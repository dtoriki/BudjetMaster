/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются классы MailDispatcher, MailDispatcherHealthCheck и MailDispatcherOptionsValidator.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Отправленное письмо отмечается и не отправляется снова.
 * 2. Временный сбой приводит к повтору с растущей паузой, а окончательный отказ и лишние попытки — нет.
 * 3. Просроченное письмо не отправляется.
 * 4. Работающая служба отправляет письма, переживает недоступность очереди и сообщает о простое.
 */

using Dtoriki.Mail;
using Janus.Mail.Data.Entities;
using Janus.Mail.Worker.Dispatch;
using MailKit.Net.Smtp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;
using Moq;

namespace Janus.Mail.Worker.Tests;

public sealed partial class MailDispatcherTests : IDisposable
{
    private const int MAX_ATTEMPTS = 3;

    private readonly MailQueueFixture _fixture = new();
    private readonly Mock<IMailSender> _sender = new();

    public void Dispose()
    {
        _fixture.Dispose();
    }

    /*
     * Этот тест проверяет, в каком состоянии остаётся письмо после первой попытки с разным исходом.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData("none", QueuedLetterStatus.Sent)]
    [InlineData("connection", QueuedLetterStatus.Pending)]
    [InlineData("temporary", QueuedLetterStatus.Pending)]
    [InlineData("timeout", QueuedLetterStatus.Pending)]
    [InlineData("permanent", QueuedLetterStatus.Failed)]
    [InlineData("address", QueuedLetterStatus.Failed)]
    public async Task ProcessNextAsync_SetsStatus(string failure, QueuedLetterStatus expected)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SetupFailure(CreateFailure(failure));
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter(), cancellationToken);
        using MailDispatcher dispatcher = CreateDispatcher();

        // Act
        await dispatcher.ProcessNextAsync(cancellationToken);
        QueuedLetterEntity[] entities = await _fixture.ReadAsync(cancellationToken);

        // Assert
        Assert.Equal(expected, entities[0].Status);
    }

    /*
     * Этот тест проверяет, что пауза удваивается после каждой неудачи, но не превышает предела.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(1, 30)]
    [InlineData(2, 50)]
    public async Task ProcessNextAsync_IncreasesDelay(int failures, int expectedSeconds)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SetupFailure(new IOException());
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter(), cancellationToken);
        using MailDispatcher dispatcher = CreateDispatcher();

        // Act
        for (int i = 0; i < failures; i++)
        {
            _fixture.Time.Advance(TimeSpan.FromMinutes(5));
            await dispatcher.ProcessNextAsync(cancellationToken);
        }

        QueuedLetterEntity[] entities = await _fixture.ReadAsync(cancellationToken);

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), entities[0].NextAttemptAtUtc - _fixture.Time.GetUtcNow().UtcDateTime);
    }

    /*
     * Этот тест проверяет, что число попыток ограничено.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ProcessNextAsync_StopsAfterMaxAttempts()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SetupFailure(new IOException());
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter(), cancellationToken);
        using MailDispatcher dispatcher = CreateDispatcher();

        // Act
        for (int i = 0; i < MAX_ATTEMPTS + 2; i++)
        {
            await dispatcher.ProcessNextAsync(cancellationToken);
            _fixture.Time.Advance(TimeSpan.FromMinutes(5));
        }

        // Assert
        _sender.Verify(sender => sender.SendAsync(It.IsAny<MailLetter>(), It.IsAny<CancellationToken>()), Times.Exactly(MAX_ATTEMPTS));
    }

    /*
     * Этот тест проверяет, что письмо с устаревшей ссылкой не отправляется.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(59, 1)]
    [InlineData(60, 0)]
    public async Task ProcessNextAsync_SkipsExpiredLetter(int minutesLater, int expectedCount)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter(lifetime: TimeSpan.FromHours(1)), cancellationToken);
        _fixture.Time.Advance(TimeSpan.FromMinutes(minutesLater));
        using MailDispatcher dispatcher = CreateDispatcher();

        // Act
        await dispatcher.ProcessNextAsync(cancellationToken);

        // Assert
        _sender.Verify(sender => sender.SendAsync(It.IsAny<MailLetter>(), It.IsAny<CancellationToken>()), Times.Exactly(expectedCount));
    }

    /*
     * Этот тест проверяет, что причина неудачи не содержит адреса получателя из ответа сервера.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ProcessNextAsync_StoresOnlyErrorCode()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SetupFailure(CreateFailure("permanent"));
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter(), cancellationToken);
        using MailDispatcher dispatcher = CreateDispatcher();

        // Act
        await dispatcher.ProcessNextAsync(cancellationToken);
        QueuedLetterEntity[] entities = await _fixture.ReadAsync(cancellationToken);

        // Assert
        Assert.Equal("SmtpCommandException 550", entities[0].LastError);
    }

    /*
     * Этот тест проверяет, что запущенная служба сама забирает письма из очереди.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task RunningDispatcher_SendsLetter()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TaskCompletionSource<string> sent = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _sender
            .Setup(sender => sender.SendAsync(It.IsAny<MailLetter>(), It.IsAny<CancellationToken>()))
            .Callback((MailLetter letter, CancellationToken _) => sent.TrySetResult(letter.Subject))
            .Returns(Task.CompletedTask);
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter("one"), cancellationToken);
        using MailDispatcher dispatcher = CreateDispatcher();

        // Act
        await dispatcher.StartAsync(cancellationToken);
        string subject = await sent.Task.WaitAsync(cancellationToken);
        await dispatcher.StopAsync(cancellationToken);

        // Assert
        Assert.Equal("one", subject);
    }

    /*
     * Этот тест проверяет, что служба продолжает опрашивать очередь после ошибки, а не завершается.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task RunningDispatcher_KeepsPolling_WhenQueueIsUnavailable()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TaskCompletionSource polledAgain = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        Mock<IServiceScopeFactory> scopeFactory = new();
        scopeFactory
            .Setup(factory => factory.CreateScope())
            .Callback(() =>
            {
                if (Interlocked.Increment(ref calls) == 2)
                {
                    polledAgain.TrySetResult();
                }
            })
            .Throws(new InvalidOperationException());
        using MailDispatcher dispatcher = CreateDispatcher(scopeFactory.Object, TimeProvider.System);

        // Act
        await dispatcher.StartAsync(cancellationToken);
        Exception? exception = await Record.ExceptionAsync(() => polledAgain.Task.WaitAsync(cancellationToken));
        await dispatcher.StopAsync(cancellationToken);

        // Assert
        Assert.Null(exception);
    }

    /*
     * Этот тест проверяет, что проверка состояния замечает простой отправки.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(1, HealthStatus.Healthy)]
    [InlineData(10, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_ReportsSilence(int minutes, HealthStatus expected)
    {
        // Arrange
        using MailDispatcher dispatcher = CreateDispatcher();
        MailDispatcherHealthCheck check = new(dispatcher, CreateOptions(), _fixture.Time);
        _fixture.Time.Advance(TimeSpan.FromMinutes(minutes));

        // Act
        HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expected, result.Status);
    }

    /*
     * Этот тест проверяет, что нулевые значения настроек отклоняются.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(1, 1, true)]
    [InlineData(0, 1, false)]
    [InlineData(1, 0, false)]
    public void Validate_ChecksOptions(int maxAttempts, int pollSeconds, bool expected)
    {
        // Arrange
        MailDispatcherOptions options = new() { MaxAttempts = maxAttempts, PollInterval = TimeSpan.FromSeconds(pollSeconds) };

        // Act
        bool isValid = new MailDispatcherOptionsValidator().Validate(name: null, options).Succeeded;

        // Assert
        Assert.Equal(expected, isValid);
    }

    private static Exception? CreateFailure(string failure)
    {
        return failure switch
        {
            "connection" => new IOException(),
            "temporary" => new SmtpCommandException(SmtpErrorCode.MessageNotAccepted, SmtpStatusCode.ServiceNotAvailable, "later"),
            "timeout" => new OperationCanceledException(),
            "permanent" => new SmtpCommandException(SmtpErrorCode.RecipientNotAccepted, SmtpStatusCode.MailboxUnavailable, "user@example.test unknown"),
            "address" => new ParseException("address", 0, 0),
            _ => null,
        };
    }

    private static Microsoft.Extensions.Options.IOptions<MailDispatcherOptions> CreateOptions()
    {
        return Microsoft.Extensions.Options.Options.Create(new MailDispatcherOptions()
        {
            MaxAttempts = MAX_ATTEMPTS,
            PollInterval = TimeSpan.FromMilliseconds(10),
            RetryDelay = TimeSpan.FromSeconds(30),
            MaxRetryDelay = TimeSpan.FromSeconds(50),
        });
    }

    private void SetupFailure(Exception? exception)
    {
        if (exception is not null)
        {
            _sender.Setup(sender => sender.SendAsync(It.IsAny<MailLetter>(), It.IsAny<CancellationToken>())).ThrowsAsync(exception);
        }
    }

    private MailDispatcher CreateDispatcher()
    {
        return CreateDispatcher(_fixture.ScopeFactory, _fixture.Time);
    }

    private MailDispatcher CreateDispatcher(IServiceScopeFactory scopeFactory, TimeProvider timeProvider)
    {
        return new MailDispatcher(scopeFactory, _sender.Object, CreateOptions(), timeProvider, NullLogger<MailDispatcher>.Instance);
    }
}
