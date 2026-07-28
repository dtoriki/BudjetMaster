using System.Reflection;
using Dtoriki.Identity.HostDefault;

namespace Dtoriki.BudjetMaster.Auth;

/// <summary>
/// Точка входа сервера авторизации BudjetMaster.
/// </summary>
/// <remarks>
/// Построение и запуск хоста разделены: ошибка конфигурации перехватывается до старта,
/// и вместо аварийного завершения процесса поднимается резервный хост, отвечающий 503.
/// Так балансировщик получает корректный ответ, а причина сбоя остаётся в журнале.
/// </remarks>
internal sealed class Program
{
    private static readonly Assembly _resourceAssembly = typeof(Program).Assembly;

    /// <summary>
    /// Запускает приложение.
    /// </summary>
    /// <param name="args">Аргументы командной строки.</param>
    /// <returns>Задача, завершающаяся при остановке хоста.</returns>
    public static async Task Main(string[] args)
    {
        try
        {
            using IHost host = new AppHostDefaultBuilder<AppStartup>(_resourceAssembly, args).BuildHost();

            AppHostDefaultRunner runner = new(
                host,
                () => new SchemaMigrationResolver(),
                () => new DataFixMigrationResolver());

            await runner.RunHostAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            await Console.Error.WriteLineAsync(exception.ToString()).ConfigureAwait(false);

            using IHost fallbackHost = new AppHostFallbackBuilder(exception).BuildHost();

            AppHostFallbackRunner fallbackRunner = new(fallbackHost);

            await fallbackRunner.RunHostAsync().ConfigureAwait(false);
        }
    }

    private Program()
    {
    }
}
