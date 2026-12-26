using System.Globalization;
using System.Net;
using Dtoriki.Blazor.Localization.Components;
using Dtoriki.Blazor.Localization.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Moq;

namespace Dtoriki.Blazor.Localization.Tests;

/*
 * Выводит LanguageProvider с содержимым без браузера. Страница открыта на русском языке, доступен и английский.
 * Вместо словаря используется имя текущей культуры: по нему видно, на каком языке прочитан текст.
 */
internal sealed class LanguagePage : IAsyncDisposable
{
    private readonly ServiceProvider _provider;
    private readonly HtmlRenderer _renderer;
    private HtmlRootComponent _root;

    public LanguageProvider Language { get; private set; }

    private LanguagePage()
    {
        Mock<IStringLocalizer<object>> localizer = new();
        localizer
            .Setup(texts => texts[It.IsAny<string>()])
            .Returns((string name) => new LocalizedString(name, CultureInfo.CurrentUICulture.Name));

        _provider = new ServiceCollection()
            .AddLogging()
            .AddBlazorLocalization()
            .Configure<RequestLocalizationOptions>(options => options.SupportedUICultures =
            [
                CultureInfo.GetCultureInfo("ru"),
                CultureInfo.GetCultureInfo("en"),
            ])
            .AddSingleton(localizer.Object)
            .AddSingleton(Mock.Of<IJSRuntime>())
            .BuildServiceProvider();
        _renderer = new HtmlRenderer(_provider, _provider.GetRequiredService<ILoggerFactory>());
    }

    public static async Task<LanguagePage> OpenAsync(RenderFragment content)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru");
        LanguagePage page = new();
        await page.RenderAsync(content);

        return page;
    }

    public CircuitCulture CircuitCulture => _provider.GetRequiredService<CircuitCulture>();

    public Task ExecuteAsync(Func<Task> action)
    {
        return _renderer.Dispatcher.InvokeAsync(action);
    }

    public Task ChangeLanguageAsync(string language)
    {
        return _renderer.Dispatcher.InvokeAsync(() => Language.OnLanguageChanged(language));
    }

    public Task<string> GetHtmlAsync()
    {
        return _renderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(_root.ToHtmlString()));
    }

    public async ValueTask DisposeAsync()
    {
        await _renderer.DisposeAsync();
        await _provider.DisposeAsync();
    }

    private Task RenderAsync(RenderFragment content)
    {
        RenderFragment page = builder =>
        {
            builder.OpenComponent<LanguageProvider>(0);
            builder.AddComponentParameter(1, nameof(LanguageProvider.ChildContent), content);
            builder.AddComponentReferenceCapture(2, reference => Language = (LanguageProvider)reference);
            builder.CloseComponent();
        };

        return _renderer.Dispatcher.InvokeAsync(async () => _root = await _renderer.RenderComponentAsync<FragmentHost>(
            ParameterView.FromDictionary(new Dictionary<string, object> { [nameof(FragmentHost.Content)] = page })));
    }

    private sealed class FragmentHost : ComponentBase
    {
        [Parameter]
        public RenderFragment Content { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.AddContent(0, Content);
        }
    }
}
