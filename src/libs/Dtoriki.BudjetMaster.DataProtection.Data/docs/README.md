# Dtoriki.BudjetMaster.DataProtection.Data

**Целевая платформа:** .NET 11

**Зависимости:**

- [Microsoft.AspNetCore.DataProtection.EntityFrameworkCore](https://www.nuget.org/packages/Microsoft.AspNetCore.DataProtection.EntityFrameworkCore)
- [Microsoft.EntityFrameworkCore](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore)
- [Dtoriki.Data.Core](../../Dtoriki.Data.Core/docs/README.md)
- [Dtoriki.Data.Npgsql](../../Dtoriki.Data.Npgsql/docs/README.md)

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

- Хранит ключи ASP.NET Core Data Protection в базе `budjet_master`, в схеме `data_protection`.
- Делает защищённые данные (куки входа, antiforgery-токены) независимыми от машины, папки запуска и профиля пользователя.
- Задаёт имя сборки миграций и схему истории миграций контекста ключей.

---

## Публичный API

Классы:

- `BudjetMasterDataProtectionContext` — контекст с таблицей `data_protection_keys` в схеме `data_protection` (константа `SCHEMA_NAME`).
  Исключения: `ArgumentNullException`, `ObjectDisposedException`, `DbUpdateException`, `DbUpdateConcurrencyException`, `OperationCanceledException`, `InvalidOperationException`.

- `BudjetMasterDataProtectionDbConnection` — параметры подключения. Имя секции конфигурации по умолчанию — `BudjetMasterDb` (константа `SECTION_NAME`).

- `DataProtectionKeyConfiguration` — имена таблицы и колонок ключа в стиле lower_snake_case.
  Исключения: `ArgumentNullException`.

- `DependencyInjection` — метод расширения регистрации хранилища ключей.
  Исключения: `ArgumentNullException`, `ArgumentException`, `InvalidOperationException`.

### Методы

#### AddBudjetMasterDataProtection(IConfiguration, string, string?, RemoteCertificateValidationCallback?)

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
services.AddBudjetMasterDataProtection(configuration, "Dtoriki.BudjetMaster.Auth");
```

Регистрация с шифрованием ключей сертификатом:

```csharp
services
    .AddBudjetMasterDataProtection(configuration, "Dtoriki.BudjetMaster.Auth")
    .ProtectKeysWithCertificate(certificate);
```

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| Конфигурация равна `null` | `AddBudjetMasterDataProtection` | `ArgumentNullException` |
| Имя приложения пусто | `AddBudjetMasterDataProtection` | `ArgumentException` |
| Секция конфигурации отсутствует | `AddBudjetMasterDataProtection` | `InvalidOperationException` |
| Параметры контекста равны `null` | Конструктор `BudjetMasterDataProtectionContext` | `ArgumentNullException` |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| Шифрование ключей | Без `ProtectKeysWith…` ключи лежат в базе в открытом виде |
| СУБД | Только PostgreSQL |
| Смена имени приложения | Делает ранее выданные куки и токены нечитаемыми |
| Прежние ключи | Ключи из профиля пользователя в базу не переносятся |

---

## Покрытие тестами

Схему, историю миграций, выбор хранилища, имя приложения и отключение вывода ключей в журнал
проверяют тесты `BudjetMasterDataProtectionTests`.

---

## Рекомендации по использованию

- Включить шифрование ключей сертификатом до развёртывания в рабочей среде.
- Ограничить доступ к схеме `data_protection` отдельной ролью базы данных.
- Не менять имя приложения после развёртывания.

---

*© Dtoriki.BudjetMaster — 2026.*
