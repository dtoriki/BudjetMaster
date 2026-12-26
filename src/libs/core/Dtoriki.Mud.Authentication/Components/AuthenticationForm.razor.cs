using Dtoriki.Blazor.Localization;
using Dtoriki.Identity.Services.Sign;
using Dtoriki.Mud.Authentication.Resources;
using Microsoft.AspNetCore.Components;

namespace Dtoriki.Mud.Authentication.Components;

/// <summary>
/// Компонент формы входа на MudBlazor.
/// </summary>
/// <remarks>
/// Компонент не выдаёт аутентификационную куку: в Blazor Server заголовки ответа к моменту
/// его работы уже отправлены. Вместо этого он проверяет учётные данные, получает одноразовый
/// токен и выполняет полную навигацию браузера на страницу
/// <see cref="Routes.PERFORM_LOGIN"/>, которая обменивает токен на куку.
/// <para>
/// Навигация выполняется с принудительной перезагрузкой: без неё переход остался бы внутри
/// SignalR-соединения, страница обмена не получила бы обычный HTTP-запрос и кука не была бы выдана.
/// </para>
/// </remarks>
/// <exception cref="InvalidOperationException"/>
public partial class AuthenticationForm : LocalizedComponentBase<AuthenticationTexts>
{
    // Хранится итог, а не текст ошибки: текст меняется вместе с языком страницы.
    private SignInOperationResult<Guid>? _failure;

    /// <summary>
    /// Возвращает или задаёт службу проверки учётных данных.
    /// </summary>
    [Inject]
    private ISignService SignService { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт службу навигации.
    /// </summary>
    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт заголовок формы. Если он не задан, используется стандартный.
    /// </summary>
    [Parameter]
    public string? Title { get; set; }

    /// <summary>
    /// Возвращает или задаёт локальный адрес возврата после успешного входа.
    /// </summary>
    [Parameter]
    public string ReturnUrl { get; set; } = "/";

    /// <summary>
    /// Возвращает или задаёт адрес страницы восстановления пароля. Если он не задан, ссылка не показывается.
    /// </summary>
    [Parameter]
    public string? ForgotPasswordUrl { get; set; }

    /// <summary>
    /// Возвращает или задаёт обратный вызов, выполняемый после неуспешной попытки входа.
    /// </summary>
    [Parameter]
    public EventCallback<SignInOperationResult<Guid>> OnSignInFailed { get; set; }

    /// <summary>
    /// Возвращает или задаёт модель данных формы.
    /// </summary>
    protected AuthenticationFormModel Model { get; set; } = new();

    /// <summary>
    /// Возвращает сообщение об ошибке, отображаемое над полями формы.
    /// </summary>
    protected string? ErrorMessage
    {
        get
        {
            ApplyCulture();

            return _failure is null || !string.IsNullOrWhiteSpace(_failure.Reason)
                ? _failure?.Reason
                : Localizer[AuthenticationTexts.SIGN_IN_FAILED];
        }
    }

    /// <summary>
    /// Возвращает или задаёт признак выполнения запроса входа.
    /// </summary>
    protected bool IsBusy { get; set; }

    /// <summary>
    /// Проверяет учётные данные и переходит на страницу выдачи аутентификационной куки.
    /// </summary>
    /// <returns>Задача, завершающаяся после проверки учётных данных либо после начала навигации.</returns>
    protected async Task SubmitAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        _failure = null;

        try
        {
            (SignInOperationResult<Guid> result, string? token) = await SignService
                .IssueSignInTokenAsync(Model.UserName, Model.Password, Model.RememberMe)
                .ConfigureAwait(true);

            if (!result.IsSuccess || string.IsNullOrWhiteSpace(token))
            {
                _failure = result;

                if (OnSignInFailed.HasDelegate)
                {
                    await OnSignInFailed.InvokeAsync(result).ConfigureAwait(true);
                }

                return;
            }

            string target = $"{Routes.PERFORM_LOGIN}?token={Uri.EscapeDataString(token)}&returnUrl={Uri.EscapeDataString(ReturnUrl)}";

            NavigationManager.NavigateTo(target, forceLoad: true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
