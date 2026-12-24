using Microsoft.AspNetCore.Identity;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Janus.Identity.Data;

/// <summary>
/// Предоставляет методы расширения для настройки ASP.NET Core Identity по правилам Janus.
/// </summary>
public static class IdentityOptionsExtensions
{
    private const int PASSWORD_MIN_LENGTH = 12;
    private const int LOCKOUT_MAX_FAILED_ATTEMPTS = 5;

    /*
     * Знака @ в имени пользователя быть не должно: вход принимает и имя, и адрес почты, причём имя
     * проверяется первым. С именем, равным чужому адресу, можно было бы помешать владельцу адреса войти.
     */
    private const string USER_NAME_CHARACTERS = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._+";

    extension(IdentityOptions options)
    {
        /// <summary>
        /// Применяет правила учётных записей Janus: состав имени пользователя, политику пароля, блокировку и имена клеймов.
        /// </summary>
        /// <remarks>
        /// Правила проверяются при каждом сохранении пользователя, поэтому все приложения,
        /// работающие с базой Identity, должны применять один и тот же набор.
        /// </remarks>
        public void ApplyJanusRules()
        {
            options.User.RequireUniqueEmail = true;
            options.User.AllowedUserNameCharacters = USER_NAME_CHARACTERS;
            options.SignIn.RequireConfirmedAccount = false;
            options.Password.RequiredLength = PASSWORD_MIN_LENGTH;
            options.Lockout.MaxFailedAccessAttempts = LOCKOUT_MAX_FAILED_ATTEMPTS;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

            /*
             * Имена клеймов приводятся к схеме OpenID Connect: без этого в токен попадут
             * длинные URI-клеймы WS-Federation, которых клиенты не ожидают.
             */
            options.ClaimsIdentity.UserIdClaimType = Claims.Subject;
            options.ClaimsIdentity.UserNameClaimType = Claims.Name;
            options.ClaimsIdentity.RoleClaimType = Claims.Role;
            options.ClaimsIdentity.EmailClaimType = Claims.Email;
        }
    }
}
