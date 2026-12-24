namespace Ape.Volo.Shared.Attributes;

/// <summary>
/// 声明控制器或接口方法在演示模式下允许执行
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
public sealed class AllowInDemoModeAttribute : Attribute;
