/*
 * Этот файл сгенерирован с помощью Claude Opus 5 (claude-opus-5).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс IdentityUserEntity.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Валидация и нормализация имени пользователя.
 * 2. Валидация и нормализация адреса электронной почты.
 * 3. Согласованность пары Email и NormalizedEmail.
 * 4. Валидация номера телефона.
 * 5. Валидация счётчика неудачных попыток входа и времени блокировки.
 * 6. Инварианты мягкого удаления: SoftDelete, Recover, идемпотентность.
 * 7. Аудит временных меток: SetCreated, Touch.
 */

using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Data.Tests;

public partial class IdentityUserEntityTests
{
    /*
     * Этот тест проверяет, что конструктор с именем пользователя
     * заполняет нормализованное имя в верхнем регистре.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Constructor_SetsNormalizedUserNameToUpperCase_WhenUserNameProvided()
    {
        // Arrange
        const string USER_NAME = "Mikhail";

        // Act
        IdentityUserEntity user = new(USER_NAME);

        // Assert
        Assert.Equal("MIKHAIL", user.NormalizedUserName);
    }

    /*
     * Этот тест проверяет, что конструктор выбрасывает ArgumentException
     * при пустом или состоящем из пробелов имени пользователя.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Constructor_ThrowsArgumentException_WhenUserNameIsWhiteSpace(string userName)
    {
        // Arrange & Act
        ArgumentException exception = Assert.ThrowsAny<ArgumentException>(() => new IdentityUserEntity(userName));

        // Assert
        Assert.NotNull(exception);
    }

    /*
     * Этот тест проверяет, что установка Email автоматически
     * заполняет NormalizedEmail нормализованным значением.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Email_SetsNormalizedEmail_WhenValueIsValid()
    {
        // Arrange
        IdentityUserEntity user = new();

        // Act
        user.Email = " m.loskutov@smile-tech.study ";

        // Assert
        Assert.Equal("M.LOSKUTOV@SMILE-TECH.STUDY", user.NormalizedEmail);
    }

    /*
     * Этот тест проверяет, что установка Email в null
     * очищает также и NormalizedEmail.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Email_ClearsNormalizedEmail_WhenValueIsNull()
    {
        // Arrange
        IdentityUserEntity user = new() { Email = "user@example.com" };

        // Act
        user.Email = null;

        // Assert
        Assert.Null(user.NormalizedEmail);
    }

    /*
     * Этот тест проверяет, что установка Email выбрасывает FormatException
     * при некорректном формате адреса.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("not-an-email")]
    [InlineData("@example.com")]
    [InlineData("user@")]
    [InlineData("user@example")]
    [InlineData("a@b@c.com")]
    public void Email_ThrowsFormatException_WhenValueHasInvalidFormat(string email)
    {
        // Arrange
        IdentityUserEntity user = new();

        // Act & Assert
        Assert.Throws<FormatException>(() => user.Email = email);
    }

    /*
     * Этот тест проверяет, что NormalizedEmail нельзя установить,
     * пока не задан Email.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void NormalizedEmail_ThrowsInvalidOperationException_WhenEmailIsNotSet()
    {
        // Arrange
        IdentityUserEntity user = new();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => user.NormalizedEmail = "USER@EXAMPLE.COM");
    }

    /*
     * Этот тест проверяет, что NormalizedEmail выбрасывает ArgumentException,
     * если значение не соответствует текущему Email.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void NormalizedEmail_ThrowsArgumentException_WhenValueDoesNotMatchEmail()
    {
        // Arrange
        IdentityUserEntity user = new() { Email = "user@example.com" };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => user.NormalizedEmail = "OTHER@EXAMPLE.COM");
    }

    /*
     * Этот тест проверяет, что установка PhoneNumber выбрасывает FormatException,
     * если количество значащих цифр выходит за допустимый диапазон.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("12345")]
    [InlineData("1234567890123456")]
    public void PhoneNumber_ThrowsFormatException_WhenDigitCountIsOutOfRange(string phoneNumber)
    {
        // Arrange
        IdentityUserEntity user = new();

        // Act & Assert
        Assert.Throws<FormatException>(() => user.PhoneNumber = phoneNumber);
    }

    /*
     * Этот тест проверяет, что PhoneNumber принимает номер
     * с допустимыми форматирующими символами.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void PhoneNumber_AcceptsValue_WhenNumberContainsFormattingCharacters()
    {
        // Arrange
        IdentityUserEntity user = new();

        // Act
        user.PhoneNumber = "+7 (999) 123-45-67";

        // Assert
        Assert.Equal("+7 (999) 123-45-67", user.PhoneNumber);
    }

    /*
     * Этот тест проверяет, что установка PhoneNumber выбрасывает FormatException,
     * если символ '+' находится не в первой позиции.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void PhoneNumber_ThrowsFormatException_WhenPlusIsNotLeading()
    {
        // Arrange
        IdentityUserEntity user = new();

        // Act & Assert
        Assert.Throws<FormatException>(() => user.PhoneNumber = "7+9991234567");
    }

    /*
     * Этот тест проверяет, что AccessFailedCount выбрасывает
     * ArgumentOutOfRangeException при отрицательном значении.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void AccessFailedCount_ThrowsArgumentOutOfRangeException_WhenValueIsNegative()
    {
        // Arrange
        IdentityUserEntity user = new();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => user.AccessFailedCount = -1);
    }

    /*
     * Этот тест проверяет, что LockoutEnd выбрасывает ArgumentException,
     * если смещение значения отлично от нуля.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void LockoutEnd_ThrowsArgumentException_WhenOffsetIsNotZero()
    {
        // Arrange
        IdentityUserEntity user = new();
        DateTimeOffset value = new(2026, 7, 28, 12, 0, 0, TimeSpan.FromHours(3));

        // Act & Assert
        Assert.Throws<ArgumentException>(() => user.LockoutEnd = value);
    }

    /*
     * Этот тест проверяет, что SoftDelete переводит сущность
     * в состояние удалённой.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void SoftDelete_SetsIsDeletedToTrue()
    {
        // Arrange
        IdentityUserEntity user = new("mikhail");

        // Act
        user.SoftDelete();

        // Assert
        Assert.True(user.IsDeleted);
    }

    /*
     * Этот тест проверяет, что SoftDelete фиксирует метку времени удаления.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void SoftDelete_SetsDeletedAtUtc()
    {
        // Arrange
        IdentityUserEntity user = new("mikhail");

        // Act
        user.SoftDelete();

        // Assert
        Assert.NotNull(user.DeletedAtUtc);
    }

    /*
     * Этот тест проверяет, что Recover очищает метку времени удаления.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Recover_ClearsDeletedAtUtc_WhenEntityWasDeleted()
    {
        // Arrange
        IdentityUserEntity user = new("mikhail");
        user.SoftDelete();

        // Act
        user.Recover();

        // Assert
        Assert.Null(user.DeletedAtUtc);
    }

    /*
     * Этот тест проверяет, что Recover фиксирует метку времени восстановления.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Recover_SetsRecoveredAtUtc_WhenEntityWasDeleted()
    {
        // Arrange
        IdentityUserEntity user = new("mikhail");
        user.SoftDelete();

        // Act
        user.Recover();

        // Assert
        Assert.NotNull(user.RecoveredAtUtc);
    }

    /*
     * Этот тест проверяет, что повторный вызов SoftDelete идемпотентен
     * и не изменяет ранее зафиксированную метку удаления.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void SoftDelete_IsIdempotent_WhenCalledTwice()
    {
        // Arrange
        IdentityUserEntity user = new("mikhail");
        user.SoftDelete();
        DateTime? firstDeletedAt = user.DeletedAtUtc;

        // Act
        user.SoftDelete();

        // Assert
        Assert.Equal(firstDeletedAt, user.DeletedAtUtc);
    }

    /*
     * Этот тест проверяет, что установка IsDeleted в true
     * эквивалентна вызову SoftDelete.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void IsDeleted_SetToTrue_FixesDeletedAtUtc()
    {
        // Arrange
        IdentityUserEntity user = new("mikhail");

        // Act
        user.IsDeleted = true;

        // Assert
        Assert.NotNull(user.DeletedAtUtc);
    }

    /*
     * Этот тест проверяет, что SetCreated выбрасывает ArgumentException,
     * если переданное значение не в формате UTC.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void SetCreated_ThrowsArgumentException_WhenValueIsNotUtc()
    {
        // Arrange
        IdentityUserEntity user = new("mikhail");
        DateTime localTime = new(2026, 7, 28, 12, 0, 0, DateTimeKind.Local);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => user.SetCreated(localTime));
    }

    /*
     * Этот тест проверяет, что Touch устанавливает метку последнего изменения
     * не раньше метки создания.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Touch_SetsLastUpdatedAtUtcNotEarlierThanCreatedAtUtc()
    {
        // Arrange
        IdentityUserEntity user = new("mikhail");
        user.SetCreated(new DateTime(2026, 7, 28, 12, 0, 0, DateTimeKind.Utc));

        // Act
        user.Touch();

        // Assert
        Assert.True(user.LastUpdatedAtUtc >= user.CreatedAtUtc);
    }
}
