using Dtoriki.Data.Core.FluentConfigurations;
using Janus.Budget.Contracts;
using Janus.Budget.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Janus.Budget.Data.FluentConfigurations;

/// <summary>
/// Конфигурация таблицы операций.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public sealed class OperationConfiguration : EntityBaseImplConfiguration<OperationEntity, Guid>
{
    private const string TABLE_NAME = "operations";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="OperationConfiguration"/>.
    /// </summary>
    public OperationConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<OperationEntity> builder)
    {
        base.Configure(builder);

        // Перевод без второго счёта или категория у перевода исказили бы остатки и отчёты.
        builder.ToTable(TABLE_NAME, table =>
        {
            table.HasCheckConstraint("CK_operations_amount", "amount > 0");
            table.HasCheckConstraint(
                "CK_operations_kind",
                "(kind = 'Transfer' and target_account_id is not null and target_account_id <> account_id and category_id is null and mcc is null)"
                + " or (kind <> 'Transfer' and target_account_id is null)");
        });

        builder.Property(operation => operation.Id).ValueGeneratedNever();
        builder.Property(operation => operation.UserId).HasColumnName("user_id");
        builder.Property(operation => operation.Kind).HasColumnName("kind").HasConversion<string>().HasMaxLength(JanusBudgetContext.OPERATION_KIND_MAX_LENGTH);
        builder.Property(operation => operation.Date).HasColumnName("date");
        builder.Property(operation => operation.Amount)
            .HasColumnName("amount")
            .HasPrecision(JanusBudgetContext.AMOUNT_PRECISION, BudgetLimits.AMOUNT_SCALE);
        builder.Property(operation => operation.AccountId).HasColumnName("account_id");
        builder.Property(operation => operation.TargetAccountId).HasColumnName("target_account_id");
        builder.Property(operation => operation.CategoryId).HasColumnName("category_id");
        builder.Property(operation => operation.Mcc).HasColumnName("mcc").HasMaxLength(MccCode.LENGTH);
        builder.Property(operation => operation.Title).HasColumnName("title").HasMaxLength(BudgetLimits.OPERATION_TITLE_MAX_LENGTH);

        // Счёт с операциями удалить нельзя: вместе с ним изменилась бы история.
        builder.HasOne<AccountEntity>().WithMany().HasForeignKey(operation => operation.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AccountEntity>().WithMany().HasForeignKey(operation => operation.TargetAccountId).OnDelete(DeleteBehavior.Restrict);

        // Удаление категории не трогает суммы и даты: операции остаются без неё.
        builder.HasOne(operation => operation.Category).WithMany().HasForeignKey(operation => operation.CategoryId).OnDelete(DeleteBehavior.SetNull);
    }

    /// <inheritdoc/>
    protected override void ConfigureIndexes(EntityTypeBuilder<OperationEntity> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.HasKey(operation => operation.Id);
        builder.HasIndex(operation => new { operation.UserId, operation.Date });
    }
}
