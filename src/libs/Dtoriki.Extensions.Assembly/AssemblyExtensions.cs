using System.Reflection;

// Namespace намеренно короче имени проекта: потребители импортируют `using Dtoriki.Extensions;`,
// а не `using Dtoriki.Extensions.Assembly;`.
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Dtoriki.Extensions;
#pragma warning restore IDE0130

/// <summary>
/// Предоставляет методы расширения для чтения встроенных ресурсов сборки.
/// </summary>
/// <remarks>
/// Используется для загрузки файлов конфигурации и корневых сертификатов, встроенных в сборку.
/// Такой способ не зависит от рабочего каталога процесса и одинаково работает при запуске
/// из среды разработки, из опубликованного каталога и из контейнера.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ArgumentException"/>
/// <exception cref="InvalidOperationException"/>
public static class AssemblyExtensions
{
    extension(Assembly assembly)
    {
        /// <summary>
        /// Загружает встроенный ресурс сборки в виде потока.
        /// </summary>
        /// <param name="resourcePath">Путь ресурса либо его окончание, например <c>appsettings.json</c>.</param>
        /// <returns>
        /// Поток ресурса, если найдено ровно одно совпадение; иначе <see cref="Stream.Null"/>.
        /// </returns>
        /// <remarks>
        /// Отсутствие ресурса не считается ошибкой и возвращает <see cref="Stream.Null"/>:
        /// вызывающая сторона решает, обязателен ли ресурс. Неоднозначность же является ошибкой
        /// конфигурации сборки и приводит к исключению.
        /// </remarks>
        /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="resourcePath"/> пуст или состоит из пробелов.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если найдено несколько ресурсов, соответствующих <paramref name="resourcePath"/>.</exception>
        public Stream LoadResourceAsStream(string resourcePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(resourcePath);

            string[] matches = assembly
                .GetManifestResourceNames()
                .Where(name => name.Equals(resourcePath, StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith($".{resourcePath}", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            if (matches.Length == 0)
            {
                return Stream.Null;
            }

            if (matches.Length > 1)
            {
                throw new InvalidOperationException(
                    $"Ресурсу '{resourcePath}' в сборке '{assembly.GetName().Name}' соответствует несколько элементов: {string.Join(", ", matches)}.");
            }

            return assembly.GetManifestResourceStream(matches[0]) ?? Stream.Null;
        }

        /// <summary>
        /// Проверяет наличие встроенного ресурса в сборке.
        /// </summary>
        /// <param name="resourcePath">Путь ресурса либо его окончание.</param>
        /// <returns><see langword="true"/>, если ресурс найден; иначе <see langword="false"/>.</returns>
        /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="resourcePath"/> пуст или состоит из пробелов.</exception>
        public bool HasResource(string resourcePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(resourcePath);

            return assembly
                .GetManifestResourceNames()
                .Any(name => name.Equals(resourcePath, StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith($".{resourcePath}", StringComparison.OrdinalIgnoreCase));
        }
    }
}
