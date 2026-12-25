namespace Janus.Mud;

/// <summary>
/// Цвета одной темы Janus.
/// </summary>
public sealed class JanusPalette
{
    /// <summary>
    /// Возвращает цвета тёмной темы.
    /// </summary>
    public static JanusPalette Dark { get; } = new()
    {
        Background = "#120c17",
        BackgroundGlow = "#21142c",
        Surface = "#21162b",
        Card = "rgba(33, 22, 43, .86)",
        Line = "#4a3758",
        Text = "#fbf2f0",
        TextMuted = "#b9a6c2",
        Field = "#170f1e",
        FieldBorder = "#7d6690",
        Action = "#ff7b5f",
        ActionHover = "#ff9179",
        ActionText = "#220c0c",
        ErrorSurface = "#3a1620",
        ErrorText = "#ffc2b8",
        Ins = "#56e0b4",
        Outs = "#ff7b5f",
        FlowIns = "#56e0b4",
        FlowOuts = "#ff7b5f",
        FlowCore = "#ffeee2",
        HasGlow = true,
    };

    /// <summary>
    /// Возвращает цвета светлой темы.
    /// </summary>
    public static JanusPalette Light { get; } = new()
    {
        Background = "#f7f0f4",
        BackgroundGlow = "#fffafa",
        Surface = "#ffffff",
        Card = "rgba(255, 255, 255, .9)",
        Line = "#e0d2dd",
        Text = "#2a1833",
        TextMuted = "#6c5776",
        Field = "#ffffff",
        FieldBorder = "#927c9c",
        Action = "#c43a25",
        ActionHover = "#a92e1b",
        ActionText = "#ffffff",
        ErrorSurface = "#fde8e3",
        ErrorText = "#8c1c0c",
        Ins = "#0a7a5b",
        Outs = "#c43a25",
        FlowIns = "#0a8c68",
        FlowOuts = "#d6442c",
        FlowCore = "#4a2858",
        HasGlow = false,
    };

    /// <summary>
    /// Возвращает или инициализирует фон страницы.
    /// </summary>
    public required string Background { get; init; }

    /// <summary>
    /// Возвращает или инициализирует фон страницы вокруг круга на рисунке.
    /// </summary>
    public required string BackgroundGlow { get; init; }

    /// <summary>
    /// Возвращает или инициализирует непрозрачный фон панелей.
    /// </summary>
    public required string Surface { get; init; }

    /// <summary>
    /// Возвращает или инициализирует полупрозрачный фон карточки поверх рисунка.
    /// </summary>
    public required string Card { get; init; }

    /// <summary>
    /// Возвращает или инициализирует рамку карточки и разделители.
    /// </summary>
    public required string Line { get; init; }

    /// <summary>
    /// Возвращает или инициализирует основной цвет текста.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    /// Возвращает или инициализирует цвет второстепенного текста.
    /// </summary>
    public required string TextMuted { get; init; }

    /// <summary>
    /// Возвращает или инициализирует фон поля ввода.
    /// </summary>
    public required string Field { get; init; }

    /// <summary>
    /// Возвращает или инициализирует рамку поля ввода.
    /// </summary>
    public required string FieldBorder { get; init; }

    /// <summary>
    /// Возвращает или инициализирует цвет кнопок и отмеченных флажков.
    /// </summary>
    public required string Action { get; init; }

    /// <summary>
    /// Возвращает или инициализирует цвет кнопки под указателем.
    /// </summary>
    public required string ActionHover { get; init; }

    /// <summary>
    /// Возвращает или инициализирует цвет текста на кнопке.
    /// </summary>
    public required string ActionText { get; init; }

    /// <summary>
    /// Возвращает или инициализирует фон сообщения об ошибке.
    /// </summary>
    public required string ErrorSurface { get; init; }

    /// <summary>
    /// Возвращает или инициализирует цвет текста ошибки.
    /// </summary>
    public required string ErrorText { get; init; }

    /// <summary>
    /// Возвращает или инициализирует цвет доходов в тексте.
    /// </summary>
    public required string Ins { get; init; }

    /// <summary>
    /// Возвращает или инициализирует цвет расходов в тексте.
    /// </summary>
    public required string Outs { get; init; }

    /// <summary>
    /// Возвращает или инициализирует цвет доходов на рисунке в формате <c>#rrggbb</c>.
    /// </summary>
    public required string FlowIns { get; init; }

    /// <summary>
    /// Возвращает или инициализирует цвет расходов на рисунке в формате <c>#rrggbb</c>.
    /// </summary>
    public required string FlowOuts { get; init; }

    /// <summary>
    /// Возвращает или инициализирует цвет щели между половинами круга в формате <c>#rrggbb</c>.
    /// </summary>
    public required string FlowCore { get; init; }

    /// <summary>
    /// Возвращает или инициализирует признак свечения на рисунке.
    /// </summary>
    public required bool HasGlow { get; init; }
}
