namespace Janus.DataProtection.Data;

/// <summary>
/// Содержит значения Data Protection, общие для приложений Janus.
/// </summary>
public static class JanusDataProtectionDefaults
{
    /// <summary>
    /// Имя приложения Data Protection. Значение входит в защищённые данные: приложения, которые читают коды,
    /// куки и письма друг друга, используют одно имя, а его смена делает недействительным всё выданное ранее.
    /// </summary>
    public const string APPLICATION_NAME = "Janus.Auth";
}
