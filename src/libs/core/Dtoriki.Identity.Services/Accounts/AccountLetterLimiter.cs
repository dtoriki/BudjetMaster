using System.Net;
using System.Threading.RateLimiting;
using Dtoriki.Identity.Services.Register;
using Microsoft.Extensions.Options;

namespace Dtoriki.Identity.Services.Accounts;

// Лимит на пользователя не даёт завалить чужой ящик письмами, даже если запросы идут с разных адресов.
internal sealed class AccountLetterLimiter : IDisposable
{
    private readonly PartitionedRateLimiter<string> _addresses;
    private readonly PartitionedRateLimiter<(Guid UserId, string Kind)> _users;

    public AccountLetterLimiter(IOptions<AccountMailOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _addresses = CreateLimiter<string>(options.Value.AddressPermitLimit, options.Value.AddressWindow);
        _users = CreateLimiter<(Guid, string)>(options.Value.UserPermitLimit, options.Value.UserWindow);
    }

    public bool TryAcquire(IPAddress? address)
    {
        using RateLimitLease lease = _addresses.AttemptAcquire(SelfRegistrationService.GetPartitionKey(address));

        return lease.IsAcquired;
    }

    public bool TryAcquire(Guid userId, string kind)
    {
        using RateLimitLease lease = _users.AttemptAcquire((userId, kind));

        return lease.IsAcquired;
    }

    public void Dispose()
    {
        _addresses.Dispose();
        _users.Dispose();
    }

    private static PartitionedRateLimiter<TKey> CreateLimiter<TKey>(int permitLimit, TimeSpan window)
        where TKey : notnull
    {
        return PartitionedRateLimiter.Create<TKey, TKey>(key => RateLimitPartition.GetFixedWindowLimiter(
            key,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
            }));
    }
}
