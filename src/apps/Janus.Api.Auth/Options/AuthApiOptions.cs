namespace Janus.Api.Auth.Options;

/// <summary>
/// Параметры проверки токенов и доступа браузерных клиентов, загружаемые из секции конфигурации <c>AuthApi</c>.
/// </summary>
public sealed class AuthApiOptions
{
    /// <summary>
    /// Имя секции конфигурации, из которой загружаются параметры.
    /// </summary>
    public const string SECTION_NAME = "AuthApi";

    /// <summary>
    /// Возвращает или задаёт адрес сервера авторизации, токены которого принимает API.
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт ресурс (audience), которому должен быть адресован токен.
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт адреса браузерных клиентов, которым разрешены запросы к API.
    /// </summary>
    public string[] AllowedOrigins { get; set; } = [];
}
