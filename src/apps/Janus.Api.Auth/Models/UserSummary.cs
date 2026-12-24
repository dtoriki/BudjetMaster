namespace Janus.Api.Auth.Models;

/// <summary>
/// Краткие сведения о пользователе для списка.
/// </summary>
/// <param name="Id">Идентификатор пользователя.</param>
/// <param name="UserName">Имя пользователя.</param>
/// <param name="Email">Адрес электронной почты.</param>
/// <param name="IsBlocked">Признак бессрочной блокировки.</param>
/// <param name="CreatedAtUtc">Дата и время (UTC) регистрации.</param>
public sealed record UserSummary(Guid Id, string UserName, string Email, bool IsBlocked, DateTime CreatedAtUtc);
