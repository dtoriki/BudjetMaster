namespace Janus.Api.Auth.Models;

/// <summary>
/// Страница списка.
/// </summary>
/// <typeparam name="TItem">Тип элемента списка.</typeparam>
/// <param name="Items">Элементы страницы.</param>
/// <param name="TotalCount">Общее число элементов, подходящих под условие.</param>
public sealed record PageResult<TItem>(IReadOnlyList<TItem> Items, int TotalCount);
