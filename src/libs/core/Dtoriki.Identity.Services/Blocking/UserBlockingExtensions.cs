using Dtoriki.Identity.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Services.Blocking;

/// <summary>
/// Предоставляет методы расширения для бессрочной блокировки пользователей.
/// </summary>
/// <remarks>
/// Бессрочная блокировка хранится как окончание блокировки, равное <see cref="DateTimeOffset.MaxValue"/>.
/// Этим она отличается от временной, которую ASP.NET Core Identity ставит после серии неверных паролей:
/// временная запрещает только ввод пароля и не прерывает действующие сессии, иначе посторонний
/// мог бы завершить чужую сессию, несколько раз ошибившись в пароле.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
public static class UserBlockingExtensions
{
    extension(IdentityUserEntity user)
    {
        /// <summary>
        /// Возвращает <see langword="true"/>, если пользователь заблокирован бессрочно; иначе <see langword="false"/>.
        /// </summary>
        public bool IsBlocked => user.LockoutEnabled && user.LockoutEnd == DateTimeOffset.MaxValue;
    }

    extension(UserManager<IdentityUserEntity> userManager)
    {
        /// <summary>
        /// Блокирует пользователя бессрочно и обновляет его метку безопасности.
        /// </summary>
        /// <param name="user">Блокируемый пользователь.</param>
        /// <returns>Результат операции ASP.NET Core Identity.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="user"/> равен <see langword="null"/>.</exception>
        public async Task<IdentityResult> BlockAsync(IdentityUserEntity user)
        {
            ArgumentNullException.ThrowIfNull(user);

            IdentityResult enableResult = await userManager.SetLockoutEnabledAsync(user, enabled: true).ConfigureAwait(false);
            if (!enableResult.Succeeded)
            {
                return enableResult;
            }

            IdentityResult blockResult = await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue).ConfigureAwait(false);
            if (!blockResult.Succeeded)
            {
                return blockResult;
            }

            return await userManager.UpdateSecurityStampAsync(user).ConfigureAwait(false);
        }

        /// <summary>
        /// Снимает с пользователя блокировку и сбрасывает счётчик неудачных попыток входа.
        /// </summary>
        /// <param name="user">Разблокируемый пользователь.</param>
        /// <returns>Результат операции ASP.NET Core Identity.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="user"/> равен <see langword="null"/>.</exception>
        public async Task<IdentityResult> UnblockAsync(IdentityUserEntity user)
        {
            ArgumentNullException.ThrowIfNull(user);

            // Снять можно только разрешённую блокировку: без признака LockoutEnabled Identity вернёт ошибку.
            IdentityResult enableResult = await userManager.SetLockoutEnabledAsync(user, enabled: true).ConfigureAwait(false);
            if (!enableResult.Succeeded)
            {
                return enableResult;
            }

            IdentityResult unblockResult = await userManager.SetLockoutEndDateAsync(user, lockoutEnd: null).ConfigureAwait(false);
            if (!unblockResult.Succeeded)
            {
                return unblockResult;
            }

            return await userManager.ResetAccessFailedCountAsync(user).ConfigureAwait(false);
        }
    }
}
