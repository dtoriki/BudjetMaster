# Janus Ins & Outs

Приложение для учёта бюджета: транзакции, расчётные периоды, ежедневные лимиты, аналитика отклонений.

**Платформа:** .NET 11 · Blazor WebAssembly · ASP.NET Core · PostgreSQL

---

## Содержание

- [Что делает приложение](#что-делает-приложение)
- [Стек технологий](#стек-технологий)
- [Структура репозитория](#структура-репозитория)
- [Документация](#документация)
- [Запуск](#запуск)

---

## Что делает приложение

- Ведёт счета в рублях, доходы, расходы, переводы между своими счетами и плановые платежи.
- Показывает на главной, откуда пришли и куда ушли деньги («Поток») и как меняется остаток («Время»).

Планируется:

- Импорт транзакций из файла и через API.
- Ведёт расчётные периоды с бюджетным лимитом и ежедневным пересчётом остатков.
- Показывает отклонение фактических трат от медианы за период.
- Разбивает траты на настраиваемые зоны (число зон, названия и пороги — произвольные).

---

## Стек технологий

| Слой | Технология |
|------|-----------|
| Веб-клиент | Blazor WebAssembly (.NET 11) |
| API | ASP.NET Core 11 |
| Авторизация | ASP.NET Core Identity + OpenIddict 7.x |
| Интерфейс входа | Blazor Server + MudBlazor 9.x |
| База данных | PostgreSQL 18 |
| ORM | Entity Framework Core 11 |
| Почта | MailKit; при разработке — Mailpit |
| Тесты | xUnit v3, Moq |

---

## Структура репозитория

```
Janus/
├── src/
│   ├── libs/
│   │   ├── core/                              — общие библиотеки, не зависящие от приложения
│   │   │   ├── Dtoriki.Blazor.Localization/   — смена языка страниц Blazor
│   │   │   ├── Dtoriki.Blazor.Localization.Server/
│   │   │   ├── Dtoriki.Data.Core/             — базовые EF Core абстракции
│   │   │   ├── Dtoriki.Data.Npgsql/           — настройка EF Core под PostgreSQL
│   │   │   ├── Dtoriki.Extensions.Assembly/   — чтение встроенных ресурсов
│   │   │   ├── Dtoriki.Hosting/               — контракты хоста и резолверов миграций
│   │   │   ├── Dtoriki.Identity.HostDefault/  — основной и резервный хосты
│   │   │   ├── Dtoriki.Identity.Data/         — сущности и контексты Identity
│   │   │   ├── Dtoriki.Identity.Services/     — регистрация и вход по одноразовому токену
│   │   │   ├── Dtoriki.Mail/                  — отправка писем по SMTP
│   │   │   ├── Dtoriki.OpenIddict.Data/       — сущности OpenIddict
│   │   │   └── Dtoriki.Mud.Authentication/    — формы входа и регистрации на MudBlazor
│   │   └── janus/                             — библиотеки приложения
│   │       ├── Janus.Budget.Contracts/        — запросы и ответы API бюджета
│   │       ├── Janus.Budget.Data/             — счета и операции в базе
│   │       ├── Janus.Budget.Data.Migrations/
│   │       ├── Janus.Budget.Mud/              — компоненты главной страницы
│   │       ├── Janus.DataProtection.Data/     — ключи Data Protection в базе
│   │       ├── Janus.DataProtection.Data.Migrations/
│   │       ├── Janus.Identity.Data/           — контекст Identity + OpenIddict
│   │       ├── Janus.Identity.Data.Migrations/
│   │       ├── Janus.Mail.Data/               — очередь писем в базе
│   │       ├── Janus.Mail.Data.Migrations/
│   │       ├── Janus.Mail.Layout/             — оформление писем
│   │       └── Janus.Mud/                     — тема, рисунок и каркас страниц входа
│   └── apps/
│       ├── Janus.Auth/                        — сервер авторизации (OpenIddict)
│       ├── Janus.Api.Auth/                    — API управления пользователями
│       ├── Janus.Mail.Worker/                 — отправка писем из очереди
│       ├── Janus.Api/                         — API счетов, операций и отчётов
│       └── Janus.Web/                         — веб-приложение на Blazor WebAssembly
├── tests/
├── tools/
│   ├── MigrationHelp/                         — утилита создания миграций
│   ├── MigrationHelp.Design/                  — design-time фабрики контекстов
│   └── MigrationHelp.Common/
├── docs/
│   ├── architecture/auth-server.md
│   ├── architecture/budget.md
│   └── src/README.md
├── Directory.Build.props
├── Directory.Packages.props
├── Janus.slnx
└── README.md
```

---

## Документация

- [Архитектура сервера авторизации](./docs/architecture/auth-server.md)
- [Бюджет и главная страница](./docs/architecture/budget.md)

---

## Запуск

Предварительные требования: .NET 11 SDK, PostgreSQL 18.

Сборка решения:

```bash
dotnet build Janus.slnx
```

Запуск тестов:

```bash
dotnet test Janus.slnx
```

Создание миграции для контекста Identity:

```bash
pwsh ./run-migrationhelp.ps1
```

Утилита предложит выбрать операцию и контекст. Перед генерацией она требует чистого рабочего
каталога: незафиксированные изменения нужно закоммитить или убрать в стеш.

Запуск сервера авторизации:

```bash
dotnet run --project src/apps/Janus.Auth
```

Запуск всего приложения вместе с базой:

```bash
dotnet run --project src/apps/Janus.AppHost
```

Веб-приложение откроется по адресу `https://localhost:5001`. Для запуска нужен Docker. Письма при таком запуске никуда не уходят: их показывает Mailpit, ссылка на него
есть в панели Aspire. Если сервер авторизации запущен отдельно, письма ждут в базе, пока не запущен
`Janus.Mail.Worker`; тот отправляет их на порт 1025 этого компьютера.

Как завести первого администратора, описано в разделе
[Регистрация и первый администратор](./docs/architecture/auth-server.md#регистрация-и-первый-администратор).

У каждой рабочей копии (`git worktree`) своя база. При первом запуске AppHost в новой копии туда копируется база
основной папки, останавливать её для этого не нужно. Дальше базы независимы. Чтобы скопировать базу ещё раз,
узнайте имя тома, пока AppHost рабочей копии запущен, затем остановите его и удалите том командой `docker volume rm`:

```bash
docker ps --no-trunc --filter name=postgres- --format "{{.Mounts}}"
```

В среде разработки миграции применяются автоматически, а клиенты и области регистрируются
из секции конфигурации `AuthServer`.

---

*© Janus Ins & Outs — 2026.*
