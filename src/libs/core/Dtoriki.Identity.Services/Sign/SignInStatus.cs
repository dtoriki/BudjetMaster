namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Определяет результат попытки входа пользователя.
/// </summary>
public enum SignInStatus
{
    /// <summary>
    /// Вход выполнен успешно.
    /// </summary>
    Success = 0,

    /// <summary>
    /// Учётные данные не указаны или не прошли проверку.
    /// </summary>
    InvalidCredentials = 1,

    /// <summary>
    /// Пользователь с указанным именем не найден.
    /// </summary>
    NotFound = 2,

    /// <summary>
    /// Учётная запись временно заблокирована.
    /// </summary>
    LockedOut = 3,

    /// <summary>
    /// Требуется подтверждение вторым фактором.
    /// </summary>
    RequiresTwoFactor = 4,

    /// <summary>
    /// Вход запрещён, например до подтверждения учётной записи.
    /// </summary>
    CannotSignIn = 5,

    /// <summary>
    /// Операция отменена вызывающей стороной.
    /// </summary>
    Cancelled = 6,

    /// <summary>
    /// Вход не выполнен по иной причине.
    /// </summary>
    Failed = 7,
}
