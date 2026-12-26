using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Moq;
using MudBlazor.Services;

namespace Janus.Mud.Tests;

// Выводит компонент в HTML без браузера: вызовы JavaScript получает Mock.
internal sealed class ComponentRenderer : IAsyncDisposable
{
    private readonly ServiceProvider _provider;
    private readonly HtmlRenderer _renderer;

    public ComponentRenderer()
    {
        _provider = new ServiceCollection()
            .AddLogging()
            .AddLocalization()
            .Configure<RequestLocalizationOptions>(options => options.SupportedUICultures =
            [
                CultureInfo.GetCultureInfo("ru"),
                CultureInfo.GetCultureInfo("en"),
            ])
            .AddMudServices()
            .AddSingleton(JsRuntime.Object)
            .BuildServiceProvider();
        _renderer = new HtmlRenderer(_provider, _provider.GetRequiredService<ILoggerFactory>());
    }

    public Mock<IJSRuntime> JsRuntime { get; } = new();

    public Task<string> RenderAsync<TComponent>(Dictionary<string, object?> parameters)
        where TComponent : IComponent
    {
        return RenderAsync<TComponent>(parameters, () => Task.CompletedTask);
    }

    // Выполняет действие после первого вывода и возвращает разметку, которая получилась в итоге.
    public Task<string> RenderAsync<TComponent>(Dictionary<string, object?> parameters, Func<Task> action)
        where TComponent : IComponent
    {
        return _renderer.Dispatcher.InvokeAsync(async () =>
        {
            Microsoft.AspNetCore.Components.Web.HtmlRendering.HtmlRootComponent component =
                await _renderer.RenderComponentAsync<TComponent>(ParameterView.FromDictionary(parameters));
            await action();

            return WebUtility.HtmlDecode(component.ToHtmlString());
        });
    }

    public async ValueTask DisposeAsync()
    {
        await _renderer.DisposeAsync();
        await _provider.DisposeAsync();
    }
}
