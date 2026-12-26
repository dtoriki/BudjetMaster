using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Dtoriki.Identity.Services.Accounts;
using Dtoriki.Identity.Services.Resources;
using Dtoriki.Identity.Services.Results;
using Dtoriki.Identity.Services.Sign;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dtoriki.Identity.Services.Register;

/// <summary>
/// Регистрирует пользователей по их собственному запросу и ограничивает число попыток с одного сетевого адреса.
/// </summary>
/// <remarks>
/// Частота ограничивается здесь, а не в конвейере HTTP: форма Blazor Server отправляется
/// внутри SignalR-соединения, и отдельного HTTP-запроса на каждую отправку нет.
/// <para>
/// Регистрация выполняется в отдельной области служб с собственным контекстом данных.
/// После неё пользователю отправляется письмо для подтверждения адреса; сбой отправки регистрацию не отменяет.
/// Счётчики хранятся в памяти процесса, поэтому при нескольких экземплярах приложения у каждого свой счёт.
/// </para>
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ArgumentException"/>
/// <exception cref="ObjectDisposedException"/>
/// <exception cref="OperationCanceledException"/>
public sealed class SelfRegistrationService : ISelfRegistrationService, IDisposable
{
    private const int IPV6_NETWORK_BYTES = 8;
    private const string UNKNOWN_ADDRESS = "unknown";

    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ISignInTokenCache _tokenCache;
    private readonly IEmailConfirmationService _confirmationService;
    private readonly IStringLocalizer<IdentityTexts> _localizer;
    private readonly ILogger<SelfRegistrationService> _logger;
    private readonly PartitionedRateLimiter<string> _limiter;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="SelfRegistrationService"/>.
    /// </summary>
    /// <param name="serviceScopeFactory">Фабрика областей служб DI-контейнера.</param>
    /// <param name="tokenCache">Хранилище одноразовых токенов входа.</param>
    /// <param name="confirmationService">Служба подтверждения адреса электронной почты.</param>
    /// <param name="options">Параметры самостоятельной регистрации.</param>
    /// <param name="localizer">Словарь текстов.</param>
    /// <param name="logger">Логгер для записи неотправленных писем.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public SelfRegistrationService(
        IServiceScopeFactory serviceScopeFactory,
        ISignInTokenCache tokenCache,
        IEmailConfirmationService confirmationService,
        IOptions<SelfRegistrationOptions> options,
        IStringLocalizer<IdentityTexts> localizer,
        ILogger<SelfRegistrationService> logger)
    {
        ArgumentNullException.ThrowIfNull(serviceScopeFactory);
        ArgumentNullException.ThrowIfNull(tokenCache);
        ArgumentNullException.ThrowIfNull(confirmationService);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(logger);

        _serviceScopeFactory = serviceScopeFactory;
        _tokenCache = tokenCache;
        _confirmationService = confirmationService;
        _localizer = localizer;
        _logger = logger;
        _limiter = CreateLimiter(options.Value);
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="userName"/>, <paramref name="email"/> или <paramref name="password"/> пусты либо состоят из пробелов.</exception>
    /// <exception cref="ObjectDisposedException">Выбрасывается, если служба уже освобождена.</exception>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    public async Task<OperationResult<string>> RegisterAsync(
        string userName,
        string email,
        string password,
        IPAddress? clientAddress,
        CancellationToken cancellationToken = default)
    {
        using RateLimitLease lease = _limiter.AttemptAcquire(GetPartitionKey(clientAddress));
        if (!lease.IsAcquired)
        {
            return OperationResult<string>.Failure(() => [_localizer[IdentityTexts.REGISTRATION_LIMIT_EXCEEDED]]);
        }

        await using AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();

        OperationResult<UserRegisterSuccessObject> result = await scope.ServiceProvider
            .GetRequiredService<IUserRegisterService>()
            .RegisterAsync(userName, email, password, [], cancellationToken)
            .ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            return OperationResult<string>.Failure(() => result.Reasons.Distinct().ToArray());
        }

        await SendConfirmationAsync(result.Value.User.Id).ConfigureAwait(false);

        string token = _tokenCache.Store(result.Value.User.Id.ToString(), isPersistent: false);

        return OperationResult<string>.Success(token);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _limiter.Dispose();
    }

    /*
     * Провайдер выдаёт абоненту IPv6 целую сеть /64, поэтому отдельный адрес из неё ничего не ограничивает:
     * счётчик ведётся на сеть. Адрес IPv4, записанный в форме IPv6, считается тем же адресом IPv4.
     */
    internal static string GetPartitionKey(IPAddress? address)
    {
        if (address is null)
        {
            return UNKNOWN_ADDRESS;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            return address.MapToIPv4().ToString();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address.ToString();
        }

        byte[] bytes = address.GetAddressBytes();
        Array.Clear(bytes, IPV6_NETWORK_BYTES, bytes.Length - IPV6_NETWORK_BYTES);

        return new IPAddress(bytes).ToString();
    }

    // Учётная запись уже создана, поэтому сбой с письмом не отменяет регистрацию, а отмена запроса не мешает отправке.
    private async Task SendConfirmationAsync(Guid userId)
    {
        try
        {
            await _confirmationService.SendAsync(userId, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Письмо для подтверждения адреса пользователя {UserId} не создано.", userId);
        }
    }

    private static PartitionedRateLimiter<string> CreateLimiter(SelfRegistrationOptions options)
    {
        return PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetFixedWindowLimiter(
            key,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = options.PermitLimit,
                Window = options.Window,
            }));
    }
}
