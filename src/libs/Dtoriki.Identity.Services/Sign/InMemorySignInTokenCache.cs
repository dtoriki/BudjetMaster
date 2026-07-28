using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Потокобезопасная реализация <see cref="ISignInTokenCache"/> в памяти процесса.
/// </summary>
/// <remarks>
/// Токен пригоден к однократному использованию: чтение и удаление выполняются под общей
/// блокировкой, поэтому при гонке двух запросов ровно один получит данные.
/// <para>
/// Реализация непригодна для развёртывания в нескольких экземплярах без закрепления сессии:
/// токен, выданный одним процессом, не будет найден другим. Для такого сценария нужна
/// реализация поверх распределённого кэша.
/// </para>
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ArgumentException"/>
public sealed class InMemorySignInTokenCache : ISignInTokenCache, IDisposable
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly Lock _syncRoot = new();
    private readonly TimeSpan _tokenLifetime;

    private bool _isDisposed;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="InMemorySignInTokenCache"/>.
    /// </summary>
    /// <param name="options">Параметры хранилища токенов.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="options"/> равен <see langword="null"/>.</exception>
    public InMemorySignInTokenCache(IOptions<InMemorySignInTokenCacheOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _tokenLifetime = options.Value.TokenLifetime;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="userId"/> пуст или состоит из пробелов.</exception>
    /// <exception cref="ObjectDisposedException">Выбрасывается, если хранилище уже освобождено.</exception>
    public string Store(string userId, bool isPersistent)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        string token = Guid.NewGuid().ToString("N");

        using (_syncRoot.EnterScope())
        {
            _cache.Set(token, (UserId: userId, IsPersistent: isPersistent), _tokenLifetime);
        }

        return token;
    }

    /// <inheritdoc/>
    /// <exception cref="ObjectDisposedException">Выбрасывается, если хранилище уже освобождено.</exception>
    public bool TryConsume(string token, out string userId, out bool isPersistent)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        userId = string.Empty;
        isPersistent = false;

        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        using (_syncRoot.EnterScope())
        {
            if (!_cache.TryGetValue(token, out (string UserId, bool IsPersistent) entry))
            {
                return false;
            }

            _cache.Remove(token);

            userId = entry.UserId;
            isPersistent = entry.IsPersistent;

            return true;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _cache.Dispose();
        _isDisposed = true;
    }
}
