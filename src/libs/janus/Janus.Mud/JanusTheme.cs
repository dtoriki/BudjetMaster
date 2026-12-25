using MudBlazor;

namespace Janus.Mud;

/// <summary>
/// Тема MudBlazor и CSS-переменные в цветах и шрифте Janus.
/// </summary>
public static class JanusTheme
{
    private const string FIELD_RADIUS = "10px";
    private const string NORMAL_LETTER_SPACING = "normal";

    private static readonly string[] _fontFamily = ["Golos Text", "system-ui", "sans-serif"];

    /// <summary>
    /// Возвращает тему MudBlazor со светлой и тёмной палитрами.
    /// </summary>
    public static MudTheme Theme { get; } = CreateTheme();

    /// <summary>
    /// Возвращает правила CSS с цветами обеих тем.
    /// </summary>
    /// <remarks>
    /// Действующую тему выбирает атрибут <c>data-janus-theme</c> элемента <c>html</c>. Правила задают
    /// переменные <c>--janus-*</c> и основные переменные <c>--mud-palette-*</c>, поэтому страница
    /// получает верные цвета до подключения Blazor.
    /// </remarks>
    public static string CssVariables { get; } =
        CreateCssRule("light", JanusPalette.Light) + CreateCssRule("dark", JanusPalette.Dark);

    private static MudTheme CreateTheme()
    {
        PaletteLight light = new();
        ApplyColors(light, JanusPalette.Light);

        PaletteDark dark = new();
        ApplyColors(dark, JanusPalette.Dark);

        return new MudTheme()
        {
            PaletteLight = light,
            PaletteDark = dark,
            LayoutProperties = new LayoutProperties() { DefaultBorderRadius = FIELD_RADIUS },
            Typography = new Typography()
            {
                Default = new DefaultTypography() { FontFamily = _fontFamily, LetterSpacing = NORMAL_LETTER_SPACING },
                H1 = new H1Typography()
                {
                    FontSize = "42px",
                    FontWeight = "700",
                    LineHeight = "1.1",
                    LetterSpacing = "-.02em",
                },
                H5 = new H5Typography()
                {
                    FontSize = "23px",
                    FontWeight = "600",
                    LineHeight = "1.2",
                    LetterSpacing = NORMAL_LETTER_SPACING,
                },
                Body1 = new Body1Typography() { FontSize = "16px", LetterSpacing = NORMAL_LETTER_SPACING },
                Body2 = new Body2Typography() { FontSize = "15px", LineHeight = "1.4", LetterSpacing = NORMAL_LETTER_SPACING },
                Button = new ButtonTypography()
                {
                    FontSize = "17px",
                    FontWeight = "600",
                    LetterSpacing = NORMAL_LETTER_SPACING,
                    TextTransform = "none",
                },
            },
        };
    }

    private static void ApplyColors(Palette target, JanusPalette colors)
    {
        target.Primary = colors.Action;
        target.PrimaryDarken = colors.ActionHover;
        target.PrimaryContrastText = colors.ActionText;
        target.Background = colors.Background;
        target.Surface = colors.Surface;
        target.TextPrimary = colors.Text;
        target.TextSecondary = colors.TextMuted;
        target.ActionDefault = colors.TextMuted;
        target.LinesDefault = colors.Line;
        target.LinesInputs = colors.FieldBorder;
        target.Error = colors.ErrorText;
    }

    private static string CreateCssRule(string themeName, JanusPalette colors)
    {
        return $$"""
            :root[data-janus-theme={{themeName}}] {
                color-scheme: {{themeName}};
                --janus-background: {{colors.Background}};
                --janus-background-glow: {{colors.BackgroundGlow}};
                --janus-card: {{colors.Card}};
                --janus-line: {{colors.Line}};
                --janus-text: {{colors.Text}};
                --janus-text-muted: {{colors.TextMuted}};
                --janus-field: {{colors.Field}};
                --janus-action: {{colors.Action}};
                --janus-action-text: {{colors.ActionText}};
                --janus-error-surface: {{colors.ErrorSurface}};
                --janus-error-text: {{colors.ErrorText}};
                --janus-ins: {{colors.Ins}};
                --janus-outs: {{colors.Outs}};
                --janus-flow-ins: {{colors.FlowIns}};
                --janus-flow-outs: {{colors.FlowOuts}};
                --janus-flow-core: {{colors.FlowCore}};
                --janus-flow-glow: {{(colors.HasGlow ? 1 : 0)}};
                --mud-palette-primary: {{colors.Action}};
                --mud-palette-primary-darken: {{colors.ActionHover}};
                --mud-palette-primary-text: {{colors.ActionText}};
                --mud-palette-background: {{colors.Background}};
                --mud-palette-surface: {{colors.Surface}};
                --mud-palette-text-primary: {{colors.Text}};
                --mud-palette-text-secondary: {{colors.TextMuted}};
                --mud-palette-action-default: {{colors.TextMuted}};
                --mud-palette-lines-default: {{colors.Line}};
                --mud-palette-lines-inputs: {{colors.FieldBorder}};
                --mud-palette-error: {{colors.ErrorText}};
            }

            """;
    }
}
