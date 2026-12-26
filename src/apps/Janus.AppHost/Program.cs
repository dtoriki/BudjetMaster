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

/*
 * Mailpit принимает письма и никуда их не пересылает: они открываются на его странице, ссылка есть в панели Aspire.
 * Настройки повторяют секцию Mail приложения Janus.Mail.Worker, поэтому для настоящего почтового сервиса код не меняется.
 */
IResourceBuilder<MailPitContainerResource> mailpit = builder
    .AddMailPit("mailpit")
    // Обратный поиск имени отправителя внутри контейнера задерживает каждое письмо на 8 секунд.
    .WithEnvironment("MP_SMTP_DISABLE_RDNS", "true");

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

/*
 * API бюджета само применяет миграции своей схемы budget. Сервер авторизации нужен ему,
 * чтобы проверять токены.
 */
IResourceBuilder<DotnetProjectResource> api = builder
    .AddDotnetProject("api", "../Janus.Api/Janus.Api.csproj")
    .WithReference(janusDb)
    .WithEnvironment("Api__Issuer", auth.GetEndpoint("https"))
    .WithHttpHealthCheck("/health", endpointName: "https")
    .WaitFor(auth);

/*
 * Веб-приложение работает в браузере, поэтому адреса берёт не из окружения, а из wwwroot/appsettings.Development.json.
 */
builder
    .AddDotnetProject("web", "../Janus.Web/Janus.Web.csproj")
    .WaitFor(auth)
    .WaitFor(api);

/*
 * Отправка ждёт сервер авторизации по той же причине: таблицу очереди создают его миграции.
 * Только этому приложению нужен почтовый сервер, остальные лишь ставят письма в очередь.
 */
builder
    .AddDotnetProject("mail-worker", "../Janus.Mail.Worker/Janus.Mail.Worker.csproj")
    .WithReference(janusDb)
    .WithEnvironment("Mail__Host", mailpit.Resource.Host)
    .WithEnvironment("Mail__Port", mailpit.Resource.Port)
    .WithHttpHealthCheck("/health", endpointName: "http")
    .WaitFor(auth)
    .WaitFor(mailpit);

await builder.Build().RunAsync();
