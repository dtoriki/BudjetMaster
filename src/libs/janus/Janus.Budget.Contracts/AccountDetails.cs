namespace Janus.Budget.Contracts;

/// <summary>
/// Счёт с остатком.
/// </summary>
/// <param name="Id">Идентификатор счёта.</param>
/// <param name="Name">Название.</param>
/// <param name="OpeningBalance">Остаток до первой операции, в рублях.</param>
/// <param name="Balance">Остаток на запрошенный день, в рублях.</param>
public sealed record AccountDetails(Guid Id, string Name, decimal OpeningBalance, decimal Balance);
