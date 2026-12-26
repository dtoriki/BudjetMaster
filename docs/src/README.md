# Документация кодовой базы — Janus Ins & Outs

**Платформа:** .NET 11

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
│   ├── core/                                      # Общие библиотеки, не зависящие от приложения
│   │   ├── Dtoriki.Blazor.Localization/           # Смена языка страниц Blazor без перезагрузки
│   │   ├── Dtoriki.Blazor.Localization.Server/    # Смена языка в приложениях Blazor Server
│   │   ├── Dtoriki.Data.Core/                     # Ядро работы с данными (EF Core, сущности, контекст)
│   │   ├── Dtoriki.Data.Npgsql/                   # Настройка EF Core под PostgreSQL
│   │   ├── Dtoriki.Extensions.Assembly/           # Чтение встроенных ресурсов сборки
│   │   ├── Dtoriki.Hosting/                       # Контракты построения и запуска хоста
│   │   ├── Dtoriki.Identity.HostDefault/          # Реализации хост-билдера и хост-раннера
│   │   ├── Dtoriki.Identity.Data/                 # Слой данных Identity: сущности, контексты, конфигурации
│   │   ├── Dtoriki.Identity.Services/             # Регистрация пользователей и вход по одноразовому токену
│   │   ├── Dtoriki.Mail/                          # Отправка писем по SMTP и контракт очереди
│   │   ├── Dtoriki.OpenIddict.Data/               # Сущности OpenIddict с аудитом и snake_case-схемой
│   │   └── Dtoriki.Mud.Authentication/            # Формы входа и регистрации на MudBlazor и выдача куки
│   └── janus/                                     # Библиотеки приложения
│       ├── Janus.Budget.Contracts/                # Запросы и ответы API бюджета
│       ├── Janus.Budget.Data/                     # Счета и операции в базе
│       ├── Janus.Budget.Data.Migrations/          # Миграции счетов и операций
│       ├── Janus.Budget.Mud/                      # Компоненты главной страницы
│       ├── Janus.DataProtection.Data/             # Хранение ключей Data Protection в базе
│       ├── Janus.DataProtection.Data.Migrations/  # Миграции контекста ключей
│       ├── Janus.Identity.Data/                   # Контекст Identity и OpenIddict для Janus
│       ├── Janus.Identity.Data.Migrations/        # Миграции контекста Identity
│       ├── Janus.Mail.Data/                       # Очередь писем в базе
│       ├── Janus.Mail.Data.Migrations/            # Миграции очереди писем
│       ├── Janus.Mail.Layout/                     # Оформление писем в стиле Janus
│       └── Janus.Mud/                             # Тема MudBlazor, рисунок и каркас страниц входа
└── apps/
    ├── Janus.Auth/                                # Сервер авторизации (OpenID Connect)
    ├── Janus.Api/                                 # API счетов, операций и отчётов
    ├── Janus.Web/                                 # Веб-приложение на Blazor WebAssembly
    ├── Janus.Api.Auth/                            # API управления пользователями
    └── Janus.Mail.Worker/                         # Отправка писем из очереди
```

---

## Библиотеки

- `Dtoriki.Blazor.Localization` — смена языка страниц Blazor без перезагрузки. [Документация](../../src/libs/core/Dtoriki.Blazor.Localization/docs/README.md)

- `Dtoriki.Blazor.Localization.Server` — подключение смены языка к приложениям Blazor Server. [Документация](../../src/libs/core/Dtoriki.Blazor.Localization.Server/docs/README.md)

- `Dtoriki.Data.Core` — ядро доступа к данным: контекст, сущности, EF-конфигурации, расширения. [Документация](../../src/libs/core/Dtoriki.Data.Core/docs/README.md)

- `Dtoriki.Data.Npgsql` — настройка контекстов EF Core под PostgreSQL: строки подключения, сборка миграций, проверка SSL-сертификата. [Документация](../../src/libs/core/Dtoriki.Data.Npgsql/docs/README.md)

- `Dtoriki.Identity.Data` — сущности и контексты ASP.NET Core Identity с аудитом времени и мягким удалением. [Документация](../../src/libs/core/Dtoriki.Identity.Data/docs/README.md)

- `Dtoriki.Identity.Services` — регистрация, удаление и блокировка пользователей, проверка учётных данных, выдача одноразового токена входа, подтверждение адреса и восстановление пароля. [Документация](../../src/libs/core/Dtoriki.Identity.Services/docs/README.md)

- `Dtoriki.Mail` — отправка писем по SMTP и контракт очереди писем. [Документация](../../src/libs/core/Dtoriki.Mail/docs/README.md)

- `Dtoriki.Extensions.Assembly` — чтение встроенных ресурсов сборки: файлов конфигурации и корневых сертификатов.

- `Dtoriki.Hosting` — контракты построения и запуска хоста, а также резолверов миграций схемы и данных.

- `Dtoriki.Identity.HostDefault` — построитель хоста с конфигурацией из встроенных ресурсов и раннер, применяющий миграции до старта. Содержит резервный хост, отвечающий 503 при сбое запуска.

- `Dtoriki.OpenIddict.Data` — сущности OpenIddict с аудитом времени и схемой в стиле lower_snake_case. [Документация](../../src/libs/core/Dtoriki.OpenIddict.Data/docs/README.md)

- `Dtoriki.Mud.Authentication` — формы входа, регистрации, подтверждения адреса и восстановления пароля на MudBlazor и страница обмена одноразового токена на аутентификационную куку.

- `Janus.Budget.Contracts` — запросы и ответы API бюджета и ограничения. [Документация](../../src/libs/janus/Janus.Budget.Contracts/docs/README.md)

- `Janus.Budget.Data` — счета и операции в базе `janus`, в схеме `budget`. [Документация](../../src/libs/janus/Janus.Budget.Data/docs/README.md)

- `Janus.Budget.Data.Migrations` — сборка миграций счетов и операций. Содержит только сгенерированный код EF Core.

- `Janus.Budget.Mud` — компоненты главной страницы: «Поток», «Время», списки и окна. [Документация](../../src/libs/janus/Janus.Budget.Mud/docs/README.md)

- `Janus.DataProtection.Data` — хранение ключей ASP.NET Core Data Protection в базе `janus`, в схеме `data_protection`. [Документация](../../src/libs/janus/Janus.DataProtection.Data/docs/README.md)

- `Janus.DataProtection.Data.Migrations` — сборка миграций контекста ключей. Содержит только сгенерированный код EF Core.

- `Janus.Identity.Data` — контекст сервера авторизации, объединяющий таблицы Identity и OpenIddict. [Документация](../../src/libs/janus/Janus.Identity.Data/docs/README.md)

- `Janus.Identity.Data.Migrations` — сборка миграций контекста сервера авторизации. Содержит только сгенерированный код EF Core.

- `Janus.Mail.Data` — очередь писем в базе `janus`, в схеме `mail`, с зашифрованным содержимым. [Документация](../../src/libs/janus/Janus.Mail.Data/docs/README.md)

- `Janus.Mail.Data.Migrations` — сборка миграций очереди писем. Содержит только сгенерированный код EF Core.

- `Janus.Mail.Layout` — оформление писем в стиле страниц входа Janus. [Документация](../../src/libs/janus/Janus.Mail.Layout/docs/README.md)

- `Janus.Mud` — тема MudBlazor в цветах Janus, переключатели темы и языка, меню профиля, анимированный рисунок и каркас страниц входа и регистрации. [Документация](../../src/libs/janus/Janus.Mud/docs/README.md)

---

## Приложения

- `Janus.Auth` — сервер авторизации OpenID Connect на OpenIddict. [Архитектура](../architecture/auth-server.md)

- `Janus.Api` — API счетов, операций и отчётов. [Описание](../architecture/budget.md#api-бюджета)

- `Janus.Web` — веб-приложение с главной страницей. [Описание](../architecture/budget.md#веб-приложение)

- `Janus.Api.Auth` — API профиля, пользователей и ролей. [Описание](../architecture/auth-server.md#api-управления-пользователями)

- `Janus.Mail.Worker` — отправка писем из очереди с повторами. [Описание](../architecture/auth-server.md#очередь-и-отправка)

---

## Инструменты

- `MigrationHelp` — интерактивная утилита создания снепшотов и миграций. Обнаруживает все реализации `IDesignTimeDbContextFactory<>` в проекте `MigrationHelp.Design` и определяет сборку миграций по атрибуту `DbMigrationContextInfo`.

- `MigrationHelp.Design` — design-time фабрики контекстов. Добавление нового контекста в утилиту сводится к созданию фабрики с атрибутом `DbMigrationContextInfo` и ссылки на проект.

- `MigrationHelp.Common` — атрибут `DbMigrationContextInfo`, связывающий контекст с именем сборки миграций.

---

*© Janus Ins & Outs — 2026.*
