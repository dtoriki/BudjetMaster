# Документация кодовой базы — Dtoriki.BudjetMaster

**Платформа:** .NET 10

[← Назад к README](../../README.md)

---

## Содержание

- [Структура кодовой базы](#структура-кодовой-базы)
- [Библиотеки](#библиотеки)
- [Приложения](#приложения)
- [Инструменты](#инструменты)

---

## Структура кодовой базы

```
src/
├── libs/
│   ├── Dtoriki.Data.Core/                          # Ядро работы с данными (EF Core, сущности, контекст)
│   ├── Dtoriki.Data.Npgsql/                        # Настройка EF Core под PostgreSQL
│   ├── Dtoriki.Extensions.Assembly/                # Чтение встроенных ресурсов сборки
│   ├── Dtoriki.Hosting/                            # Контракты построения и запуска хоста
│   ├── Dtoriki.Identity.HostDefault/               # Реализации хост-билдера и хост-раннера
│   ├── Dtoriki.Identity.Data/                      # Слой данных Identity: сущности, контексты, конфигурации
│   ├── Dtoriki.Identity.Services/                  # Регистрация пользователей и вход по одноразовому токену
│   ├── Dtoriki.OpenIddict.Data/                    # Сущности OpenIddict с аудитом и snake_case-схемой
│   ├── Dtoriki.Mud.Authentication/                 # Форма входа на MudBlazor и выдача куки
│   ├── Dtoriki.BudjetMaster.DataProtection.Data/   # Хранение ключей Data Protection в базе
│   ├── Dtoriki.BudjetMaster.DataProtection.Data.Migrations/  # Миграции контекста ключей
│   ├── Dtoriki.BudjetMaster.Identity.Data/         # Контекст Identity и OpenIddict для BudjetMaster
│   └── Dtoriki.BudjetMaster.Identity.Data.Migrations/  # Миграции контекста Identity
└── apps/
    └── Dtoriki.BudjetMaster.Auth/                  # Сервер авторизации (OpenID Connect)
```

---

## Библиотеки

- `Dtoriki.Data.Core` — ядро доступа к данным: контекст, сущности, EF-конфигурации, расширения. [Документация](../../src/libs/Dtoriki.Data.Core/docs/README.md)

- `Dtoriki.Data.Npgsql` — настройка контекстов EF Core под PostgreSQL: строки подключения, сборка миграций, проверка SSL-сертификата. [Документация](../../src/libs/Dtoriki.Data.Npgsql/docs/README.md)

- `Dtoriki.Identity.Data` — сущности и контексты ASP.NET Core Identity с аудитом времени и мягким удалением. [Документация](../../src/libs/Dtoriki.Identity.Data/docs/README.md)

- `Dtoriki.Identity.Services` — регистрация и удаление пользователей, проверка учётных данных и выдача одноразового токена входа. [Документация](../../src/libs/Dtoriki.Identity.Services/docs/README.md)

- `Dtoriki.Extensions.Assembly` — чтение встроенных ресурсов сборки: файлов конфигурации и корневых сертификатов.

- `Dtoriki.Hosting` — контракты построения и запуска хоста, а также резолверов миграций схемы и данных.

- `Dtoriki.Identity.HostDefault` — построитель хоста с конфигурацией из встроенных ресурсов и раннер, применяющий миграции до старта. Содержит резервный хост, отвечающий 503 при сбое запуска.

- `Dtoriki.OpenIddict.Data` — сущности OpenIddict с аудитом времени и схемой в стиле lower_snake_case. [Документация](../../src/libs/Dtoriki.OpenIddict.Data/docs/README.md)

- `Dtoriki.Mud.Authentication` — форма входа на MudBlazor и страница обмена одноразового токена на аутентификационную куку.

- `Dtoriki.BudjetMaster.DataProtection.Data` — хранение ключей ASP.NET Core Data Protection в базе `budjet_master`, в схеме `data_protection`. [Документация](../../src/libs/Dtoriki.BudjetMaster.DataProtection.Data/docs/README.md)

- `Dtoriki.BudjetMaster.DataProtection.Data.Migrations` — сборка миграций контекста ключей. Содержит только сгенерированный код EF Core.

- `Dtoriki.BudjetMaster.Identity.Data` — контекст сервера авторизации, объединяющий таблицы Identity и OpenIddict. [Документация](../../src/libs/Dtoriki.BudjetMaster.Identity.Data/docs/README.md)

- `Dtoriki.BudjetMaster.Identity.Data.Migrations` — сборка миграций контекста сервера авторизации. Содержит только сгенерированный код EF Core.

---

## Приложения

- `Dtoriki.BudjetMaster.Auth` — сервер авторизации OpenID Connect на OpenIddict. [Архитектура](../architecture/auth-server.md)

---

## Инструменты

- `MigrationHelp` — интерактивная утилита создания снепшотов и миграций. Обнаруживает все реализации `IDesignTimeDbContextFactory<>` в проекте `MigrationHelp.Design` и определяет сборку миграций по атрибуту `DbMigrationContextInfo`.

- `MigrationHelp.Design` — design-time фабрики контекстов. Добавление нового контекста в утилиту сводится к созданию фабрики с атрибутом `DbMigrationContextInfo` и ссылки на проект.

- `MigrationHelp.Common` — атрибут `DbMigrationContextInfo`, связывающий контекст с именем сборки миграций.

---

*© Dtoriki.BudjetMaster — 2026.*
