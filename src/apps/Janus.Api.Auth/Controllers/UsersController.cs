using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Blocking;
using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Results;
using Janus.Api.Auth.Authorization;
using Janus.Api.Auth.Models;
using Janus.Api.Auth.Resources;
using Janus.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Janus.Api.Auth.Controllers;

/// <summary>
/// Управляет пользователями и их ролями. Доступен только администратору.
/// </summary>
/// <remarks>
/// Администратор не может заблокировать или удалить себя и снять с себя роль администратора:
/// так в системе всегда остаётся хотя бы один действующий администратор.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
[Authorize(AuthApiPolicies.ADMINISTRATOR)]
[Route("api/users")]
public sealed class UsersController : AuthApiController
{
    private readonly JanusIdentityContext _context;
    private readonly RoleManager<IdentityRoleEntity> _roleManager;
    private readonly IUserRegisterService _registerService;
    private readonly IStringLocalizer<ApiAuthTexts> _localizer;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="UsersController"/>.
    /// </summary>
    /// <param name="context">Контекст Identity.</param>
    /// <param name="userManager">Менеджер пользователей ASP.NET Core Identity.</param>
    /// <param name="roleManager">Менеджер ролей ASP.NET Core Identity.</param>
    /// <param name="registerService">Служба регистрации и удаления пользователей.</param>
    /// <param name="localizer">Словарь текстов.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public UsersController(
        JanusIdentityContext context,
        UserManager<IdentityUserEntity> userManager,
        RoleManager<IdentityRoleEntity> roleManager,
        IUserRegisterService registerService,
        IStringLocalizer<ApiAuthTexts> localizer)
        : base(userManager)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(roleManager);
        ArgumentNullException.ThrowIfNull(registerService);
        ArgumentNullException.ThrowIfNull(localizer);

        _context = context;
        _roleManager = roleManager;
        _registerService = registerService;
        _localizer = localizer;
    }

    /// <summary>
    /// Возвращает страницу списка пользователей, упорядоченного по имени.
    /// </summary>
    /// <param name="query">Условия выборки.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Страница списка и общее число подходящих пользователей.</returns>
    /// <exception cref="OperationCanceledException">Выбрасывается, если запрос прерван клиентом.</exception>
    [HttpGet]
    public async Task<ActionResult<PageResult<UserSummary>>> GetListAsync([FromQuery] UserListQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<IdentityUserEntity> users = _context.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string search = UserManager.NormalizeName(query.Search.Trim());
            users = users.Where(user => user.NormalizedUserName!.Contains(search) || user.NormalizedEmail!.Contains(search));
        }

        int totalCount = await users.CountAsync(cancellationToken).ConfigureAwait(false);

        IdentityUserEntity[] page = await users
            .OrderBy(user => user.NormalizedUserName)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToArrayAsync(cancellationToken)
            .ConfigureAwait(false);

        UserSummary[] items = page
            .Select(user => new UserSummary(
                user.Id,
                user.UserName ?? string.Empty,
                user.Email ?? string.Empty,
                user.IsBlocked,
                user.CreatedAtUtc))
            .ToArray();

        return new PageResult<UserSummary>(items, totalCount);
    }

    /// <summary>
    /// Возвращает сведения о пользователе.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <returns>Сведения о пользователе либо 404.</returns>
    [HttpGet("{userId:guid}")]
    public async Task<ActionResult<UserDetails>> GetAsync(Guid userId)
    {
        IdentityUserEntity? user = await FindUserAsync(userId).ConfigureAwait(false);
        if (user is null)
        {
            return NotFound();
        }

        return await CreateDetailsAsync(user).ConfigureAwait(false);
    }

    /// <summary>
    /// Выполняет мягкое удаление пользователя.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>204 при успехе, 404, если пользователь не найден, либо 409 при попытке удалить себя.</returns>
    /// <exception cref="OperationCanceledException">Выбрасывается, если запрос прерван клиентом.</exception>
    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (IsCurrentUser(userId))
        {
            return SelfChangeConflict(_localizer[ApiAuthTexts.SELF_DELETION_FORBIDDEN]);
        }

        if (await FindUserAsync(userId).ConfigureAwait(false) is null)
        {
            return NotFound();
        }

        OperationResult<UserDeletionSuccessObject> result = await _registerService.DeleteAsync(userId, cancellationToken).ConfigureAwait(false);

        return result.IsSuccess
            ? NoContent()
            : Problem(string.Join(" ", result.Reasons), statusCode: StatusCodes.Status400BadRequest);
    }

    /// <summary>
    /// Блокирует пользователя бессрочно. Доступ к этому API прекращается сразу, новые токены не выдаются.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <returns>204 при успехе, 404, если пользователь не найден, либо 409 при попытке заблокировать себя.</returns>
    [HttpPut("{userId:guid}/block")]
    public async Task<IActionResult> BlockAsync(Guid userId)
    {
        if (IsCurrentUser(userId))
        {
            return SelfChangeConflict(_localizer[ApiAuthTexts.SELF_BLOCK_FORBIDDEN]);
        }

        IdentityUserEntity? user = await FindUserAsync(userId).ConfigureAwait(false);
        if (user is null)
        {
            return NotFound();
        }

        return ToResponse(await UserManager.BlockAsync(user).ConfigureAwait(false));
    }

    /// <summary>
    /// Снимает с пользователя блокировку.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <returns>204 при успехе либо 404, если пользователь не найден.</returns>
    [HttpDelete("{userId:guid}/block")]
    public async Task<IActionResult> UnblockAsync(Guid userId)
    {
        IdentityUserEntity? user = await FindUserAsync(userId).ConfigureAwait(false);
        if (user is null)
        {
            return NotFound();
        }

        return ToResponse(await UserManager.UnblockAsync(user).ConfigureAwait(false));
    }

    /// <summary>
    /// Назначает пользователю существующую роль. Повторное назначение ничего не меняет.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <param name="role">Имя роли.</param>
    /// <returns>204 при успехе либо 404, если пользователь или роль не найдены.</returns>
    [HttpPut("{userId:guid}/roles/{role}")]
    public async Task<IActionResult> AddRoleAsync(Guid userId, string role)
    {
        IdentityUserEntity? user = await FindUserAsync(userId).ConfigureAwait(false);
        if (user is null || !await _roleManager.RoleExistsAsync(role).ConfigureAwait(false))
        {
            return NotFound();
        }

        if (await UserManager.IsInRoleAsync(user, role).ConfigureAwait(false))
        {
            return NoContent();
        }

        return ToResponse(await UserManager.AddToRoleAsync(user, role).ConfigureAwait(false));
    }

    /// <summary>
    /// Снимает с пользователя роль. Снятие роли, которой у пользователя нет, ничего не меняет.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <param name="role">Имя роли.</param>
    /// <returns>204 при успехе, 404, если пользователь не найден, либо 409 при попытке снять с себя роль администратора.</returns>
    [HttpDelete("{userId:guid}/roles/{role}")]
    public async Task<IActionResult> RemoveRoleAsync(Guid userId, string role)
    {
        if (IsCurrentUser(userId) && string.Equals(role, JanusRoles.ADMINISTRATOR, StringComparison.OrdinalIgnoreCase))
        {
            return SelfChangeConflict(_localizer[ApiAuthTexts.SELF_DEMOTION_FORBIDDEN]);
        }

        IdentityUserEntity? user = await FindUserAsync(userId).ConfigureAwait(false);
        if (user is null)
        {
            return NotFound();
        }

        if (!await UserManager.IsInRoleAsync(user, role).ConfigureAwait(false))
        {
            return NoContent();
        }

        return ToResponse(await UserManager.RemoveFromRoleAsync(user, role).ConfigureAwait(false));
    }

    private bool IsCurrentUser(Guid userId)
    {
        return User.GetUserId() == userId;
    }

    private Task<IdentityUserEntity?> FindUserAsync(Guid userId)
    {
        return UserManager.FindByIdAsync(userId.ToString());
    }

    private ObjectResult SelfChangeConflict(string detail)
    {
        return Problem(detail, statusCode: StatusCodes.Status409Conflict);
    }
}
