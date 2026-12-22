﻿namespace Ape.Volo.Api.Extensions;

/// <summary>
/// 启动期密钥校验
/// </summary>
public static class SecretValidationExtensions
{
    /// <summary>
    /// 校验运行必需的密钥已通过配置、环境变量或用户机密提供
    /// </summary>
    /// <param name="configuration">配置根</param>
    public static void ValidateRequiredSecrets(this IConfiguration configuration)
    {
        Require(configuration, "System:HmacSecret", "生成 AppSecret 用的 HMAC 密钥", minLength: 16);
    }

    /// <summary>
    /// 读取并校验单个密钥。
    /// </summary>
    /// <param name="configuration">配置根</param>
    /// <param name="key">配置键</param>
    /// <param name="description">用途说明，写入异常信息</param>
    /// <param name="minLength">最小长度</param>
    /// <exception cref="InvalidOperationException">缺失或过短</exception>
    private static string Require(IConfiguration configuration, string key, string description, int minLength = 1)
    {
        var value = configuration[key];
        if (string.IsNullOrWhiteSpace(value) || value.Length < minLength)
        {
            throw new InvalidOperationException(
                $"缺少必需配置 {key}（{description}）。请通过 appsettings.Development.json、" +
                $"环境变量或 dotnet user-secrets 提供，长度至少 {minLength}。");
        }

        return value;
    }
}
