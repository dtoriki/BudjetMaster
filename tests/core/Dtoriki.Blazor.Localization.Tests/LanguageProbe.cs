using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Dtoriki.Blazor.Localization.Tests;

// Выводит язык словаря и значение, которое хранит компонент: по нему видно, что компонент не создан заново.
internal sealed class LanguageProbe : LocalizedComponentBase<object>
{
    private string _input = string.Empty;

    [Parameter]
    public Action<LanguageProbe> Captured { get; set; }

    public static RenderFragment CreateContent(Action<LanguageProbe> captured)
    {
        return builder =>
        {
            builder.OpenComponent<LanguageProbe>(0);
            builder.AddComponentParameter(1, nameof(Captured), captured);
            builder.CloseComponent();
        };
    }

    public void Enter(string input)
    {
        _input = input;
        StateHasChanged();
    }

    protected override void OnInitialized()
    {
        Captured(this);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, $"[{Localizer["Any"].Value}:{_input}]");
    }
}
