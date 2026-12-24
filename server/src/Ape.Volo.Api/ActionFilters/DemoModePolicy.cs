using Ape.Volo.Core.ConfigOptions;

namespace Ape.Volo.Api.ActionFilters;

/// <summary>
/// 演示模式路由放行与下载拦截规则判断
/// </summary>
public static class DemoModePolicy
{
    /// <summary>
    /// 演示模式下默认放行的只读与会话路由
    /// </summary>
    private static readonly string[] BuiltInAllowedRoutes =
    [
        "POST /api/auth/login",
        "POST /api/auth/refresh-token",
        "DELETE /api/auth/logout",
        "POST /api/menu/build-tree"
    ];

    /// <summary>
    /// 判断请求方法是否属于无副作用读取请求
    /// </summary>
    /// <param name="method">HTTP 请求方法</param>
    public static bool IsSafeReadMethod(string method) =>
        HttpMethods.IsGet(method) ||
        HttpMethods.IsHead(method) ||
        HttpMethods.IsOptions(method);

    /// <summary>
    /// 判断请求是否命中内置或配置的放行规则
    /// </summary>
    /// <param name="method">HTTP 请求方法</param>
    /// <param name="path">请求路径</param>
    /// <param name="options">演示模式配置</param>
    public static bool IsRouteAllowed(string method, string path, DemoModeOptions options)
    {
        var normalizedPath = NormalizePath(path);
        foreach (var builtInRule in BuiltInAllowedRoutes)
        {
            if (MatchesRule(method, normalizedPath, builtInRule))
            {
                return true;
            }
        }

        if (options.AllowedRoutes is not { Length: > 0 })
        {
            return false;
        }

        foreach (var configuredRule in options.AllowedRoutes)
        {
            if (MatchesRule(method, normalizedPath, configuredRule))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 判断请求路径是否属于导出或下载接口
    /// </summary>
    /// <param name="path">请求路径</param>
    public static bool IsDownloadRequest(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        foreach (var segment in segments)
        {
            if (segment.Equals("download", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 解析生效的演示模式提示文案
    /// </summary>
    /// <param name="options">演示模式配置</param>
    public static string ResolveMessage(DemoModeOptions options) =>
        string.IsNullOrWhiteSpace(options.Message) ? DemoModeOptions.DefaultMessage : options.Message.Trim();

    /// <summary>
    /// 判断单条放行规则是否匹配当前请求
    /// </summary>
    /// <param name="method">HTTP 请求方法</param>
    /// <param name="normalizedPath">已规范化的请求路径</param>
    /// <param name="rawRule">放行规则文本</param>
    private static bool MatchesRule(string method, string normalizedPath, string? rawRule)
    {
        if (string.IsNullOrWhiteSpace(rawRule))
        {
            return false;
        }

        var trimmed = rawRule.Trim();
        var rulePath = trimmed;
        var spaceIndex = trimmed.IndexOf(' ');
        if (spaceIndex > 0)
        {
            var ruleMethod = trimmed[..spaceIndex].Trim();
            if (!ruleMethod.Equals("*", StringComparison.Ordinal) &&
                !ruleMethod.Equals(method, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            rulePath = trimmed[(spaceIndex + 1)..].Trim();
        }

        if (string.IsNullOrWhiteSpace(rulePath))
        {
            return false;
        }

        if (rulePath.EndsWith("/*", StringComparison.Ordinal))
        {
            var prefix = NormalizePath(rulePath[..^2]);
            return normalizedPath.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
                   normalizedPath.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);
        }

        if (rulePath.EndsWith('*'))
        {
            var prefix = NormalizePath(rulePath[..^1]);
            return normalizedPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        var normalizedRulePath = NormalizePath(rulePath);
        return normalizedPath.Equals(normalizedRulePath, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 统一补齐前导斜杠并移除末尾多余斜杠
    /// </summary>
    /// <param name="path">原始路径文本</param>
    private static string NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/";
        }

        var trimmed = path.Trim();
        if (!trimmed.StartsWith('/'))
        {
            trimmed = "/" + trimmed;
        }

        return trimmed.Length > 1 ? trimmed.TrimEnd('/') : trimmed;
    }
}
