using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Accounts;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Sign;
using Dtoriki.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Dtoriki.Identity.Services.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для регистрации служб Identity в DI-контейнере.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует службу регистрации и удаления пользователей.
        /// </summary>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Служба регистрируется с временем жизни scoped, поскольку зависит от
        /// <c>UserManager</c> и <c>RoleManager</c>, привязанных к области запроса.
        /// </remarks>
        public IServiceCollection AddIdentityRegisterServices()
        {
            services.AddLocalization();
            services.TryAddScoped<IUserRegisterService, UserRegisterService>();

            return services;
        }

        /// <summary>
        /// Регистрирует службу самостоятельной регистрации пользователей.
        /// </summary>
        /// <param name="configuration">Конфигурация, содержащая секцию <c>SelfRegistration</c>. Может быть <see langword="null"/> — тогда применяются значения по умолчанию.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Служба регистрируется как singleton, поскольку хранит счётчики попыток. Для её работы нужны
        /// службы, которые добавляют <c>AddIdentityRegisterServices</c>, <c>AddSign</c> и <c>AddAccountMail</c>.
        /// </remarks>
        public IServiceCollection AddSelfRegistration(IConfiguration? configuration = null)
        {
            services.AddLocalization();

            OptionsBuilder<SelfRegistrationOptions> optionsBuilder = services
                .AddOptions<SelfRegistrationOptions>()
                .Validate(
                    options => options.PermitLimit > 0 && options.Window > TimeSpan.Zero,
                    $"В секции '{SelfRegistrationOptions.SECTION_NAME}' лимит и период должны быть больше нуля.")
                .ValidateOnStart();

            if (configuration is not null)
            {
                optionsBuilder.Bind(configuration.GetSection(SelfRegistrationOptions.SECTION_NAME));
            }

            services.TryAddSingleton<ISelfRegistrationService, SelfRegistrationService>();

            return services;
        }

        /// <summary>
        /// Регистрирует службы проверки учётных данных и обмена одноразового токена входа на куку.
        /// </summary>
        /// <param name="configuration">Конфигурация, содержащая секцию <c>SignInTokenCache</c>. Может быть <see langword="null"/> — тогда применяются значения по умолчанию.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Хранилище токенов регистрируется как singleton: токен, выданный одним запросом,
        /// должен быть доступен другому. Обработчик токена — scoped, поскольку зависит
        /// от менеджеров ASP.NET Core Identity.
        /// </remarks>
        public IServiceCollection AddSign(IConfiguration? configuration = null)
        {
            if (configuration is not null)
            {
                services.Configure<InMemorySignInTokenCacheOptions>(
                    configuration.GetSection(InMemorySignInTokenCacheOptions.SECTION_NAME));
            }
            else
            {
                services.AddOptions<InMemorySignInTokenCacheOptions>();
            }

            services.AddLocalization();
            services.TryAddSingleton<ISignInTokenCache, InMemorySignInTokenCache>();
            services.TryAddScoped<ISignInTokenProcessor, SignInTokenProcessor>();
            services.TryAddScoped<ISignService, SignService>();

            return services;
        }

        /// <summary>
        /// Регистрирует службы подтверждения адреса и восстановления пароля письмом.
        /// </summary>
        /// <param name="configureOptions">Делегат, который задаёт название и адрес приложения. Выполняется до привязки секции конфигурации.</param>
        /// <param name="configuration">Конфигурация, содержащая секцию <c>AccountMail</c>. Может быть <see langword="null"/> — тогда секция не читается.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Службы регистрируются как singleton, поскольку хранят счётчики писем. Для их работы нужны
        /// реализация <c>IMailQueue</c> и коды, которые добавляет <c>AddAccountTokenProviders</c>.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configureOptions"/> равен <see langword="null"/>.</exception>
        public IServiceCollection AddAccountMail(Action<AccountMailOptions> configureOptions, IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(configureOptions);

            OptionsBuilder<AccountMailOptions> optionsBuilder = services
                .AddOptions<AccountMailOptions>()
                .Configure(configureOptions)
                .Validate(
                    options => !string.IsNullOrWhiteSpace(options.ProductName) && IsWebAddress(options.BaseUrl),
                    $"Для писем нужны {nameof(AccountMailOptions.ProductName)} и абсолютный адрес {nameof(AccountMailOptions.BaseUrl)}.")
                .Validate(
                    options => options.AddressPermitLimit > 0
                        && options.UserPermitLimit > 0
                        && options.AddressWindow > TimeSpan.Zero
                        && options.UserWindow > TimeSpan.Zero,
                    $"В секции '{AccountMailOptions.SECTION_NAME}' лимиты и периоды должны быть больше нуля.")
                .ValidateOnStart();

            if (configuration is not null)
            {
                optionsBuilder.Bind(configuration.GetSection(AccountMailOptions.SECTION_NAME));
            }

            services.AddLocalization();
            services.TryAddSingleton<IMailLayout, PlainMailLayout>();
            services.TryAddSingleton<AccountLetterLimiter>();
            services.TryAddSingleton<IEmailConfirmationService, EmailConfirmationService>();
            services.TryAddSingleton<IPasswordRecoveryService, PasswordRecoveryService>();

            return services;
        }
    }

    extension(IdentityBuilder builder)
    {
        /// <summary>
        /// Регистрирует поставщиков кодов для ссылок из писем со сроками из <see cref="AccountTokenLifetimes"/>.
        /// </summary>
        /// <returns>Тот же построитель для цепочки вызовов.</returns>
        /// <remarks>
        /// Код защищён ключами Data Protection. Приложения, которые выдают и проверяют коды друг друга,
        /// должны использовать общие ключи и одно имя приложения Data Protection.
        /// </remarks>
        public IdentityBuilder AddAccountTokenProviders()
        {
            builder.Services.Configure<DataProtectionTokenProviderOptions>(
                options => options.TokenLifespan = AccountTokenLifetimes.PasswordReset);

            builder.Services.Configure<IdentityOptions>(options =>
            {
                options.Tokens.EmailConfirmationTokenProvider = EmailConfirmationTokenProvider.NAME;
                options.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultProvider;
            });

            return builder
                .AddTokenProvider<DataProtectorTokenProvider<IdentityUserEntity>>(TokenOptions.DefaultProvider)
                .AddTokenProvider<EmailConfirmationTokenProvider>(EmailConfirmationTokenProvider.NAME);
        }

        /// <summary>
        /// Добавляет к правилам пароля запрет задать текущий пароль повторно. Правило действует при смене и при сбросе пароля.
        /// </summary>
        /// <returns>Тот же построитель для цепочки вызовов.</returns>
        public IdentityBuilder AddNewPasswordValidator()
        {
            builder.Services.AddLocalization();

            return builder.AddPasswordValidator<NewPasswordValidator>();
        }
    }

    private static bool IsWebAddress(string address)
    {
        return Uri.TryCreate(address, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
    }
}
