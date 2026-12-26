using Dtoriki.Identity.Services.Accounts;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Dtoriki.Mud.Authentication.Components;

/// <summary>
/// Компонент подтверждения адреса электронной почты, который открывается по ссылке из письма.
/// </summary>
/// <remarks>
/// Адрес подтверждает нажатие кнопки, а не открытие страницы: почтовые сервисы сами открывают ссылки
/// из писем при проверке на вирусы.
/// </remarks>
public partial class EmailConfirmationForm : ComponentBase
{
    private bool HasLink => UserId is not null && !string.IsNullOrWhiteSpace(Code);

    /// <summary>
    /// Возвращает или задаёт службу подтверждения адреса.
    /// </summary>
    [Inject]
    private IEmailConfirmationService ConfirmationService { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт заголовок формы.
    /// </summary>
    [Parameter]
    public string Title { get; set; } = "Подтверждение адреса";

    /// <summary>
    /// Возвращает или задаёт идентификатор пользователя из ссылки.
    /// </summary>
    [Parameter]
    public Guid? UserId { get; set; }

    /// <summary>
    /// Возвращает или задаёт код из ссылки.
    /// </summary>
    [Parameter]
    public string? Code { get; set; }

    /// <summary>
    /// Возвращает или задаёт признак выполнения запроса.
    /// </summary>
    protected bool IsBusy { get; set; }

    /// <summary>
    /// Возвращает или задаёт признак подтверждённого адреса.
    /// </summary>
    protected bool IsConfirmed { get; set; }

    /// <summary>
    /// Возвращает или задаёт признак недействительной ссылки.
    /// </summary>
    protected bool IsRejected { get; set; }

    /// <summary>
    /// Возвращает или задаёт сообщение об итоге запроса нового письма. До запроса — <see langword="null"/>.
    /// </summary>
    protected string? LetterMessage { get; set; }

    /// <summary>
    /// Возвращает или задаёт вид сообщения об итоге запроса нового письма.
    /// </summary>
    protected Severity LetterSeverity { get; set; }

    /// <summary>
    /// Подтверждает адрес кодом из ссылки.
    /// </summary>
    /// <returns>Задача, завершающаяся после обработки запроса.</returns>
    protected async Task ConfirmAsync()
    {
        if (IsBusy || UserId is not { } userId || string.IsNullOrWhiteSpace(Code))
        {
            return;
        }

        IsBusy = true;

        try
        {
            IsConfirmed = await ConfirmationService.ConfirmAsync(userId, Code).ConfigureAwait(true);
            IsRejected = !IsConfirmed;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Запрашивает письмо с новой ссылкой.
    /// </summary>
    /// <returns>Задача, завершающаяся после обработки запроса.</returns>
    protected async Task SendLetterAsync()
    {
        if (IsBusy || UserId is not { } userId)
        {
            return;
        }

        IsBusy = true;

        try
        {
            ConfirmationLetterStatus status = await ConfirmationService.SendAsync(userId).ConfigureAwait(true);

            (LetterSeverity, LetterMessage) = status switch
            {
                ConfirmationLetterStatus.Queued => (Severity.Success, "Новая ссылка отправлена на адрес из учётной записи."),
                ConfirmationLetterStatus.NotRequired => (Severity.Info, "Новая ссылка не нужна: адрес уже подтверждён или учётная запись недоступна."),
                ConfirmationLetterStatus.LimitExceeded => (Severity.Error, "Писем отправлено слишком много. Повторите попытку позже."),
                _ => (Severity.Error, "Письмо сейчас нельзя отправить. Повторите попытку позже."),
            };
        }
        finally
        {
            IsBusy = false;
        }
    }
}
