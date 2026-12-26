/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс JanusProfileMenu.
 *
 * Тесты покрывают следующие аспекты:
 * 1. На кнопке меню стоит первая буква имени.
 * 2. Меню закрыто, пока его не открыли.
 */

using Janus.Mud.Components;

namespace Janus.Mud.Tests;

public partial class JanusProfileMenuTests
{
    /*
     * Этот тест проверяет, что на кнопке выводится первая буква имени заглавной.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task Render_ShowsInitial()
    {
        // Arrange
        await using ComponentRenderer renderer = new();

        // Act
        string html = await renderer.RenderAsync<JanusProfileMenu>(new Dictionary<string, object?>() { [nameof(JanusProfileMenu.Name)] = "мария" });

        // Assert
        Assert.Matches(@">\s*М\s*<", html);
    }

    /*
     * Этот тест проверяет, что закрытое меню не выводит адрес пользователя.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task Render_HidesEmail_WhenMenuIsClosed()
    {
        // Arrange
        await using ComponentRenderer renderer = new();

        // Act
        string html = await renderer.RenderAsync<JanusProfileMenu>(new Dictionary<string, object?>() { [nameof(JanusProfileMenu.Email)] = "maria@example.test" });

        // Assert
        Assert.DoesNotContain("maria@example.test", html);
    }
}
