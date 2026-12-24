namespace Dtoriki.Mud.Authentication;

/// <summary>
/// Параметры страницы обмена одноразового токена входа на аутентификационную куку.
/// </summary>
public sealed class PerformLoginOptions
{
    /// <summary>
    /// Возвращает или задаёт адрес страницы входа, на которую выполняется возврат при ошибке
    /// обработки токена. Значение по умолчанию — <c>/login</c>.
    /// </summary>
    public string LoginUrl { get; set; } = "/login";
}
