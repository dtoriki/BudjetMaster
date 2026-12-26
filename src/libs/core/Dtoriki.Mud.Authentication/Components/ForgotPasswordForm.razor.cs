using Dtoriki.Blazor.Localization;
using Dtoriki.Identity.Services.Accounts;
using Dtoriki.Mud.Authentication.Resources;
using Microsoft.AspNetCore.Components;

namespace Dtoriki.Mud.Authentication.Components;

/// <summary>
/// Компонент формы запроса ссылки для восстановления пароля.
/// </summary>
/// <remarks>
/// Ответ одинаков для зарегистрированного и неизвестного адреса.
/// </remarks>
public partial class ForgotPasswordForm : LocalizedComponentBase<AuthenticationTexts>
{
    /// <summary>
    /// Возвращает или задаёт службу восстановления пароля.
    /// </summary>
    [Inject]
    private IPasswordRecoveryService RecoveryService { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт заголовок формы. Если он не задан, используется стандартный.
    /// </summary>
    [Parameter]
    public string? Title { get; set; }

    /// <summary>
    /// Возвращает или задаёт модель данных формы.
    /// </summary>
    protected ForgotPasswordFormModel Model { get; set; } = new();

    /// <summary>
    /// Возвращает или задаёт признак превышения числа запросов.
    /// </summary>
    protected bool IsLimitExceeded { get; set; }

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
        IsLimitExceeded = false;

        try
        {
            IsCompleted = await RecoveryService.RequestAsync(Model.Email, ClientAddressHubFilter.Current).ConfigureAwait(true);
            IsLimitExceeded = !IsCompleted;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
