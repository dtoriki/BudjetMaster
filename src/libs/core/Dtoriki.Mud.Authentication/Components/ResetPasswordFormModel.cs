using System.ComponentModel.DataAnnotations;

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
    [Required(ErrorMessage = "Укажите пароль.")]
    [StringLength(PASSWORD_MAX_LENGTH, ErrorMessage = "Пароль слишком длинный.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт повтор нового пароля.
    /// </summary>
    [Required(ErrorMessage = "Повторите пароль.")]
    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают.")]
    public string PasswordConfirmation { get; set; } = string.Empty;
}
