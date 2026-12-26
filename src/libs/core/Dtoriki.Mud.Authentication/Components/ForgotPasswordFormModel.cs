using System.ComponentModel.DataAnnotations;
using Dtoriki.Mud.Authentication.Resources;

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
    [Required(ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.EmailRequired))]
    [EmailAddress(ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.EmailInvalid))]
    [StringLength(TEXT_MAX_LENGTH, ErrorMessageResourceType = typeof(ValidationTexts), ErrorMessageResourceName = nameof(ValidationTexts.EmailTooLong))]
    public string Email { get; set; } = string.Empty;
}
