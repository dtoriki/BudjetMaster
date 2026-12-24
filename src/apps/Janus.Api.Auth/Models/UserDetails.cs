namespace Janus.Api.Auth.Models;

/// <summary>
/// Сведения о пользователе вместе с его ролями.
/// </summary>
/// <param name="Id">Идентификатор пользователя.</param>
/// <param name="UserName">Имя пользователя.</param>
/// <param name="Email">Адрес электронной почты.</param>
/// <param name="IsEmailConfirmed">Признак подтверждения адреса электронной почты.</param>
/// <param name="IsBlocked">Признак бессрочной блокировки.</param>
/// <param name="CreatedAtUtc">Дата и время (UTC) регистрации.</param>
/// <param name="Roles">Имена ролей пользователя.</param>
public sealed record UserDetails(
    Guid Id,
    string UserName,
    string Email,
    bool IsEmailConfirmed,
    bool IsBlocked,
    DateTime CreatedAtUtc,
    IReadOnlyList<string> Roles);
