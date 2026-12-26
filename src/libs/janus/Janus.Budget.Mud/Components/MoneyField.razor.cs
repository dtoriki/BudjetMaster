using Microsoft.AspNetCore.Components;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Крупное поле для суммы в рублях. Когда ввод закончен, сумма выводится с разделителями тысяч.
/// </summary>
public partial class MoneyField : ComponentBase
{
    private string? _text;
    private decimal? _shownValue;

    /// <summary>
    /// Возвращает или задаёт сумму. <see langword="null"/> — поле пустое или сумма введена с ошибкой.
    /// </summary>
    [Parameter]
    public decimal? Value { get; set; }

    /// <summary>
    /// Возвращает или задаёт обработчик ввода суммы.
    /// </summary>
    [Parameter]
    public EventCallback<decimal?> ValueChanged { get; set; }

    /// <summary>
    /// Возвращает или задаёт подпись поля.
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// Возвращает или задаёт текст ошибки либо <see langword="null"/>, если ошибки нет.
    /// </summary>
    [Parameter]
    public string? ErrorText { get; set; }

    /// <summary>
    /// Возвращает или задаёт признак того, что поле получает фокус при открытии.
    /// </summary>
    [Parameter]
    public bool AutoFocus { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="MoneyField"/>.
    /// </summary>
    public MoneyField()
    {
    }

    /// <inheritdoc/>
    protected override void OnParametersSet()
    {
        // Свой же ввод возвращается сюда параметром, и текст под курсором менять нельзя.
        if (Value != _shownValue)
        {
            _shownValue = Value;
            _text = Value is null ? null : MoneyText.FormatNumber(Value.Value);
        }
    }

    private async Task OnTextChangedAsync(string? text)
    {
        _text = text;
        _shownValue = MoneyText.TryParse(text, out decimal amount) ? amount : null;

        await ValueChanged.InvokeAsync(_shownValue);
    }

    private void OnBlur()
    {
        if (_shownValue is not null)
        {
            _text = MoneyText.FormatNumber(_shownValue.Value);
        }
    }
}
