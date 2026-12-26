/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс HomeViewStorage.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Чтение сохранённого вида, пустого и испорченного значения.
 * 2. Работа без доступа к хранилищу браузера.
 */

using Janus.Budget.Mud;
using Janus.Web.Services;
using Microsoft.JSInterop;
using Moq;

namespace Janus.Web.Tests;

// Вызовы JavaScript здесь только описывают заглушку, поэтому обрабатывать их ошибки не нужно.
#pragma warning disable BL0016

public partial class HomeViewStorageTests
{
    /*
     * Этот тест проверяет, что непонятное значение заменяется видом «Поток».
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("time", "Time")]
    [InlineData("flow", "Flow")]
    [InlineData("7", "Flow")]
    [InlineData("other", "Flow")]
    [InlineData(null, "Flow")]
    public async Task ReadAsync_ReturnsSavedView(string? saved, string expected)
    {
        // Arrange
        Mock<IJSRuntime> jsRuntime = new();
        jsRuntime.Setup(runtime => runtime.InvokeAsync<string?>("localStorage.getItem", It.IsAny<object?[]?>())).ReturnsAsync(saved);
        HomeViewStorage storage = new(jsRuntime.Object);

        // Act
        HomeView view = await storage.ReadAsync();

        // Assert
        Assert.Equal(expected, view.ToString());
    }

    /*
     * Этот тест проверяет, что страница открывается, даже если браузер запрещает данные сайтов.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task ReadAsync_ReturnsFlow_WhenStorageIsBlocked()
    {
        // Arrange
        Mock<IJSRuntime> jsRuntime = new();
        jsRuntime.Setup(runtime => runtime.InvokeAsync<string?>(It.IsAny<string>(), It.IsAny<object?[]?>())).ThrowsAsync(new JSException("Access is denied"));
        HomeViewStorage storage = new(jsRuntime.Object);

        // Act
        HomeView view = await storage.ReadAsync();

        // Assert
        Assert.Equal(HomeView.Flow, view);
    }
}
