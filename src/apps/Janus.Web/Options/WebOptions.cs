namespace Janus.Web.Options;

/// <summary>
/// Адреса, с которыми работает веб-приложение.
/// </summary>
/// <remarks>
/// Файл с этими параметрами загружает браузер, поэтому секретов в них быть не должно.
/// </remarks>
public sealed class WebOptions
{
    /// <summary>
    /// Имя секции конфигурации.
    /// </summary>
    public const string SECTION_NAME = "Web";

    /// <summary>
    /// Возвращает или задаёт адрес сервера авторизации.
    /// </summary>
    public string Authority { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт идентификатор приложения на сервере авторизации.
    /// </summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт адрес API бюджета.
    /// </summary>
    public string ApiAddress { get; set; } = string.Empty;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="WebOptions"/>.
    /// </summary>
    public WebOptions()
    {
    }
}
