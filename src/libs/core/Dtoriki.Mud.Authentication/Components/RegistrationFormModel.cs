using System.ComponentModel.DataAnnotations;
using Dtoriki.Mud.Authentication.Resources;

namespace Dtoriki.Mud.Authentication.Components;

/// <summary>
/// Данные формы регистрации пользователя.
/// </summary>
public sealed class RegistrationFormModel
{
    private const int TEXT_MAX_LENGTH = 256;

    // Верхняя граница не даёт нагружать сервер хэшированием очень длинных строк.
    private const int PASSWORD_MAX_LENGTH = 128;

    /// <summary>
    /// Возвращает или задаёт имя пользователя.
    /// </summary>
    [Required(ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.UserNameRequired))]
    [StringLength(TEXT_MAX_LENGTH, ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.UserNameTooLong))]
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт адрес электронной почты.
    /// </summary>
    [Required(ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.EmailRequired))]
    [EmailAddress(ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.EmailInvalid))]
    [StringLength(TEXT_MAX_LENGTH, ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.EmailTooLong))]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт пароль.
    /// </summary>
    [Required(ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.PasswordRequired))]
    [StringLength(PASSWORD_MAX_LENGTH, ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.PasswordTooLong))]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт повтор пароля.
    /// </summary>
    [Required(ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.PasswordConfirmationRequired))]
    [Compare(nameof(Password), ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.PasswordConfirmationMismatch))]
    public string PasswordConfirmation { get; set; } = string.Empty;
}
