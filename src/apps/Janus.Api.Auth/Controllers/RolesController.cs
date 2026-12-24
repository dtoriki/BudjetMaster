using Janus.Api.Auth.Authorization;
using Janus.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Janus.Api.Auth.Controllers;

/// <summary>
/// Возвращает роли, которые можно назначить пользователям. Доступен только администратору.
/// </summary>
/// <exception cref="ArgumentNullException"/>
[ApiController]
[Authorize(AuthApiPolicies.ADMINISTRATOR)]
[Route("api/roles")]
public sealed class RolesController : ControllerBase
{
    private readonly JanusIdentityContext _context;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="RolesController"/>.
    /// </summary>
    /// <param name="context">Контекст Identity.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="context"/> равен <see langword="null"/>.</exception>
    public RolesController(JanusIdentityContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
    }

    /// <summary>
    /// Возвращает имена всех ролей по алфавиту.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Имена ролей.</returns>
    /// <exception cref="OperationCanceledException">Выбрасывается, если запрос прерван клиентом.</exception>
    [HttpGet]
    public async Task<ActionResult<string[]>> GetAsync(CancellationToken cancellationToken)
    {
        return await _context.Roles
            .Select(role => role.Name!)
            .Order()
            .ToArrayAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
