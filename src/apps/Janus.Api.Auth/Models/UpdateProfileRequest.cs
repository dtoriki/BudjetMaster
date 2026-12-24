using System.ComponentModel.DataAnnotations;

namespace Janus.Api.Auth.Models;

/// <summary>
/// Новые данные профиля текущего пользователя.
/// </summary>
public sealed class UpdateProfileRequest
{
    private const int EMAIL_MAX_LENGTH = 256;

    /// <summary>
    /// Возвращает или инициализирует адрес электронной почты.
    /// </summary>
    [Required]
    [EmailAddress]
    [StringLength(EMAIL_MAX_LENGTH)]
    public string Email { get; init; } = string.Empty;
}
