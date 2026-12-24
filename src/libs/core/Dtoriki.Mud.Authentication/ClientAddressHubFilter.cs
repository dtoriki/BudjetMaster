using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;

namespace Dtoriki.Mud.Authentication;

/// <summary>
/// Запоминает сетевой адрес клиента на время обработки сообщения SignalR.
/// </summary>
/// <remarks>
/// У компонента Blazor Server нет собственного HTTP-запроса, а <see cref="IHttpContextAccessor"/>
/// для интерактивных компонентов не предназначен. Адрес берётся из соединения, по которому пришло событие.
/// <para>
/// Фильтр подключается вызовом <c>AddServerSideBlazor().AddHubOptions(options => options.AddFilter&lt;ClientAddressHubFilter&gt;())</c>.
/// </para>
/// </remarks>
/// <exception cref="ArgumentNullException"/>
public sealed class ClientAddressHubFilter : IHubFilter
{
    private static readonly AsyncLocal<IPAddress?> _current = new();

    /// <summary>
    /// Возвращает адрес клиента, чьё сообщение обрабатывается, либо <see langword="null"/>, если адрес неизвестен.
    /// </summary>
    public static IPAddress? Current => _current.Value;

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        ArgumentNullException.ThrowIfNull(invocationContext);
        ArgumentNullException.ThrowIfNull(next);

        _current.Value = invocationContext.Context.GetHttpContext()?.Connection.RemoteIpAddress;

        return await next(invocationContext).ConfigureAwait(false);
    }
}
