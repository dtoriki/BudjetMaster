/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит интеграционные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются классы AppStartup, ActiveUserHandler, ProfileController,
 * RolesController и UsersController на API, поднятом в памяти.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Без токена и с токеном, выданным другому API, доступа нет.
 * 2. Токен без области auth-api и токен клиента без пользователя не дают доступа.
 * 3. Управление пользователями доступно только администратору.
 * 4. Блокировка и снятие роли действуют сразу, при ещё не истёкшем токене.
 * 5. Администратор не может лишить доступа самого себя.
 * 6. Профиль, список, удаление и роли работают с данными в базе.
 */

using System.Net;
using System.Net.Http.Json;
using Janus.Api.Auth.Models;
using Janus.Identity.Data;

namespace Janus.Api.Auth.Tests;

public partial class AuthApiTests
{
    private const string PROFILE_URI = "/api/profile";
    private const string USERS_URI = "/api/users";

    /*
     * Этот тест проверяет, что запрос без токена отклоняется.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(PROFILE_URI)]
    [InlineData(USERS_URI)]
    [InlineData("/api/roles")]
    public async Task Request_ReturnsUnauthorized_WhenTokenIsMissing(string uri)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsync(HttpMethod.Get, uri, token: null, cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что принимается только токен этого API с нужной областью.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(JanusScopes.AUTH_API, AuthApiFixture.AUDIENCE, HttpStatusCode.OK)]
    [InlineData(JanusScopes.AUTH_API, "janus-api", HttpStatusCode.Unauthorized)]
    [InlineData(JanusScopes.BUDGET_API, AuthApiFixture.AUDIENCE, HttpStatusCode.Forbidden)]
    public async Task Request_ChecksAudienceAndScope(string scope, string audience, HttpStatusCode expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);
        string token = api.CreateToken(api.UserId.ToString(), scope, audience);

        // Act
        using HttpResponseMessage response = await api.SendAsync(HttpMethod.Get, PROFILE_URI, token, cancellationToken);

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что токен клиента без пользователя не даёт доступа.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Request_ReturnsForbidden_WhenSubjectIsClient()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsync(HttpMethod.Get, PROFILE_URI, api.CreateToken("some-client"), cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что обычный пользователь не может управлять пользователями и ролями.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("GET", USERS_URI)]
    [InlineData("GET", "/api/roles")]
    [InlineData("GET", USERS_URI + "/{admin}")]
    [InlineData("DELETE", USERS_URI + "/{admin}")]
    [InlineData("PUT", USERS_URI + "/{admin}/block")]
    [InlineData("DELETE", USERS_URI + "/{admin}/block")]
    [InlineData("PUT", USERS_URI + "/{user}/roles/Administrator")]
    [InlineData("DELETE", USERS_URI + "/{admin}/roles/Administrator")]
    public async Task Administration_ReturnsForbidden_WhenUserIsNotAdministrator(string method, string uri)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(new HttpMethod(method), Expand(api, uri), cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что заблокированный или удалённый пользователь сразу теряет доступ.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("PUT", USERS_URI + "/{user}/block")]
    [InlineData("DELETE", USERS_URI + "/{user}")]
    public async Task Request_ReturnsForbidden_WhenAccessIsRevoked(string method, string uri)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);
        using HttpResponseMessage revocation = await api.SendAsAdministratorAsync(new HttpMethod(method), Expand(api, uri), cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(HttpMethod.Get, PROFILE_URI, cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что после снятия блокировки доступ возвращается.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task Unblock_RestoresAccess()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);
        string uri = Expand(api, USERS_URI + "/{user}/block");
        using HttpResponseMessage block = await api.SendAsAdministratorAsync(HttpMethod.Put, uri, cancellationToken);
        using HttpResponseMessage unblock = await api.SendAsAdministratorAsync(HttpMethod.Delete, uri, cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(HttpMethod.Get, PROFILE_URI, cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что администратор не может лишить доступа самого себя.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("DELETE", USERS_URI + "/{admin}")]
    [InlineData("PUT", USERS_URI + "/{admin}/block")]
    [InlineData("DELETE", USERS_URI + "/{admin}/roles/administrator")]
    public async Task Administration_ReturnsConflict_WhenAdministratorTargetsSelf(string method, string uri)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsAdministratorAsync(new HttpMethod(method), Expand(api, uri), cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что назначенная роль сохраняется, а снятая удаляется.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(false, new string[] { JanusRoles.ADMINISTRATOR })]
    [InlineData(true, new string[0])]
    public async Task Roles_AreAssignedAndRemoved(bool isRemoved, string[] expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);
        string uri = Expand(api, USERS_URI + "/{user}/roles/Administrator");

        // Act
        using HttpResponseMessage assignment = await api.SendAsAdministratorAsync(HttpMethod.Put, uri, cancellationToken);
        if (isRemoved)
        {
            using HttpResponseMessage removal = await api.SendAsAdministratorAsync(HttpMethod.Delete, uri, cancellationToken);
        }

        // Assert
        Assert.Equal(expected, await api.GetUserRolesAsync());
    }

    /*
     * Этот тест проверяет, что несуществующие пользователь и роль дают ответ 404.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("GET", USERS_URI + "/00000000-0000-0000-0000-000000000001")]
    [InlineData("DELETE", USERS_URI + "/00000000-0000-0000-0000-000000000001")]
    [InlineData("PUT", USERS_URI + "/{user}/roles/Unknown")]
    public async Task Administration_ReturnsNotFound_WhenTargetDoesNotExist(string method, string uri)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsAdministratorAsync(new HttpMethod(method), Expand(api, uri), cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /*
     * Этот тест проверяет, что список отбирается по части имени или адреса и делится на страницы.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("", new string[] { "root", "tester" })]
    [InlineData("?search=TEST", new string[] { "root", "tester" })]
    [InlineData("?search=tester", new string[] { "tester" })]
    [InlineData("?page=2&pageSize=1", new string[] { "tester" })]
    public async Task Users_AreFilteredAndPaged(string query, string[] expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsAdministratorAsync(HttpMethod.Get, USERS_URI + query, cancellationToken);
        PageResult<UserSummary>? page = await response.Content.ReadFromJsonAsync<PageResult<UserSummary>>(cancellationToken);

        // Assert
        Assert.Equal(expected, page!.Items.Select(user => user.UserName));
    }

    /*
     * Этот тест проверяет, что адрес почты меняется на свободный и не меняется на занятый или неверный.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("new@example.test", HttpStatusCode.NoContent)]
    [InlineData("root@example.test", HttpStatusCode.BadRequest)]
    [InlineData("not-an-email", HttpStatusCode.BadRequest)]
    public async Task UpdateProfile_ValidatesEmail(string email, HttpStatusCode expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AuthApiFixture api = await AuthApiFixture.StartAsync(cancellationToken);

        // Act
        using HttpResponseMessage response = await api.SendAsUserAsync(
            HttpMethod.Put,
            PROFILE_URI,
            cancellationToken,
            new UpdateProfileRequest() { Email = email });

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    private static string Expand(AuthApiFixture api, string uri)
    {
        return uri
            .Replace("{admin}", api.AdministratorId.ToString())
            .Replace("{user}", api.UserId.ToString());
    }
}
