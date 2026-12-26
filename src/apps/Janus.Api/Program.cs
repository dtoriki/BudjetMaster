using System.Reflection;
using Dtoriki.Identity.HostDefault;

namespace Janus.Api;

/// <summary>
/// Точка входа API бюджета Janus.
/// </summary>
/// <remarks>
/// Перед стартом приложение применяет миграции схемы <c>budget</c>: других приложений, которые её меняют, нет.
/// При ошибке конфигурации вместо основного хоста поднимается резервный, отвечающий 503.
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

            AppHostDefaultRunner runner = new(host, () => new SchemaMigrationResolver());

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
