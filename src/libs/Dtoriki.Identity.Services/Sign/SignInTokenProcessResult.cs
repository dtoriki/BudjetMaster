namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Представляет результат обработки одноразового токена входа.
/// </summary>
/// <param name="Status">Статус обработки токена.</param>
public sealed record SignInTokenProcessResult(SignInTokenProcessStatus Status)
{
    /// <summary>
    /// Возвращает <see langword="true"/>, если токен обработан успешно; иначе <see langword="false"/>.
    /// </summary>
    public bool IsSuccess => Status == SignInTokenProcessStatus.Success;
}
