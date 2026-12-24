# Dtoriki.BudjetMaster

Приложение для учёта бюджета: транзакции, расчётные периоды, ежедневные лимиты, аналитика отклонений.

**Платформа:** .NET 10 · Blazor WebAssembly · ASP.NET Core · PostgreSQL

---

## Содержание

- [Что делает приложение](#что-делает-приложение)
- [Стек технологий](#стек-технологий)
- [Структура репозитория](#структура-репозитория)
- [Документация](#документация)
- [Запуск](#запуск)

---

## Что делает приложение

- Хранит транзакции из нескольких источников: ручной ввод, импорт из файла, импорт через API.
- Ведёт расчётные периоды с бюджетным лимитом и ежедневным пересчётом остатков.
- Показывает отклонение фактических трат от медианы за период.
- Разбивает траты на настраиваемые зоны (число зон, названия и пороги — произвольные).
- Поддерживает несколько счетов.

---

## Стек технологий

| Слой | Технология |
|------|-----------|
| Веб-клиент | Blazor WebAssembly (.NET 10) |
| API | ASP.NET Core 10 |
| Авторизация | ASP.NET Core Identity + OpenIddict 7.x |
| Интерфейс входа | Blazor Server + MudBlazor 9.x |
| База данных | PostgreSQL 16 |
| ORM | Entity Framework Core 10 |
| Тесты | xUnit v3, Moq |

---

## Структура репозитория

```
Dtoriki.BudjetMaster/
├── src/
│   ├── libs/
│   │   ├── Dtoriki.Data.Core/                          — базовые EF Core абстракции
│   │   ├── Dtoriki.Data.Npgsql/                        — настройка EF Core под PostgreSQL
│   │   ├── Dtoriki.Extensions.Assembly/                — чтение встроенных ресурсов
│   │   ├── Dtoriki.Hosting/                            — контракты хоста и резолверов миграций
│   │   ├── Dtoriki.Identity.HostDefault/               — основной и резервный хосты
│   │   ├── Dtoriki.Identity.Data/                      — сущности и контексты Identity
│   │   ├── Dtoriki.Identity.Services/                  — регистрация и вход по одноразовому токену
│   │   ├── Dtoriki.OpenIddict.Data/                    — сущности OpenIddict
│   │   ├── Dtoriki.Mud.Authentication/                 — форма входа на MudBlazor
│   │   ├── Dtoriki.BudjetMaster.DataProtection.Data/   — ключи Data Protection в базе
│   │   ├── Dtoriki.BudjetMaster.DataProtection.Data.Migrations/
│   │   ├── Dtoriki.BudjetMaster.Identity.Data/         — контекст Identity + OpenIddict
│   │   └── Dtoriki.BudjetMaster.Identity.Data.Migrations/
│   └── apps/
│       ├── Dtoriki.BudjetMaster.Auth/                  — сервер авторизации (OpenIddict)
│       ├── Dtoriki.BudjetMaster.Api/                   — REST API (планируется)
│       └── Dtoriki.BudjetMaster.Web/                   — Blazor WebAssembly (планируется)
├── tests/
├── tools/
│   ├── MigrationHelp/                                  — утилита создания миграций
│   ├── MigrationHelp.Design/                           — design-time фабрики контекстов
│   └── MigrationHelp.Common/
├── docs/
│   ├── architecture/auth-server.md
│   └── src/README.md
├── Directory.Build.props
├── Directory.Packages.props
├── Dtoriki.BudjetMaster.slnx
└── README.md
```

---

## Документация

- [Архитектура сервера авторизации](./docs/architecture/auth-server.md)

---

## Запуск

Предварительные требования: .NET 10 SDK, PostgreSQL 16.

Сборка решения:

```bash
dotnet build Dtoriki.BudjetMaster.slnx
```

Запуск тестов:

```bash
dotnet test Dtoriki.BudjetMaster.slnx
```

Создание миграции для контекста Identity:

```bash
pwsh ./run-migrationhelp.ps1
```

Утилита предложит выбрать операцию и контекст. Перед генерацией она требует чистого рабочего
каталога: незафиксированные изменения нужно закоммитить или убрать в стеш.

Запуск сервера авторизации:

```bash
dotnet run --project src/apps/Dtoriki.BudjetMaster.Auth
```

В среде разработки миграции применяются автоматически, а клиенты и области регистрируются
из секции конфигурации `AuthServer`.

---

*© Dtoriki.BudjetMaster — 2026.*
