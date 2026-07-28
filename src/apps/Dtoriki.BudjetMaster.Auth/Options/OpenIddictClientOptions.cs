namespace Dtoriki.BudjetMaster.Auth.Options;

/// <summary>
/// Описывает регистрируемое клиентское приложение OpenIddict, загружаемое из конфигурации.
/// </summary>
public sealed class OpenIddictClientOptions
{
    /// <summary>
    /// Возвращает или задаёт идентификатор клиента (<c>client_id</c>).
    /// </summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт отображаемое имя клиента.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт секрет клиента. Пустое значение означает публичный клиент,
    /// для которого обязателен PKCE.
    /// </summary>
    /// <remarks>
    /// Секрет не должен храниться в <c>appsettings.json</c> в рабочей среде — используйте
    /// пользовательские секреты, переменные окружения или хранилище секретов.
    /// </remarks>
    public string? ClientSecret { get; set; }

    /// <summary>
    /// Возвращает или задаёт список URI перенаправления после успешного входа.
    /// </summary>
    public string[] RedirectUris { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт список URI перенаправления после выхода.
    /// </summary>
    public string[] PostLogoutRedirectUris { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт список областей (scopes), доступных клиенту, без префикса <c>scp:</c>.
    /// </summary>
    public string[] Scopes { get; set; } = [];
}
