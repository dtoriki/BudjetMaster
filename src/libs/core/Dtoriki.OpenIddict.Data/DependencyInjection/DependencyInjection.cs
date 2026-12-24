using Dtoriki.OpenIddict.Data.Entities;
using Dtoriki.OpenIddict.Data.FluentConfigurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dtoriki.OpenIddict.Data.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для подключения сущностей OpenIddict к модели данных
/// и к ядру OpenIddict.
/// </summary>
/// <remarks>
/// Пара методов используется совместно: <c>UseDtorikiOpenIddictEntities</c> регистрирует
/// сущности и их Fluent-конфигурации в модели контекста, а <c>UseDtorikiOpenIddictEntities</c>
/// для <see cref="OpenIddictCoreBuilder"/> подменяет реализации хранилищ OpenIddict.
/// Вызов только одного из них приведёт к расхождению модели и хранилища.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
public static class DependencyInjection
{
    extension(ModelBuilder builder)
    {
        /// <summary>
        /// Регистрирует сущности OpenIddict и их Fluent-конфигурации в модели данных.
        /// </summary>
        /// <returns>Тот же построитель модели для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Метод заменяет вызов <c>UseOpenIddict</c> из пакета OpenIddict: тот регистрирует
        /// стандартные сущности с именами таблиц в стиле PascalCase, тогда как здесь применяются
        /// собственные сущности с аудитом времени и именами в стиле lower_snake_case.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Выбрасывается, если построитель модели равен <see langword="null"/>.</exception>
        public ModelBuilder UseDtorikiOpenIddictEntities()
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.UseOpenIddict<
                OpenIddictApplicationEntity,
                OpenIddictAuthorizationEntity,
                OpenIddictScopeEntity,
                OpenIddictTokenEntity,
                Guid>();

            builder
                .ApplyConfiguration(new OpenIddictApplicationEntityConfiguration())
                .ApplyConfiguration(new OpenIddictAuthorizationEntityConfiguration())
                .ApplyConfiguration(new OpenIddictScopeEntityConfiguration())
                .ApplyConfiguration(new OpenIddictTokenEntityConfiguration());

            return builder;
        }
    }

    extension(OpenIddictCoreBuilder builder)
    {
        /// <summary>
        /// Подключает хранилище Entity Framework Core с собственными сущностями OpenIddict.
        /// </summary>
        /// <typeparam name="TContext">Тип контекста, в модели которого зарегистрированы сущности OpenIddict.</typeparam>
        /// <returns>Тот же построитель ядра OpenIddict для построения цепочки вызовов.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если построитель равен <see langword="null"/>.</exception>
        public OpenIddictCoreBuilder UseDtorikiOpenIddictEntities<TContext>()
            where TContext : DbContext
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder
                .UseEntityFrameworkCore()
                .UseDbContext<TContext>()
                .ReplaceDefaultEntities<
                    OpenIddictApplicationEntity,
                    OpenIddictAuthorizationEntity,
                    OpenIddictScopeEntity,
                    OpenIddictTokenEntity,
                    Guid>();

            return builder;
        }
    }
}
