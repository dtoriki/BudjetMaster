namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Параметры хранилища одноразовых токенов входа в памяти процесса.
/// </summary>
public sealed class InMemorySignInTokenCacheOptions
{
    /// <summary>
    /// Имя секции конфигурации, из которой загружаются параметры.
    /// </summary>
    public const string SECTION_NAME = "SignInTokenCache";

    /// <summary>
    /// Возвращает или задаёт время жизни одноразового токена.
    /// </summary>
    /// <remarks>
    /// Значение должно покрывать один переход браузера от формы входа к странице выдачи куки.
    /// Увеличение срока расширяет окно, в котором перехваченный токен остаётся пригодным.
    /// Значение по умолчанию — одна минута.
    /// </remarks>
    public TimeSpan TokenLifetime { get; set; } = TimeSpan.FromMinutes(1);
}
