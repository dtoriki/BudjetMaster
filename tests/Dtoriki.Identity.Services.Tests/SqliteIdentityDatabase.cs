using Dtoriki.Identity.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Dtoriki.Identity.Services.Tests;

/*
 * Временная база SQLite в памяти. Живёт, пока открыто соединение, поэтому каждый тест
 * получает собственную пустую базу и может проверять данные из независимого контекста.
 */
internal sealed class SqliteIdentityDatabase : IDisposable
{
    public SqliteConnection Connection { get; } = new("DataSource=:memory:");

    public SqliteIdentityDatabase()
    {
        Connection.Open();

        using TestIdentityContext context = CreateContext();

        context.Database.EnsureCreated();
    }

    public TestIdentityContext CreateContext()
    {
        return new TestIdentityContext(new DbContextOptionsBuilder<TestIdentityContext>().UseSqlite(Connection).Options);
    }

    public void Dispose()
    {
        Connection.Dispose();
    }
}

internal sealed class TestIdentityContext : IdentityContextBase
{
    public TestIdentityContext(DbContextOptions<TestIdentityContext> options)
        : base(options)
    {
    }
}
