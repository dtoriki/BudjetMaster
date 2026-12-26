using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;

namespace Janus.ServiceDefaults;

/// <summary>
/// Предоставляет методы расширения для выбора языка ответа.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public static class LanguageExtensions
{
    private const string DEFAULT_LANGUAGE = "ru";
    private const string ENGLISH_LANGUAGE = "en";

    /// <summary>
    /// Регистрирует словари и задаёт языки приложений Janus: русский и английский.
    /// </summary>
    /// <param name="services">Коллекция служб.</param>
    /// <returns>Ту же коллекцию служб для построения цепочки вызовов.</returns>
    /// <remarks>
    /// Язык берётся из cookie, а без неё — из заголовка <c>Accept-Language</c>. Если подходящего языка там нет,
    /// используется русский. Язык запроса применяет <c>UseRequestLocalization</c>.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="services"/> равна <see langword="null"/>.</exception>
    public static IServiceCollection AddJanusLanguages(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        CultureInfo[] cultures = [CultureInfo.GetCultureInfo(DEFAULT_LANGUAGE), CultureInfo.GetCultureInfo(ENGLISH_LANGUAGE)];

        services.AddLocalization();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            options.DefaultRequestCulture = new RequestCulture(DEFAULT_LANGUAGE);
            options.SupportedCultures = cultures;
            options.SupportedUICultures = cultures;
            options.RequestCultureProviders =
            [
                new CookieRequestCultureProvider(),
                new AcceptLanguageHeaderRequestCultureProvider(),
            ];
        });

        return services;
    }
}
