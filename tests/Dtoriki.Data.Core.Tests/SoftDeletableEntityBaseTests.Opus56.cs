/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс SoftDeletableEntityBase<TKey>.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Сеттер RecoveredAtUtc: запрет даты восстановления у удалённой сущности.
 */

namespace Dtoriki.Data.Core.Tests;

public partial class SoftDeletableEntityBaseTests
{
    /*
     * Этот тест проверяет, что сеттер RecoveredAtUtc выбрасывает InvalidOperationException,
     * если сущность удалена: у удалённой сущности не может быть даты восстановления.
     * Дата берётся позже DeletedAtUtc, чтобы исключение не могла вызвать проверка порядка дат.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void RecoveredAtUtcSetter_ThrowsInvalidOperationException_WhenIsDeleted()
    {
        // Arrange
        TestSoftEntity entity = CreateWithTimestamps(new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        entity.IsDeleted = true;
        DateTime afterDeletedAt = entity.DeletedAtUtc!.Value.AddSeconds(1);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => entity.RecoveredAtUtc = afterDeletedAt);
    }
}
