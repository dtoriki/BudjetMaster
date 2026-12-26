using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Dtoriki.Blazor.Localization.Server;

/*
 * Каждое событие страницы Blazor Server начинается с культурой соединения, то есть с языком,
 * которым страница открыта. Обработчик заменяет её языком, выбранным позже.
 */
internal sealed class CircuitCultureHandler : CircuitHandler
{
    private readonly CircuitCulture _culture;

    public CircuitCultureHandler(CircuitCulture culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        _culture = culture;
    }

    public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(Func<CircuitInboundActivityContext, Task> next)
    {
        return async context =>
        {
            CircuitCulture.Apply(_culture.Selected);

            await next(context).ConfigureAwait(false);
        };
    }
}
