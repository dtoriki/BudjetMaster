using Dtoriki.Blazor.Localization.Server.DependencyInjection;
using Dtoriki.Identity.Data.DependencyInjection;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.DependencyInjection;
using Dtoriki.Identity.Services.Errors;
using Dtoriki.Mud.Authentication;
using Dtoriki.Mud.Authentication.DependencyInjection;
using Dtoriki.OpenIddict.Data.DependencyInjection;
using Janus.Auth.Options;
using Janus.Auth.Seed;
using Janus.DataProtection.Data;
using Janus.DataProtection.Data.DependencyInjection;
using Janus.Identity.Data;
using Janus.Identity.Data.DependencyInjection;
using Janus.Mail.Data.DependencyInjection;
using Janus.Mail.Layout.DependencyInjection;
using Janus.ServiceDefaults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Janus.Auth;

/// <summary>
/// Настраивает службы и конвейер обработки запросов сервера авторизации.
/// </summary>
/// <remarks>
/// Класс-стартап используется вместо минимального API верхнего уровня, чтобы построение хоста
/// оставалось в <c>AppHostDefaultBuilder</c>, а конфигурация приложения — здесь.
/// Это разделение позволяет поднять резервный хост при сбое настройки.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class AppStartup
{
    private const string LOGIN_PATH = "/login";
    private const string ACCESS_DENIED_PATH = "/access-denied";

    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AppStartup"/>.
    /// </summary>
    /// <param name="configuration">Конфигурация приложения.</param>
    /// <param name="environment">Сведения о среде выполнения.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public AppStartup(IConfiguration configuration, IWebHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        _configuration = configuration;
        _environment = environment;
    }

    /// <summary>
    /// Регистрирует службы приложения в DI-контейнере.
    /// </summary>
    /// <param name="services">Коллекция служб.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="services"/> равна <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">Выбрасывается, если отсутствует обязательная секция конфигурации либо не настроены сертификаты для рабочей среды.</exception>
    public void ConfigureServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        AuthServerOptions authServerOptions = BindAuthServerOptions(services);

        services.AddJanusIdentityData(_configuration);

        /*
         * Ключи хранятся в базе в открытом виде: шифрование подключается здесь же методом
         * ProtectKeysWithCertificate, когда для рабочей среды появятся сертификаты.
         */
        services.AddJanusDataProtection(_configuration, JanusDataProtectionDefaults.APPLICATION_NAME);

        ConfigureIdentity(services);
        ConfigureOpenIddict(services, authServerOptions);
        ConfigureCors(services, authServerOptions);

        services.AddIdentityRegisterServices();
        services.AddSelfRegistration(_configuration);
        services.AddJanusMailQueue(_configuration);
        services.AddJanusMailLayout();
        services.AddAccountMail(
            options =>
            {
                options.ProductName = JanusApplication.NAME;
                options.BaseUrl = authServerOptions.Issuer;
            },
            _configuration);
        services.AddMudBlazorAuthentication(_configuration, options => options.LoginUrl = LOGIN_PATH);

        services.AddSingleton<OpenIddictSeeder>();
        services.AddSingleton<AdministratorSeeder>();

        services.AddJanusLanguages();
        services.AddBlazorServerLocalization();
        services.AddRazorPages();
        services
            .AddServerSideBlazor()
            .AddHubOptions(options => options.AddFilter<ClientAddressHubFilter>());
        services.AddControllers();

        services.AddDefaultServices(_configuration);
    }

    /// <summary>
    /// Настраивает конвейер обработки запросов.
    /// </summary>
    /// <param name="application">Построитель конвейера приложения.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="application"/> равен <see langword="null"/>.</exception>
    public void Configure(IApplicationBuilder application)
    {
        ArgumentNullException.ThrowIfNull(application);

        string applicationUrl = application.ApplicationServices
            .GetRequiredService<IOptions<AuthServerOptions>>()
            .Value
            .ApplicationUrl;

        if (_environment.IsDevelopment())
        {
            application.UseDeveloperExceptionPage();
        }
        else
        {
            application.UseExceptionHandler("/error");
            application.UseHsts();
        }

        application.UseHttpsRedirection();
        application.UseStaticFiles();

        application.UseRequestLocalization();
        application.UseRouting();

        /*
         * CORS подключается до аутентификации: документ обнаружения и ключи отдаёт сам OpenIddict
         * внутри UseAuthentication, и до более поздних обработчиков такой запрос не доходит.
         */
        application.UseCors();

        application.UseAuthentication();
        application.UseAuthorization();

        application.UseEndpoints(endpoints =>
        {
            endpoints.MapRazorPages();
            endpoints.MapControllers();
            endpoints.MapBlazorHub();

            /*
             * Своей главной страницы у сервера нет. Сюда приводит вход без адреса возврата: со страницы,
             * открытой напрямую, после смены пароля или по истёкшему одноразовому токену.
             */
            endpoints.MapGet("/", () => Results.Redirect(applicationUrl));
            endpoints.MapFallbackToPage("/_Host");
            endpoints.MapDefaultEndpoints();
        });
    }

    private AuthServerOptions BindAuthServerOptions(IServiceCollection services)
    {
        services
            .AddOptions<AuthServerOptions>()
            .Bind(_configuration.GetSection(AuthServerOptions.SECTION_NAME))
            .ValidateOnStart();

        AuthServerOptions options = _configuration
            .GetRequiredSection(AuthServerOptions.SECTION_NAME)
            .Get<AuthServerOptions>()
            ?? throw new InvalidOperationException(
                $"Секция конфигурации '{AuthServerOptions.SECTION_NAME}' отсутствует или не может быть привязана.");

        if (!Uri.TryCreate(options.Issuer, UriKind.Absolute, out _))
        {
            throw new InvalidOperationException(
                $"В секции конфигурации '{AuthServerOptions.SECTION_NAME}' в {nameof(AuthServerOptions.Issuer)} должен быть указан абсолютный адрес.");
        }

        if (!Uri.TryCreate(options.ApplicationUrl, UriKind.Absolute, out Uri? applicationUrl)
            || (applicationUrl.Scheme != Uri.UriSchemeHttps && applicationUrl.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException(
                $"В секции конфигурации '{AuthServerOptions.SECTION_NAME}' в {nameof(AuthServerOptions.ApplicationUrl)} должен быть указан адрес приложения.");
        }

        return options;
    }

    private static void ConfigureIdentity(IServiceCollection services)
    {
        services
            .AddIdentity<IdentityUserEntity, IdentityRoleEntity>(options => options.ApplyJanusRules())
            .AddIdentityContextStores<JanusIdentityContext>()
            .AddErrorDescriber<LocalizedIdentityErrorDescriber>()
            .AddDefaultTokenProviders()
            .AddAccountTokenProviders()
            .AddNewPasswordValidator();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = LOGIN_PATH;
            options.LogoutPath = Routes.PERFORM_LOGIN;
            options.AccessDeniedPath = ACCESS_DENIED_PATH;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
        });
    }

    /*
     * Браузерный клиент работает с другого адреса и сам запрашивает документ обнаружения, ключи и токены.
     * Разрешённые адреса берутся из RedirectUris, поэтому новый клиент не требует отдельной настройки.
     * Куки в таких запросах не нужны, и AllowCredentials намеренно не включается.
     */
    private static void ConfigureCors(IServiceCollection services, AuthServerOptions authServerOptions)
    {
        string[] origins = authServerOptions.Clients
            .Where(client => string.IsNullOrWhiteSpace(client.ClientSecret))
            .SelectMany(client => client.RedirectUris)
            .Select(redirectUri => new Uri(redirectUri, UriKind.Absolute))
            .Where(uri => uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            .Select(uri => uri.GetLeftPart(UriPartial.Authority))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins(origins)
            .WithMethods(HttpMethods.Get, HttpMethods.Post)
            .AllowAnyHeader()));
    }

    private void ConfigureOpenIddict(IServiceCollection services, AuthServerOptions authServerOptions)
    {
        services
            .AddOpenIddict()
            .AddCore(options => options.UseDtorikiOpenIddictEntities<JanusIdentityContext>())
            .AddServer(options =>
            {
                /*
                 * Издатель задан явно: ресурсные серверы сверяют его с адресом из своих настроек,
                 * а без этого он повторял бы адрес, по которому пришёл запрос.
                 */
                options.SetIssuer(authServerOptions.Issuer);

                options
                    .SetAuthorizationEndpointUris("connect/authorize")
                    .SetTokenEndpointUris("connect/token")
                    .SetUserInfoEndpointUris("connect/userinfo")
                    .SetEndSessionEndpointUris("connect/logout");

                options
                    .AllowAuthorizationCodeFlow()
                    .RequireProofKeyForCodeExchange()
                    .AllowRefreshTokenFlow()
                    .AllowClientCredentialsFlow();

                options.RegisterScopes(
                    Scopes.OpenId,
                    Scopes.Profile,
                    Scopes.Email,
                    Scopes.Roles,
                    Scopes.OfflineAccess,
                    JanusScopes.BUDGET_API,
                    JanusScopes.AUTH_API);

                options.SetAccessTokenLifetime(authServerOptions.AccessTokenLifetime);
                options.SetRefreshTokenLifetime(authServerOptions.RefreshTokenLifetime);

                /*
                 * Access-токен выдаётся подписанным, но не зашифрованным: ресурсный сервер
                 * проверяет подпись локально по JWKS, без обращения к auth-серверу.
                 * Шифрование потребовало бы раздачи ключа расшифровки каждому ресурсному серверу.
                 */
                options.DisableAccessTokenEncryption();

                ConfigureCertificates(options);

                options
                    .UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough()
                    .EnableUserInfoEndpointPassthrough()
                    .EnableEndSessionEndpointPassthrough()
                    .EnableStatusCodePagesIntegration();
            })
            .AddValidation(options =>
            {
                options.UseLocalServer();
                options.UseAspNetCore();
            });
    }

    private void ConfigureCertificates(OpenIddictServerBuilder options)
    {
        if (_environment.IsDevelopment())
        {
            options
                .AddDevelopmentEncryptionCertificate()
                .AddDevelopmentSigningCertificate();

            return;
        }

        /*
         * Сертификаты разработки хранятся в профиле пользователя и пересоздаются при его смене,
         * из-за чего все ранее выданные токены становятся невалидными. Для рабочей среды
         * ключи должны приходить из защищённого хранилища.
         */
        throw new InvalidOperationException(
            "Не сконфигурированы сертификаты подписи и шифрования для рабочей среды. "
            + "Замените этот блок загрузкой сертификатов из защищённого хранилища.");
    }
}
