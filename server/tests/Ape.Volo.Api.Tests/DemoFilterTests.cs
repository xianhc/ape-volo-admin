using Ape.Volo.Api.ActionFilters;
using Ape.Volo.Application.Contracts.Identity.Menus;
using Ape.Volo.Core.ConfigOptions;
using Ape.Volo.Shared.Attributes;
using Ape.Volo.Shared.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Xunit;

namespace Ape.Volo.Api.Tests;

/// <summary>
/// 演示模式只读保护过滤器与放行规则测试
/// </summary>
public class DemoFilterTests
{
    [Fact]
    public async Task BlocksMutationsAndDownloadsWhenEnabled()
    {
        var filter = CreateFilter(new DemoModeOptions
        {
            Enabled = true,
            BlockDownloads = true,
            Message = "演示环境禁止修改"
        });

        var createException = await Assert.ThrowsAsync<DemoRequestException>(() =>
            ExecuteAsync(filter, HttpMethods.Post, "/api/user/create"));
        Assert.Equal("演示环境禁止修改", createException.Message);

        await Assert.ThrowsAsync<DemoRequestException>(() =>
            ExecuteAsync(filter, HttpMethods.Put, "/api/user/update"));

        await Assert.ThrowsAsync<DemoRequestException>(() =>
            ExecuteAsync(filter, HttpMethods.Delete, "/api/user/delete"));

        await Assert.ThrowsAsync<DemoRequestException>(() =>
            ExecuteAsync(filter, HttpMethods.Post, "/api/user/download"));

        await Assert.ThrowsAsync<DemoRequestException>(() =>
            ExecuteAsync(filter, HttpMethods.Get, "/api/online/download"));
    }

    [Fact]
    public async Task AllowsSafeReadsBuiltInAuthAndMenuTreeAndConfiguredRoutes()
    {
        var filter = CreateFilter(new DemoModeOptions
        {
            Enabled = true,
            BlockDownloads = true,
            AllowedRoutes =
            [
                "POST /api/custom/allowed",
                "/api/public-demo/*"
            ]
        });

        Assert.True(await ExecuteAsync(filter, HttpMethods.Get, "/api/user/get-list"));
        Assert.True(await ExecuteAsync(filter, HttpMethods.Head, "/health/index"));
        Assert.True(await ExecuteAsync(filter, HttpMethods.Options, "/api/user/create"));
        Assert.True(await ExecuteAsync(filter, HttpMethods.Post, "/api/auth/login"));
        Assert.True(await ExecuteAsync(filter, HttpMethods.Post, "/api/auth/refresh-token"));
        Assert.True(await ExecuteAsync(filter, HttpMethods.Delete, "/api/auth/logout"));
        Assert.True(await ExecuteAsync(filter, HttpMethods.Post, "/api/menu/build-tree"));
        Assert.True(await ExecuteAsync(filter, HttpMethods.Post, "/api/custom/allowed"));
        Assert.True(await ExecuteAsync(filter, HttpMethods.Put, "/api/public-demo/items/1"));
        Assert.True(await ExecuteAsync(filter, HttpMethods.Post, "/api/any/marked", new AllowInDemoModeAttribute()));

        await Assert.ThrowsAsync<DemoRequestException>(() =>
            ExecuteAsync(filter, HttpMethods.Delete, "/api/custom/allowed"));
    }

    [Fact]
    public async Task AllowsDownloadsWhenBlockDownloadsIsDisabled()
    {
        var filter = CreateFilter(new DemoModeOptions
        {
            Enabled = true,
            BlockDownloads = false
        });

        Assert.True(await ExecuteAsync(filter, HttpMethods.Get, "/api/online/download"));
        Assert.True(await ExecuteAsync(filter, HttpMethods.Post, "/api/user/download"));
        await Assert.ThrowsAsync<DemoRequestException>(() =>
            ExecuteAsync(filter, HttpMethods.Post, "/api/user/create"));
    }

    [Fact]
    public void MenuBuildTreeContractDeclaresAllowInDemoMode()
    {
        var method = typeof(IMenuService).GetMethod(nameof(IMenuService.BuildTreeAsync));
        Assert.NotNull(method);
        Assert.True(method!.IsDefined(typeof(AllowInDemoModeAttribute), inherit: true));
    }

    private static DemoFilter CreateFilter(DemoModeOptions options) =>
        new(new StaticOptionsMonitor<DemoModeOptions>(options));

    private static async Task<bool> ExecuteAsync(
        DemoFilter filter,
        string method,
        string path,
        params object[] metadata)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = method;
        httpContext.Request.Path = path;
        var descriptor = new ActionDescriptor
        {
            EndpointMetadata = [.. metadata]
        };
        var actionContext = new ActionContext(httpContext, new RouteData(), descriptor);
        var executingContext = new ActionExecutingContext(
            actionContext,
            [],
            new Dictionary<string, object?>(),
            controller: new object());

        var executed = false;
        await filter.OnActionExecutionAsync(executingContext, () =>
        {
            executed = true;
            return Task.FromResult(new ActionExecutedContext(actionContext, [], controller: new object()));
        });
        return executed;
    }

    private sealed class StaticOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;

        public T Get(string? name) => value;

        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
