using Janus.Api.Authorization;
using Janus.Api.Options;
using Janus.Api.Services;
using Janus.Budget.Data.DependencyInjection;
using Janus.Identity.Data;
using Janus.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;

namespace Janus.Api;

/// <summary>
/// Настраивает службы и конвейер обработки запросов API бюджета.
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
    /// <exception cref="InvalidOperationException">Выбрасывается, если секция <c>Api</c> отсутствует либо в ней не заданы издатель или ресурс.</exception>
    public void ConfigureServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        ApiOptions options = GetApiOptions();

        services.AddJanusBudgetData(_configuration);
        services.AddScoped<BudgetReader>();
        services.AddScoped<BudgetWriter>();

        ConfigureAuthentication(services, options);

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
     * Подпись проверяется открытыми ключами, которые сервер авторизации публикует сам. Субъект токена
     * Client Credentials — идентификатор клиента, а не пользователя, и счетов у него нет.
     */
    private static void ConfigureAuthentication(IServiceCollection services, ApiOptions apiOptions)
    {
        services
            .AddOpenIddict()
            .AddValidation(options =>
            {
                options.SetIssuer(apiOptions.Issuer);
                options.AddAudiences(apiOptions.Audience);
                options.UseSystemNetHttp();
                options.UseAspNetCore();
            });

        services.AddAuthentication(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);

        AuthorizationPolicy userPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context => context.User.HasScope(JanusScopes.BUDGET_API) && context.User.GetUserId() is not null)
            .Build();

        services.AddAuthorizationBuilder().SetDefaultPolicy(userPolicy);
    }

    private ApiOptions GetApiOptions()
    {
        ApiOptions options = _configuration
            .GetRequiredSection(ApiOptions.SECTION_NAME)
            .Get<ApiOptions>()
            ?? new ApiOptions();

        // Без ресурса проверка токена приняла бы и токен, выданный для другого API.
        if (string.IsNullOrWhiteSpace(options.Issuer) || string.IsNullOrWhiteSpace(options.Audience))
        {
            throw new InvalidOperationException(
                $"В секции конфигурации '{ApiOptions.SECTION_NAME}' должны быть заданы {nameof(ApiOptions.Issuer)} и {nameof(ApiOptions.Audience)}.");
        }

        return options;
    }
}
