namespace Janus.AppHost;

internal static class RepositoryFolder
{
    private const string GIT_NAME = ".git";
    private const string GIT_FILE_PREFIX = "gitdir:";
    private const string WORKTREES_FOLDER_NAME = "worktrees";

    /*
     * Возвращает тот же путь в основной папке репозитория или null, если path уже лежит в ней.
     * В рабочей копии .git — это файл со строкой «gitdir: <основная папка>/.git/worktrees/<имя>».
     */
    public static string? FindInMainFolder(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string fullPath = Path.GetFullPath(path);
        DirectoryInfo? root = new FileInfo(fullPath).Directory;

        while (root is not null && !Path.Exists(Path.Combine(root.FullName, GIT_NAME)))
        {
            root = root.Parent;
        }

        string gitFile = Path.Combine(root?.FullName ?? string.Empty, GIT_NAME);
        if (root is null || !File.Exists(gitFile))
        {
            return null;
        }

        string content = File.ReadAllText(gitFile).Trim();
        if (!content.StartsWith(GIT_FILE_PREFIX, StringComparison.Ordinal))
        {
            return null;
        }

        DirectoryInfo gitFolder = new(Path.GetFullPath(content[GIT_FILE_PREFIX.Length..].Trim(), root.FullName));

        // У подмодуля .git — тоже файл, но ведёт он в .git/modules.
        return gitFolder.Parent is { Name: WORKTREES_FOLDER_NAME, Parent.Parent: { } mainFolder }
            ? Path.Combine(mainFolder.FullName, Path.GetRelativePath(root.FullName, fullPath))
            : null;
    }
}
