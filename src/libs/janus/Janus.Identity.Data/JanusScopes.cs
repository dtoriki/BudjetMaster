namespace Janus.Identity.Data;

/// <summary>
/// Содержит имена областей (scopes), которые открывают доступ к API Janus.
/// </summary>
public static class JanusScopes
{
    /// <summary>
    /// Имя области, открывающей доступ к API бюджета.
    /// </summary>
    public const string BUDGET_API = "budget-api";

    /// <summary>
    /// Имя области, открывающей доступ к API профиля, пользователей и ролей.
    /// </summary>
    public const string AUTH_API = "auth-api";
}
