using Dtoriki.Identity.Services.Results;

namespace Dtoriki.Identity.Services.Register;

/// <summary>
/// Определяет контракт службы регистрации и удаления пользователей Identity.
/// </summary>
public interface IUserRegisterService
{
    /// <summary>
    /// Регистрирует нового пользователя и назначает ему указанные роли.
    /// </summary>
    /// <param name="userName">Имя пользователя.</param>
    /// <param name="email">Адрес электронной почты.</param>
    /// <param name="password">Пароль в открытом виде.</param>
    /// <param name="roles">Роли, назначаемые пользователю. Отсутствующие роли создаются.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Результат операции с данными зарегистрированного пользователя либо перечнем причин отказа.</returns>
    Task<OperationResult<UserRegisterSuccessObject>> RegisterAsync(
        string userName,
        string email,
        string password,
        IReadOnlyList<string> roles,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Выполняет мягкое удаление пользователя по идентификатору.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Результат операции с данными удаления либо перечнем причин отказа.</returns>
    Task<OperationResult<UserDeletionSuccessObject>> DeleteAsync(Guid userId, CancellationToken cancellationToken = default);
}
