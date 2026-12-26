using Aspire.Hosting.Dotnet;
using Janus.AppHost;
using Microsoft.Extensions.Configuration;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

/*
 * Имя ресурса БД намеренно совпадает с именем секции конфигурации JanusDb.
 * Aspire инжектирует переменную окружения:
 *   ConnectionStrings__JanusDb=Host=...;Port=...;Database=...;...
 *
 * AppHostDefaultBuilder в Auth подключает AddEnvironmentVariables() после встроенных appsettings,
 * поэтому значение читается через IConfiguration.GetConnectionString("JanusDb")
 * и подставляется в PostgresContextOptions.RawConnectionString — без изменений в appsettings.
 *
 * Имя физической базы данных ("janus") намеренно отличается от имени ресурса:
 * ресурс — логическая единица Aspire, БД — физическое имя в PostgreSQL.
 * База общая для всего приложения: таблицы сервера авторизации лежат в её схеме "identity".
 *
 * Данные Postgres лежат в томе Docker и сохраняются между запусками.
 * Имя тома зависит от пути к AppHost, поэтому у каждой рабочей копии своя база.
 * При первом запуске в новой рабочей копии туда копируется база основной папки, дальше они независимы.
 * Пароль Aspire создаёт сам и хранит вне репозитория, отдельно для каждого DOTNET_ENVIRONMENT.
 * Если сменить окружение, вход в базу из существующего тома не сработает.
 */
IResourceBuilder<PostgresServerResource> postgres = builder
    .AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();

if (builder.ExecutionContext.IsRunMode)
{
    await DatabaseCopy.CopyFromMainFolderAsync(postgres.Resource, Path.Combine(builder.AppHostDirectory, "Janus.AppHost.csproj"));
}

IResourceBuilder<PostgresDatabaseResource> janusDb = postgres
    .AddDatabase("JanusDb", databaseName: "janus");

IResourceBuilder<DotnetProjectResource> auth = builder
    .AddDotnetProject("auth", "../Janus.Auth/Janus.Auth.csproj")
    .WithReference(janusDb)
    .WithHttpHealthCheck("/health", endpointName: "https")
    .WaitFor(janusDb);

/*
 * Первый администратор создаётся сервером авторизации, если его данные заданы в секретах AppHost:
 *   dotnet user-secrets set "Administrator:UserName" "..." --project src/apps/Janus.AppHost
 * и так же Administrator:Email и Administrator:Password. Без них приложение работает, но без администратора.
 */
IConfigurationSection administrator = builder.Configuration.GetSection("Administrator");
if (administrator["Password"] is { Length: > 0 } administratorPassword)
{
    auth
        .WithEnvironment("AuthServer__Administrator__UserName", administrator["UserName"])
        .WithEnvironment("AuthServer__Administrator__Email", administrator["Email"])
        .WithEnvironment(
            "AuthServer__Administrator__Password",
            builder.AddParameter("administrator-password", administratorPassword, secret: true));
}

/*
 * API ждёт, пока сервер авторизации не ответит на проверку состояния: к этому моменту он уже применил
 * миграции общей схемы identity. Само API миграции не применяет.
 */
builder
    .AddDotnetProject("api-auth", "../Janus.Api.Auth/Janus.Api.Auth.csproj")
    .WithReference(janusDb)
    .WithEnvironment("AuthApi__Issuer", auth.GetEndpoint("https"))
    .WaitFor(auth);

await builder.Build().RunAsync();
