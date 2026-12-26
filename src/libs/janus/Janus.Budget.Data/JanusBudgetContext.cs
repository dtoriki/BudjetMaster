using Dtoriki.Data.Core.Context;
using Janus.Budget.Data.Entities;
using Janus.Budget.Data.FluentConfigurations;
using Microsoft.EntityFrameworkCore;

namespace Janus.Budget.Data;

/// <summary>
/// Контекст счетов и операций.
/// </summary>
public sealed class JanusBudgetContext : EfContextBase
{
    /// <summary>
    /// Имя схемы с таблицами бюджета и историей их миграций.
    /// </summary>
    public const string SCHEMA_NAME = "budget";

    /// <summary>
    /// Число значащих цифр в столбцах с суммами.
    /// </summary>
    public const int AMOUNT_PRECISION = 18;

    /// <summary>
    /// Длина столбцов с видом операции.
    /// </summary>
    public const int OPERATION_KIND_MAX_LENGTH = 16;

    /// <summary>
    /// Возвращает счета.
    /// </summary>
    public DbSet<AccountEntity> Accounts => Set<AccountEntity>();

    /// <summary>
    /// Возвращает категории.
    /// </summary>
    public DbSet<CategoryEntity> Categories => Set<CategoryEntity>();

    /// <summary>
    /// Возвращает справочник MCC.
    /// </summary>
    public DbSet<MccEntity> Mccs => Set<MccEntity>();

    /// <summary>
    /// Возвращает операции.
    /// </summary>
    public DbSet<OperationEntity> Operations => Set<OperationEntity>();

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="JanusBudgetContext"/>.
    /// </summary>
    /// <param name="options">Параметры контекста.</param>
    public JanusBudgetContext(DbContextOptions<JanusBudgetContext> options)
        : base(options)
    {
    }

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        _ = modelBuilder.HasDefaultSchema(SCHEMA_NAME);
        _ = modelBuilder.ApplyConfiguration(new AccountConfiguration());
        _ = modelBuilder.ApplyConfiguration(new CategoryConfiguration());
        _ = modelBuilder.ApplyConfiguration(new MccConfiguration());
        _ = modelBuilder.ApplyConfiguration(new OperationConfiguration());
    }
}
