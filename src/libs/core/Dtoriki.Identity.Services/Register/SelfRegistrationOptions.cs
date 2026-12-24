namespace Dtoriki.Identity.Services.Register;

/// <summary>
/// Параметры самостоятельной регистрации пользователей.
/// </summary>
public sealed class SelfRegistrationOptions
{
    /// <summary>
    /// Имя секции конфигурации, из которой загружаются параметры.
    /// </summary>
    public const string SECTION_NAME = "SelfRegistration";

    /// <summary>
    /// Возвращает или задаёт число попыток регистрации, разрешённых одному сетевому адресу за <see cref="Window"/>.
    /// Значение по умолчанию — 10.
    /// </summary>
    public int PermitLimit { get; set; } = 10;

    /// <summary>
    /// Возвращает или задаёт период, за который считаются попытки. Значение по умолчанию — 10 минут.
    /// </summary>
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(10);
}
