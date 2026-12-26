using System.ComponentModel.DataAnnotations;
using Janus.Api.Resources;
using Janus.Api.Services;
using Janus.Budget.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;

namespace Janus.Api.Controllers;

/// <summary>
/// Возвращает и изменяет операции пользователя: доходы, расходы, переводы и плановые платежи.
/// </summary>
/// <exception cref="ArgumentNullException"/>
[Route("api/operations")]
public sealed class OperationsController : BudgetController
{
    private readonly BudgetReader _reader;
    private readonly BudgetWriter _writer;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="OperationsController"/>.
    /// </summary>
    /// <param name="services">Поставщик служб запроса.</param>
    /// <param name="localizer">Словарь текстов.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public OperationsController(IServiceProvider services, IStringLocalizer<ApiTexts> localizer)
        : base(localizer)
    {
        ArgumentNullException.ThrowIfNull(services);

        _reader = services.GetRequiredService<BudgetReader>();
        _writer = services.GetRequiredService<BudgetWriter>();
    }

    /// <summary>
    /// Возвращает операции за период.
    /// </summary>
    /// <param name="from">Первый день периода.</param>
    /// <param name="to">Последний день периода.</param>
    /// <param name="limit">Наибольшее число операций в ответе.</param>
    /// <param name="oldestFirst">Признак порядка от ранних операций к поздним. По умолчанию сначала идут поздние.</param>
    /// <returns>Операции за период.</returns>
    [HttpGet]
    public IAsyncEnumerable<OperationDetails> GetAsync(
        [FromQuery][BindRequired] DateOnly from,
        [FromQuery][BindRequired] DateOnly to,
        [FromQuery][Range(1, BudgetLimits.OPERATIONS_PAGE_MAX_SIZE)] int limit = BudgetLimits.OPERATIONS_PAGE_MAX_SIZE,
        [FromQuery] bool oldestFirst = false)
    {
        return _reader.GetOperationsAsync(UserId, from, to, limit, oldestFirst);
    }

    /// <summary>
    /// Создаёт операцию.
    /// </summary>
    /// <param name="request">Данные операции.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Идентификатор операции либо 400 с причиной отказа.</returns>
    [HttpPost]
    public async Task<ActionResult<Guid>> CreateAsync(SaveOperationRequest request, CancellationToken cancellationToken)
    {
        if (await _writer.ValidateAsync(UserId, request, cancellationToken).ConfigureAwait(false) is { } reason)
        {
            return Refuse(reason);
        }

        return await _writer.CreateOperationAsync(UserId, request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Изменяет операцию.
    /// </summary>
    /// <param name="id">Идентификатор операции.</param>
    /// <param name="request">Новые данные операции.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>204 при успехе, 400 с причиной отказа либо 404, если операции у пользователя нет.</returns>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAsync(Guid id, SaveOperationRequest request, CancellationToken cancellationToken)
    {
        if (await _writer.ValidateAsync(UserId, request, cancellationToken).ConfigureAwait(false) is { } reason)
        {
            return Refuse(reason);
        }

        return await _writer.UpdateOperationAsync(UserId, id, request, cancellationToken).ConfigureAwait(false)
            ? NoContent()
            : NotFound();
    }

    /// <summary>
    /// Удаляет операцию.
    /// </summary>
    /// <param name="id">Идентификатор операции.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>204 при успехе либо 404, если операции у пользователя нет.</returns>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _writer.DeleteOperationAsync(UserId, id, cancellationToken).ConfigureAwait(false)
            ? NoContent()
            : NotFound();
    }
}
