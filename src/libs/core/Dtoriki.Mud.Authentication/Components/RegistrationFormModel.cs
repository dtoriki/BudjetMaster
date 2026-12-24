using System.ComponentModel.DataAnnotations;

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
    [Required(ErrorMessage = "Укажите имя пользователя.")]
    [StringLength(TEXT_MAX_LENGTH, ErrorMessage = "Имя пользователя слишком длинное.")]
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт адрес электронной почты.
    /// </summary>
    [Required(ErrorMessage = "Укажите адрес электронной почты.")]
    [EmailAddress(ErrorMessage = "Адрес электронной почты указан неверно.")]
    [StringLength(TEXT_MAX_LENGTH, ErrorMessage = "Адрес электронной почты слишком длинный.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт пароль.
    /// </summary>
    [Required(ErrorMessage = "Укажите пароль.")]
    [StringLength(PASSWORD_MAX_LENGTH, ErrorMessage = "Пароль слишком длинный.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт повтор пароля.
    /// </summary>
    [Required(ErrorMessage = "Повторите пароль.")]
    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают.")]
    public string PasswordConfirmation { get; set; } = string.Empty;
}
