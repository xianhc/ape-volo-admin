using Ape.Volo.Core.ConfigOptions;
using Ape.Volo.Shared.Attributes;
using Ape.Volo.Shared.Exceptions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace Ape.Volo.Api.ActionFilters;

/// <summary>
/// 演示模式只读保护过滤器
/// </summary>
public sealed class DemoFilter : IAsyncActionFilter, IOrderedFilter
{
    private readonly IOptionsMonitor<DemoModeOptions> _options;

    /// <summary>
    /// 初始化演示模式过滤器
    /// </summary>
    /// <param name="options">演示模式配置监视器</param>
    public DemoFilter(IOptionsMonitor<DemoModeOptions> options)
    {
        _options = options;
    }

    /// <summary>
    /// 先于操作日志过滤器执行，避免被拦截的演示请求写入操作日志
    /// </summary>
    public int Order => -1000;

    /// <summary>
    /// 在演示模式下拦截未放行的写操作与受控下载请求
    /// </summary>
    /// <param name="context">Action 执行上下文</param>
    /// <param name="next">后续管道委托</param>
    /// <exception cref="DemoRequestException">演示模式下命中拦截规则</exception>
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var currentOptions = _options.CurrentValue;
        if (!currentOptions.Enabled)
        {
            await next();
            return;
        }

        var isMarkedAllowed = context.ActionDescriptor.EndpointMetadata
            .OfType<AllowInDemoModeAttribute>()
            .Any();
        if (isMarkedAllowed)
        {
            await next();
            return;
        }

        var request = context.HttpContext.Request;
        var method = request.Method;
        var path = request.Path.Value ?? string.Empty;
        if (DemoModePolicy.IsRouteAllowed(method, path, currentOptions))
        {
            await next();
            return;
        }

        if (DemoModePolicy.IsDownloadRequest(path))
        {
            if (currentOptions.BlockDownloads)
            {
                throw new DemoRequestException(DemoModePolicy.ResolveMessage(currentOptions));
            }

            await next();
            return;
        }

        if (!DemoModePolicy.IsSafeReadMethod(method))
        {
            throw new DemoRequestException(DemoModePolicy.ResolveMessage(currentOptions));
        }

        await next();
    }
}
