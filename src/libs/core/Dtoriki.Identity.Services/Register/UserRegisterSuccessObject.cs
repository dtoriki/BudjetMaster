using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Services.Register;

/// <summary>
/// Содержит данные успешно зарегистрированного пользователя.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public sealed class UserRegisterSuccessObject
{
    /// <summary>
    /// Возвращает зарегистрированного пользователя.
    /// </summary>
    public IdentityUserEntity User { get; }

    /// <summary>
    /// Возвращает перечень ролей, назначенных пользователю при регистрации.
    /// </summary>
    public IReadOnlyList<string> AssignedRoles { get; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="UserRegisterSuccessObject"/>.
    /// </summary>
    /// <param name="user">Зарегистрированный пользователь.</param>
    /// <param name="assignedRoles">Роли, назначенные пользователю.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public UserRegisterSuccessObject(IdentityUserEntity user, IReadOnlyList<string> assignedRoles)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(assignedRoles);

        User = user;
        AssignedRoles = assignedRoles;
    }
}
