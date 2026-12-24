using Dtoriki.Data.Core.Extensions;
using Dtoriki.Identity.Data.Abstract.Contexts;
using Dtoriki.Identity.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dtoriki.Identity.Data.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для регистрации контекстов Identity и их абстракций в DI-контейнере.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ArgumentException"/>
/// <exception cref="InvalidOperationException"/>
public static class DependencyInjection
{
    extension(IdentityBuilder builder)
    {
        /// <summary>
        /// Регистрирует хранилища пользователей и ролей Identity поверх контекста с суррогатными ключами связей.
        /// </summary>
        /// <typeparam name="TContext">Тип контекста Identity.</typeparam>
        /// <returns>Тот же построитель для построения цепочки вызовов.</returns>
        public IdentityBuilder AddIdentityContextStores<TContext>()
            where TContext : IdentityContextBase
        {
            return builder
                .AddUserStore<IdentityUserStore<TContext>>()
                .AddEntityFrameworkStores<TContext>();
        }
    }

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует контекст Identity с идентификаторами типа <see cref="Guid"/> и все его абстракции.
        /// </summary>
        /// <typeparam name="TContext">Тип контекста Identity.</typeparam>
        /// <param name="configure">Делегат конфигурации параметров контекста.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configure"/> равен <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если у контекста отсутствует подходящий публичный конструктор.</exception>
        public IServiceCollection AddIdentityContext<TContext>(Action<DbContextOptionsBuilder> configure)
            where TContext : IdentityContextBase
        {
            services.AddIdentityContext<
                TContext,
                IdentityUserEntity,
                IdentityRoleEntity,
                IdentityUserClaimEntity,
                IdentityUserRoleEntity,
                Guid,
                IdentityUserLoginEntity,
                IdentityRoleClaimEntity,
                IdentityUserTokenEntity,
                Guid>(configure);

            services.TryAddAbstractEfContext<IIdentityContext, TContext>();
            services.TryAddAbstractEfContext<IIdentityUsersContext, TContext>();
            services.TryAddAbstractEfContext<IIdentityRolesContext, TContext>();
            services.TryAddAbstractEfContext<IIdentityUserRolesContext, TContext>();
            services.TryAddAbstractEfContext<IIdentityUserClaimsContext, TContext>();
            services.TryAddAbstractEfContext<IIdentityRoleClaimsContext, TContext>();
            services.TryAddAbstractEfContext<IIdentityUserLoginsContext, TContext>();
            services.TryAddAbstractEfContext<IIdentityUserTokensContext, TContext>();

            return services;
        }

        /// <summary>
        /// Регистрирует контекст Identity с идентификаторами типа <see cref="Guid"/> и все его абстракции под ключом.
        /// </summary>
        /// <typeparam name="TContext">Тип контекста Identity.</typeparam>
        /// <param name="key">Ключ регистрации зависимости.</param>
        /// <param name="configure">Делегат конфигурации параметров контекста.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configure"/> равен <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="key"/> пустой или состоит из пробелов.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если у контекста отсутствует подходящий публичный конструктор.</exception>
        public IServiceCollection AddIdentityContextKeyed<TContext>(string key, Action<DbContextOptionsBuilder> configure)
            where TContext : IdentityContextBase
        {
            services.AddIdentityContextKeyed<
                TContext,
                IdentityUserEntity,
                IdentityRoleEntity,
                IdentityUserClaimEntity,
                IdentityUserRoleEntity,
                Guid,
                IdentityUserLoginEntity,
                IdentityRoleClaimEntity,
                IdentityUserTokenEntity,
                Guid>(key, configure);

            services.TryAddAbstractEfContextKeyed<IIdentityContext, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityUsersContext, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityRolesContext, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityUserRolesContext, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityUserClaimsContext, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityRoleClaimsContext, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityUserLoginsContext, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityUserTokensContext, TContext>(key);

            return services;
        }

        /// <summary>
        /// Регистрирует generic-контекст Identity и все его абстракции.
        /// </summary>
        /// <typeparam name="TContext">Тип контекста Identity.</typeparam>
        /// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
        /// <typeparam name="TRole">Тип сущности роли.</typeparam>
        /// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
        /// <typeparam name="TUserRole">Тип сущности связи пользователь ↔ роль.</typeparam>
        /// <typeparam name="TUserRoleKey">Тип суррогатного ключа связи пользователь ↔ роль.</typeparam>
        /// <typeparam name="TUserLogin">Тип сущности внешнего логина.</typeparam>
        /// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
        /// <typeparam name="TUserToken">Тип сущности токена пользователя.</typeparam>
        /// <typeparam name="TKey">Тип первичного ключа пользователя и роли.</typeparam>
        /// <param name="configure">Делегат конфигурации параметров контекста.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configure"/> равен <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если у контекста отсутствует подходящий публичный конструктор.</exception>
        public IServiceCollection AddIdentityContext<TContext, TUser, TRole, TUserClaim, TUserRole, TUserRoleKey, TUserLogin, TRoleClaim, TUserToken, TKey>(
            Action<DbContextOptionsBuilder> configure)
            where TContext : IdentityContextBase<TUser, TRole, TUserClaim, TUserRole, TUserRoleKey, TUserLogin, TRoleClaim, TUserToken, TKey>
            where TKey : IEquatable<TKey>
            where TUserRoleKey : IEquatable<TUserRoleKey>
            where TUserToken : IdentityUserTokenEntity<TUserToken, TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TKey>
            where TUser : IdentityUserEntity<TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>
            where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>
            where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUser, TUserClaim, TUserLogin, TUserToken, TKey>
            where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUser, TUserClaim, TUserLogin, TUserToken, TKey>
            where TUserLogin : IdentityUserLoginEntity<TUserLogin, TUser, TUserClaim, TRole, TRoleClaim, TUserToken, TKey>
            where TUserRole : IdentityUserRoleEntity<TKey, TUserRoleKey>
        {
            services.ConfigureEfContext<TContext>(configure);

            services.TryAddAbstractEfContext<IIdentityContext<TUser, TRole, TKey, TUserClaim, TUserRole, TUserRoleKey, TUserLogin, TRoleClaim, TUserToken>, TContext>();
            services.TryAddAbstractEfContext<IIdentityUsersContext<TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>, TContext>();
            services.TryAddAbstractEfContext<IIdentityRolesContext<TRole, TRoleClaim, TUser, TUserClaim, TUserLogin, TUserToken, TKey>, TContext>();
            services.TryAddAbstractEfContext<IIdentityUserRolesContext<TUser, TUserRole, TUserRoleKey, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>, TContext>();
            services.TryAddAbstractEfContext<IIdentityUserClaimsContext<TUserClaim, TUser, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>, TContext>();
            services.TryAddAbstractEfContext<IIdentityRoleClaimsContext<TRoleClaim, TRole, TUser, TUserClaim, TUserLogin, TUserToken, TKey>, TContext>();
            services.TryAddAbstractEfContext<IIdentityUserLoginsContext<TUserLogin, TUser, TUserClaim, TRole, TRoleClaim, TUserToken, TKey>, TContext>();
            services.TryAddAbstractEfContext<IIdentityUserTokensContext<TUserToken, TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TKey>, TContext>();

            return services;
        }

        /// <summary>
        /// Регистрирует generic-контекст Identity и все его абстракции под ключом.
        /// </summary>
        /// <typeparam name="TContext">Тип контекста Identity.</typeparam>
        /// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
        /// <typeparam name="TRole">Тип сущности роли.</typeparam>
        /// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
        /// <typeparam name="TUserRole">Тип сущности связи пользователь ↔ роль.</typeparam>
        /// <typeparam name="TUserRoleKey">Тип суррогатного ключа связи пользователь ↔ роль.</typeparam>
        /// <typeparam name="TUserLogin">Тип сущности внешнего логина.</typeparam>
        /// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
        /// <typeparam name="TUserToken">Тип сущности токена пользователя.</typeparam>
        /// <typeparam name="TKey">Тип первичного ключа пользователя и роли.</typeparam>
        /// <param name="key">Ключ регистрации зависимости.</param>
        /// <param name="configure">Делегат конфигурации параметров контекста.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configure"/> равен <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="key"/> пустой или состоит из пробелов.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если у контекста отсутствует подходящий публичный конструктор.</exception>
        public IServiceCollection AddIdentityContextKeyed<TContext, TUser, TRole, TUserClaim, TUserRole, TUserRoleKey, TUserLogin, TRoleClaim, TUserToken, TKey>(
            string key,
            Action<DbContextOptionsBuilder> configure)
            where TContext : IdentityContextBase<TUser, TRole, TUserClaim, TUserRole, TUserRoleKey, TUserLogin, TRoleClaim, TUserToken, TKey>
            where TKey : IEquatable<TKey>
            where TUserRoleKey : IEquatable<TUserRoleKey>
            where TUserToken : IdentityUserTokenEntity<TUserToken, TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TKey>
            where TUser : IdentityUserEntity<TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>
            where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>
            where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUser, TUserClaim, TUserLogin, TUserToken, TKey>
            where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUser, TUserClaim, TUserLogin, TUserToken, TKey>
            where TUserLogin : IdentityUserLoginEntity<TUserLogin, TUser, TUserClaim, TRole, TRoleClaim, TUserToken, TKey>
            where TUserRole : IdentityUserRoleEntity<TKey, TUserRoleKey>
        {
            services.ConfigureEfContextKeyed<TContext>(key, configure);

            services.TryAddAbstractEfContextKeyed<IIdentityContext<TUser, TRole, TKey, TUserClaim, TUserRole, TUserRoleKey, TUserLogin, TRoleClaim, TUserToken>, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityUsersContext<TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityRolesContext<TRole, TRoleClaim, TUser, TUserClaim, TUserLogin, TUserToken, TKey>, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityUserRolesContext<TUser, TUserRole, TUserRoleKey, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityUserClaimsContext<TUserClaim, TUser, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityRoleClaimsContext<TRoleClaim, TRole, TUser, TUserClaim, TUserLogin, TUserToken, TKey>, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityUserLoginsContext<TUserLogin, TUser, TUserClaim, TRole, TRoleClaim, TUserToken, TKey>, TContext>(key);
            services.TryAddAbstractEfContextKeyed<IIdentityUserTokensContext<TUserToken, TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TKey>, TContext>(key);

            return services;
        }
    }
}
