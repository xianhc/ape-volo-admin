﻿using Ape.Volo.Api.Imaging;
using Ape.Volo.Api.Storage;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ape.Volo.Api.Extensions;

/// <summary>
/// 宿主适配器注册
/// </summary>
public static class HostServicesExtensions
{
    /// <summary>
    /// 注册宿主对应用端口的实现
    /// </summary>
    /// <param name="services">服务集合</param>
    public static IServiceCollection AddHostServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IClientEnvironment, ClientEnvironment>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<IFileTypeResolver, FileTypeResolver>();
        services.AddSingleton<ICaptchaImageGenerator, CaptchaImageGenerator>();
        return services;
    }
}
