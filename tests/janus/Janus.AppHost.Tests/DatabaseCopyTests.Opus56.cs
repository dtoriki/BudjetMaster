/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются классы RepositoryFolder и DatabaseCopy.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Основная папка находится только из рабочей копии, но не из самой основной папки и не из подмодуля.
 * 2. Имя тома основной папки выводится, только если правило Aspire для имён не изменилось.
 */

namespace Janus.AppHost.Tests;

public sealed partial class DatabaseCopyTests : IDisposable
{
    private const string PROJECT = "src/App/App.csproj";

    private readonly string _root = Directory.CreateTempSubdirectory("janus-apphost-").FullName;

    public void Dispose()
    {
        Directory.Delete(_root, recursive: true);
    }

    /*
     * Этот тест проверяет, что из рабочей копии находится тот же проект в основной папке.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("gitdir: {0}/main/.git/worktrees/copy", "main/" + PROJECT)]
    [InlineData("gitdir: ../../.git/worktrees/copy", PROJECT)]
    [InlineData("gitdir: {0}/main/.git/modules/copy", null)]
    [InlineData("другое содержимое", null)]
    [InlineData(null, null)]
    public void FindInMainFolder_ReturnsMainPath_OnlyForWorktree(string? gitFile, string? expected)
    {
        // Arrange
        string folder = Path.Combine(_root, "nested", "copy");
        Directory.CreateDirectory(Path.Combine(folder, "src", "App"));
        if (gitFile is null)
        {
            Directory.CreateDirectory(Path.Combine(folder, ".git"));
        }
        else
        {
            File.WriteAllText(Path.Combine(folder, ".git"), string.Format(gitFile, _root) + "\n");
        }

        // Act
        string? path = RepositoryFolder.FindInMainFolder(Path.Combine(folder, PROJECT));

        // Assert
        Assert.Equal(expected is null ? null : Path.GetFullPath(expected, _root), path);
    }

    /*
     * Этот тест проверяет, что имя тома меняется только вместе с хешем пути.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("app-8a5edab282-postgres-data", true)]
    [InlineData("app-0000000000-postgres-data", false)]
    public void GetMainVolumeName_ReturnsName_OnlyWhenHashMatches(string volumeName, bool expected)
    {
        // Arrange & Act
        string? mainVolumeName = DatabaseCopy.GetMainVolumeName(volumeName, projectPath: "/", mainProjectPath: "/main");

        // Assert
        Assert.Equal(expected, mainVolumeName is not null && mainVolumeName != volumeName);
    }
}
