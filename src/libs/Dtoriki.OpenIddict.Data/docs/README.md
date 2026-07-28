# Dtoriki.OpenIddict.Data

**Целевая платформа:** [.NET 10](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-10)

**Зависимости:**

- [OpenIddict.EntityFrameworkCore](https://www.nuget.org/packages/OpenIddict.EntityFrameworkCore)
- [Microsoft.EntityFrameworkCore](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore)
- [Dtoriki.Data.Core](../../Dtoriki.Data.Core/docs/README.md)

[← Назад к обзору кодовой базы](../../../../docs/src/README.md)

---

## Содержание

- [Назначение](#назначение)
- [Краткий обзор](#краткий-обзор)
- [Публичный API](#публичный-api)
- [Схема базы данных](#схема-базы-данных)
- [Инварианты и правила](#инварианты-и-правила)
- [Сценарии использования](#сценарии-использования)
- [Обработка ошибок](#обработка-ошибок)
- [Ограничения и допущения](#ограничения-и-допущения)
- [Покрытие тестами](#покрытие-тестами)
- [Рекомендации по использованию](#рекомендации-по-использованию)

---

## Назначение

- Заменяет стандартные сущности OpenIddict собственными с аудитом времени создания и изменения.
- Приводит имена таблиц и колонок к единому для проекта стилю lower_snake_case.
- Держит определения сущностей и их Fluent-конфигурации в одной библиотеке, отдельно от контекста приложения.

---

## Краткий обзор

Библиотека содержит четыре сущности — приложение, авторизация, область и токен — и по одной
Fluent-конфигурации на каждую. Пара методов расширения подключает сущности к модели данных
и к ядру OpenIddict.

Ключ всех сущностей — `Guid`, что совпадает с типом ключа сущностей Identity и позволяет
хранить обе группы таблиц в одной базе без разнородных идентификаторов.

---

## Публичный API

Классы:

- `OpenIddictApplicationEntity` — клиентское приложение с аудитом времени.
  Исключения: `ArgumentException`, `ArgumentOutOfRangeException`, `InvalidOperationException`.

- `OpenIddictAuthorizationEntity` — авторизация с аудитом времени.

- `OpenIddictScopeEntity` — область с аудитом времени.

- `OpenIddictTokenEntity` — токен с аудитом времени.

- `OpenIddictApplicationEntityConfiguration`, `OpenIddictAuthorizationEntityConfiguration`, `OpenIddictScopeEntityConfiguration`, `OpenIddictTokenEntityConfiguration` — Fluent-конфигурации сущностей.

- `DependencyInjection` — методы расширения подключения сущностей.
  Исключения: `ArgumentNullException`.

### Методы расширения

#### UseDtorikiOpenIddictEntities(ModelBuilder)

Регистрирует сущности и их Fluent-конфигурации в модели данных.

**Вход / ранние выходы:** заменяет вызов `UseOpenIddict` из пакета OpenIddict.

**Исключения:**

- `ArgumentNullException` — если построитель модели равен `null`.

#### UseDtorikiOpenIddictEntities(OpenIddictCoreBuilder)

Подключает хранилище Entity Framework Core с собственными сущностями.

**Исключения:**

- `ArgumentNullException` — если построитель равен `null`.

---

## Схема базы данных

| Таблица | Назначение |
|---------|-----------|
| `openiddict_applications` | Клиентские приложения: `client_id`, `client_secret`, `redirect_uris`, `permissions` |
| `openiddict_authorizations` | Выданные авторизации: `subject`, `status`, `scopes` |
| `openiddict_scopes` | Области: `name`, `resources` |
| `openiddict_tokens` | Токены: `payload`, `status`, `expiration_date_utc` |

Каждая таблица содержит колонки `id`, `created_at_utc`, `last_updated_at_utc`
и `concurrency_token`.

---

## Инварианты и правила

| Область | Условие | Гарантия |
|---------|---------|----------|
| Ключи | Все сущности | Тип идентификатора — `Guid` |
| Аудит | Сущность добавляется | `CreatedAtUtc` заполняется контекстом при сохранении |
| Аудит | Сущность изменяется | `LastUpdatedAtUtc` обновляется монотонно |
| Уникальность | `openiddict_applications` | `client_id` уникален |
| Уникальность | `openiddict_scopes` | `name` уникален |
| Уникальность | `openiddict_tokens` | `reference_id` уникален |
| Регистрация | Модель и ядро | Оба метода расширения должны вызываться совместно |

---

## Сценарии использования

Регистрация сущностей в модели контекста:

```csharp
protected override void OnModelCreating(ModelBuilder builder)
{
    base.OnModelCreating(builder);

    _ = builder.UseDtorikiOpenIddictEntities();
}
```

Подключение хранилища к ядру OpenIddict:

```csharp
services
    .AddOpenIddict()
    .AddCore(options => options.UseDtorikiOpenIddictEntities<MyIdentityContext>());
```

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| Построитель равен `null` | Оба метода расширения | `ArgumentNullException` |
| Метка создания позже метки изменения | Сеттер `CreatedAtUtc` | `ArgumentOutOfRangeException` |
| Значение времени не в формате UTC | Сеттеры меток | `ArgumentException` |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| Наследование | Сущности наследуются от базовых типов OpenIddict, а не от `EntityBase`: дженерик-ограничения `ReplaceDefaultEntities` не допускают иной базы. Контракт `IEntity` реализуется полями аудита |
| Мягкое удаление | Не применяется: очистку просроченных токенов и авторизаций выполняет сама OpenIddict |
| Тип ключа | Фиксирован как `Guid` и не параметризуется |
| Совместное использование | Вызов только одного из методов расширения приводит к расхождению модели и хранилища |

---

## Покрытие тестами

Отдельный тестовый проект не создан: сущности не содержат логики сверх аудита времени,
который покрыт тестами `Dtoriki.Data.Core.Tests` и `Dtoriki.Identity.Data.Tests`.

---

## Рекомендации по использованию

- Вызывать регистрацию сущностей последней в `OnModelCreating`, после конфигурации Identity.
- Не задавать метки аудита вручную — их заполняет контекст при сохранении.
- При переходе со стандартных сущностей OpenIddict предусмотреть миграцию данных: имена таблиц отличаются.

---

*© Dtoriki.BudjetMaster — 2026.*
