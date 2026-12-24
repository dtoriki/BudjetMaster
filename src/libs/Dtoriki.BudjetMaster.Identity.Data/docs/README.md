# Dtoriki.BudjetMaster.Identity.Data

**Целевая платформа:** [.NET 10](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-10)

**Зависимости:**

- [OpenIddict.EntityFrameworkCore](https://www.nuget.org/packages/OpenIddict.EntityFrameworkCore)
- [Dtoriki.Data.Core](../../Dtoriki.Data.Core/docs/README.md)
- [Dtoriki.Data.Npgsql](../../Dtoriki.Data.Npgsql/docs/README.md)
- [Dtoriki.Identity.Data](../../Dtoriki.Identity.Data/docs/README.md)

[← Назад к обзору кодовой базы](../../../../docs/src/README.md)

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

- `BudjetMasterIdentityContext` — контекст сервера авторизации: таблицы Identity и OpenIddict в схеме `identity` (константа `SCHEMA_NAME`).
  Исключения: `ArgumentNullException`, `ObjectDisposedException`, `DbUpdateException`, `DbUpdateConcurrencyException`, `OperationCanceledException`, `InvalidOperationException`, `NotSupportedException`.

- `BudjetMasterIdentityDbConnection` — параметры подключения к базе данных сервера авторизации. Имя секции конфигурации по умолчанию — `BudjetMasterDb` (константа `SECTION_NAME`).

- `DependencyInjection` — методы расширения регистрации слоя данных.
  Исключения: `ArgumentNullException`, `InvalidOperationException`.

### Методы

#### AddBudjetMasterIdentityData(IConfiguration, string?, RemoteCertificateValidationCallback?)

Привязывает секцию конфигурации, регистрирует контекст и все абстракции Identity, настраивает Npgsql
указывает сборку миграций `Dtoriki.BudjetMaster.Identity.Data.Migrations` и размещает историю миграций в схеме `identity`.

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
| Состав данных | Любая операция | Бизнес-данные приложения в контексте не хранятся |

---

## Сценарии использования

Регистрация в приложении:

```csharp
builder.Services.AddBudjetMasterIdentityData(builder.Configuration);
```

Секция конфигурации:

```json
{
  "BudjetMasterDb": {
    "UseSSL": false,
    "ConnectionString": "Host=localhost;Port=5432;Database=budjet_master;Username=postgres;Password=postgres"
  }
}
```

Создание миграции:

```bash
pwsh ./run-migrationhelp.ps1
```

В меню выбирается пункт «Создать миграцию», затем контекст `BudjetMasterIdentityContext`.

Перенос данных из базы с прежним именем `budjetmaster_identity`. Команды выполняются при остановленном
приложении и до его первого запуска с новыми настройками, пока базы `budjet_master` ещё нет:

```sql
-- Подключение к базе postgres
ALTER DATABASE budjetmaster_identity RENAME TO budjet_master;

-- Подключение к базе budjet_master
CREATE SCHEMA identity;
ALTER TABLE public."__EFMigrationsHistory" SET SCHEMA identity;
```

Остальные таблицы перенесёт миграция `MoveToIdentitySchema`.

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| Конфигурация равна `null` | `AddBudjetMasterIdentityData` | `ArgumentNullException` |
| Секция конфигурации отсутствует | `AddBudjetMasterIdentityData` | `InvalidOperationException` |
| Включён SSL, колбэк валидации не передан | `AddBudjetMasterIdentityData` | `ArgumentNullException` |
| Параметры контекста равны `null` | Конструктор `BudjetMasterIdentityContext` | `ArgumentNullException` |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| СУБД | Только PostgreSQL: модель использует частичные индексы с фильтрами |
| Единая схема | Таблицы Identity и OpenIddict живут в одной схеме; разделение потребует второго контекста |
| Перенос данных | База с прежним именем `budjetmaster_identity` автоматически не переносится |
| Мягкое удаление | Применяется к сущностям Identity, но не к сущностям OpenIddict |
| Design-time | Строка подключения design-time фабрики фиктивна и не пригодна для применения миграций |

---

## Покрытие тестами

Отдельный тестовый проект не создан: унаследованная логика покрыта проектом `Dtoriki.Identity.Data.Tests`.
Размещение таблиц и истории миграций в схеме `identity` проверяют тесты `BudjetMasterIdentityContextTests`.
Имя секции `BudjetMasterDb` проверяют тесты `BudjetMasterIdentityDependencyInjectionTests`.

---

## Рекомендации по использованию

- Размещать бизнес-данные в той же базе `budjet_master`, но в других схемах и через отдельный контекст.
- Применять миграции отдельным шагом развёртывания, а не при старте приложения в рабочей среде.
- При добавлении новых сущностей проверять, что вызов регистрации OpenIddict остаётся последним в `OnModelCreating`.

---

*© Dtoriki.BudjetMaster — 2026.*
