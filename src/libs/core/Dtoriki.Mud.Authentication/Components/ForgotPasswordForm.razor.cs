using Dtoriki.Identity.Services.Accounts;
using Microsoft.AspNetCore.Components;

namespace Dtoriki.Mud.Authentication.Components;

/// <summary>
/// Компонент формы запроса ссылки для восстановления пароля.
/// </summary>
/// <remarks>
/// Ответ одинаков для зарегистрированного и неизвестного адреса.
/// </remarks>
public partial class ForgotPasswordForm : ComponentBase
{
    private const string LIMIT_MESSAGE = "Слишком много запросов. Повторите попытку позже.";

    /// <summary>
    /// Возвращает или задаёт службу восстановления пароля.
    /// </summary>
    [Inject]
    private IPasswordRecoveryService RecoveryService { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт заголовок формы.
    /// </summary>
    [Parameter]
    public string Title { get; set; } = "Восстановление пароля";

    /// <summary>
    /// Возвращает или задаёт модель данных формы.
    /// </summary>
    protected ForgotPasswordFormModel Model { get; set; } = new();

    /// <summary>
    /// Возвращает или задаёт сообщение об ошибке, отображаемое над полем.
    /// </summary>
    protected string? ErrorMessage { get; set; }

    /// <summary>
    /// Возвращает или задаёт признак выполнения запроса.
    /// </summary>
    protected bool IsBusy { get; set; }

    /// <summary>
    /// Возвращает или задаёт признак принятого запроса.
    /// </summary>
    protected bool IsCompleted { get; set; }

    /// <summary>
    /// Запрашивает письмо со ссылкой.
    /// </summary>
    /// <returns>Задача, завершающаяся после обработки запроса.</returns>
    protected async Task SubmitAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;

        try
        {
            IsCompleted = await RecoveryService.RequestAsync(Model.Email, ClientAddressHubFilter.Current).ConfigureAwait(true);

            if (!IsCompleted)
            {
                ErrorMessage = LIMIT_MESSAGE;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
}
