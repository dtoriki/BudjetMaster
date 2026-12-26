# Janus.Identity.Data

**Целевая платформа:** [.NET 11](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-11/overview)

**Зависимости:**

- [OpenIddict.EntityFrameworkCore](https://www.nuget.org/packages/OpenIddict.EntityFrameworkCore)
- [Dtoriki.Data.Core](../../../core/Dtoriki.Data.Core/docs/README.md)
- [Dtoriki.Data.Npgsql](../../../core/Dtoriki.Data.Npgsql/docs/README.md)
- [Dtoriki.Identity.Data](../../../core/Dtoriki.Identity.Data/docs/README.md)

[← Назад к обзору кодовой базы](../../../../../docs/src/README.md)

---

## Содержание

- [Назначение](#назначение)
- [Публичный API](#публичный-api)
- [Инварианты и правила](#инварианты-и-правила)
- [Сценарии использования](#сценарии-использования)
- [Обработка ошибок](#обработка-ошибок)
- [Ограничения и допущения](#ограничения-и-допущения)
- [Покрытие тестами](#покрытие-тестами)
- [Рекомендации по использованию](#рекомендации-по-использованию)

---

## Назначение

- Замыкает generic-слой Identity на конкретный контекст сервера авторизации.
- Регистрирует сущности OpenIddict в той же модели данных, что и сущности Identity.
- Привязывает параметры подключения из конфигурации и настраивает провайдер Npgsql.
- Задаёт имя сборки миграций, единое для приложения и утилиты `MigrationHelp`.

---

## Публичный API

Классы:

- `JanusIdentityContext` — контекст сервера авторизации: таблицы Identity и OpenIddict в схеме `identity` (константа `SCHEMA_NAME`).
  Исключения: `ArgumentNullException`, `ObjectDisposedException`, `DbUpdateException`, `DbUpdateConcurrencyException`, `OperationCanceledException`, `InvalidOperationException`, `NotSupportedException`.

- `JanusIdentityDbConnection` — параметры подключения к базе данных сервера авторизации. Имя секции конфигурации по умолчанию — `JanusDb` (константа `SECTION_NAME`).

- `JanusApplication` — название приложения.

- `JanusRoles` — имена ролей приложения: `ADMINISTRATOR`.

- `JanusScopes` — имена областей доступа: `BUDGET_API` и `AUTH_API`.

- `IdentityOptionsExtensions` — метод `ApplyJanusRules` с общими правилами имён, паролей, блокировки и клеймов.

- `DependencyInjection` — методы расширения регистрации слоя данных.
  Исключения: `ArgumentNullException`, `InvalidOperationException`.

### Методы

#### AddJanusIdentityData(IConfiguration, string?, RemoteCertificateValidationCallback?)

Привязывает секцию конфигурации, регистрирует контекст и все абстракции Identity, настраивает Npgsql
указывает сборку миграций `Janus.Identity.Data.Migrations` и размещает историю миграций в схеме `identity`.

**Исключения:**

- `ArgumentNullException` — если конфигурация равна `null` либо включён SSL, а колбэк валидации не передан.
- `InvalidOperationException` — если секция конфигурации отсутствует.

---

## Инварианты и правила

| Область | Условие | Гарантия |
|---------|---------|----------|
| Модель | `OnModelCreating` | Сущности OpenIddict регистрируются после конфигурации Identity |
| Ключи | Сущности OpenIddict | Тип идентификатора — `Guid`, как у сущностей Identity |
| Сборка миграций | Регистрация контекста | Имя сборки задаётся константой и не дублируется по коду |
| Схема | Все таблицы контекста и `__EFMigrationsHistory` | Размещаются в схеме `identity` |
| Имя пользователя | Применены правила `ApplyJanusRules` | Не содержит `@` и потому не совпадает с чужим адресом почты |
| Состав данных | Любая операция | Бизнес-данные приложения в контексте не хранятся |

---

## Сценарии использования

Регистрация в приложении:

```csharp
builder.Services.AddJanusIdentityData(builder.Configuration);
```

Секция конфигурации:

```json
{
  "JanusDb": {
    "UseSSL": false,
    "ConnectionString": "Host=localhost;Port=5432;Database=janus;Username=postgres;Password=postgres"
  }
}
```

Создание миграции:

```bash
pwsh ./run-migrationhelp.ps1
```

В меню выбирается пункт «Создать миграцию», затем контекст `JanusIdentityContext`.

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| Конфигурация равна `null` | `AddJanusIdentityData` | `ArgumentNullException` |
| Секция конфигурации отсутствует | `AddJanusIdentityData` | `InvalidOperationException` |
| Включён SSL, колбэк валидации не передан | `AddJanusIdentityData` | `ArgumentNullException` |
| Параметры контекста равны `null` | Конструктор `JanusIdentityContext` | `ArgumentNullException` |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| СУБД | Только PostgreSQL: модель использует частичные индексы с фильтрами |
| Единая схема | Таблицы Identity и OpenIddict живут в одной схеме; разделение потребует второго контекста |
| Мягкое удаление | Применяется к сущностям Identity, но не к сущностям OpenIddict |
| Design-time | Строка подключения design-time фабрики фиктивна и не пригодна для применения миграций |

---

## Покрытие тестами

Отдельный тестовый проект не создан: унаследованная логика покрыта проектом `Dtoriki.Identity.Data.Tests`.
Размещение таблиц и истории миграций в схеме `identity` проверяют тесты `JanusIdentityContextTests`.
Имя секции `JanusDb` проверяют тесты `JanusIdentityDependencyInjectionTests`.

---

## Рекомендации по использованию

- Размещать бизнес-данные в той же базе `janus`, но в других схемах и через отдельный контекст.
- Применять миграции отдельным шагом развёртывания, а не при старте приложения в рабочей среде.
- При добавлении новых сущностей проверять, что вызов регистрации OpenIddict остаётся последним в `OnModelCreating`.

---

*© Janus — 2026.*
