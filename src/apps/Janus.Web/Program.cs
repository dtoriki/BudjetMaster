using System.Globalization;
using Dtoriki.Blazor.Localization;
using Dtoriki.Blazor.Localization.DependencyInjection;
using Janus.Mud.DependencyInjection;
using Janus.Web.Options;
using Janus.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

namespace Janus.Web;

/// <summary>
/// Точка входа веб-приложения Janus. Приложение целиком работает в браузере.
/// </summary>
internal sealed class Program
{
    private const string API_SCOPE = "budget-api";

    // Порядок совпадает с атрибутом data-languages в index.html: первый язык действует по умолчанию.
    private static readonly CultureInfo[] _languages = [CultureInfo.GetCultureInfo("ru"), CultureInfo.GetCultureInfo("en")];

    /// <summary>
    /// Запускает приложение.
    /// </summary>
    /// <param name="args">Аргументы запуска.</param>
    /// <returns>Задача, которая не завершается, пока открыта страница.</returns>
    public static async Task Main(string[] args)
    {
        WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.RootComponents.Add<App>("#app");
        builder.RootComponents.Add<HeadOutlet>("head::after");

        WebOptions options = GetOptions(builder.Configuration);

        builder.Services.AddJanusMud();
        builder.Services.AddBlazorLocalization();
        builder.Services.Configure<BlazorLocalizationOptions>(localization => localization.Languages = _languages);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<HomeViewStorage>();

        ConfigureAuthentication(builder.Services, options);

        await using WebAssemblyHost host = builder.Build();

        await ApplyLanguageAsync(host.Services.GetRequiredService<IJSRuntime>());
        await host.RunAsync();
    }

    // Токен добавляется только к запросам к API бюджета: другим адресам он попасть не должен.
    private static void ConfigureAuthentication(IServiceCollection services, WebOptions options)
    {
        services.AddOidcAuthentication(authentication =>
        {
            authentication.ProviderOptions.Authority = options.Authority;
            authentication.ProviderOptions.ClientId = options.ClientId;
            authentication.ProviderOptions.ResponseType = "code";
            authentication.ProviderOptions.DefaultScopes.Add("email");
            authentication.ProviderOptions.DefaultScopes.Add("offline_access");
            authentication.ProviderOptions.DefaultScopes.Add(API_SCOPE);
            authentication.AuthenticationPaths.LogOutSucceededPath = string.Empty;
        });

        services
            .AddHttpClient<BudgetClient>(client => client.BaseAddress = new Uri(options.ApiAddress))
            .AddHttpMessageHandler(provider => provider
                .GetRequiredService<AuthorizationMessageHandler>()
                .ConfigureHandler(authorizedUrls: [options.ApiAddress], scopes: [API_SCOPE]));
    }

    // Язык уже выбран в language.js и записан в атрибут lang элемента html.
    private static async Task ApplyLanguageAsync(IJSRuntime jsRuntime)
    {
        string? name = null;

        try
        {
            name = await jsRuntime.InvokeAsync<string?>("document.documentElement.getAttribute", "lang");
        }
        catch (JSException)
        {
            // Без атрибута действует язык по умолчанию.
        }

        CultureInfo culture = _languages.FirstOrDefault(language => language.Name == name) ?? _languages[0];

        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
    }

    private static WebOptions GetOptions(IConfiguration configuration)
    {
        WebOptions options = configuration.GetSection(WebOptions.SECTION_NAME).Get<WebOptions>() ?? new WebOptions();

        if (string.IsNullOrWhiteSpace(options.Authority) || string.IsNullOrWhiteSpace(options.ApiAddress))
        {
            throw new InvalidOperationException(
                $"В секции конфигурации '{WebOptions.SECTION_NAME}' должны быть заданы {nameof(WebOptions.Authority)} и {nameof(WebOptions.ApiAddress)}.");
        }

        return options;
    }
}
