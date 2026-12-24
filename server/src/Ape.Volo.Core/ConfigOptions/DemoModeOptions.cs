using Ape.Volo.Common.Attributes;

namespace Ape.Volo.Core.ConfigOptions;

/// <summary>
/// 演示模式只读保护配置
/// </summary>
[OptionsSettings]
public class DemoModeOptions
{
    /// <summary>
    /// 默认拦截提示信息
    /// </summary>
    public const string DefaultMessage = "当前为演示环境，禁止修改或删除数据！";

    /// <summary>
    /// 是否启用演示模式只读保护并注入过滤器
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 是否同时拦截导出与下载接口
    /// </summary>
    public bool BlockDownloads { get; set; } = true;

    /// <summary>
    /// 拦截请求时返回给客户端的提示文案
    /// </summary>
    public string Message { get; set; } = DefaultMessage;

    /// <summary>
    /// 演示模式下额外放行的路由规则列表
    /// </summary>
    public string[] AllowedRoutes { get; set; } = [];
}
