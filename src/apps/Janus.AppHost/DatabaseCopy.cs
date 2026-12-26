using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Janus.AppHost;

/*
 * При первом запуске в новой рабочей копии (git worktree) копирует в её том базу основной папки.
 * Дальше базы независимы. Существующий том никогда не перезаписывается, а база основной папки только читается.
 */
internal static class DatabaseCopy
{
    private const int HASH_LENGTH = 10;
    private const string SOURCE_PATH = "/source";

    // Работающую базу нельзя копировать файлами: pg_basebackup отдаёт согласованную копию без её остановки.
    // Без «-c fast» копирование ждёт плановой контрольной точки, а это минуты.
    private const string BACKUP_COMMAND = "PGPASSWORD=\"$POSTGRES_PASSWORD\" pg_basebackup -U postgres -D - -Ft -X fetch -c fast";
    private const string RESTORE_COMMAND = "mkdir -p \"$PGDATA\" && tar -xf - -C \"$PGDATA\" && chmod 700 \"$PGDATA\" && chown -R postgres:postgres \"$PGDATA\"";

    public static async Task CopyFromMainFolderAsync(IResource database, string projectPath)
    {
        ArgumentNullException.ThrowIfNull(database);

        ContainerMountAnnotation volume = database.Annotations
            .OfType<ContainerMountAnnotation>()
            .Single(mount => mount.Type == ContainerMountType.Volume);
        ContainerImageAnnotation image = database.Annotations.OfType<ContainerImageAnnotation>().Last();

        if (RepositoryFolder.FindInMainFolder(projectPath) is not { } mainProjectPath
            || GetMainVolumeName(volume.Source!, projectPath, mainProjectPath) is not { } mainVolume)
        {
            return;
        }

        string[] volumes = (await RunDockerAsync(["volume", "ls", "--format", "{{.Name}}"]).ConfigureAwait(false))
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (volumes.Contains(volume.Source) || !volumes.Contains(mainVolume))
        {
            return;
        }

        Console.WriteLine($"Копирую базу основной папки: {mainVolume} -> {volume.Source}");

        try
        {
            await CopyAsync(mainVolume, volume.Source!, volume.Target, $"{image.Registry ?? "docker.io"}/{image.Image}:{image.Tag}").ConfigureAwait(false);
        }
        catch
        {
            // Тома до этого запуска не было. Недописанный том помешал бы и запуску базы, и новой попытке.
            await RunDockerAsync(["volume", "rm", "--force", volume.Source!]).ConfigureAwait(false);

            throw;
        }
    }

    /*
     * Имя тома Aspire строит из хеша пути к проекту. Если хеш своего пути в имени не найден,
     * правило изменилось, и имя тома основной папки неизвестно.
     */
    internal static string? GetMainVolumeName(string volumeName, string projectPath, string mainProjectPath)
    {
        string hash = GetPathHash(projectPath);

        return volumeName.Contains(hash, StringComparison.Ordinal)
            ? volumeName.Replace(hash, GetPathHash(mainProjectPath), StringComparison.Ordinal)
            : null;
    }

    private static string GetPathHash(string path)
    {
        string normalizedPath = OperatingSystem.IsWindows() ? path.ToLowerInvariant() : path;

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedPath)))[..HASH_LENGTH];
    }

    private static async Task CopyAsync(string sourceVolume, string targetVolume, string targetPath, string image)
    {
        string containers = await RunDockerAsync(["ps", "--quiet", "--filter", $"volume={sourceVolume}"]).ConfigureAwait(false);
        string? container = containers.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();

        if (container is null)
        {
            await RunDockerAsync(
                [
                    "run", "--rm", "--network", "none", "--entrypoint", "cp",
                    "--volume", $"{sourceVolume}:{SOURCE_PATH}:ro",
                    "--volume", $"{targetVolume}:{targetPath}",
                    image, "-a", $"{SOURCE_PATH}/.", targetPath,
                ]).ConfigureAwait(false);

            return;
        }

        using Process backup = StartDocker(["exec", container, "sh", "-c", BACKUP_COMMAND], redirectInput: false);
        using Process restore = StartDocker(
            [
                "run", "--rm", "--interactive", "--network", "none", "--entrypoint", "sh",
                "--volume", $"{targetVolume}:{targetPath}",
                image, "-c", RESTORE_COMMAND,
            ],
            redirectInput: true);

        Task<string> backupError = backup.StandardError.ReadToEndAsync();
        Task<string> restoreError = restore.StandardError.ReadToEndAsync();
        Task<string> restoreOutput = restore.StandardOutput.ReadToEndAsync();

        try
        {
            await backup.StandardOutput.BaseStream.CopyToAsync(restore.StandardInput.BaseStream).ConfigureAwait(false);
        }
        catch (IOException)
        {
            // Получатель завершился раньше времени: причина есть в его коде возврата и сообщении.
        }

        // Без этого при сбое получателя pg_basebackup ждал бы, пока прочитают его вывод.
        backup.StandardOutput.Close();
        restore.StandardInput.Close();

        await restoreOutput.ConfigureAwait(false);
        await EnsureSucceededAsync(restore, restoreError).ConfigureAwait(false);
        await EnsureSucceededAsync(backup, backupError).ConfigureAwait(false);
    }

    private static async Task<string> RunDockerAsync(string[] arguments)
    {
        using Process process = StartDocker(arguments, redirectInput: false);
        Task<string> error = process.StandardError.ReadToEndAsync();
        string output = await process.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
        await EnsureSucceededAsync(process, error).ConfigureAwait(false);

        return output;
    }

    private static Process StartDocker(string[] arguments, bool redirectInput)
    {
        ProcessStartInfo startInfo = new("docker", arguments)
        {
            RedirectStandardInput = redirectInput,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        return Process.Start(startInfo) ?? throw new InvalidOperationException("Не удалось запустить docker.");
    }

    private static async Task EnsureSucceededAsync(Process process, Task<string> error)
    {
        string message = await error.ConfigureAwait(false);
        await process.WaitForExitAsync().ConfigureAwait(false);

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Не удалось скопировать базу основной папки: {message.Trim()}");
        }
    }
}
