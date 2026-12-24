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
 */
IResourceBuilder<PostgresServerResource> postgres = builder
    .AddPostgres("postgres")
    .WithPgAdmin();

IResourceBuilder<PostgresDatabaseResource> budjetMasterDb = postgres
    .AddDatabase("BudjetMasterDb", databaseName: "budjet_master");

builder
    .AddDotnetProject("auth", "../Dtoriki.BudjetMaster.Auth/Dtoriki.BudjetMaster.Auth.csproj")
    .WithReference(budjetMasterDb)
    .WaitFor(budjetMasterDb);

await builder.Build().RunAsync();
