using System.ComponentModel.DataAnnotations;

namespace Janus.Api.Auth.Models;

/// <summary>
/// Данные для смены пароля текущего пользователя.
/// </summary>
public sealed class ChangePasswordRequest
{
    // Верхняя граница не даёт нагружать сервер хэшированием очень длинных строк.
    private const int PASSWORD_MAX_LENGTH = 128;

    /// <summary>
    /// Возвращает или инициализирует текущий пароль.
    /// </summary>
    [Required]
    [StringLength(PASSWORD_MAX_LENGTH)]
    public string CurrentPassword { get; init; } = string.Empty;

    /// <summary>
    /// Возвращает или инициализирует новый пароль.
    /// </summary>
    [Required]
    [StringLength(PASSWORD_MAX_LENGTH)]
    public string NewPassword { get; init; } = string.Empty;
}
