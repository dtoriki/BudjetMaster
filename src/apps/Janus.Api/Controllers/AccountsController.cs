using Janus.Api.Resources;
using Janus.Api.Services;
using Janus.Budget.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;

namespace Janus.Api.Controllers;

/// <summary>
/// Возвращает и изменяет счета пользователя.
/// </summary>
/// <exception cref="ArgumentNullException"/>
[Route("api/accounts")]
public sealed class AccountsController : BudgetController
{
    private readonly BudgetReader _reader;
    private readonly BudgetWriter _writer;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AccountsController"/>.
    /// </summary>
    /// <param name="services">Поставщик служб запроса.</param>
    /// <param name="localizer">Словарь текстов.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public AccountsController(IServiceProvider services, IStringLocalizer<ApiTexts> localizer)
        : base(localizer)
    {
        ArgumentNullException.ThrowIfNull(services);

        _reader = services.GetRequiredService<BudgetReader>();
        _writer = services.GetRequiredService<BudgetWriter>();
    }

    /// <summary>
    /// Возвращает счета с остатками на указанный день.
    /// </summary>
    /// <param name="on">День. Его задаёт клиент: «сегодня» зависит от часового пояса пользователя.</param>
    /// <returns>Счета в порядке создания.</returns>
    [HttpGet]
    public IAsyncEnumerable<AccountDetails> GetAsync([FromQuery][BindRequired] DateOnly on)
    {
        return _reader.GetAccountsAsync(UserId, on);
    }

    /// <summary>
    /// Создаёт счёт.
    /// </summary>
    /// <param name="request">Данные счёта.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Идентификатор счёта либо 400 с причиной отказа.</returns>
    [HttpPost]
    public async Task<ActionResult<Guid>> CreateAsync(SaveAccountRequest request, CancellationToken cancellationToken)
    {
        if (BudgetWriter.Validate(request) is { } reason)
        {
            return Refuse(reason);
        }

        return await _writer.CreateAccountAsync(UserId, request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Изменяет название и начальный остаток счёта.
    /// </summary>
    /// <param name="id">Идентификатор счёта.</param>
    /// <param name="request">Новые данные счёта.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>204 при успехе, 400 с причиной отказа либо 404, если счёта у пользователя нет.</returns>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAsync(Guid id, SaveAccountRequest request, CancellationToken cancellationToken)
    {
        if (BudgetWriter.Validate(request) is { } reason)
        {
            return Refuse(reason);
        }

        return await _writer.UpdateAccountAsync(UserId, id, request, cancellationToken).ConfigureAwait(false)
            ? NoContent()
            : NotFound();
    }

    /// <summary>
    /// Удаляет счёт без операций.
    /// </summary>
    /// <param name="id">Идентификатор счёта.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>204 при успехе, 404, если счёта у пользователя нет, либо 409, если по счёту есть операции.</returns>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        AccountDeletionStatus status = await _writer.DeleteAccountAsync(UserId, id, cancellationToken).ConfigureAwait(false);

        return status switch
        {
            AccountDeletionStatus.Deleted => NoContent(),
            AccountDeletionStatus.HasOperations => Refuse(ApiTexts.ACCOUNT_HAS_OPERATIONS, StatusCodes.Status409Conflict),
            _ => NotFound(),
        };
    }
}
