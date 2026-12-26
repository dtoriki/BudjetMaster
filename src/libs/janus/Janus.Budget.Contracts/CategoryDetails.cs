namespace Janus.Budget.Contracts;

/// <summary>
/// Категория, созданная пользователем.
/// </summary>
/// <param name="Id">Идентификатор категории.</param>
/// <param name="Kind">Вид операций, для которых она предназначена: доход или расход.</param>
/// <param name="Name">Название.</param>
public sealed record CategoryDetails(Guid Id, OperationKind Kind, string Name);
