/*
 * Этот файл сгенерирован с помощью Claude Opus 5 (claude-opus-5).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс IdentityUserRoleEntity.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Валидация суррогатного идентификатора связи.
 * 2. Инварианты мягкого удаления связи пользователь ↔ роль.
 */

using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Data.Tests;

public partial class IdentityUserRoleEntityTests
{
    /*
     * Этот тест проверяет, что установка Id в значение по умолчанию
     * выбрасывает ArgumentException.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Id_ThrowsArgumentException_WhenValueIsDefault()
    {
        // Arrange
        IdentityUserRoleEntity userRole = new();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => userRole.Id = Guid.Empty);
    }

    /*
     * Этот тест проверяет, что установка непустого Id сохраняет значение.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Id_StoresValue_WhenValueIsNotDefault()
    {
        // Arrange
        IdentityUserRoleEntity userRole = new();
        Guid expected = Guid.NewGuid();

        // Act
        userRole.Id = expected;

        // Assert
        Assert.Equal(expected, userRole.Id);
    }

    /*
     * Этот тест проверяет, что после мягкого удаления и восстановления
     * метки удаления и восстановления не заданы одновременно.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Recover_ClearsDeletedAtUtc_AfterSoftDelete()
    {
        // Arrange
        IdentityUserRoleEntity userRole = new() { Id = Guid.NewGuid() };
        userRole.SoftDelete();

        // Act
        userRole.Recover();

        // Assert
        Assert.Null(userRole.DeletedAtUtc);
    }

    /*
     * Этот тест проверяет, что новая связь по умолчанию не помечена как удалённая.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void IsDeleted_IsFalse_ForNewEntity()
    {
        // Arrange & Act
        IdentityUserRoleEntity userRole = new();

        // Assert
        Assert.False(userRole.IsDeleted);
    }
}
