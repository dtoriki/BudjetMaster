using Dtoriki.Mail;
using Janus.Mail.Data;
using Janus.Mail.Data.DependencyInjection;
using Janus.Mail.Data.Entities;
using Janus.Mail.Data.Queue;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dtoriki.Testing;

/*
 * Собирает настоящую очередь поверх временной базы SQLite. Заменены только база, ключи шифрования
 * и часы: ошибки закрепления писем возникают в самих запросах, и подмена хранилища их бы скрыла.
 */
internal sealed class MailQueueFixture : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ServiceProvider _serviceProvider;

    public ManualTimeProvider Time { get; } = new();

    public IServiceScopeFactory ScopeFactory => _serviceProvider.GetRequiredService<IServiceScopeFactory>();

    public MailQueueFixture()
    {
        _connection.Open();

        Dictionary<string, string?> settings = new()
        {
            ["JanusDb:Host"] = "unused",
            ["JanusDb:Database"] = "unused",
            ["JanusDb:UserName"] = "unused",
            ["JanusDb:Password"] = "unused",
        };

        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(Time);
        services.AddSingleton<IDataProtectionProvider, EphemeralDataProtectionProvider>();
        services.AddJanusMailQueue(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        services.RemoveAll<DbContextOptions<JanusMailContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<JanusMailContext>>();
        services.AddDbContext<JanusMailContext>(options => options.UseSqlite(_connection));
        _serviceProvider = services.BuildServiceProvider();

        using IServiceScope scope = _serviceProvider.CreateScope();
        scope.ServiceProvider.GetRequiredService<JanusMailContext>().Database.EnsureCreated();
    }

    public static MailLetter CreateLetter(string subject = "one", TimeSpan? lifetime = null)
    {
        return new MailLetter("user@example.test", subject, "text", "<p>html</p>", lifetime);
    }

    public Task EnqueueAsync(MailLetter letter, CancellationToken cancellationToken)
    {
        return _serviceProvider.GetRequiredService<IMailQueue>().EnqueueAsync(letter, cancellationToken);
    }

    // Каждое обращение выполняется в своей области служб, как у отдельного экземпляра приложения.
    public async Task<TResult> UseStoreAsync<TResult>(Func<IMailQueueStore, Task<TResult>> action)
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();

        return await action(scope.ServiceProvider.GetRequiredService<IMailQueueStore>());
    }

    public async Task UseStoreAsync(Func<IMailQueueStore, Task> action)
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<IMailQueueStore>());
    }

    public async Task<QueuedLetterEntity[]> ReadAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();

        return await scope.ServiceProvider
            .GetRequiredService<JanusMailContext>()
            .Letters
            .AsNoTracking()
            .OrderBy(letter => letter.CreatedAtUtc)
            .ToArrayAsync(cancellationToken);
    }

    public void Dispose()
    {
        _serviceProvider.Dispose();
        _connection.Dispose();
    }
}
