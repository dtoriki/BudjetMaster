using Dtoriki.BudjetMaster.Auth.Options;
using Dtoriki.BudjetMaster.Auth.Seed;
using Dtoriki.BudjetMaster.DataProtection.Data.DependencyInjection;
using Dtoriki.BudjetMaster.ServiceDefaults;
using Dtoriki.BudjetMaster.Identity.Data;
using Dtoriki.BudjetMaster.Identity.Data.DependencyInjection;
using Dtoriki.Identity.Data.DependencyInjection;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.DependencyInjection;
using Dtoriki.Mud.Authentication;
using Dtoriki.Mud.Authentication.DependencyInjection;
using Dtoriki.OpenIddict.Data.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Dtoriki.BudjetMaster.Auth;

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
    private const string DATA_PROTECTION_APPLICATION_NAME = "Dtoriki.BudjetMaster.Auth";
    private const string LOGIN_PATH = "/login";
    private const string ACCESS_DENIED_PATH = "/access-denied";
    private const int PASSWORD_MIN_LENGTH = 12;
    private const int LOCKOUT_MAX_FAILED_ATTEMPTS = 5;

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

        services.AddBudjetMasterIdentityData(_configuration);

        /*
         * Ключи хранятся в базе в открытом виде: шифрование подключается здесь же методом
         * ProtectKeysWithCertificate, когда для рабочей среды появятся сертификаты.
         */
        services.AddBudjetMasterDataProtection(_configuration, DATA_PROTECTION_APPLICATION_NAME);

        ConfigureIdentity(services);
        ConfigureOpenIddict(services, authServerOptions);
        ConfigureCors(services, authServerOptions);

        services.AddIdentityRegisterServices();
        services.AddMudBlazorAuthentication(_configuration, options => options.LoginUrl = LOGIN_PATH);

        services.AddSingleton<OpenIddictSeeder>();

        services.AddRazorPages();
        services.AddServerSideBlazor();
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

        return _configuration
            .GetRequiredSection(AuthServerOptions.SECTION_NAME)
            .Get<AuthServerOptions>()
            ?? throw new InvalidOperationException(
                $"Секция конфигурации '{AuthServerOptions.SECTION_NAME}' отсутствует или не может быть привязана.");
    }

    private static void ConfigureIdentity(IServiceCollection services)
    {
        services
            .AddIdentity<IdentityUserEntity, IdentityRoleEntity>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedAccount = false;
                options.Password.RequiredLength = PASSWORD_MIN_LENGTH;
                options.Lockout.MaxFailedAccessAttempts = LOCKOUT_MAX_FAILED_ATTEMPTS;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

                /*
                 * Имена клеймов приводятся к схеме OpenID Connect: без этого в токен попадут
                 * длинные URI-клеймы WS-Federation, которых клиенты не ожидают.
                 */
                options.ClaimsIdentity.UserIdClaimType = Claims.Subject;
                options.ClaimsIdentity.UserNameClaimType = Claims.Name;
                options.ClaimsIdentity.RoleClaimType = Claims.Role;
                options.ClaimsIdentity.EmailClaimType = Claims.Email;
            })
            .AddIdentityContextStores<BudjetMasterIdentityContext>()
            .AddDefaultTokenProviders();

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
            .AddCore(options => options.UseDtorikiOpenIddictEntities<BudjetMasterIdentityContext>())
            .AddServer(options =>
            {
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
                    "budget-api");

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
