namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Определяет результат обработки одноразового токена входа.
/// </summary>
public enum SignInTokenProcessStatus
{
    /// <summary>
    /// Токен принят, аутентификационная кука выдана.
    /// </summary>
    Success = 0,

    /// <summary>
    /// Токен не найден: истёк, уже использован или не существовал.
    /// </summary>
    TokenExpired = 1,

    /// <summary>
    /// Пользователь, связанный с токеном, не найден.
    /// </summary>
    UserNotFound = 2,
}
