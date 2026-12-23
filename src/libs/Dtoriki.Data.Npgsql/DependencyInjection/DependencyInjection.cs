using System.Net.Security;
using Dtoriki.Data.Core.Context;
using Dtoriki.Data.Core.Extensions;
using Dtoriki.Data.Core.Options;
using Dtoriki.Data.Npgsql.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace Dtoriki.Data.Npgsql.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для конфигурации и регистрации контекстов Entity Framework Core
/// с провайдером Npgsql (PostgreSQL).
/// </summary>
/// <remarks>
/// Методы покрывают три уровня настройки:
/// <list type="bullet">
///   <item><description>Настройка провайдера Npgsql (сборка миграций, валидация SSL-сертификата сервера).</description></item>
///   <item><description>Настройка <see cref="DbContextOptionsBuilder"/> строкой подключения.</description></item>
///   <item><description>Регистрация контекста в DI-контейнере с биндингом секции конфигурации.</description></item>
/// </list>
/// Валидация сертификата не привязана к конкретному облачному провайдеру: колбэк передаётся вызывающей стороной.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ArgumentException"/>
/// <exception cref="InvalidOperationException"/>
public static class DependencyInjection
{
    extension(NpgsqlDbContextOptionsBuilder builder)
    {
        /// <summary>
        /// Конфигурирует параметры провайдера Npgsql: задаёт сборку миграций, схему таблицы истории и настраивает
        /// проверку SSL-сертификата сервера.
        /// </summary>
        /// <typeparam name="TConString">Тип опций подключения, реализующий <see cref="IEfContextConnectionString"/>.</typeparam>
        /// <param name="connectionStringOptions">Опции подключения к базе данных.</param>
        /// <param name="remoteCertificateValidationCallback">Колбэк валидации удалённого SSL-сертификата. Обязателен, если включён <see cref="IEfContextConnectionString.UseSSL"/>.</param>
        /// <param name="migrationAssembly">Имя сборки, содержащей миграции EF Core. Если <see langword="null"/> или состоит из пробелов, сборка миграций не переопределяется.</param>
        /// <param name="migrationsHistorySchema">Схема таблицы истории миграций. Если <see langword="null"/> или состоит из пробелов, используется схема по умолчанию.</param>
        /// <returns>Тот же экземпляр <see cref="NpgsqlDbContextOptionsBuilder"/> для построения цепочки вызовов.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="connectionStringOptions"/> равен <see langword="null"/>, либо если включён <see cref="IEfContextConnectionString.UseSSL"/>, а <paramref name="remoteCertificateValidationCallback"/> равен <see langword="null"/>.</exception>
        public NpgsqlDbContextOptionsBuilder ConfigureNpgsqlDbContextOptionsBuilder<TConString>(
            TConString connectionStringOptions,
            RemoteCertificateValidationCallback? remoteCertificateValidationCallback = null,
            string? migrationAssembly = null,
            string? migrationsHistorySchema = null)
            where TConString : IEfContextConnectionString
        {
            ArgumentNullException.ThrowIfNull(connectionStringOptions);

            if (connectionStringOptions.UseSSL && remoteCertificateValidationCallback is null)
            {
                throw new ArgumentNullException(
                    nameof(remoteCertificateValidationCallback),
                    $"Параметр '{nameof(remoteCertificateValidationCallback)}' обязателен, когда {nameof(IEfContextConnectionString.UseSSL)} включён.");
            }

            if (!string.IsNullOrWhiteSpace(migrationAssembly))
            {
                builder.MigrationsAssembly(migrationAssembly);
            }

            if (!string.IsNullOrWhiteSpace(migrationsHistorySchema))
            {
                builder.MigrationsHistoryTable(HistoryRepository.DefaultTableName, migrationsHistorySchema);
            }

            if (!connectionStringOptions.UseSSL)
            {
                return builder;
            }

            builder.ConfigureDataSource(
                dataSourceBuilder => dataSourceBuilder.UseSslClientAuthenticationOptionsCallback(
                    sslOptions => sslOptions.RemoteCertificateValidationCallback = remoteCertificateValidationCallback));

            return builder;
        }
    }

    extension(DbContextOptionsBuilder builder)
    {
        /// <summary>
        /// Конфигурирует <see cref="DbContextOptionsBuilder"/> для работы с PostgreSQL через провайдер Npgsql.
        /// </summary>
        /// <typeparam name="TConString">Тип опций подключения, реализующий <see cref="IEfContextConnectionString"/>.</typeparam>
        /// <param name="connectionStringOptions">Опции подключения с заполненной строкой подключения и признаком использования SSL.</param>
        /// <param name="remoteCertificateValidationCallback">Колбэк валидации удалённого SSL-сертификата. Обязателен, если включён <see cref="IEfContextConnectionString.UseSSL"/>.</param>
        /// <param name="migrationAssembly">Имя сборки, содержащей миграции EF Core.</param>
        /// <param name="migrationsHistorySchema">Схема таблицы истории миграций. Если <see langword="null"/> или состоит из пробелов, используется схема по умолчанию.</param>
        /// <returns>Тот же экземпляр <see cref="DbContextOptionsBuilder"/> для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Детализированные ошибки и логирование чувствительных данных включаются флагом
        /// <c>EnableSensitiveDataLogging</c> опций <c>PostgresContextOptions</c>.
        /// Предупреждение <see cref="RelationalEventId.PendingModelChangesWarning"/> понижается до уровня журналирования,
        /// чтобы расхождение модели и последней миграции не приводило к исключению во время выполнения.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="connectionStringOptions"/> равен <see langword="null"/>, либо если включён <see cref="IEfContextConnectionString.UseSSL"/>, а <paramref name="remoteCertificateValidationCallback"/> равен <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Выбрасывается, если строка подключения пуста или состоит из пробелов.</exception>
        public DbContextOptionsBuilder ConfigureNpgsqlDbContextOptionsBuilder<TConString>(
            TConString connectionStringOptions,
            RemoteCertificateValidationCallback? remoteCertificateValidationCallback = null,
            string? migrationAssembly = null,
            string? migrationsHistorySchema = null)
            where TConString : IEfContextConnectionString
        {
            ArgumentNullException.ThrowIfNull(connectionStringOptions);
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionStringOptions.ConnectionString);

            if (connectionStringOptions.UseSSL && remoteCertificateValidationCallback is null)
            {
                throw new ArgumentNullException(
                    nameof(remoteCertificateValidationCallback),
                    $"Параметр '{nameof(remoteCertificateValidationCallback)}' обязателен, когда {nameof(IEfContextConnectionString.UseSSL)} включён.");
            }

            /*
             * Диагностика управляется конфигурацией, а не директивами компиляции:
             * иначе в Release-сборке нельзя включить подробный вывод при разборе инцидента,
             * а в Debug-сборке он включается там, где не нужен.
             */
            if (connectionStringOptions is PostgresContextOptions { EnableSensitiveDataLogging: true })
            {
                builder.EnableDetailedErrors();
                builder.EnableSensitiveDataLogging();
            }

            builder.UseNpgsql(
                connectionStringOptions.ConnectionString,
                npgsqlOptions => npgsqlOptions.ConfigureNpgsqlDbContextOptionsBuilder(
                    connectionStringOptions,
                    remoteCertificateValidationCallback,
                    migrationAssembly,
                    migrationsHistorySchema));

            builder.ConfigureWarnings(warnings => warnings.Log(RelationalEventId.PendingModelChangesWarning));

            return builder;
        }
    }

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Привязывает секцию конфигурации к опциям подключения и регистрирует их как singleton.
        /// </summary>
        /// <typeparam name="TConString">Тип опций подключения, реализующий <see cref="IEfContextConnectionString"/> и имеющий публичный конструктор без параметров.</typeparam>
        /// <param name="configuration">Конфигурация, содержащая секцию с параметрами подключения.</param>
        /// <param name="configSection">Имя секции конфигурации. Если <see langword="null"/>, используется имя типа <typeparamref name="TConString"/>.</param>
        /// <returns>Привязанный экземпляр опций подключения.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configuration"/> равен <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если ни значение <c>ConnectionStrings:&lt;configSection&gt;</c>, ни секция конфигурации <paramref name="configSection"/> не найдены.</exception>
        public TConString AddNpgsqlConnectionStringOptions<TConString>(IConfiguration configuration, string? configSection = null)
            where TConString : class, IEfContextConnectionString, new()
        {
            ArgumentNullException.ThrowIfNull(configuration);

            TConString connectionStringOptions = new();
            string section = configSection ?? typeof(TConString).Name;

            /*
             * .NET Aspire инжектирует строку подключения через переменную окружения
             * ConnectionStrings__<section>, которую IConfiguration читает как GetConnectionString(section).
             * Если такое значение присутствует, используем его напрямую и пропускаем бинд секции:
             * это позволяет запускать приложение через AppHost без изменений в appsettings.
             */
            string? aspireConnectionString = configuration.GetConnectionString(section);

            if (aspireConnectionString is not null && connectionStringOptions is PostgresContextOptions pgOptions)
            {
                pgOptions.RawConnectionString = aspireConnectionString;
            }
            else
            {
                configuration.GetRequiredSection(section).Bind(connectionStringOptions);
            }

            services.TryAddSingleton(connectionStringOptions);

            return connectionStringOptions;
        }

        /// <summary>
        /// Регистрирует контекст <typeparamref name="TContext"/> с провайдером Npgsql, привязывая параметры
        /// подключения из конфигурации. Повторная регистрация уже зарегистрированного контекста не выполняется.
        /// </summary>
        /// <typeparam name="TContext">Тип контекста базы данных, реализующий <see cref="IEfContext"/>.</typeparam>
        /// <typeparam name="TConString">Тип опций подключения, реализующий <see cref="IEfContextConnectionString"/> и имеющий публичный конструктор без параметров.</typeparam>
        /// <param name="configuration">Конфигурация, содержащая секцию с параметрами подключения.</param>
        /// <param name="configSection">Имя секции конфигурации. Если <see langword="null"/>, используется имя типа <typeparamref name="TConString"/>.</param>
        /// <param name="remoteCertificateValidationCallback">Колбэк валидации удалённого SSL-сертификата. Обязателен, если в конфигурации включён <see cref="IEfContextConnectionString.UseSSL"/>.</param>
        /// <param name="migrationAssembly">Имя сборки, содержащей миграции EF Core.</param>
        /// <param name="migrationsHistorySchema">Схема таблицы истории миграций. Если <see langword="null"/> или состоит из пробелов, используется схема по умолчанию.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configuration"/> равен <see langword="null"/>, либо если включён <see cref="IEfContextConnectionString.UseSSL"/>, а <paramref name="remoteCertificateValidationCallback"/> равен <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если секция конфигурации отсутствует либо у контекста нет подходящего публичного конструктора.</exception>
        public IServiceCollection TryConfigureNpgsqlContext<TContext, TConString>(
            IConfiguration configuration,
            string? configSection = null,
            RemoteCertificateValidationCallback? remoteCertificateValidationCallback = null,
            string? migrationAssembly = null,
            string? migrationsHistorySchema = null)
            where TContext : DbContext, IEfContext
            where TConString : class, IEfContextConnectionString, new()
        {
            ArgumentNullException.ThrowIfNull(configuration);

            if (services.Any(descriptor => descriptor.ServiceType == typeof(TContext)))
            {
                return services;
            }

            TConString connectionStringOptions = services.AddNpgsqlConnectionStringOptions<TConString>(configuration, configSection);

            services.ConfigureEfContext<TContext>(
                builder => builder.ConfigureNpgsqlDbContextOptionsBuilder(
                    connectionStringOptions,
                    remoteCertificateValidationCallback,
                    migrationAssembly,
                    migrationsHistorySchema));

            return services;
        }
    }
}
