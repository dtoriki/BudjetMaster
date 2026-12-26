/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется язык ответов API.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Описание отказа приходит на языке из заголовка Accept-Language, без него — на русском.
 */

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Janus.Api.Auth.Tests;

public partial class ApiLanguageTests
{
    /*
     * Этот тест проверяет, на каком языке администратор получает отказ удалить собственную учётную запись.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(null, "Нельзя удалить собственную учётную запись.")]
    [InlineData("en-US", "You can't delete your own account.")]
    public async Task DeleteSelf_ReturnsReason_InRequestedLanguage(string? acceptLanguage, string expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsAdministratorAsync(
            HttpMethod.Delete, $"/api/users/{api.AdministratorId}", cancellationToken, acceptLanguage);

        // Assert
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        Assert.Equal(expected, problem.GetProperty("detail").GetString());
    }
}
