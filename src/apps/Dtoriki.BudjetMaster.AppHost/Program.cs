IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

/*
 * Имя ресурса БД намеренно совпадает с именем секции конфигурации BudjetMasterDb.
 * Aspire инжектирует переменную окружения:
 *   ConnectionStrings__BudjetMasterDb=Host=...;Port=...;Database=...;...
 *
 * AppHostDefaultBuilder в Auth подключает AddEnvironmentVariables() после встроенных appsettings,
 * поэтому значение читается через IConfiguration.GetConnectionString("BudjetMasterDb")
 * и подставляется в PostgresContextOptions.RawConnectionString — без изменений в appsettings.
 *
 * Имя физической базы данных ("budjet_master") намеренно отличается от имени ресурса:
 * ресурс — логическая единица Aspire, БД — физическое имя в PostgreSQL.
 * База общая для всего приложения: таблицы сервера авторизации лежат в её схеме "identity".
 *
 * Данные Postgres лежат в томе Docker и сохраняются между запусками.
 * Имя тома зависит от пути к AppHost, поэтому у каждой рабочей копии своя база.
 * Пароль Aspire создаёт сам и хранит вне репозитория, отдельно для каждого DOTNET_ENVIRONMENT.
 * Если сменить окружение, вход в базу из существующего тома не сработает.
 */
IResourceBuilder<PostgresServerResource> postgres = builder
    .AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();

IResourceBuilder<PostgresDatabaseResource> budjetMasterDb = postgres
    .AddDatabase("BudjetMasterDb", databaseName: "budjet_master");

builder
    .AddDotnetProject("auth", "../Dtoriki.BudjetMaster.Auth/Dtoriki.BudjetMaster.Auth.csproj")
    .WithReference(budjetMasterDb)
    .WaitFor(budjetMasterDb);

await builder.Build().RunAsync();
