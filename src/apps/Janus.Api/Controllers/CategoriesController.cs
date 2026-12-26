using Janus.Api.Resources;
using Janus.Api.Services;
using Janus.Budget.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Janus.Api.Controllers;

/// <summary>
/// Возвращает и изменяет категории пользователя.
/// </summary>
/// <exception cref="ArgumentNullException"/>
[Route("api/categories")]
public sealed class CategoriesController : BudgetController
{
    private readonly BudgetReader _reader;
    private readonly BudgetWriter _writer;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="CategoriesController"/>.
    /// </summary>
    /// <param name="services">Поставщик служб запроса.</param>
    /// <param name="localizer">Словарь текстов.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public CategoriesController(IServiceProvider services, IStringLocalizer<ApiTexts> localizer)
        : base(localizer)
    {
        ArgumentNullException.ThrowIfNull(services);

        _reader = services.GetRequiredService<BudgetReader>();
        _writer = services.GetRequiredService<BudgetWriter>();
    }

    /// <summary>
    /// Возвращает категории доходов и расходов.
    /// </summary>
    /// <returns>Категории по алфавиту.</returns>
    [HttpGet]
    public IAsyncEnumerable<CategoryDetails> GetAsync()
    {
        return _reader.GetCategoriesAsync(UserId);
    }

    /// <summary>
    /// Возвращает категорию последней операции пользователя с указанным кодом вида торговой точки.
    /// </summary>
    /// <param name="mcc">Код вида торговой точки.</param>
    /// <param name="kind">Вид операции.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Категория либо 204, если операций с этим кодом и категорией нет.</returns>
    [HttpGet("by-mcc/{mcc}")]
    public async Task<ActionResult<CategoryDetails>> FindByMccAsync(string mcc, OperationKind kind, CancellationToken cancellationToken)
    {
        CategoryDetails? category = await _reader.FindCategoryByMccAsync(UserId, kind, mcc, cancellationToken).ConfigureAwait(false);

        return category is null ? NoContent() : category;
    }

    /// <summary>
    /// Создаёт категорию.
    /// </summary>
    /// <param name="request">Данные категории.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Идентификатор категории, 400 с причиной отказа либо 409, если такое название уже есть.</returns>
    [HttpPost]
    public async Task<ActionResult<Guid>> CreateAsync(SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        if (BudgetWriter.Validate(request) is { } reason)
        {
            return Refuse(reason);
        }

        Guid? id = await _writer.CreateCategoryAsync(UserId, request, cancellationToken).ConfigureAwait(false);

        return id is null ? Refuse(ApiTexts.CATEGORY_EXISTS, StatusCodes.Status409Conflict) : id.Value;
    }

    /// <summary>
    /// Переименовывает категорию. Новое название видно и у прежних операций.
    /// </summary>
    /// <param name="id">Идентификатор категории.</param>
    /// <param name="request">Новые данные категории.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>204 при успехе, 400 с причиной отказа, 404, если категории этого вида у пользователя нет, либо 409, если такое название уже есть.</returns>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAsync(Guid id, SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        if (BudgetWriter.Validate(request) is { } reason)
        {
            return Refuse(reason);
        }

        CategorySaveStatus status = await _writer.UpdateCategoryAsync(UserId, id, request, cancellationToken).ConfigureAwait(false);

        return status switch
        {
            CategorySaveStatus.Saved => NoContent(),
            CategorySaveStatus.NameTaken => Refuse(ApiTexts.CATEGORY_EXISTS, StatusCodes.Status409Conflict),
            _ => NotFound(),
        };
    }

    /// <summary>
    /// Удаляет категорию. Её операции остаются без категории.
    /// </summary>
    /// <param name="id">Идентификатор категории.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>204 при успехе либо 404, если категории у пользователя нет.</returns>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _writer.DeleteCategoryAsync(UserId, id, cancellationToken).ConfigureAwait(false)
            ? NoContent()
            : NotFound();
    }
}
