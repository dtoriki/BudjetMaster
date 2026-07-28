namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Определяет контракт обмена одноразового токена входа на аутентификационную куку.
/// </summary>
public interface ISignInTokenProcessor
{
    /// <summary>
    /// Потребляет одноразовый токен и выдаёт аутентификационную куку.
    /// </summary>
    /// <param name="token">Одноразовый токен входа.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат обработки токена.</returns>
    Task<SignInTokenProcessResult> ProcessAsync(string token, CancellationToken cancellationToken = default);
}
