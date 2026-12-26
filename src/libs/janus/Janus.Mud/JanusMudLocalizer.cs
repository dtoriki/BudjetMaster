using Janus.Mud.Resources;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace Janus.Mud;

// Переводит подписи, которые MudBlazor добавляет сам. Их читают экранные дикторы.
internal sealed class JanusMudLocalizer : MudLocalizer
{
    private static readonly Dictionary<string, string> _keys = new()
    {
        ["MudBaseDatePicker_Open"] = JanusMudTexts.CALENDAR_OPEN,
        ["MudBaseDatePicker_PrevMonth"] = JanusMudTexts.PREVIOUS_MONTH,
        ["MudBaseDatePicker_NextMonth"] = JanusMudTexts.NEXT_MONTH,
        ["MudBaseDatePicker_PrevYear"] = JanusMudTexts.PREVIOUS_YEAR,
        ["MudBaseDatePicker_NextYear"] = JanusMudTexts.NEXT_YEAR,
    };

    private readonly IStringLocalizer<JanusMudTexts> _localizer;

    public JanusMudLocalizer(IStringLocalizer<JanusMudTexts> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        _localizer = localizer;
    }

    // Для ключа без перевода MudBlazor подставит собственный английский текст.
    public override LocalizedString this[string key] => _keys.TryGetValue(key, out string? name)
        ? _localizer[name]
        : new LocalizedString(key, key, resourceNotFound: true);

    public override LocalizedString this[string key, params object[] arguments] => _keys.TryGetValue(key, out string? name)
        ? _localizer[name, arguments]
        : new LocalizedString(key, key, resourceNotFound: true);
}
