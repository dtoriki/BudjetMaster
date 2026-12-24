using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Results;
using Janus.Auth.Options;
using Janus.Identity.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Janus.Auth.Seed;

/// <summary>
/// Создаёт первого администратора из конфигурации.
/// </summary>
/// <remarks>
/// Администратор создаётся только новой учётной записью и только пока в базе нет ни одного администратора.
/// Уже существующая учётная запись с тем же именем или адресом роль не получает: при открытой регистрации
/// её мог заранее завести посторонний.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
public sealed class AdministratorSeeder
{
    private readonly AdministratorOptions? _options;
    private readonly ILogger<AdministratorSeeder> _logger;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AdministratorSeeder"/>.
    /// </summary>
    /// <param name="options">Параметры сервера авторизации.</param>
    /// <param name="logger">Логгер для записи результата.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public AdministratorSeeder(IOptions<AuthServerOptions> options, ILogger<AdministratorSeeder> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _options = options.Value.Administrator;
        _logger = logger;
    }

    /// <summary>
    /// Создаёт администратора, если он задан в конфигурации и ещё не существует.
    /// </summary>
    /// <param name="serviceProvider">Поставщик служб области видимости, в которой доступны службы Identity.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Задача, завершающаяся после проверки или создания администратора.</returns>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="serviceProvider"/> равен <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    public async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        UserManager<IdentityUserEntity> userManager = serviceProvider.GetRequiredService<UserManager<IdentityUserEntity>>();

        IList<IdentityUserEntity> administrators = await userManager.GetUsersInRoleAsync(JanusRoles.ADMINISTRATOR).ConfigureAwait(false);
        if (administrators.Count > 0)
        {
            return;
        }

        if (_options is null
            || string.IsNullOrWhiteSpace(_options.UserName)
            || string.IsNullOrWhiteSpace(_options.Email)
            || string.IsNullOrWhiteSpace(_options.Password))
        {
            _logger.LogWarning(
                "В базе нет администратора, а секция '{SectionName}' не заполнена: управлять пользователями некому.",
                $"{AuthServerOptions.SECTION_NAME}:{nameof(AuthServerOptions.Administrator)}");

            return;
        }

        OperationResult<UserRegisterSuccessObject> result = await serviceProvider
            .GetRequiredService<IUserRegisterService>()
            .RegisterAsync(_options.UserName, _options.Email, _options.Password, [JanusRoles.ADMINISTRATOR], cancellationToken)
            .ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            _logger.LogError("Не удалось создать администратора: {Reasons}", string.Join(" ", result.Reasons.Distinct()));

            return;
        }

        _logger.LogInformation("Создан администратор {UserId}.", result.Value.User.Id);
    }
}
