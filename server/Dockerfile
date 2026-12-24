# syntax=docker/dockerfile:1
# 构建上下文为仓库根目录。
FROM mcr.microsoft.com/dotnet/sdk:11.0.101 AS restore
WORKDIR /src/server
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    NUGET_ENHANCED_MAX_NETWORK_TRY_COUNT=6 \
    NUGET_ENHANCED_NETWORK_RETRY_DELAY_MILLISECONDS=2000

# 还原层只依赖公共属性与项目文件，源码改动可复用 NuGet 缓存。
COPY server/global.json server/Directory.Build.props server/Directory.Packages.props ./
COPY server/src/Ape.Volo.Shared/*.csproj src/Ape.Volo.Shared/
COPY server/src/Ape.Volo.Common/*.csproj src/Ape.Volo.Common/
COPY server/src/Ape.Volo.Entity/*.csproj src/Ape.Volo.Entity/
COPY server/src/Ape.Volo.Core/*.csproj src/Ape.Volo.Core/
COPY server/src/Ape.Volo.Application.Contracts/*.csproj src/Ape.Volo.Application.Contracts/
COPY server/src/Ape.Volo.Application/*.csproj src/Ape.Volo.Application/
COPY server/src/Ape.Volo.Api/*.csproj src/Ape.Volo.Api/
RUN dotnet restore src/Ape.Volo.Api/Ape.Volo.Api.csproj

FROM restore AS publish
COPY server/src/ src/
RUN dotnet publish src/Ape.Volo.Api/Ape.Volo.Api.csproj \
    --configuration Release --no-restore --output /out -p:UseAppHost=false \
    && test -s /out/resources/ip/ip2region_v4.xdb \
    && test -s /out/resources/ip/ip2region_v6.xdb

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS api
WORKDIR /app
USER root
# Linux 验证码字体渲染与健康检查工具
RUN apt-get -o Acquire::Retries=4 -o Acquire::http::Timeout=30 update \
    && apt-get -o Acquire::Retries=4 -o Acquire::http::Timeout=30 install -y --no-install-recommends \
        curl fontconfig fonts-liberation \
    && rm -rf /var/lib/apt/lists/*
COPY LICENSE /usr/share/doc/ape-volo-admin/LICENSE
COPY --from=publish /out/ ./
RUN install -d -o "$APP_UID" -m 0750 /app/data /app/logs /app/wwwroot/uploads
ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    Kestrel__Limits__MaxRequestBodySize=134217728
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=45s --retries=3 \
    CMD ["curl", "--fail", "--silent", "--max-time", "4", "http://127.0.0.1:8080/health/index"]
ENTRYPOINT ["dotnet", "Ape.Volo.Api.dll"]
