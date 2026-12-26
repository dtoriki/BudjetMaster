using Dtoriki.Identity.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Services.Accounts;

/*
 * Identity вызывает проверку перед каждой записью пароля, поэтому она действует и при смене, и при сбросе.
 * При сбросе код из ссылки к этому моменту уже проверен: без него узнать, совпал ли пароль, нельзя.
 */
internal sealed class NewPasswordValidator : IPasswordValidator<IdentityUserEntity>
{
    private const string PASSWORD_NOT_CHANGED_CODE = "PasswordNotChanged";
    private const string PASSWORD_NOT_CHANGED_DESCRIPTION = "Новый пароль должен отличаться от текущего.";

    public Task<IdentityResult> ValidateAsync(UserManager<IdentityUserEntity> manager, IdentityUserEntity user, string? password)
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(user);

        // У новой учётной записи пароля ещё нет.
        bool isCurrent = user.PasswordHash is { } passwordHash
            && password is not null
            && manager.PasswordHasher.VerifyHashedPassword(user, passwordHash, password) != PasswordVerificationResult.Failed;

        return Task.FromResult(isCurrent
            ? IdentityResult.Failed(new IdentityError { Code = PASSWORD_NOT_CHANGED_CODE, Description = PASSWORD_NOT_CHANGED_DESCRIPTION })
            : IdentityResult.Success);
    }
}
