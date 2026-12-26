namespace Janus.Budget.Contracts;

/// <summary>
/// Операция по счёту. Операция с будущей датой — плановый платёж: в остаток она входит с наступлением этой даты.
/// </summary>
/// <param name="Id">Идентификатор операции.</param>
/// <param name="Kind">Вид операции.</param>
/// <param name="Date">День операции.</param>
/// <param name="Amount">Сумма в рублях, всегда больше нуля.</param>
/// <param name="AccountId">Счёт расхода или дохода, а для перевода — счёт, с которого он сделан.</param>
/// <param name="TargetAccountId">Счёт, на который сделан перевод. У остальных операций — <see langword="null"/>.</param>
/// <param name="Category">Название категории либо <see langword="null"/>, если её нет. У перевода её нет никогда.</param>
/// <param name="Mcc">Код вида торговой точки либо <see langword="null"/>, если он не указан. У перевода его нет никогда.</param>
/// <param name="Title">Название либо <see langword="null"/>, если оно не задано.</param>
public sealed record OperationDetails(
    Guid Id,
    OperationKind Kind,
    DateOnly Date,
    decimal Amount,
    Guid AccountId,
    Guid? TargetAccountId,
    string? Category,
    string? Mcc,
    string? Title);
