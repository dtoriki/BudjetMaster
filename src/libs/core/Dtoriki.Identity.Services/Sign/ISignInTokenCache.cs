namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Определяет контракт временного хранилища одноразовых токенов входа.
/// </summary>
/// <remarks>
/// Хранилище решает задачу, специфичную для Blazor Server: компонент работает внутри
/// SignalR-соединения, когда заголовки ответа уже отправлены, поэтому выдать аутентификационную
/// куку напрямую из компонента нельзя. Компонент проверяет учётные данные, кладёт результат
/// в это хранилище и перенаправляет браузер на обычную HTTP-страницу, которая обменивает
/// токен на куку.
/// </remarks>
public interface ISignInTokenCache
{
    /// <summary>
    /// Сохраняет данные подтверждённой сессии входа и возвращает одноразовый токен.
    /// </summary>
    /// <param name="userId">Строковое представление идентификатора пользователя.</param>
    /// <param name="isPersistent">Признак сохранения сессии между запусками браузера.</param>
    /// <returns>Одноразовый токен.</returns>
    string Store(string userId, bool isPersistent);

    /// <summary>
    /// Пытается получить и немедленно удалить данные по токену.
    /// </summary>
    /// <param name="token">Одноразовый токен.</param>
    /// <param name="userId">Идентификатор пользователя, если токен найден и не истёк.</param>
    /// <param name="isPersistent">Признак сохранения сессии, если токен найден и не истёк.</param>
    /// <returns><see langword="true"/>, если токен существовал и не истёк; иначе <see langword="false"/>.</returns>
    bool TryConsume(string token, out string userId, out bool isPersistent);
}
