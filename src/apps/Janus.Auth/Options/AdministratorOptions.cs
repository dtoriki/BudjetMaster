namespace Janus.Auth.Options;

/// <summary>
/// Учётные данные первого администратора, загружаемые из секции конфигурации <c>AuthServer:Administrator</c>.
/// </summary>
/// <remarks>
/// Значения не должны храниться в <c>appsettings.json</c>: их передают переменными окружения
/// или через хранилище секретов.
/// </remarks>
public sealed class AdministratorOptions
{
    /// <summary>
    /// Возвращает или задаёт имя пользователя администратора.
    /// </summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт адрес электронной почты администратора.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт пароль администратора.
    /// </summary>
    public string Password { get; set; } = string.Empty;
}
