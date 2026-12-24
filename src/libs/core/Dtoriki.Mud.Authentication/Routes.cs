namespace Dtoriki.Mud.Authentication;

/// <summary>
/// Содержит маршруты страниц аутентификации, предоставляемых библиотекой.
/// </summary>
public static class Routes
{
    /// <summary>
    /// Маршрут страницы обмена одноразового токена входа на аутентификационную куку.
    /// </summary>
    public const string PERFORM_LOGIN = "/account/perform-login";
}
