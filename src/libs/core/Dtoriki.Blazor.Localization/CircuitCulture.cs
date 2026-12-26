using System.Globalization;

namespace Dtoriki.Blazor.Localization;

// Язык, выбранный на открытой странице. До выбора действует язык запроса, которым страница открыта.
internal sealed class CircuitCulture
{
    public CultureInfo? Selected { get; private set; }

    // Меняет культуру и в текущем потоке выполнения, чтобы её увидел вывод, который идёт сразу за выбором.
    public void Select(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        Selected = culture;
        Apply(culture);
    }

    public static void Apply(CultureInfo? culture)
    {
        if (culture is not null)
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }
    }
}
