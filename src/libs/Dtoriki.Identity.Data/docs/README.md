# Dtoriki.Identity.Data

**Целевая платформа:** [.NET 10](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-10)

**Зависимости:**

- [Microsoft.AspNetCore.Identity.EntityFrameworkCore](https://www.nuget.org/packages/Microsoft.AspNetCore.Identity.EntityFrameworkCore)
- [Microsoft.EntityFrameworkCore](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore)
- [Microsoft.Extensions.Caching.Memory](https://www.nuget.org/packages/Microsoft.Extensions.Caching.Memory)
- [Dtoriki.Data.Core](../../Dtoriki.Data.Core/docs/README.md)

[← Назад к обзору кодовой базы](../../../../docs/src/README.md)

---

## Содержание

- [Назначение](#назначение)
- [Краткий обзор](#краткий-обзор)
- [Публичный API](#публичный-api)
- [Схема базы данных](#схема-базы-данных)
- [Инварианты и правила](#инварианты-и-правила)
- [Взаимодействие типов](#взаимодействие-типов)
- [Сценарии использования](#сценарии-использования)
- [Обработка ошибок](#обработка-ошибок)
- [Ограничения и допущения](#ограничения-и-допущения)
- [Покрытие тестами](#покрытие-тестами)
- [Расширение библиотеки](#расширение-библиотеки)
- [Рекомендации по использованию](#рекомендации-по-использованию)

---

## Назначение

- Расширяет сущности ASP.NET Core Identity аудитом времени создания и изменения.
- Добавляет мягкое удаление с каскадным распространением по навигациям.
- Задаёт единую схему именования таблиц и колонок в стиле `lower_snake_case`.
- Обеспечивает уникальность бизнес-ключей через частичные индексы среди неудалённых строк.
- Предоставляет набор узких интерфейсов контекста вместо одного «толстого» контракта.

---

## Краткий обзор

Библиотека построена в двух слоях. Generic-слой параметризуется типами всех семи сущностей Identity
и типом ключа, что позволяет проекту-потребителю подменить любую сущность собственной реализацией.
Конкретный слой замыкает generic-типы на идентификаторы `Guid` и служит точкой входа по умолчанию.

Мягкое удаление реализовано на уровне контекста: вызов `DbSet.Remove` перехватывается в `SaveChanges`,
запись переводится в состояние `Modified`, у неё проставляется признак удаления, после чего обход
навигаций распространяет удаление на зависимые сущности согласно `DeleteBehavior`. Каскад идёт только
от главной сущности к зависимым: удаление клейма не затрагивает его владельца. После успешного
сохранения удалённые записи отвязываются от контекста.

---

## Публичный API

Классы:

- `IdentityContextBase<TUser, TRole, TUserClaim, TUserRole, TUserRoleKey, TUserLogin, TRoleClaim, TUserToken, TKey>` — generic-базовый контекст: транзакции, аудит меток, каскадное мягкое удаление.
  Исключения: `ArgumentNullException`, `ObjectDisposedException`, `DbUpdateException`, `DbUpdateConcurrencyException`, `OperationCanceledException`, `InvalidOperationException`, `NotSupportedException`.

- `IdentityContextBase` — контекст с идентификаторами `Guid`.

- `IdentityUserStore<TContext>` — хранилище пользователей Identity, которое ищет связи с ролями и токены по значениям полей, а не по составному ключу. Регистрируется методом `AddIdentityContextStores<TContext>()` вместо `AddEntityFrameworkStores<TContext>()`.
  Исключения: `ArgumentNullException`, `ObjectDisposedException`, `OperationCanceledException`.
  Исключения: те же, что у generic-базы.

- `IdentityUserEntity<...>` / `IdentityUserEntity` — пользователь с валидацией имени, адреса электронной почты и номера телефона.
  Исключения: `ArgumentException`, `ArgumentOutOfRangeException`, `FormatException`, `InvalidOperationException`.

- `IdentityRoleEntity<...>` / `IdentityRoleEntity` — роль с валидацией имени.
  Исключения: `ArgumentException`, `ArgumentOutOfRangeException`, `InvalidOperationException`.

- `IdentityUserClaimEntity<...>` / `IdentityUserClaimEntity` — пользовательский клейм. Собственный ключ имеет тип `int`.

- `IdentityRoleClaimEntity<...>` / `IdentityRoleClaimEntity` — клейм роли. Собственный ключ имеет тип `int`.

- `IdentityUserLoginEntity<...>` / `IdentityUserLoginEntity` — внешний логин с суррогатным ключом.

- `IdentityUserTokenEntity<...>` / `IdentityUserTokenEntity` — токен пользователя с суррогатным ключом.

- `IdentityUserRoleEntity<TRelKey, TUserRoleKey>` / `IdentityUserRoleEntity` — связь пользователь ↔ роль с суррогатным ключом.

- `DependencyInjection` — методы расширения регистрации контекста и его абстракций.
  Исключения: `ArgumentNullException`, `ArgumentException`, `InvalidOperationException`.

Интерфейсы:

- `IIdentityContext<...>` / `IIdentityContext` — агрегирующий контракт контекста.
- `IIdentityUsersContext<...>` / `IIdentityUsersContext` — доступ к пользователям.
- `IIdentityRolesContext<...>` / `IIdentityRolesContext` — доступ к ролям.
- `IIdentityUserRolesContext<...>` / `IIdentityUserRolesContext` — доступ к связям пользователь ↔ роль.
- `IIdentityUserClaimsContext<...>` / `IIdentityUserClaimsContext` — доступ к пользовательским клеймам.
- `IIdentityRoleClaimsContext<...>` / `IIdentityRoleClaimsContext` — доступ к клеймам ролей.
- `IIdentityUserLoginsContext<...>` / `IIdentityUserLoginsContext` — доступ к внешним логинам.
- `IIdentityUserTokensContext<...>` / `IIdentityUserTokensContext` — доступ к токенам.

Fluent-конфигурации: по одной на каждую сущность, в пространстве имён `Dtoriki.Identity.Data.FluentConfigurations`.

---

## Схема базы данных

```mermaid
erDiagram
    identity_users {
        uuid id PK
        text user_name
        text normalized_user_name
        text email
        text normalized_email
        text password_hash
        bool is_deleted
        timestamptz created_at_utc
        timestamptz last_updated_at_utc
    }

    identity_roles {
        uuid id PK
        text name
        text normalized_name
        bool is_deleted
    }

    identity_user_roles {
        uuid id PK
        uuid user_id FK
        uuid role_id FK
        bool is_deleted
    }

    identity_user_claims {
        int id PK
        uuid user_id FK
        text claim_type
        text claim_value
        bool is_deleted
    }

    identity_role_claims {
        int id PK
        uuid role_id FK
        text claim_type
        text claim_value
        bool is_deleted
    }

    identity_user_logins {
        uuid id PK
        uuid user_id FK
        text login_provider
        text provider_key
        bool is_deleted
    }

    identity_user_tokens {
        uuid id PK
        uuid user_id FK
        text login_provider
        text name
        text value
        bool is_deleted
    }

    identity_users ||--o{ identity_user_roles : "состоит в"
    identity_roles ||--o{ identity_user_roles : "включает"
    identity_users ||--o{ identity_user_claims : "имеет"
    identity_roles ||--o{ identity_role_claims : "имеет"
    identity_users ||--o{ identity_user_logins : "имеет"
    identity_users ||--o{ identity_user_tokens : "имеет"
```

---

## Инварианты и правила

| Область | Условие | Гарантия |
|---------|---------|----------|
| Мягкое удаление | `IsDeleted` == `true` | `DeletedAtUtc` задана, `RecoveredAtUtc` равна `null` |
| Мягкое удаление | Сущность восстановлена | `RecoveredAtUtc` задана, `DeletedAtUtc` равна `null` |
| Мягкое удаление | Повторный вызов `SoftDelete` или `Recover` | Состояние и метки не изменяются |
| Аудит | Сущность добавляется | `CreatedAtUtc` заполняется, если не задана явно |
| Аудит | Сущность изменяется | `LastUpdatedAtUtc` обновляется монотонно |
| Email | Значение установлено | `NormalizedEmail` пересчитывается автоматически |
| Email | Значение сброшено в `null` | `NormalizedEmail` очищается |
| Уникальность | Запись помечена удалённой | Не участвует в уникальных индексах |
| Выборки | Любой запрос к `DbSet` | Удалённые записи отфильтрованы глобальным фильтром |

---

## Взаимодействие типов

Уникальность бизнес-ключей обеспечивается совместной работой трёх механизмов, ни один из которых
не виден при чтении отдельного типа:

```mermaid
flowchart LR
    A[SoftDeletableEntityConfiguration] -->|HasQueryFilter| B[EF Core Runtime]
    C[HasFilterWithNotDeleted] -->|partial unique index| D[(PostgreSQL)]
    E[IdentityContextBase] -->|перехват Remove в SaveChanges| B
```

Следствие: удалённый пользователь освобождает своё имя и адрес электронной почты для повторной
регистрации, но остаётся в базе для аудита. Разработчику не нужно вручную добавлять условие
`!x.IsDeleted` в запросы — оно уже задано на уровне конфигурации.

Второе неочевидное следствие: сущности внешнего логина, токена и связи пользователь ↔ роль получают
суррогатный первичный ключ вместо составного ключа ASP.NET Core Identity. Без этого база данных
не смогла бы хранить несколько удалённых записей с одинаковой парой значений.

---

## Сценарии использования

Регистрация контекста с идентификаторами `Guid`:

```csharp
services.AddIdentityContext<MyIdentityContext>(builder => builder.UseNpgsql(connectionString));
```

Использование узкого контракта вместо полного контекста:

```csharp
public sealed class UserLookupService
{
    private readonly IIdentityUsersContext _context;

    public UserLookupService(IIdentityUsersContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
    }

    public Task<IdentityUserEntity?> FindByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken)
    {
        return _context.Users.FirstOrDefaultAsync(user => user.NormalizedUserName == normalizedName, cancellationToken);
    }
}
```

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| Параметры контекста равны `null` | Конструктор контекста | `ArgumentNullException` |
| Обращение к освобождённому контексту | `SaveChanges`, `BeginTransaction` | `ObjectDisposedException` |
| Навигация с `DeleteBehavior.Restrict` при мягком удалении | `SaveChanges` | `NotSupportedException` |
| Одновременно заданы метки удаления и восстановления | Геттеры сущности | `InvalidOperationException` |
| Некорректный формат email | Сеттер `Email` | `FormatException` |
| Отрицательное число неудачных попыток входа | Сеттер `AccessFailedCount` | `ArgumentOutOfRangeException` |
| Установка суррогатного ключа в значение по умолчанию | Сеттер `Id` | `ArgumentException` |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| `DeleteBehavior.Restrict` | Не поддерживается для мягкого удаления |
| Частичные индексы | Требуют СУБД с поддержкой фильтров индекса (PostgreSQL, SQL Server) |
| Каскадное удаление | Загружает связанные навигации, что порождает дополнительные запросы |
| Связи пользователь ↔ роль | При мягком удалении пользователя или роли сами связи не помечаются удалёнными |
| Физическое удаление | Выполняется только явными методами `HardRemove*` из `Dtoriki.Data.Core` |
| Валидация email и телефона | Минимально достаточная; полная проверка делегируется валидаторам ASP.NET Core Identity |
| Ключи клеймов | Имеют тип `int`, унаследованный от базовых типов Identity, и не параметризуются |

---

## Покрытие тестами

Проект `Dtoriki.Identity.Data.Tests`:

- Валидация имени пользователя, адреса электронной почты и номера телефона.
- Согласованность пары `Email` и `NormalizedEmail`.
- Валидация счётчика неудачных попыток входа и времени блокировки.
- Инварианты и идемпотентность мягкого удаления и восстановления.
- Валидация суррогатного ключа связи пользователь ↔ роль.
- Аудит временных меток: `SetCreated` и `Touch`.
- Мягкое удаление через контекст: запись остаётся в базе, каскад доходит до клеймов и не затрагивает владельца.

---

## Расширение библиотеки

Для подмены сущности собственной реализацией нужно унаследовать соответствующий generic-тип,
замкнуть остальные параметры и зарегистрировать контекст перегрузкой `AddIdentityContext`
с полным списком типов. Fluent-конфигурации параметризованы теми же типами и переиспользуются
без изменений.

---

## Рекомендации по использованию

- Регистрировать хранилища Identity методом `AddIdentityContextStores`: стандартный `AddEntityFrameworkStores` не находит роли и токены по суррогатному ключу.
- Внедрять узкий интерфейс контекста, а не `IIdentityContext` целиком: это ограничивает область изменений.
- Не задавать `CreatedAtUtc` и `LastUpdatedAtUtc` вручную — контекст заполняет их при сохранении.
- Для восстановления удалённой записи использовать `IgnoreQueryFilters`, иначе запись не будет найдена.
- Не заменять `DeleteBehavior.Restrict` на мягкое удаление: проверка ограничения выполняется раньше перехвата.

---

*© Dtoriki.BudjetMaster — 2026.*
