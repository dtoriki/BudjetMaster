using Dtoriki.Identity.Services.Accounts;
using Dtoriki.Identity.Services.Results;
using Microsoft.AspNetCore.Components;

namespace Dtoriki.Mud.Authentication.Components;

/// <summary>
/// Компонент формы нового пароля, которая открывается по ссылке из письма.
/// </summary>
public partial class ResetPasswordForm : ComponentBase
{
    private bool HasLink => UserId is not null && !string.IsNullOrWhiteSpace(Code);

    /// <summary>
    /// Возвращает или задаёт службу восстановления пароля.
    /// </summary>
    [Inject]
    private IPasswordRecoveryService RecoveryService { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт заголовок формы.
    /// </summary>
    [Parameter]
    public string Title { get; set; } = "Новый пароль";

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
    /// Возвращает или задаёт подсказку с требованиями к паролю.
    /// </summary>
    [Parameter]
    public string? PasswordHint { get; set; }

    /// <summary>
    /// Возвращает или задаёт модель данных формы.
    /// </summary>
    protected ResetPasswordFormModel Model { get; set; } = new();

    /// <summary>
    /// Возвращает или задаёт причины отказа, отображаемые над полями формы.
    /// </summary>
    protected IReadOnlyList<string> Errors { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт признак выполнения запроса.
    /// </summary>
    protected bool IsBusy { get; set; }

    /// <summary>
    /// Возвращает или задаёт имя пользователя, пароль которого изменён. До успешной смены — <see langword="null"/>.
    /// </summary>
    protected string? UserName { get; set; }

    /// <summary>
    /// Задаёт новый пароль.
    /// </summary>
    /// <returns>Задача, завершающаяся после обработки запроса.</returns>
    protected async Task SubmitAsync()
    {
        if (IsBusy || UserId is not { } userId || string.IsNullOrWhiteSpace(Code))
        {
            return;
        }

        IsBusy = true;
        Errors = [];

        try
        {
            OperationResult<string> result = await RecoveryService.ResetAsync(userId, Code, Model.Password).ConfigureAwait(true);

            if (!result.IsSuccess)
            {
                Errors = result.Reasons;

                return;
            }

            UserName = result.Value;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
