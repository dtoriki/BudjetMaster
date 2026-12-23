# Dtoriki.Data.Npgsql

**Целевая платформа:** [.NET 10](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-10)

**Зависимости:**

- [Npgsql.EntityFrameworkCore.PostgreSQL](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL)
- [Microsoft.EntityFrameworkCore](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore)
- [Microsoft.Extensions.Configuration.Binder](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Binder)
- [Dtoriki.Data.Core](../../Dtoriki.Data.Core/docs/README.md)

[← Назад к обзору кодовой базы](../../../../docs/src/README.md)

---

## Содержание

- [Назначение](#назначение)
- [Краткий обзор](#краткий-обзор)
- [Публичный API](#публичный-api)
- [Инварианты и правила](#инварианты-и-правила)
- [Сценарии использования](#сценарии-использования)
- [Обработка ошибок](#обработка-ошибок)
- [Ограничения и допущения](#ограничения-и-допущения)
- [Покрытие тестами](#покрытие-тестами)
- [Рекомендации по использованию](#рекомендации-по-использованию)

---

## Назначение

- Настраивает контексты Entity Framework Core на работу с PostgreSQL через провайдер Npgsql.
- Привязывает параметры подключения из конфигурации к типизированным опциям.
- Задаёт сборку миграций для контекста без дублирования строкового литерала по коду.
- Подключает проверку SSL-сертификата сервера, не привязываясь к конкретному облачному провайдеру.

---

## Краткий обзор

Библиотека предоставляет три уровня настройки, каждый из которых можно использовать самостоятельно:
настройка провайдера Npgsql, настройка `DbContextOptionsBuilder` и регистрация контекста в DI-контейнере.

Валидация SSL-сертификата вынесена в параметр: вызывающая сторона передаёт
`RemoteCertificateValidationCallback`, поэтому библиотека не зависит от набора корневых сертификатов
конкретного хостинг-провайдера.

---

## Публичный API

Классы:

- `PostgresContextOptions` — параметры подключения (хост, порт, база, учётные данные, SSL, пулинг, таймауты), собирающие строку подключения динамически. Реализует `IEfContextConnectionString`.

- `DependencyInjection` — статический класс методов расширения для настройки и регистрации контекстов.
  Исключения: `ArgumentNullException`, `ArgumentException`, `InvalidOperationException`.

### Методы расширения

#### ConfigureNpgsqlDbContextOptionsBuilder(NpgsqlDbContextOptionsBuilder)

Задаёт сборку миграций, схему таблицы истории миграций и настраивает проверку SSL-сертификата на уровне провайдера Npgsql.

**Вход / ранние выходы:** при выключенном `UseSSL` настройка сертификата пропускается.

**Исключения:**

- `ArgumentNullException` — если опции подключения равны `null` либо включён `UseSSL`, а колбэк валидации не передан.

#### ConfigureNpgsqlDbContextOptionsBuilder(DbContextOptionsBuilder)

Настраивает построитель параметров контекста на использование PostgreSQL.

**Вход / ранние выходы:** пустая строка подключения приводит к отказу до обращения к провайдеру.

**Пример:**

```csharp
builder.ConfigureNpgsqlDbContextOptionsBuilder(connectionStringOptions, callback, "MyApp.Migrations");
```

**Исключения:**

- `ArgumentNullException` — если опции подключения равны `null` либо включён `UseSSL`, а колбэк валидации не передан.
- `ArgumentException` — если строка подключения пуста или состоит из пробелов.

#### AddNpgsqlConnectionStringOptions(IServiceCollection)

Привязывает секцию конфигурации к опциям подключения и регистрирует их как singleton.

**Исключения:**

- `ArgumentNullException` — если конфигурация равна `null`.
- `InvalidOperationException` — если запрошенная секция отсутствует.

#### TryConfigureNpgsqlContext(IServiceCollection)

Регистрирует контекст с провайдером Npgsql. Повторная регистрация уже зарегистрированного контекста не выполняется.

**Исключения:**

- `ArgumentNullException` — если конфигурация равна `null` либо включён `UseSSL`, а колбэк валидации не передан.
- `InvalidOperationException` — если секция конфигурации отсутствует либо у контекста нет подходящего публичного конструктора.

---

## Инварианты и правила

| Область | Условие | Гарантия |
|---------|---------|----------|
| SSL | `UseSSL` == `true` | Колбэк валидации сертификата обязателен, иначе отказ до подключения |
| SSL | `UseSSL` == `false` | Настройка проверки сертификата не применяется |
| Сборка миграций | Имя пустое или состоит из пробелов | Сборка миграций не переопределяется |
| История миграций | `migrationsHistorySchema` пустая или состоит из пробелов | Используется схема по умолчанию |
| Повторная регистрация | Контекст уже зарегистрирован | Коллекция сервисов возвращается без изменений |
| Строка подключения | Пустая или пробельная | Отказ на этапе настройки построителя |

---

## Сценарии использования

Минимальный сценарий — подключение без SSL:

```csharp
builder.Services.TryConfigureNpgsqlContext<MyContext, PostgresContextOptions>(
    builder.Configuration,
    configSection: "MyDbConnection");
```

Расширенный сценарий — подключение с проверкой сертификата и явной сборкой миграций:

```csharp
RemoteCertificateValidationCallback callback = (sender, certificate, chain, errors) => errors == SslPolicyErrors.None;

builder.Services.TryConfigureNpgsqlContext<MyContext, MyDbConnection>(
    builder.Configuration,
    configSection: null,
    remoteCertificateValidationCallback: callback,
    migrationAssembly: "MyApp.Migrations");
```

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| Опции подключения равны `null` | Все методы настройки | `ArgumentNullException` |
| Включён SSL, колбэк не передан | Оба `ConfigureNpgsqlDbContextOptionsBuilder` | `ArgumentNullException` |
| Пустая строка подключения | `ConfigureNpgsqlDbContextOptionsBuilder(DbContextOptionsBuilder)` | `ArgumentException` |
| Секция конфигурации отсутствует | `AddNpgsqlConnectionStringOptions` | `InvalidOperationException` |
| У контекста нет подходящего конструктора | `TryConfigureNpgsqlContext` | `InvalidOperationException` |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| Провайдер | Поддерживается только PostgreSQL через Npgsql |
| Корневые сертификаты | Библиотека их не загружает — источник определяет вызывающая сторона |
| Диагностика | Детализированные ошибки и логирование чувствительных данных включаются флагом `EnableSensitiveDataLogging` в конфигурации |
| Расхождение модели и миграций | `PendingModelChangesWarning` понижено до журналирования и не прерывает выполнение |
| Пулинг контекстов | `AddDbContextPool` не используется |

---

## Покрытие тестами

Отдельный тестовый проект не создан: логика библиотеки состоит из конфигурационных вызовов EF Core
и проверяется косвенно через интеграционные сценарии проектов-потребителей.

---

## Рекомендации по использованию

- Хранить строку подключения в пользовательских секретах или переменных окружения, а не в `appsettings.json`.
- Наследовать `PostgresContextOptions` для каждой базы данных: имя типа задаёт имя секции конфигурации.
- Включать `UseSSL` в любой среде, где база данных доступна за пределами локальной машины.
- Указывать имя сборки миграций явно, а не полагаться на сборку контекста.

---

*© Dtoriki.BudjetMaster — 2026.*
