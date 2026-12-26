using Dtoriki.Identity.Data.DependencyInjection;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.DependencyInjection;
using Dtoriki.Identity.Services.Errors;
using Janus.Api.Auth.Authorization;
using Janus.Api.Auth.Options;
using Janus.DataProtection.Data;
using Janus.DataProtection.Data.DependencyInjection;
using Janus.Identity.Data;
using Janus.Identity.Data.DependencyInjection;
using Janus.Mail.Data.DependencyInjection;
using Janus.Mail.Layout.DependencyInjection;
using Janus.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using OpenIddict.Validation.AspNetCore;

namespace Janus.Api.Auth;

/// <summary>
/// Настраивает службы и конвейер обработки запросов API профиля, пользователей и ролей.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class AppStartup
{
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
    /// <exception cref="InvalidOperationException">Выбрасывается, если секция <c>AuthApi</c> отсутствует либо в ней не заданы издатель или ресурс.</exception>
    public void ConfigureServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        AuthApiOptions options = GetAuthApiOptions();

        services.AddJanusIdentityData(_configuration);

        /*
         * Ссылку из письма проверяет сервер авторизации, поэтому код в ней должен быть защищён его ключами.
         * Они лежат в той же базе, и для них нужно то же имя приложения.
         */
        services.AddJanusDataProtection(_configuration, JanusDataProtectionDefaults.APPLICATION_NAME);

        ConfigureIdentity(services);
        ConfigureAuthentication(services, options);
        ConfigureAuthorization(services);

        services.AddJanusMailQueue(_configuration);
        services.AddJanusMailLayout();
        services.AddAccountMail(
            mail =>
            {
                mail.ProductName = JanusApplication.NAME;
                mail.BaseUrl = options.Issuer;
            },
            _configuration);

        services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
            .WithOrigins(options.AllowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()));

        services.AddJanusLanguages();
        services.AddProblemDetails();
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

        application.UseExceptionHandler();

        if (!_environment.IsDevelopment())
        {
            application.UseHsts();
        }

        application.UseHttpsRedirection();

        application.UseRequestLocalization();
        application.UseRouting();
        application.UseCors();

        application.UseAuthentication();
        application.UseAuthorization();

        application.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
            endpoints.MapDefaultEndpoints();
        });
    }

    /*
     * AddIdentityCore вместо AddIdentity: API принимает только токены, и схемы аутентификации по кукам ему не нужны.
     * Правила учётных записей те же, что у сервера авторизации, иначе одно приложение отклоняло бы записи другого.
     */
    private static void ConfigureIdentity(IServiceCollection services)
    {
        services
            .AddIdentityCore<IdentityUserEntity>(options => options.ApplyJanusRules())
            .AddRoles<IdentityRoleEntity>()
            .AddIdentityContextStores<JanusIdentityContext>()
            .AddErrorDescriber<LocalizedIdentityErrorDescriber>()
            .AddAccountTokenProviders()
            .AddNewPasswordValidator();

        services.AddIdentityRegisterServices();
    }

    /*
     * Подпись проверяется открытыми ключами, которые сервер авторизации публикует сам. Ключ расшифровки
     * не нужен: access-токены подписаны, но не зашифрованы.
     */
    private static void ConfigureAuthentication(IServiceCollection services, AuthApiOptions authApiOptions)
    {
        services
            .AddOpenIddict()
            .AddValidation(options =>
            {
                options.SetIssuer(authApiOptions.Issuer);
                options.AddAudiences(authApiOptions.Audience);
                options.UseSystemNetHttp();
                options.UseAspNetCore();
            });

        services.AddAuthentication(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    private static void ConfigureAuthorization(IServiceCollection services)
    {
        AuthorizationPolicy userPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new ActiveUserRequirement())
            .Build();

        AuthorizationPolicy administratorPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new ActiveUserRequirement(JanusRoles.ADMINISTRATOR))
            .Build();

        services
            .AddAuthorizationBuilder()
            .SetDefaultPolicy(userPolicy)
            .AddPolicy(AuthApiPolicies.ADMINISTRATOR, administratorPolicy);

        services.AddScoped<IAuthorizationHandler, ActiveUserHandler>();
    }

    private AuthApiOptions GetAuthApiOptions()
    {
        AuthApiOptions options = _configuration
            .GetRequiredSection(AuthApiOptions.SECTION_NAME)
            .Get<AuthApiOptions>()
            ?? new AuthApiOptions();

        // Без ресурса проверка токена приняла бы и токен, выданный для другого API.
        if (string.IsNullOrWhiteSpace(options.Issuer) || string.IsNullOrWhiteSpace(options.Audience))
        {
            throw new InvalidOperationException(
                $"В секции конфигурации '{AuthApiOptions.SECTION_NAME}' должны быть заданы {nameof(AuthApiOptions.Issuer)} и {nameof(AuthApiOptions.Audience)}.");
        }

        return options;
    }
}
