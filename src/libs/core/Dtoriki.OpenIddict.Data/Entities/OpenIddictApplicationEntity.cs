using Dtoriki.Data.Core.Entities;
using Dtoriki.Data.Core.Extensions;
using OpenIddict.EntityFrameworkCore.Models;

namespace Dtoriki.OpenIddict.Data.Entities;

/// <summary>
/// Клиентское приложение OpenIddict с аудитом времени создания и изменения.
/// </summary>
/// <remarks>
/// Тип наследуется от базового типа <c>OpenIddict.EntityFrameworkCore.Models</c>, поскольку дженерик-ограничения OpenIddict
/// не допускают иной базы, и реализует <see cref="IEntity"/> композицией полей аудита.
/// Это даёт те же колонки <c>created_at_utc</c> и <c>last_updated_at_utc</c>, что и у сущностей,
/// унаследованных от <c>EntityBase</c>, при сохранении совместимости с хранилищем OpenIddict.
/// </remarks>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
public class OpenIddictApplicationEntity : OpenIddictEntityFrameworkCoreApplication<Guid, OpenIddictAuthorizationEntity, OpenIddictTokenEntity>, IEntity
{
    private DateTime _createdAtUtc;
    private long _lastUpdatedAtTicks;

    internal bool _infrastructureFlushed;
    internal int _infrastructureFlushStarted;

    internal DateTime? _createdAtUtcInfrastructure;
    internal DateTime? _lastUpdatedAtInfrastructure;

    /// <summary>
    /// Возвращает или задаёт дату и время (UTC) создания записи.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если значение не в формате <see cref="DateTimeKind.Utc"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение позже <see cref="LastUpdatedAtUtc"/>.</exception>
    public DateTime CreatedAtUtc
    {
        get
        {
            FlushInfrastructure();

            return _createdAtUtc;
        }

        set => SetCreated(value);
    }

    /// <summary>
    /// Возвращает или задаёт дату и время (UTC) последнего изменения записи.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если значение не в формате <see cref="DateTimeKind.Utc"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение раньше <see cref="CreatedAtUtc"/>.</exception>
    public DateTime LastUpdatedAtUtc
    {
        get
        {
            FlushInfrastructure();

            return new DateTime(Interlocked.Read(ref _lastUpdatedAtTicks), DateTimeKind.Utc);
        }

        set
        {
            FlushInfrastructure();

            if (value.Ticks == Interlocked.Read(ref _lastUpdatedAtTicks))
            {
                return;
            }

            _ = this.SetLastUpdatedAtUtcSafe(ref _lastUpdatedAtTicks, _createdAtUtc, value);
        }
    }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="OpenIddictApplicationEntity"/>.
    /// </summary>
    public OpenIddictApplicationEntity()
    {
        _createdAtUtc = DateTime.SpecifyKind(default, DateTimeKind.Utc);
    }

    /// <summary>
    /// Обновляет <see cref="LastUpdatedAtUtc"/> до текущего момента UTC.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при превышении числа попыток атомарного обновления метки.</exception>
    public virtual void Touch()
    {
        FlushInfrastructure();

        _ = this.TouchSafe(ref _lastUpdatedAtTicks, _createdAtUtc);
    }

    /// <summary>
    /// Устанавливает дату и время (UTC) создания записи.
    /// </summary>
    /// <param name="dateTime">Дата и время создания в формате UTC.</param>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="dateTime"/> не в формате UTC.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если <paramref name="dateTime"/> позже <see cref="LastUpdatedAtUtc"/>.</exception>
    public void SetCreated(DateTime dateTime)
    {
        if (_createdAtUtc.Ticks == dateTime.Ticks)
        {
            return;
        }

        FlushInfrastructure();

        _ = this.SetCreatedAtUtcSafe(ref _createdAtUtc, ref _lastUpdatedAtTicks, dateTime);
    }

    /// <summary>
    /// Выполняет ленивый перенос значений временных меток, загруженных ORM, в рабочие поля.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при нарушении инварианта порядка меток.</exception>
    protected virtual void FlushInfrastructure()
    {
        if (Volatile.Read(ref _infrastructureFlushed))
        {
            return;
        }

        _ = this.FlushInfrastructureTimestampsSafe(
            ref _infrastructureFlushStarted,
            ref _createdAtUtcInfrastructure,
            ref _createdAtUtc,
            ref _lastUpdatedAtInfrastructure,
            ref _lastUpdatedAtTicks,
            ref _infrastructureFlushed);
    }
}
