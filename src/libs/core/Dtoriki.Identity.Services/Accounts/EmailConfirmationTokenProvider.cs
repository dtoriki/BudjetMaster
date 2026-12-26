using Dtoriki.Identity.Data.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dtoriki.Identity.Services.Accounts;

// Отдельный поставщик нужен ради срока: у стандартного он общий для всех видов кодов.
internal sealed class EmailConfirmationTokenProvider : DataProtectorTokenProvider<IdentityUserEntity>
{
    public const string NAME = "EmailConfirmation";

    public EmailConfirmationTokenProvider(
        IDataProtectionProvider dataProtectionProvider,
        IOptions<EmailConfirmationTokenProviderOptions> options,
        ILogger<DataProtectorTokenProvider<IdentityUserEntity>> logger)
        : base(dataProtectionProvider, options, logger)
    {
    }
}

internal sealed class EmailConfirmationTokenProviderOptions : DataProtectionTokenProviderOptions
{
    public EmailConfirmationTokenProviderOptions()
    {
        Name = EmailConfirmationTokenProvider.NAME;
        TokenLifespan = AccountTokenLifetimes.EmailConfirmation;
    }
}
