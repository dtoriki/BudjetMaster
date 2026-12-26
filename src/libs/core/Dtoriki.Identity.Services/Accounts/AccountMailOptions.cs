namespace Dtoriki.Identity.Services.Accounts;

/// <summary>
/// Параметры писем о подтверждении адреса и восстановлении пароля.
/// </summary>
public sealed class AccountMailOptions
{
    /// <summary>
    /// Имя секции конфигурации, из которой загружаются параметры.
    /// </summary>
    public const string SECTION_NAME = "AccountMail";

    /// <summary>
    /// Возвращает или задаёт название приложения, которое указывается в письмах.
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт адрес приложения, на страницы которого ведут ссылки.
    /// </summary>
    /// <remarks>
    /// Адрес задаётся в настройках, а не берётся из запроса: иначе подменой заголовка <c>Host</c>
    /// можно было бы отправить пользователю письмо со ссылкой на чужой сайт.
    /// </remarks>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт путь страницы подтверждения адреса. Значение по умолчанию — <c>/confirm-email</c>.
    /// </summary>
    public string ConfirmEmailPath { get; set; } = "/confirm-email";

    /// <summary>
    /// Возвращает или задаёт путь страницы нового пароля. Значение по умолчанию — <c>/reset-password</c>.
    /// </summary>
    public string ResetPasswordPath { get; set; } = "/reset-password";

    /// <summary>
    /// Возвращает или задаёт число запросов на восстановление, разрешённых одному сетевому адресу за <see cref="AddressWindow"/>.
    /// Значение по умолчанию — 10.
    /// </summary>
    public int AddressPermitLimit { get; set; } = 10;

    /// <summary>
    /// Возвращает или задаёт период, за который считаются запросы сетевого адреса. Значение по умолчанию — 10 минут.
    /// </summary>
    public TimeSpan AddressWindow { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Возвращает или задаёт число писем каждого вида, разрешённых одному пользователю за <see cref="UserWindow"/>.
    /// Значение по умолчанию — 3.
    /// </summary>
    public int UserPermitLimit { get; set; } = 3;

    /// <summary>
    /// Возвращает или задаёт период, за который считаются письма пользователю. Значение по умолчанию — 1 час.
    /// </summary>
    public TimeSpan UserWindow { get; set; } = TimeSpan.FromHours(1);
}
