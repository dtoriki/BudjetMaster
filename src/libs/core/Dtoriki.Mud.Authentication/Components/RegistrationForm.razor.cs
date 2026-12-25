using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Results;
using Microsoft.AspNetCore.Components;

namespace Dtoriki.Mud.Authentication.Components;

/// <summary>
/// Компонент формы регистрации на MudBlazor.
/// </summary>
/// <remarks>
/// После регистрации браузер полностью переходит на страницу <see cref="Routes.PERFORM_LOGIN"/>,
/// которая обменивает одноразовый токен на куку и возвращает к прерванному запросу.
/// Если адрес возврата не задан, вместо формы показывается сообщение об успехе.
/// </remarks>
public partial class RegistrationForm : ComponentBase
{
    /// <summary>
    /// Возвращает или задаёт службу самостоятельной регистрации.
    /// </summary>
    [Inject]
    private ISelfRegistrationService RegistrationService { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт службу навигации.
    /// </summary>
    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт заголовок формы.
    /// </summary>
    [Parameter]
    public string Title { get; set; } = "Регистрация";

    /// <summary>
    /// Возвращает или задаёт локальный адрес возврата после регистрации.
    /// </summary>
    [Parameter]
    public string? ReturnUrl { get; set; }

    /// <summary>
    /// Возвращает или задаёт подсказку с требованиями к паролю.
    /// </summary>
    [Parameter]
    public string? PasswordHint { get; set; }

    /// <summary>
    /// Возвращает или задаёт модель данных формы.
    /// </summary>
    protected RegistrationFormModel Model { get; set; } = new();

    /// <summary>
    /// Возвращает или задаёт причины отказа, отображаемые над полями формы.
    /// </summary>
    protected IReadOnlyList<string> Errors { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт признак выполнения запроса регистрации.
    /// </summary>
    protected bool IsBusy { get; set; }

    /// <summary>
    /// Возвращает или задаёт признак завершённой регистрации без адреса возврата.
    /// </summary>
    protected bool IsCompleted { get; set; }

    /// <summary>
    /// Регистрирует пользователя и переходит на страницу выдачи аутентификационной куки.
    /// </summary>
    /// <returns>Задача, завершающаяся после регистрации либо после начала навигации.</returns>
    protected async Task SubmitAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Errors = [];

        try
        {
            OperationResult<string> result = await RegistrationService
                .RegisterAsync(Model.UserName, Model.Email, Model.Password, ClientAddressHubFilter.Current)
                .ConfigureAwait(true);

            if (!result.IsSuccess)
            {
                Errors = result.Reasons;

                return;
            }

            if (string.IsNullOrWhiteSpace(ReturnUrl))
            {
                IsCompleted = true;

                return;
            }

            string target = $"{Routes.PERFORM_LOGIN}?token={Uri.EscapeDataString(result.Value)}&returnUrl={Uri.EscapeDataString(ReturnUrl)}";

            NavigationManager.NavigateTo(target, forceLoad: true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
