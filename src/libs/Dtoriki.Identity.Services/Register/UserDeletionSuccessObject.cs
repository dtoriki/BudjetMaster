namespace Dtoriki.Identity.Services.Register;

/// <summary>
/// Содержит данные успешно удалённого пользователя.
/// </summary>
public sealed class UserDeletionSuccessObject
{
    /// <summary>
    /// Возвращает идентификатор удалённого пользователя.
    /// </summary>
    public Guid UserId { get; }

    /// <summary>
    /// Возвращает дату и время (UTC) выполнения удаления.
    /// </summary>
    public DateTime DeletedAtUtc { get; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="UserDeletionSuccessObject"/>.
    /// </summary>
    /// <param name="userId">Идентификатор удалённого пользователя.</param>
    /// <param name="deletedAtUtc">Дата и время удаления в формате UTC.</param>
    public UserDeletionSuccessObject(Guid userId, DateTime deletedAtUtc)
    {
        UserId = userId;
        DeletedAtUtc = deletedAtUtc;
    }
}
