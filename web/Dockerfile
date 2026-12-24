# syntax=docker/dockerfile:1
# 构建上下文为仓库根目录。
FROM node:24-bookworm-slim AS build
WORKDIR /src/web
ENV CI=true \
    npm_config_fetch_retries=5 \
    npm_config_fetch_timeout=120000 \
    NODE_OPTIONS=--max-old-space-size=4096
RUN npm install --global --no-audit --no-fund pnpm@12.3.4
COPY web/package.json web/pnpm-lock.yaml ./
RUN --mount=type=cache,target=/pnpm/store,sharing=locked \
    pnpm install --frozen-lockfile --store-dir=/pnpm/store --fetch-timeout=120000
COPY web/ ./
RUN pnpm run build

# 适用于前置 1Panel OpenResty / Nginx 统一终止 HTTPS 的非 root 轻量静态容器
FROM nginx:1.30-alpine AS web
COPY LICENSE /usr/share/doc/ape-volo-admin/LICENSE
COPY deploy/nginx/web-behind-proxy.conf /etc/nginx/nginx.conf
COPY --from=build /src/web/dist/ /srv/web/
USER nginx
EXPOSE 8080
STOPSIGNAL SIGQUIT
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 \
    CMD ["wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/healthz"]
ENTRYPOINT ["nginx", "-c", "/etc/nginx/nginx.conf", "-g", "daemon off;"]
