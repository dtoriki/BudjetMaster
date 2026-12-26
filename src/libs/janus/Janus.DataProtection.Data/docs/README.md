# Janus.DataProtection.Data

**Целевая платформа:** .NET 11

**Зависимости:**

- [Microsoft.AspNetCore.DataProtection.EntityFrameworkCore](https://www.nuget.org/packages/Microsoft.AspNetCore.DataProtection.EntityFrameworkCore)
- [Microsoft.EntityFrameworkCore](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore)
- [Dtoriki.Data.Core](../../../core/Dtoriki.Data.Core/docs/README.md)
- [Dtoriki.Data.Npgsql](../../../core/Dtoriki.Data.Npgsql/docs/README.md)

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

- Хранит ключи ASP.NET Core Data Protection в базе `janus`, в схеме `data_protection`.
- Делает защищённые данные (куки входа, antiforgery-токены) независимыми от машины, папки запуска и профиля пользователя.
- Задаёт имя сборки миграций и схему истории миграций контекста ключей.

---

## Публичный API

Классы:

- `JanusDataProtectionContext` — контекст с таблицей `data_protection_keys` в схеме `data_protection` (константа `SCHEMA_NAME`).
  Исключения: `ArgumentNullException`, `ObjectDisposedException`, `DbUpdateException`, `DbUpdateConcurrencyException`, `OperationCanceledException`, `InvalidOperationException`.

- `JanusDataProtectionDbConnection` — параметры подключения. Имя секции конфигурации по умолчанию — `JanusDb` (константа `SECTION_NAME`).

- `JanusDataProtectionDefaults` — имя приложения Data Protection, общее для приложений Janus (константа `APPLICATION_NAME`).

- `DataProtectionKeyConfiguration` — имена таблицы и колонок ключа в стиле lower_snake_case.
  Исключения: `ArgumentNullException`.

- `DependencyInjection` — метод расширения регистрации хранилища ключей.
  Исключения: `ArgumentNullException`, `ArgumentException`, `InvalidOperationException`.

### Методы

#### AddJanusDataProtection(IConfiguration, string, string?, RemoteCertificateValidationCallback?)

Регистрирует контекст, назначает его хранилищем ключей и задаёт имя приложения. Возвращает `IDataProtectionBuilder`,
через который подключается шифрование ключей.

**Исключения:**

- `ArgumentNullException` — если конфигурация или имя приложения равны `null`; при создании контекста — если включён SSL, а колбэк валидации не передан.
- `ArgumentException` — если имя приложения пусто или состоит из пробелов.
- `InvalidOperationException` — если секция конфигурации отсутствует.

---

## Инварианты и правила

| Область | Условие | Гарантия |
|---------|---------|----------|
| Схема | Таблица ключей и `__EFMigrationsHistory` | Размещаются в схеме `data_protection` |
| Изоляция | Разные имена приложений | Данные одного приложения не читаются другим |
| Журнал | `EnableSensitiveDataLogging` включён | Значения ключей в журнал SQL-команд не попадают |
| Порядок запуска | Старт хоста | Схема должна быть создана до запуска хоста |

---

## Сценарии использования

Регистрация в приложении:

```csharp
services.AddJanusDataProtection(configuration, JanusDataProtectionDefaults.APPLICATION_NAME);
```

Регистрация с шифрованием ключей сертификатом:

```csharp
services
    .AddJanusDataProtection(configuration, JanusDataProtectionDefaults.APPLICATION_NAME)
    .ProtectKeysWithCertificate(certificate);
```

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| Конфигурация равна `null` | `AddJanusDataProtection` | `ArgumentNullException` |
| Имя приложения пусто | `AddJanusDataProtection` | `ArgumentException` |
| Секция конфигурации отсутствует | `AddJanusDataProtection` | `InvalidOperationException` |
| Параметры контекста равны `null` | Конструктор `JanusDataProtectionContext` | `ArgumentNullException` |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| Шифрование ключей | Без `ProtectKeysWith…` ключи лежат в базе в открытом виде |
| СУБД | Только PostgreSQL |
| Смена имени приложения | Делает ранее выданные куки и токены нечитаемыми |

---

## Покрытие тестами

Схему, историю миграций, выбор хранилища, имя приложения и отключение вывода ключей в журнал
проверяют тесты `JanusDataProtectionTests`.

---

## Рекомендации по использованию

- Включить шифрование ключей сертификатом до развёртывания в рабочей среде.
- Ограничить доступ к схеме `data_protection` отдельной ролью базы данных.
- Не менять имя приложения после развёртывания.

---

*© Janus — 2026.*
