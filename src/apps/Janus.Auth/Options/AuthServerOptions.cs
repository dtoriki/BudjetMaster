namespace Janus.Auth.Options;

/// <summary>
/// Параметры сервера авторизации Janus, загружаемые из секции конфигурации <c>AuthServer</c>.
/// </summary>
public sealed class AuthServerOptions
{
    /// <summary>
    /// Имя секции конфигурации, из которой загружаются параметры.
    /// </summary>
    public const string SECTION_NAME = "AuthServer";

    /// <summary>
    /// Возвращает или задаёт издателя токенов (значение claim <c>iss</c>).
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт адрес приложения, в которое попадает пользователь, открывший корневой адрес сервера
    /// или вошедший без адреса возврата.
    /// </summary>
    public string ApplicationUrl { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт список ресурсов (audience), которым адресована область <c>budget-api</c>.
    /// </summary>
    public string[] ApiResources { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт список ресурсов (audience), которым адресована область <c>auth-api</c>.
    /// </summary>
    public string[] AuthApiResources { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт время жизни access-токена.
    /// </summary>
    public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Возвращает или задаёт время жизни refresh-токена.
    /// </summary>
    public TimeSpan RefreshTokenLifetime { get; set; } = TimeSpan.FromDays(30);

    /// <summary>
    /// Возвращает или задаёт список регистрируемых клиентских приложений.
    /// </summary>
    public OpenIddictClientOptions[] Clients { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт учётные данные первого администратора. Значение <see langword="null"/> означает, что администратор не создаётся.
    /// </summary>
    public AdministratorOptions? Administrator { get; set; }
}
