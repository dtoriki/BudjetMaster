using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Janus.Budget.Contracts;

namespace Janus.Web.Services;

// Обращается к API бюджета от имени вошедшего пользователя.
// Методы записи возвращают причину отказа на языке страницы либо null при успехе.
internal sealed class BudgetClient
{
    private const string PROBLEM_MEDIA_TYPE = "application/problem+json";
    private const string DETAIL = "detail";

    private readonly HttpClient _client;

    public BudgetClient(HttpClient client)
    {
        ArgumentNullException.ThrowIfNull(client);

        _client = client;
    }

    public IAsyncEnumerable<AccountDetails> GetAccountsAsync(DateOnly on, CancellationToken cancellationToken)
    {
        return GetManyAsync<AccountDetails>($"api/accounts?on={Format(on)}", cancellationToken);
    }

    public IAsyncEnumerable<CategoryDetails> GetCategoriesAsync(CancellationToken cancellationToken)
    {
        return GetManyAsync<CategoryDetails>("api/categories", cancellationToken);
    }

    public IAsyncEnumerable<MccDetails> GetMccsAsync(CancellationToken cancellationToken)
    {
        return GetManyAsync<MccDetails>("api/mcc", cancellationToken);
    }

    // Возвращает null, если операций с этим кодом и категорией ещё не было.
    public async Task<CategoryDetails?> FindCategoryByMccAsync(OperationKind kind, string mcc, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _client.GetAsync($"api/categories/by-mcc/{mcc}?kind={kind}", cancellationToken);
        response.EnsureSuccessStatusCode();

        return response.StatusCode == HttpStatusCode.NoContent
            ? null
            : await response.Content.ReadFromJsonAsync<CategoryDetails>(cancellationToken);
    }

    public IAsyncEnumerable<OperationDetails> GetOperationsAsync(DateOnly from, DateOnly to, bool oldestFirst, CancellationToken cancellationToken)
    {
        return GetManyAsync<OperationDetails>(
            $"api/operations?from={Format(from)}&to={Format(to)}&oldestFirst={(oldestFirst ? "true" : "false")}",
            cancellationToken);
    }

    public Task<FlowReport> GetFlowAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        return GetAsync<FlowReport>($"api/reports/flow?from={Format(from)}&to={Format(to)}", cancellationToken);
    }

    public IAsyncEnumerable<DailyBalance> GetBalancesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        return GetManyAsync<DailyBalance>($"api/reports/balance?from={Format(from)}&to={Format(to)}", cancellationToken);
    }

    public Task<string?> SaveAccountAsync(Guid? id, SaveAccountRequest request)
    {
        return SaveAsync("api/accounts", id, request);
    }

    public Task<string?> SaveCategoryAsync(Guid? id, SaveCategoryRequest request)
    {
        return SaveAsync("api/categories", id, request);
    }

    public Task<string?> SaveOperationAsync(Guid? id, SaveOperationRequest request)
    {
        return SaveAsync("api/operations", id, request);
    }

    public Task<string?> DeleteAccountAsync(Guid id)
    {
        return SendAsync(HttpMethod.Delete, $"api/accounts/{id}", null);
    }

    public Task<string?> DeleteCategoryAsync(Guid id)
    {
        return SendAsync(HttpMethod.Delete, $"api/categories/{id}", null);
    }

    public Task<string?> DeleteOperationAsync(Guid id)
    {
        return SendAsync(HttpMethod.Delete, $"api/operations/{id}", null);
    }

    // Элементы выдаются по мере чтения ответа.
    private IAsyncEnumerable<TItem> GetManyAsync<TItem>(string uri, CancellationToken cancellationToken)
        where TItem : class
    {
        return _client.GetFromJsonAsAsyncEnumerable<TItem>(uri, cancellationToken).OfType<TItem>();
    }

    private async Task<TResult> GetAsync<TResult>(string uri, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _client.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<TResult>(cancellationToken)
            ?? throw new JsonException($"Пустой ответ на запрос {uri}.");
    }

    private Task<string?> SaveAsync<TRequest>(string uri, Guid? id, TRequest request)
    {
        JsonContent content = JsonContent.Create(request);

        return id is null
            ? SendAsync(HttpMethod.Post, uri, content)
            : SendAsync(HttpMethod.Put, $"{uri}/{id}", content);
    }

    private async Task<string?> SendAsync(HttpMethod method, string uri, HttpContent? content)
    {
        using HttpRequestMessage request = new(method, uri) { Content = content };
        request.Headers.AcceptLanguage.ParseAdd(CultureInfo.CurrentUICulture.Name);

        using HttpResponseMessage response = await _client.SendAsync(request);

        // Удалённая в другой вкладке запись уже отсутствует: этого пользователь и хотел.
        if (response.IsSuccessStatusCode || (method == HttpMethod.Delete && response.StatusCode == HttpStatusCode.NotFound))
        {
            return null;
        }

        return await ReadReasonAsync(response) ?? throw new HttpRequestException(null, null, response.StatusCode);
    }

    private static async Task<string?> ReadReasonAsync(HttpResponseMessage response)
    {
        if (response.Content.Headers.ContentType?.MediaType != PROBLEM_MEDIA_TYPE)
        {
            return null;
        }

        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        return problem.TryGetProperty(DETAIL, out JsonElement detail) ? detail.GetString() : null;
    }

    private static string Format(DateOnly date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
