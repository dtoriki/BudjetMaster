namespace Janus.Budget.Contracts;

/// <summary>
/// Движение денег за период. Переводы между своими счетами в него не входят.
/// </summary>
/// <param name="Income">Доходы по категориям, от большей суммы к меньшей.</param>
/// <param name="Expenses">Расходы по категориям, от большей суммы к меньшей.</param>
/// <param name="ClosingBalance">Остаток на всех счетах в конце последнего дня периода.</param>
/// <param name="FirstOperationOn">День самой ранней операции пользователя либо <see langword="null"/>, если операций нет.</param>
public sealed record FlowReport(
    IReadOnlyList<CategoryTotal> Income,
    IReadOnlyList<CategoryTotal> Expenses,
    decimal ClosingBalance,
    DateOnly? FirstOperationOn);
