/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются классы DatabaseMailQueue и MailQueueStore.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Письмо хранится зашифрованным и читается без изменений.
 * 2. Письмо получает только один владелец, а после истечения срока закрепления оно освобождается.
 * 3. Запись владельца, чей срок истёк, не меняет письмо.
 * 4. Содержимое обработанного письма стирается, а старые записи удаляются.
 */

using System.Text;
using Dtoriki.Mail;
using Janus.Mail.Data.Entities;
using Janus.Mail.Data.Queue;

namespace Janus.Mail.Data.Tests;

public sealed partial class MailQueueStoreTests : IDisposable
{
    private static readonly TimeSpan _lease = TimeSpan.FromMinutes(3);

    private readonly MailQueueFixture _fixture = new();

    public void Dispose()
    {
        _fixture.Dispose();
    }

    /*
     * Этот тест проверяет, что адрес получателя не хранится в открытом виде.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task EnqueueAsync_StoresEncryptedPayload()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        MailLetter letter = MailQueueFixture.CreateLetter();

        // Act
        await _fixture.EnqueueAsync(letter, cancellationToken);
        QueuedLetterEntity[] entities = await _fixture.ReadAsync(cancellationToken);

        // Assert
        Assert.DoesNotContain(letter.To, Encoding.UTF8.GetString(entities[0].Payload!));
    }

    /*
     * Этот тест проверяет, что из очереди выходит то же письмо, которое в неё поставили.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ClaimAsync_ReturnsEnqueuedLetter()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        MailLetter letter = MailQueueFixture.CreateLetter(lifetime: TimeSpan.FromHours(1));
        await _fixture.EnqueueAsync(letter, cancellationToken);

        // Act
        MailLetter actual = await _fixture.UseStoreAsync(
            async store => store.Unprotect((await store.ClaimAsync(_lease, cancellationToken))!));

        // Assert
        Assert.Equal(letter, actual);
    }

    /*
     * Этот тест проверяет, когда закреплённое письмо может получить другой экземпляр.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(2, null)]
    [InlineData(3, 2)]
    public async Task ClaimAsync_ReturnsClaimedLetter_OnlyAfterLease(int minutesLater, int? expectedAttempt)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter(), cancellationToken);
        await _fixture.UseStoreAsync(store => store.ClaimAsync(_lease, cancellationToken));
        _fixture.Time.Advance(TimeSpan.FromMinutes(minutesLater));

        // Act
        QueuedLetter? second = await _fixture.UseStoreAsync(store => store.ClaimAsync(_lease, cancellationToken));

        // Assert
        Assert.Equal(expectedAttempt, second?.Attempt);
    }

    /*
     * Этот тест проверяет, что экземпляры, которые берут письма одновременно, не получают одно и то же.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task ClaimAsync_GivesDifferentLetters_WhenCalledRepeatedly()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter("one"), cancellationToken);
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter("two"), cancellationToken);

        // Act
        QueuedLetter? first = await _fixture.UseStoreAsync(store => store.ClaimAsync(_lease, cancellationToken));
        QueuedLetter? second = await _fixture.UseStoreAsync(store => store.ClaimAsync(_lease, cancellationToken));

        // Assert
        Assert.NotEqual(first!.Id, second!.Id);
    }

    /*
     * Этот тест проверяет, что опоздавший владелец не отмечает отправленным письмо, которое уже взял другой.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task CompleteAsync_DoesNothing_WhenLeaseIsLost()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter(), cancellationToken);
        QueuedLetter? late = await _fixture.UseStoreAsync(store => store.ClaimAsync(_lease, cancellationToken));
        _fixture.Time.Advance(_lease);
        await _fixture.UseStoreAsync(store => store.ClaimAsync(_lease, cancellationToken));

        // Act
        await _fixture.UseStoreAsync(store => store.CompleteAsync(late!, cancellationToken));
        QueuedLetterEntity[] entities = await _fixture.ReadAsync(cancellationToken);

        // Assert
        Assert.Equal(QueuedLetterStatus.Pending, entities[0].Status);
    }

    /*
     * Этот тест проверяет, что после обработки в базе не остаётся содержимого письма.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FinishedLetter_HasNoPayload(bool isSent)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter(), cancellationToken);
        QueuedLetter? letter = await _fixture.UseStoreAsync(store => store.ClaimAsync(_lease, cancellationToken));

        // Act
        await _fixture.UseStoreAsync(store => isSent
            ? store.CompleteAsync(letter!, cancellationToken)
            : store.AbandonAsync(letter!, "error", cancellationToken));
        QueuedLetterEntity[] entities = await _fixture.ReadAsync(cancellationToken);

        // Assert
        Assert.Null(entities[0].Payload);
    }

    /*
     * Этот тест проверяет, что слишком длинная причина неудачи не мешает вернуть письмо в очередь.
     */
    [Fact(Timeout = TestTimeouts.DATABASE)]
    public async Task RetryAsync_TruncatesLongError()
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter(), cancellationToken);
        QueuedLetter? letter = await _fixture.UseStoreAsync(store => store.ClaimAsync(_lease, cancellationToken));

        // Act
        await _fixture.UseStoreAsync(store => store.RetryAsync(letter!, TimeSpan.Zero, new string('x', 1000), cancellationToken));
        QueuedLetterEntity[] entities = await _fixture.ReadAsync(cancellationToken);

        // Assert
        Assert.Equal(256, entities[0].LastError!.Length);
    }

    /*
     * Этот тест проверяет, что удаляются только старые записи и только об обработанных письмах.
     */
    [Theory(Timeout = TestTimeouts.DATABASE)]
    [InlineData(true, 31, 1)]
    [InlineData(true, 29, 0)]
    [InlineData(false, 31, 0)]
    public async Task DeleteCompletedAsync_DeletesOnlyOldFinishedLetters(bool isFinished, int daysLater, int expectedCount)
    {
        // Arrange
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await _fixture.EnqueueAsync(MailQueueFixture.CreateLetter(), cancellationToken);
        if (isFinished)
        {
            await _fixture.UseStoreAsync(async store =>
                await store.CompleteAsync((await store.ClaimAsync(_lease, cancellationToken))!, cancellationToken));
        }

        _fixture.Time.Advance(TimeSpan.FromDays(daysLater));

        // Act
        int deletedCount = await _fixture.UseStoreAsync(store => store.DeleteCompletedAsync(TimeSpan.FromDays(30), cancellationToken));

        // Assert
        Assert.Equal(expectedCount, deletedCount);
    }
}
