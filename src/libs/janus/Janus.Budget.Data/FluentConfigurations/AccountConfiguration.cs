using Dtoriki.Data.Core.FluentConfigurations;
using Janus.Budget.Contracts;
using Janus.Budget.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Janus.Budget.Data.FluentConfigurations;

/// <summary>
/// Конфигурация таблицы счетов.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public sealed class AccountConfiguration : EntityBaseImplConfiguration<AccountEntity, Guid>
{
    private const string TABLE_NAME = "accounts";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AccountConfiguration"/>.
    /// </summary>
    public AccountConfiguration() : base()
    {
    }

    /// <inheritdoc/>
    public override void Configure(EntityTypeBuilder<AccountEntity> builder)
    {
        base.Configure(builder);

        builder.ToTable(TABLE_NAME);

        builder.Property(account => account.Id).ValueGeneratedNever();
        builder.Property(account => account.UserId).HasColumnName("user_id");
        builder.Property(account => account.Name).HasColumnName("name").HasMaxLength(BudgetLimits.ACCOUNT_NAME_MAX_LENGTH);
        builder.Property(account => account.OpeningBalance)
            .HasColumnName("opening_balance")
            .HasPrecision(JanusBudgetContext.AMOUNT_PRECISION, BudgetLimits.AMOUNT_SCALE);
    }

    /// <inheritdoc/>
    protected override void ConfigureIndexes(EntityTypeBuilder<AccountEntity> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.HasKey(account => account.Id);
        builder.HasIndex(account => account.UserId);
    }
}
