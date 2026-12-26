namespace Dtoriki.Identity.Services.Accounts;

/// <summary>
/// Содержит сроки действия ссылок из писем.
/// </summary>
public static class AccountTokenLifetimes
{
    /// <summary>
    /// Срок действия ссылки для подтверждения адреса электронной почты.
    /// </summary>
    public static readonly TimeSpan EmailConfirmation = TimeSpan.FromDays(3);

    /// <summary>
    /// Срок действия ссылки для восстановления пароля.
    /// </summary>
    public static readonly TimeSpan PasswordReset = TimeSpan.FromHours(1);
}
