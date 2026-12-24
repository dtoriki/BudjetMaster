using Janus.Auth.Options;
using Janus.Identity.Data;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Janus.Auth.Seed;

/// <summary>
/// Выполняет начальную регистрацию областей и клиентских приложений OpenIddict.
/// </summary>
/// <remarks>
/// Регистрация идемпотентна: существующие записи обновляются, отсутствующие создаются.
/// Клиенты описываются в секции конфигурации <c>AuthServer:Clients</c>, поэтому добавление
/// нового клиента не требует изменения кода.
/// <para>
/// Служба вызывается резолвером миграций данных до старта приёма запросов, а не фоновой
/// службой: иначе первые обращения к эндпоинту авторизации могли бы получить отказ
/// по неизвестному <c>client_id</c>.
/// </para>
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class OpenIddictSeeder
{
    private readonly AuthServerOptions _options;
    private readonly ILogger<OpenIddictSeeder> _logger;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="OpenIddictSeeder"/>.
    /// </summary>
    /// <param name="options">Параметры сервера авторизации.</param>
    /// <param name="logger">Логгер для записи результатов регистрации.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если любой из аргументов равен <see langword="null"/>.</exception>
    public OpenIddictSeeder(IOptions<AuthServerOptions> options, ILogger<OpenIddictSeeder> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Регистрирует области и клиентские приложения OpenIddict.
    /// </summary>
    /// <param name="serviceProvider">Поставщик служб области видимости, в которой доступны менеджеры OpenIddict.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Задача, завершающаяся после регистрации.</returns>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="serviceProvider"/> равен <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    /// <exception cref="InvalidOperationException">Выбрасывается, если у клиента не заданы обязательные параметры.</exception>
    public async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        await SeedScopesAsync(serviceProvider, cancellationToken).ConfigureAwait(false);
        await SeedClientsAsync(serviceProvider, cancellationToken).ConfigureAwait(false);
    }

    private static void AddClientPermissions(OpenIddictApplicationDescriptor descriptor, OpenIddictClientOptions client, bool isPublic)
    {
        descriptor.Permissions.Add(Permissions.Endpoints.Token);

        if (isPublic)
        {
            descriptor.Permissions.Add(Permissions.Endpoints.Authorization);
            descriptor.Permissions.Add(Permissions.Endpoints.EndSession);
            descriptor.Permissions.Add(Permissions.GrantTypes.AuthorizationCode);
            descriptor.Permissions.Add(Permissions.GrantTypes.RefreshToken);
            descriptor.Permissions.Add(Permissions.ResponseTypes.Code);
            descriptor.Permissions.Add(Permissions.Scopes.Profile);
            descriptor.Permissions.Add(Permissions.Scopes.Email);
            descriptor.Permissions.Add(Permissions.Scopes.Roles);

            // Реализация OAuth 2.1: публичный клиент не может хранить секрет, поэтому PKCE обязателен.
            descriptor.Requirements.Add(Requirements.Features.ProofKeyForCodeExchange);
        }
        else
        {
            descriptor.Permissions.Add(Permissions.GrantTypes.ClientCredentials);
        }

        foreach (string scope in client.Scopes)
        {
            descriptor.Permissions.Add(Permissions.Prefixes.Scope + scope);
        }
    }

    private async Task SeedScopesAsync(IServiceProvider provider, CancellationToken cancellationToken)
    {
        IOpenIddictScopeManager manager = provider.GetRequiredService<IOpenIddictScopeManager>();

        OpenIddictScopeDescriptor budgetApi = new()
        {
            Name = JanusScopes.BUDGET_API,
            DisplayName = "Janus API",
            Description = "Доступ к ресурсному API Janus.",
        };

        await SeedScopeAsync(manager, budgetApi, _options.ApiResources, cancellationToken).ConfigureAwait(false);

        OpenIddictScopeDescriptor authApi = new()
        {
            Name = JanusScopes.AUTH_API,
            DisplayName = "Janus Auth API",
            Description = "Доступ к профилю, пользователям и ролям Janus.",
        };

        await SeedScopeAsync(manager, authApi, _options.AuthApiResources, cancellationToken).ConfigureAwait(false);
    }

    private async Task SeedScopeAsync(
        IOpenIddictScopeManager manager,
        OpenIddictScopeDescriptor descriptor,
        string[] resources,
        CancellationToken cancellationToken)
    {
        foreach (string resource in resources)
        {
            descriptor.Resources.Add(resource);
        }

        object? existing = await manager.FindByNameAsync(descriptor.Name!, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            await manager.CreateAsync(descriptor, cancellationToken).ConfigureAwait(false);

            _logger.LogInformation("Зарегистрирована область '{ScopeName}'.", descriptor.Name);

            return;
        }

        await manager.UpdateAsync(existing, descriptor, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("Обновлена область '{ScopeName}'.", descriptor.Name);
    }

    private async Task SeedClientsAsync(IServiceProvider provider, CancellationToken cancellationToken)
    {
        IOpenIddictApplicationManager manager = provider.GetRequiredService<IOpenIddictApplicationManager>();

        foreach (OpenIddictClientOptions client in _options.Clients)
        {
            if (string.IsNullOrWhiteSpace(client.ClientId))
            {
                throw new InvalidOperationException($"У клиента в секции '{AuthServerOptions.SECTION_NAME}:Clients' не задан {nameof(client.ClientId)}.");
            }

            bool isPublic = string.IsNullOrWhiteSpace(client.ClientSecret);

            OpenIddictApplicationDescriptor descriptor = new()
            {
                ClientId = client.ClientId,
                ClientSecret = isPublic ? null : client.ClientSecret,
                DisplayName = string.IsNullOrWhiteSpace(client.DisplayName) ? client.ClientId : client.DisplayName,
                ClientType = isPublic ? ClientTypes.Public : ClientTypes.Confidential,
                ConsentType = ConsentTypes.Implicit,
            };

            foreach (string redirectUri in client.RedirectUris)
            {
                descriptor.RedirectUris.Add(new Uri(redirectUri, UriKind.Absolute));
            }

            foreach (string postLogoutRedirectUri in client.PostLogoutRedirectUris)
            {
                descriptor.PostLogoutRedirectUris.Add(new Uri(postLogoutRedirectUri, UriKind.Absolute));
            }

            AddClientPermissions(descriptor, client, isPublic);

            object? existing = await manager.FindByClientIdAsync(client.ClientId, cancellationToken).ConfigureAwait(false);
            if (existing is null)
            {
                await manager.CreateAsync(descriptor, cancellationToken).ConfigureAwait(false);

                _logger.LogInformation("Зарегистрирован клиент '{ClientId}' ({ClientType}).", client.ClientId, descriptor.ClientType);

                continue;
            }

            await manager.UpdateAsync(existing, descriptor, cancellationToken).ConfigureAwait(false);

            _logger.LogInformation("Обновлён клиент '{ClientId}' ({ClientType}).", client.ClientId, descriptor.ClientType);
        }
    }
}
