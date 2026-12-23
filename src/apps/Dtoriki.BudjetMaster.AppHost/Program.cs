IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

/*
 * Имя ресурса БД намеренно совпадает с именем секции конфигурации BudjetMasterIdentityDbConnection.
 * Aspire инжектирует переменную окружения:
 *   ConnectionStrings__BudjetMasterIdentityDbConnection=Host=...;Port=...;Database=...;...
 *
 * AppHostDefaultBuilder в Auth подключает AddEnvironmentVariables() после встроенных appsettings,
 * поэтому значение читается через IConfiguration.GetConnectionString("BudjetMasterIdentityDbConnection")
 * и подставляется в PostgresContextOptions.RawConnectionString — без изменений в appsettings.
 *
 * Имя физической базы данных ("budjetmaster_identity") намеренно отличается от имени ресурса:
 * ресурс — логическая единица Aspire, БД — физическое имя в PostgreSQL.
 */
IResourceBuilder<PostgresServerResource> postgres = builder
    .AddPostgres("postgres")
    .WithPgAdmin();

IResourceBuilder<PostgresDatabaseResource> identityDb = postgres
    .AddDatabase("BudjetMasterIdentityDbConnection", databaseName: "budjetmaster_identity");

builder
    .AddDotnetProject("auth", "../Dtoriki.BudjetMaster.Auth/Dtoriki.BudjetMaster.Auth.csproj")
    .WithReference(identityDb)
    .WaitFor(identityDb);

await builder.Build().RunAsync();
