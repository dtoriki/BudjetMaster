using Dtoriki.Blazor.Localization;
using Dtoriki.Identity.Services.Accounts;
using Dtoriki.Mud.Authentication.Resources;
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
public partial class EmailConfirmationForm : LocalizedComponentBase<AuthenticationTexts>
{
    private bool HasLink => UserId is not null && !string.IsNullOrWhiteSpace(Code);

    /// <summary>
    /// Возвращает или задаёт службу подтверждения адреса.
    /// </summary>
    [Inject]
    private IEmailConfirmationService ConfirmationService { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт заголовок формы. Если он не задан, используется стандартный.
    /// </summary>
    [Parameter]
    public string? Title { get; set; }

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
    /// Возвращает или задаёт итог запроса нового письма. До запроса — <see langword="null"/>.
    /// </summary>
    protected ConfirmationLetterStatus? LetterStatus { get; set; }

    /// <summary>
    /// Возвращает сообщение об итоге запроса нового письма.
    /// </summary>
    protected string LetterMessage => LetterStatus switch
    {
        ConfirmationLetterStatus.Queued => Localizer[AuthenticationTexts.EMAIL_CONFIRMATION_LETTER_QUEUED],
        ConfirmationLetterStatus.NotRequired => Localizer[AuthenticationTexts.EMAIL_CONFIRMATION_LETTER_NOT_REQUIRED],
        ConfirmationLetterStatus.LimitExceeded => Localizer[AuthenticationTexts.EMAIL_CONFIRMATION_LETTER_LIMIT_EXCEEDED],
        _ => Localizer[AuthenticationTexts.EMAIL_CONFIRMATION_LETTER_UNAVAILABLE],
    };

    /// <summary>
    /// Возвращает вид сообщения об итоге запроса нового письма.
    /// </summary>
    protected Severity LetterSeverity => LetterStatus switch
    {
        ConfirmationLetterStatus.Queued => Severity.Success,
        ConfirmationLetterStatus.NotRequired => Severity.Info,
        _ => Severity.Error,
    };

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
            LetterStatus = await ConfirmationService.SendAsync(userId).ConfigureAwait(true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
