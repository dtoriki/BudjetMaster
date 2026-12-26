using System.ComponentModel.DataAnnotations;

namespace Dtoriki.Mud.Authentication.Components;

/// <summary>
/// Данные формы запроса на восстановление пароля.
/// </summary>
public sealed class ForgotPasswordFormModel
{
    private const int TEXT_MAX_LENGTH = 256;

    /// <summary>
    /// Возвращает или задаёт адрес электронной почты.
    /// </summary>
    [Required(ErrorMessage = "Укажите адрес электронной почты.")]
    [EmailAddress(ErrorMessage = "Адрес электронной почты указан неверно.")]
    [StringLength(TEXT_MAX_LENGTH, ErrorMessage = "Адрес электронной почты слишком длинный.")]
    public string Email { get; set; } = string.Empty;
}
