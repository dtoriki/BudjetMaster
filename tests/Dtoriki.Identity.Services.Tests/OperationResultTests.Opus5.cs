/*
 * Этот файл сгенерирован с помощью Claude Opus 5 (claude-opus-5).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс OperationResult<TSuccess>.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Создание успешного результата и доступ к значению.
 * 2. Создание неуспешного результата и перечень причин отказа.
 * 3. Защита инварианта: обращение к значению неуспешного результата.
 * 4. Валидация аргументов фабричных методов.
 */

using Dtoriki.Identity.Services.Results;

namespace Dtoriki.Identity.Services.Tests;

public partial class OperationResultTests
{
    /*
     * Этот тест проверяет, что успешный результат помечен признаком успеха.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Success_SetsIsSuccessToTrue()
    {
        // Arrange & Act
        OperationResult<string> result = OperationResult<string>.Success("значение");

        // Assert
        Assert.True(result.IsSuccess);
    }

    /*
     * Этот тест проверяет, что успешный результат возвращает переданное значение.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Success_ReturnsProvidedValue()
    {
        // Arrange
        const string EXPECTED = "значение";

        // Act
        OperationResult<string> result = OperationResult<string>.Success(EXPECTED);

        // Assert
        Assert.Equal(EXPECTED, result.Value);
    }

    /*
     * Этот тест проверяет, что успешный результат не содержит причин отказа.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Success_HasNoReasons()
    {
        // Arrange & Act
        OperationResult<string> result = OperationResult<string>.Success("значение");

        // Assert
        Assert.Empty(result.Reasons);
    }

    /*
     * Этот тест проверяет, что Success выбрасывает ArgumentNullException
     * при передаче null.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Success_ThrowsArgumentNullException_WhenValueIsNull()
    {
        // Arrange & Act & Assert
        Assert.Throws<ArgumentNullException>(() => OperationResult<string>.Success(null!));
    }

    /*
     * Этот тест проверяет, что неуспешный результат помечен отсутствием успеха.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Failure_SetsIsSuccessToFalse()
    {
        // Arrange & Act
        OperationResult<string> result = OperationResult<string>.Failure("причина");

        // Assert
        Assert.False(result.IsSuccess);
    }

    /*
     * Этот тест проверяет, что неуспешный результат сохраняет все переданные причины.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Failure_StoresAllProvidedReasons()
    {
        // Arrange & Act
        OperationResult<string> result = OperationResult<string>.Failure("первая", "вторая");

        // Assert
        Assert.Equal(["первая", "вторая"], result.Reasons);
    }

    /*
     * Этот тест проверяет, что обращение к значению неуспешного результата
     * выбрасывает InvalidOperationException.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Value_ThrowsInvalidOperationException_WhenResultIsFailure()
    {
        // Arrange
        OperationResult<string> result = OperationResult<string>.Failure("причина");

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    /*
     * Этот тест проверяет, что Failure выбрасывает ArgumentException
     * при пустом перечне причин.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Failure_ThrowsArgumentException_WhenReasonsAreEmpty()
    {
        // Arrange & Act & Assert
        Assert.Throws<ArgumentException>(() => OperationResult<string>.Failure());
    }
}
