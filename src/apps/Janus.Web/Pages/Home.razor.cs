using System.Text.Json;
using Dtoriki.Blazor.Localization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud;
using Janus.Budget.Mud.Components;
using Janus.Web.Resources;
using Janus.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using MudBlazor;

namespace Janus.Web.Pages;

/// <summary>
/// Главная страница: деньги пользователя в виде «Поток» или «Время», счета и операции.
/// </summary>
public partial class Home : LocalizedComponentBase<WebTexts>, IDisposable
{
    private const string NEW_ACCOUNT_PATH = "accounts/new";

    private static readonly DialogOptions _dialogOptions = new() { MaxWidth = MaxWidth.ExtraSmall, FullWidth = true, CloseOnEscapeKey = true };

    private CancellationTokenSource _loading = new();
    private HomeView _view;
    private DateOnly _today;
    private BudgetPeriod _period = BudgetPeriod.CurrentMonth;
    private BudgetPeriod _shownPeriod = BudgetPeriod.CurrentMonth;
    private AccountDetails[] _accounts = [];
    private CategoryDetails[] _categories = [];
    private MccDetails[] _mccs = [];
    private OperationDetails[] _operations = [];
    private FlowReport? _report;
    private DailyBalance[]? _balances;
    private OperationDetails[] _past = [];
    private OperationDetails[] _planned = [];
    private OperationDetails[] _timelineOperations = [];
    private bool _isFailed;

    [Inject]
    private BudgetClient Client { get; set; } = default!;

    [Inject]
    private HomeViewStorage ViewStorage { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private TimeProvider TimeProvider { get; set; } = default!;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="Home"/>.
    /// </summary>
    public Home()
    {
    }

    /// <summary>
    /// Отменяет незавершённую загрузку.
    /// </summary>
    public void Dispose()
    {
        GC.SuppressFinalize(this);

        _loading.Cancel();
        _loading.Dispose();
    }

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        _view = await ViewStorage.ReadAsync();

        await LoadAsync();
    }

    // Новая загрузка отменяет предыдущую: ответ на прежний выбор не должен заменить нынешний.
    private async Task LoadAsync()
    {
        await _loading.CancelAsync();
        _loading.Dispose();
        _loading = new CancellationTokenSource();
        CancellationToken cancellationToken = _loading.Token;

        try
        {
            _today = DateOnly.FromDateTime(TimeProvider.GetLocalNow().DateTime);
            // Запросы идут одновременно, а страница меняется, когда готовы все: рисунку и спискам нужны полные данные.
            Task<AccountDetails[]> accounts = Client.GetAccountsAsync(_today, cancellationToken).ToArrayAsync(cancellationToken).AsTask();
            Task<CategoryDetails[]> categories = Client.GetCategoriesAsync(cancellationToken).ToArrayAsync(cancellationToken).AsTask();
            // Справочник одинаков для всех и не меняется, поэтому загружается один раз.
            Task<MccDetails[]> mccs = _mccs.Length > 0
                ? Task.FromResult(_mccs)
                : Client.GetMccsAsync(cancellationToken).ToArrayAsync(cancellationToken).AsTask();
            Task content = _view == HomeView.Flow ? LoadFlowAsync(cancellationToken) : LoadTimelineAsync(cancellationToken);

            await Task.WhenAll(accounts, categories, mccs, content);

            _accounts = await accounts;
            _categories = await categories;
            _mccs = await mccs;
            _isFailed = false;

            if (_accounts.Length == 0)
            {
                CreateAccount();
            }
        }
        catch (AccessTokenNotAvailableException exception)
        {
            exception.Redirect();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Пользователь уже выбрал другое или ушёл со страницы.
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or OperationCanceledException)
        {
            _isFailed = true;
        }
    }

    private async Task LoadFlowAsync(CancellationToken cancellationToken)
    {
        BudgetPeriod period = _period;
        (DateOnly from, DateOnly to) = period.GetRange(_today);
        Task<FlowReport> report = Client.GetFlowAsync(from, to, cancellationToken);
        Task<OperationDetails[]> operations = Client.GetOperationsAsync(from, to, oldestFirst: false, cancellationToken).ToArrayAsync(cancellationToken).AsTask();

        await Task.WhenAll(report, operations);

        _report = await report;
        _operations = await operations;
        _shownPeriod = period;
    }

    private async Task LoadTimelineAsync(CancellationToken cancellationToken)
    {
        DateOnly from = _today.AddDays(-MoneyTimeline.DAYS_PER_SIDE);
        DateOnly to = _today.AddDays(MoneyTimeline.DAYS_PER_SIDE);
        Task<DailyBalance[]> balances = Client.GetBalancesAsync(from, to, cancellationToken).ToArrayAsync(cancellationToken).AsTask();
        Task<OperationDetails[]> past = Client.GetOperationsAsync(from, _today, oldestFirst: false, cancellationToken).ToArrayAsync(cancellationToken).AsTask();
        Task<OperationDetails[]> planned = Client.GetOperationsAsync(_today.AddDays(1), DateOnly.MaxValue, oldestFirst: true, cancellationToken).ToArrayAsync(cancellationToken).AsTask();

        await Task.WhenAll(balances, past, planned);

        _balances = await balances;
        _past = await past;
        _planned = await planned;
        _timelineOperations = [.. _past, .. _planned];
    }

    private async Task SelectViewAsync(HomeView view)
    {
        _view = view;

        await Task.WhenAll(ViewStorage.SaveAsync(view), LoadAsync());
    }

    private async Task SelectPeriodAsync(BudgetPeriod period)
    {
        _period = period;

        await LoadAsync();
    }

    private void CreateAccount()
    {
        Navigation.NavigateTo(NEW_ACCOUNT_PATH);
    }

    private async Task EditOperationAsync(OperationDetails? operation)
    {
        DialogParameters<OperationDialog> parameters = new()
        {
            { dialog => dialog.Accounts, _accounts },
            { dialog => dialog.Categories, _categories },
            { dialog => dialog.Mccs, _mccs },
            { dialog => dialog.Today, _today },
            { dialog => dialog.Operation, operation },
            { dialog => dialog.OnFindCategory, FindCategoryAsync },
            { dialog => dialog.OnSave, request => ChangeAsync(() => Client.SaveOperationAsync(operation?.Id, request)) },
        };

        if (operation is not null)
        {
            parameters.Add(dialog => dialog.OnDelete, () => ChangeAsync(() => Client.DeleteOperationAsync(operation.Id)));
        }

        await Dialogs.ShowAsync<OperationDialog>(null, parameters, _dialogOptions);
    }

    // Подсказка необязательна: без неё пользователь выберет категорию сам.
    private async Task<string?> FindCategoryAsync(OperationKind kind, string mcc)
    {
        try
        {
            return (await Client.FindCategoryByMccAsync(kind, mcc, CancellationToken.None))?.Name;
        }
        catch (Exception exception) when (exception is AccessTokenNotAvailableException or HttpRequestException or JsonException or OperationCanceledException)
        {
            return null;
        }
    }

    private async Task EditAccountAsync(AccountDetails account)
    {
        DialogParameters<AccountDialog> parameters = new()
        {
            { dialog => dialog.Account, account },
            { dialog => dialog.OnSave, request => ChangeAsync(() => Client.SaveAccountAsync(account.Id, request)) },
            { dialog => dialog.OnDelete, () => ChangeAsync(() => Client.DeleteAccountAsync(account.Id)) },
        };

        await Dialogs.ShowAsync<AccountDialog>(null, parameters, _dialogOptions);
    }

    // Возвращает причину отказа для окна, а после успешного изменения обновляет страницу под ним.
    private async Task<string?> ChangeAsync(Func<Task<string?>> change)
    {
        try
        {
            string? failure = await change();

            if (failure is null)
            {
                await LoadAsync();
                StateHasChanged();
            }

            return failure;
        }
        catch (AccessTokenNotAvailableException exception)
        {
            exception.Redirect();

            return Localizer[WebTexts.SAVE_FAILED];
        }
        catch (HttpRequestException)
        {
            return Localizer[WebTexts.SAVE_FAILED];
        }
    }
}
