using System.ComponentModel.DataAnnotations;

namespace Janus.Api.Auth.Models;

/// <summary>
/// Условия выборки списка пользователей.
/// </summary>
public sealed class UserListQuery
{
    private const int PAGE_MAX = 1_000_000;
    private const int PAGE_SIZE_MAX = 100;
    private const int SEARCH_MAX_LENGTH = 256;

    /// <summary>
    /// Возвращает или задаёт часть имени пользователя или адреса электронной почты без учёта регистра.
    /// </summary>
    [StringLength(SEARCH_MAX_LENGTH)]
    public string? Search { get; set; }

    /// <summary>
    /// Возвращает или задаёт номер страницы, начиная с единицы.
    /// </summary>
    [Range(1, PAGE_MAX)]
    public int Page { get; set; } = 1;

    /// <summary>
    /// Возвращает или задаёт размер страницы.
    /// </summary>
    [Range(1, PAGE_SIZE_MAX)]
    public int PageSize { get; set; } = 20;
}
