using System.ComponentModel.DataAnnotations;
using Dtoriki.Mud.Authentication.Resources;

namespace Dtoriki.Mud.Authentication.Components;

/// <summary>
/// Данные формы нового пароля.
/// </summary>
public sealed class ResetPasswordFormModel
{
    // Верхняя граница не даёт нагружать сервер хэшированием очень длинных строк.
    private const int PASSWORD_MAX_LENGTH = 128;

    /// <summary>
    /// Возвращает или задаёт новый пароль.
    /// </summary>
    [Required(ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.PasswordRequired))]
    [StringLength(PASSWORD_MAX_LENGTH, ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.PasswordTooLong))]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт повтор нового пароля.
    /// </summary>
    [Required(ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.PasswordConfirmationRequired))]
    [Compare(nameof(Password), ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.PasswordConfirmationMismatch))]
    public string PasswordConfirmation { get; set; } = string.Empty;
}
