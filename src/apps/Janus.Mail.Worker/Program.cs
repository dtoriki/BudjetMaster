using System.Reflection;
using Dtoriki.Identity.HostDefault;

namespace Janus.Mail.Worker;

/// <summary>
/// Точка входа приложения, которое отправляет письма Janus.
/// </summary>
/// <remarks>
/// Приложение не применяет миграции: схему очереди создаёт и обновляет сервер авторизации.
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

            AppHostDefaultRunner runner = new(host);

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
