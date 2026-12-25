/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс AuthenticationFrame.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Каркас выводит название, подпись, рисунок, форму и строку под карточкой.
 * 2. Без строки под карточкой её места в разметке нет.
 */

using Janus.Mud.Components;
using Microsoft.AspNetCore.Components;

namespace Janus.Mud.Tests;

public partial class AuthenticationFrameTests
{
    /*
     * Этот тест проверяет, что каркас содержит каждую из своих частей,
     * при условии что заданы форма и строка под карточкой.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("<h1[^>]*>Janus</h1>")]
    [InlineData("janus-auth__ins\">Ins</span> & <span class=\"janus-auth__outs\">Outs</span>")]
    [InlineData("<canvas[^>]*role=\"img\"")]
    [InlineData("janus-auth__card\">\\s*<p>форма</p>")]
    [InlineData("janus-auth__footer\"[^>]*><i>строка</i>")]
    public async Task AuthenticationFrame_RendersPart_WhenContentAndFooterAreSet(string expectedPattern)
    {
        // Arrange
        await using ComponentRenderer renderer = new();
        Dictionary<string, object?> parameters = new()
        {
            [nameof(AuthenticationFrame.ChildContent)] = CreateFragment("<p>форма</p>"),
            [nameof(AuthenticationFrame.Footer)] = CreateFragment("<i>строка</i>"),
        };

        // Act
        string html = await renderer.RenderAsync<AuthenticationFrame>(parameters);

        // Assert
        Assert.Matches(expectedPattern, html);
    }

    /*
     * Этот тест проверяет, что каркас не выводит пустую строку под карточкой, если она не задана.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task AuthenticationFrame_OmitsFooter_WhenFooterIsNotSet()
    {
        // Arrange
        await using ComponentRenderer renderer = new();

        // Act
        string html = await renderer.RenderAsync<AuthenticationFrame>([]);

        // Assert
        Assert.DoesNotContain("janus-auth__footer", html);
    }

    private static RenderFragment CreateFragment(string markup)
    {
        return builder => builder.AddMarkupContent(0, markup);
    }
}
