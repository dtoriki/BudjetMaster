using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Errors;
using Dtoriki.Identity.Services.Resources;
using Dtoriki.Identity.Services.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Dtoriki.Identity.Services.Register;

/// <summary>
/// Реализация службы регистрации и удаления пользователей поверх ASP.NET Core Identity.
/// </summary>
/// <remarks>
/// Служба не выбрасывает исключения при ошибках доменной валидации: причины отказа возвращаются
/// в результате операции. Исключения остаются только для нарушений контракта вызова
/// (например, <see langword="null"/> в обязательном аргументе).
/// Удаление выполняется как мягкое: сущность помечается признаком <c>is_deleted</c>
/// и перестаёт попадать в выборки благодаря глобальному фильтру запросов.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ArgumentException"/>
/// <exception cref="OperationCanceledException"/>
public sealed class UserRegisterService : IUserRegisterService
{
    private readonly UserManager<IdentityUserEntity> _userManager;
    private readonly RoleManager<IdentityRoleEntity> _roleManager;
    private readonly IStringLocalizer<IdentityTexts> _localizer;
    private readonly ILogger<UserRegisterService> _logger;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="UserRegisterService"/>.
    /// </summary>
    /// <param name="userManager">Менеджер пользователей ASP.NET Core Identity.</param>
    /// <param name="roleManager">Менеджер ролей ASP.NET Core Identity.</param>
    /// <param name="localizer">Словарь текстов.</param>
    /// <param name="logger">Логгер для записи результатов операций.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public UserRegisterService(
        UserManager<IdentityUserEntity> userManager,
        RoleManager<IdentityRoleEntity> roleManager,
        IStringLocalizer<IdentityTexts> localizer,
        ILogger<UserRegisterService> logger)
    {
        ArgumentNullException.ThrowIfNull(userManager);
        ArgumentNullException.ThrowIfNull(roleManager);
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(logger);

        _userManager = userManager;
        _roleManager = roleManager;
        _localizer = localizer;
        _logger = logger;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="userName"/>, <paramref name="email"/> или <paramref name="password"/> пусты либо состоят из пробелов.</exception>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="roles"/> равен <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    public async Task<OperationResult<UserRegisterSuccessObject>> RegisterAsync(
        string userName,
        string email,
        string password,
        IReadOnlyList<string> roles,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        ArgumentNullException.ThrowIfNull(roles);

        cancellationToken.ThrowIfCancellationRequested();

        // Identity сравнивает имена ролей без учёта регистра, повторное назначение считается ошибкой.
        string[] distinctRoles = roles.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        // Роли готовятся до создания пользователя: ошибка в имени роли не должна оставлять учётную запись без ролей.
        foreach (string role in distinctRoles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            OperationResult<UserRegisterSuccessObject>? roleFailure = await EnsureRoleExistsAsync(role).ConfigureAwait(false);
            if (roleFailure is not null)
            {
                return roleFailure;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        IdentityUserEntity user = new(userName)
        {
            Email = email,
        };

        IdentityResult createResult = await CreateUserAsync(user, password).ConfigureAwait(false);
        if (!createResult.Succeeded)
        {
            return LocalizedIdentityError.CreateFailure<UserRegisterSuccessObject>(createResult);
        }

        // После создания пользователя отмена не проверяется: регистрация доводится до конца.
        IdentityResult addToRolesResult = await _userManager.AddToRolesAsync(user, distinctRoles).ConfigureAwait(false);
        if (!addToRolesResult.Succeeded)
        {
            await RollbackUserAsync(user).ConfigureAwait(false);

            return LocalizedIdentityError.CreateFailure<UserRegisterSuccessObject>(addToRolesResult);
        }

        _logger.LogInformation("Зарегистрирован пользователь {UserId} с ролями {Roles}.", user.Id, distinctRoles);

        return OperationResult<UserRegisterSuccessObject>.Success(new UserRegisterSuccessObject(user, distinctRoles));
    }

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    public async Task<OperationResult<UserDeletionSuccessObject>> DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IdentityUserEntity? user = await _userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
        if (user is null)
        {
            return OperationResult<UserDeletionSuccessObject>.Failure(() => [_localizer[IdentityTexts.USER_NOT_FOUND, userId]]);
        }

        IdentityResult deleteResult = await _userManager.DeleteAsync(user).ConfigureAwait(false);
        if (!deleteResult.Succeeded)
        {
            return LocalizedIdentityError.CreateFailure<UserDeletionSuccessObject>(deleteResult);
        }

        _logger.LogInformation("Выполнено мягкое удаление пользователя {UserId}.", userId);

        return OperationResult<UserDeletionSuccessObject>.Success(
            new UserDeletionSuccessObject(userId, user.DeletedAtUtc ?? DateTime.UtcNow));
    }

    /*
     * Между проверкой и сохранением то же имя или адрес может занять параллельная регистрация.
     * Тогда повтор отклоняет уникальный индекс, и для вызывающего это обычный отказ, а не сбой.
     */
    private async Task<IdentityResult> CreateUserAsync(IdentityUserEntity user, string password)
    {
        try
        {
            return await _userManager.CreateAsync(user, password).ConfigureAwait(false);
        }
        catch (DbUpdateException)
        {
            if (await _userManager.FindByNameAsync(user.UserName!).ConfigureAwait(false) is not null)
            {
                return IdentityResult.Failed(_userManager.ErrorDescriber.DuplicateUserName(user.UserName!));
            }

            if (await _userManager.FindByEmailAsync(user.Email!).ConfigureAwait(false) is not null)
            {
                return IdentityResult.Failed(_userManager.ErrorDescriber.DuplicateEmail(user.Email!));
            }

            throw;
        }
    }

    private async Task RollbackUserAsync(IdentityUserEntity user)
    {
        IdentityResult deleteResult = await _userManager.DeleteAsync(user).ConfigureAwait(false);
        if (!deleteResult.Succeeded)
        {
            _logger.LogError("Не удалось отменить регистрацию пользователя {UserId}: роли не назначены, учётная запись осталась.", user.Id);
        }
    }

    private async Task<OperationResult<UserRegisterSuccessObject>?> EnsureRoleExistsAsync(string role)
    {
        if (await _roleManager.RoleExistsAsync(role).ConfigureAwait(false))
        {
            return null;
        }

        IdentityResult createRoleResult = await _roleManager.CreateAsync(new IdentityRoleEntity(role)).ConfigureAwait(false);
        if (createRoleResult.Succeeded)
        {
            return null;
        }

        return LocalizedIdentityError.CreateFailure<UserRegisterSuccessObject>(createRoleResult);
    }
}
