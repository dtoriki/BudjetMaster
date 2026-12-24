using System.ComponentModel.DataAnnotations;

namespace Dtoriki.Mud.Authentication.Components;

/// <summary>
/// Данные формы входа пользователя.
/// </summary>
public sealed class AuthenticationFormModel
{
    /// <summary>
    /// Возвращает или задаёт имя пользователя либо адрес электронной почты.
    /// </summary>
    [Required(ErrorMessage = "Укажите имя пользователя или email.")]
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт пароль пользователя.
    /// </summary>
    [Required(ErrorMessage = "Укажите пароль.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт признак сохранения сессии между запусками браузера.
    /// </summary>
    public bool RememberMe { get; set; }
}
