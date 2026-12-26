using Janus.Api.Resources;
using Janus.Api.Services;
using Janus.Budget.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Janus.Api.Controllers;

/// <summary>
/// Возвращает справочник MCC, общий для всех пользователей.
/// </summary>
/// <exception cref="ArgumentNullException"/>
[Route("api/mcc")]
public sealed class MccController : BudgetController
{
    private readonly BudgetReader _reader;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="MccController"/>.
    /// </summary>
    /// <param name="services">Поставщик служб запроса.</param>
    /// <param name="localizer">Словарь текстов.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public MccController(IServiceProvider services, IStringLocalizer<ApiTexts> localizer)
        : base(localizer)
    {
        ArgumentNullException.ThrowIfNull(services);

        _reader = services.GetRequiredService<BudgetReader>();
    }

    /// <summary>
    /// Возвращает виды торговых точек.
    /// </summary>
    /// <returns>Записи справочника по возрастанию кода.</returns>
    [HttpGet]
    public IAsyncEnumerable<MccDetails> GetAsync()
    {
        return _reader.GetMccsAsync();
    }
}
