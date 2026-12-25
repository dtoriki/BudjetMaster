# Архитектура сервера авторизации — Janus Ins & Outs

**Платформа:** .NET 11 · ASP.NET Core Identity · OpenIddict 7.x · PostgreSQL

[← Назад к README](../../README.md)

---

## Содержание

- [Мотивация и цели](#мотивация-и-цели)
- [Стек технологий](#стек-технологий)
- [Обзор системы](#обзор-системы)
- [Компоненты auth-сервера](#компоненты-auth-сервера)
- [OAuth 2.0 / OIDC потоки](#oauth-20--oidc-потоки)
  - [Authorization Code + PKCE](#authorization-code--pkce)
  - [Refresh Token](#refresh-token)
- [Жизненный цикл токенов](#жизненный-цикл-токенов)
- [Структура проекта](#структура-проекта)
- [Схема базы данных](#схема-базы-данных)
- [Регистрация и первый администратор](#регистрация-и-первый-администратор)
- [API управления пользователями](#api-управления-пользователями)
- [Интеграция с API](#интеграция-с-api)
- [Конфигурация клиентов](#конфигурация-клиентов)
- [Ограничения и допущения](#ограничения-и-допущения)

---

## Мотивация и цели

Основной клиент Janus — Blazor WebAssembly. В будущем возможно подключение .NET MAUI
и сторонних интеграций. Все клиенты должны проходить аутентификацию через единую точку входа
без дублирования логики авторизации в каждом сервисе.

Цели auth-сервера:

- Единая точка выдачи токенов для всех клиентов (Blazor WASM, CLI, в будущем MAUI).
- Поддержка стандартных протоколов OAuth 2.0 + OpenID Connect поверх HTTP.
- Управление пользователями через ASP.NET Core Identity.
- Масштабируемость: добавление нового клиента — только регистрация нового `client_id`.

---

## Стек технологий

| Компонент | Технология | Назначение |
|-----------|-----------|------------|
| Веб-клиент | Blazor WebAssembly (.NET 11) | Основной клиент |
| Фреймворк auth-сервера | ASP.NET Core 11 | Хост сервера авторизации |
| Управление пользователями | ASP.NET Core Identity | Хранение, хэши паролей, роли |
| OAuth 2.0 / OIDC сервер | OpenIddict 7.x | Выдача и валидация токенов |
| OIDC-клиент (WASM) | `Microsoft.AspNetCore.Components.WebAssembly.Authentication` | PKCE, хранение токенов |
| Хранилище | PostgreSQL + EF Core 11 | Пользователи, приложения, токены |
| Интерфейс входа | Blazor Server + MudBlazor 9.x | Форма входа сервера авторизации |
| Токены | JWT (access) + opaque (refresh) | Стандартные форматы |

---

## Обзор системы

Auth-сервер — отдельное ASP.NET Core-приложение. API-сервер и клиенты с ним не связаны
напрямую: они общаются только через стандартные OIDC-эндпоинты.

```mermaid
graph TD
    subgraph Clients["Клиенты"]
        WASM["Blazor WebAssembly<br/>(основной клиент)"]
        CLI["CLI / скрипты<br/>(Client Credentials)"]
        MAUI["MAUI<br/>(будущее, опционально)"]
    end

    subgraph AuthServer["Janus.Auth<br/>(отдельное приложение)"]
        OIDC["OIDC Endpoints<br/>/connect/token<br/>/connect/authorize<br/>/connect/userinfo<br/>/.well-known/openid-configuration"]
        ID["ASP.NET Core Identity<br/>UserManager · SignInManager"]
        OID["OpenIddict<br/>Authorization · Token · Introspection"]
        AUTHDB[("PostgreSQL<br/>Users · Roles<br/>Applications · Tokens")]
    end

    subgraph API["Janus.Api<br/>(отдельное приложение)"]
        MW["JWT Bearer Middleware"]
        CTRL["Controllers / Endpoints"]
    end

    WASM -->|"Authorization Code + PKCE"| OIDC
    CLI  -->|"Client Credentials"| OIDC
    MAUI -.->|"Authorization Code + PKCE<br/>(будущее)"| OIDC

    OIDC --> ID
    OIDC --> OID
    OID  --> AUTHDB
    ID   --> AUTHDB

    WASM -->|"Bearer access_token"| MW
    MW   -->|"Валидация JWT"| OIDC
    MW   --> CTRL

    style AuthServer fill:#dbeafe,stroke:#3b82f6
    style API fill:#dcfce7,stroke:#22c55e
    style Clients fill:#fce7f3,stroke:#ec4899
    style MAUI fill:#f3f4f6,stroke:#9ca3af,stroke-dasharray:5 5
```

---

## Компоненты auth-сервера

```mermaid
graph TD
    subgraph AuthApp["Janus.Auth"]
        direction TB

        subgraph Endpoints["OIDC Endpoints (OpenIddict)"]
            EP_TOKEN["/connect/token<br/>выдача access/refresh токенов"]
            EP_AUTH["/connect/authorize<br/>старт Authorization Code flow"]
            EP_INFO["/connect/userinfo<br/>данные пользователя по токену"]
            EP_META["/.well-known/openid-configuration<br/>метаданные сервера"]
            EP_REVOKE["/connect/logout<br/>отзыв сессии"]
        end

        subgraph Identity["ASP.NET Core Identity"]
            UM["UserManager<br/>CRUD пользователей"]
            SM["SignInManager<br/>проверка пароля · 2FA"]
            RM["RoleManager<br/>роли и claims"]
        end

        subgraph OpenIddict["OpenIddict Core"]
            AM["ApplicationManager<br/>реестр клиентов"]
            TM["TokenManager<br/>выдача · отзыв токенов"]
            AuthM["AuthorizationManager<br/>сессии авторизации"]
        end

        subgraph Store["EF Core Store"]
            CTX["AuthDbContext"]
            T_USR["AspNetUsers"]
            T_APP["OpenIddictApplications"]
            T_TOK["OpenIddictTokens"]
            T_AUTH["OpenIddictAuthorizations"]
            T_SCP["OpenIddictScopes"]
        end

        EP_TOKEN --> SM
        EP_AUTH  --> SM
        EP_INFO  --> UM
        SM       --> UM
        UM       --> CTX
        AM       --> CTX
        TM       --> CTX
        AuthM    --> CTX
        CTX      --> T_USR & T_APP & T_TOK & T_AUTH & T_SCP
    end

    style Identity fill:#fef9c3,stroke:#eab308
    style OpenIddict fill:#dbeafe,stroke:#3b82f6
    style Store fill:#f3f4f6,stroke:#9ca3af
```

---

## OAuth 2.0 / OIDC потоки

### Authorization Code + PKCE

Blazor WASM — публичный клиент. `client_secret` отсутствует, PKCE обязателен.
Библиотека `Microsoft.AspNetCore.Components.WebAssembly.Authentication` генерирует `code_verifier`
и управляет редиректами автоматически.

```mermaid
sequenceDiagram
    actor User as Пользователь
    participant App as Blazor WASM
    participant Auth as Auth Server
    participant Api as Janus API

    Note over App: Генерирует code_verifier (случайная строка)<br/>code_challenge = BASE64URL(SHA256(code_verifier))

    App->>Auth: GET /connect/authorize<br/>?response_type=code<br/>&client_id=janus-web<br/>&redirect_uri=https://app.janus.local/authentication/login-callback<br/>&scope=openid profile budget-api<br/>&code_challenge=...&code_challenge_method=S256

    Auth->>User: Показать форму входа
    User->>Auth: Ввести логин / пароль

    Auth-->>App: Redirect → /authentication/login-callback<br/>?code=AUTH_CODE

    App->>Auth: POST /connect/token<br/>grant_type=authorization_code<br/>&code=AUTH_CODE<br/>&code_verifier=CODE_VERIFIER<br/>&redirect_uri=https://app.janus.local/authentication/login-callback

    Note over Auth: Проверяет code_verifier против code_challenge<br/>Выдаёт токены

    Auth-->>App: { access_token, refresh_token,<br/>id_token, expires_in }

    Note over App: Токены хранятся в памяти браузера<br/>(управляется фреймворком, не localStorage)

    App->>Api: GET /api/transactions<br/>Authorization: Bearer access_token

    Api-->>App: 200 OK · данные
```

---

### Refresh Token

Когда `access_token` истёк, фреймворк Blazor WASM обменивает `refresh_token` автоматически,
прозрачно для компонентов. При обновлении страницы пользователь проходит повторную аутентификацию
(токены не сохраняются между сессиями браузера).

```mermaid
sequenceDiagram
    participant App as Blazor WASM
    participant Auth as Auth Server
    participant Api as Janus API

    App->>Api: GET /api/transactions<br/>Authorization: Bearer EXPIRED_TOKEN
    Api-->>App: 401 Unauthorized

    Note over App: WebAssembly.Authentication перехватывает 401<br/>и инициирует обновление токена

    App->>Auth: POST /connect/token<br/>grant_type=refresh_token<br/>&refresh_token=STORED_REFRESH_TOKEN<br/>&client_id=janus-web

    Auth-->>App: { access_token (новый),<br/>refresh_token (ротация),<br/>expires_in }

    App->>Api: GET /api/transactions<br/>Authorization: Bearer NEW_ACCESS_TOKEN
    Api-->>App: 200 OK · данные
```

---

## Жизненный цикл токенов

```mermaid
stateDiagram-v2
    [*] --> Issued : POST /connect/token

    Issued --> Valid : expires_in > 0
    Valid --> Expired : время истекло

    Expired --> Refreshed : обмен refresh_token
    Refreshed --> Valid : новый access_token

    Valid --> Revoked : POST /connect/logout
    Expired --> Revoked : refresh_token отозван
    Refreshed --> Revoked : пользователь вышел со всех устройств

    Revoked --> [*]

    note right of Valid
        access_token TTL: 1 час
        refresh_token TTL: 30 дней
        Ротация: refresh_token обновляется
        при каждом использовании
    end note
```

---

## Структура проекта

```
src/
├── libs/
│   ├── core/                                       ← общие библиотеки, не зависящие от приложения
│   │   ├── Dtoriki.Data.Core/                      ← базовые абстракции EF Core
│   │   ├── Dtoriki.Data.Npgsql/                    ← настройка EF Core под PostgreSQL
│   │   ├── Dtoriki.Extensions.Assembly/            ← чтение встроенных ресурсов сборки
│   │   ├── Dtoriki.Hosting/                        ← контракты хост-билдера, раннера и резолверов
│   │   ├── Dtoriki.Identity.HostDefault/           ← основной и резервный хосты
│   │   ├── Dtoriki.Identity.Data/                  ← generic-слой Identity
│   │   ├── Dtoriki.Identity.Services/              ← регистрация и вход по одноразовому токену
│   │   ├── Dtoriki.OpenIddict.Data/                ← сущности OpenIddict (snake_case, аудит)
│   │   └── Dtoriki.Mud.Authentication/             ← форма входа на MudBlazor
│   └── janus/                                      ← библиотеки приложения
│       ├── Janus.DataProtection.Data/              ← хранение ключей Data Protection
│       ├── Janus.DataProtection.Data.Migrations/   ← миграции контекста ключей
│       ├── Janus.Identity.Data/                    ← контекст Identity + OpenIddict
│       ├── Janus.Identity.Data.Migrations/         ← миграции контекста
│       └── Janus.Mud/                              ← тема, рисунок и каркас страниц входа
│
└── apps/
    ├── Janus.Auth/                                 ← Auth Server
    │   ├── Program.cs                              ← точка входа: хост-билдер и хост-раннер
    │   ├── AppStartup.cs                           ← регистрация служб и конвейер запросов
    │   ├── SchemaMigrationResolver.cs              ← применение миграций схемы
    │   ├── DataFixMigrationResolver.cs             ← регистрация клиентов, областей и первого администратора
    │   ├── Controllers/AuthorizationController.cs  ← эндпоинты /connect/*
    │   ├── Pages/Login.razor                       ← форма входа на MudBlazor
    │   ├── Pages/Register.razor                    ← форма регистрации
    │   ├── Seed/                                   ← заполнение начальных данных
    │   ├── appsettings.json                        ← общая часть конфигурации
    │   ├── appsettings.Development.json            ← локальная база и подробная диагностика
    │   ├── appsettings.Staging.json                ← стенд
    │   └── appsettings.Production.json             ← рабочая среда
    └── Janus.Api.Auth/                             ← API управления пользователями
        ├── AppStartup.cs                           ← проверка токенов, политики доступа и CORS
        ├── Authorization/                          ← проверка области, блокировки и роли
        └── Controllers/                            ← профиль, пользователи и роли
```

### Запуск и конфигурация

Файлы `appsettings*.json` встроены в сборку как ресурсы и читаются потоком, поэтому набор
настроек не зависит от рабочего каталога процесса. Источники применяются в порядке возрастания
приоритета: общий файл, файл окружения, переменные окружения, аргументы командной строки.

Общий файл содержит только значения, одинаковые во всех средах: размеры пула, таймауты,
время жизни токенов. Хосты, учётные данные и адреса перенаправления заданы в файлах окружений,
поэтому в рабочей конфигурации нет локальных данных, а в локальной — рабочих.

Построение и запуск хоста разделены. При сбое конфигурации поднимается резервный хост,
отвечающий кодом 503: балансировщик получает корректный ответ, а причина остаётся в журнале.
Миграции схемы и регистрация клиентов выполняются до приёма первого запроса.

### Вход пользователя

Форма входа реализована на Blazor Server с MudBlazor. Компонент не выдаёт аутентификационную
куку напрямую: к моменту его работы заголовки ответа уже отправлены через SignalR-соединение.
Вместо этого компонент проверяет учётные данные, получает одноразовый токен и выполняет полную
навигацию браузера на страницу `/account/perform-login`, которая обрабатывает обычный
HTTP-запрос и обменивает токен на куку.

```mermaid
sequenceDiagram
    actor User as Пользователь
    participant Form as Форма входа (Blazor)
    participant Cache as Хранилище токенов
    participant Page as /account/perform-login
    participant Auth as OpenIddict

    User->>Form: Логин и пароль
    Form->>Form: Проверка учётных данных в изолированной области служб
    Form->>Cache: Сохранить одноразовый токен
    Form-->>User: Полная навигация на /account/perform-login?token=…
    User->>Page: GET с токеном
    Page->>Cache: Потребить токен (однократно)
    Page-->>User: Set-Cookie и редирект на returnUrl
    User->>Auth: Продолжение потока Authorization Code
```

Запрос с `prompt=login` или устаревшим `max_age` требует войти заново: прежняя сессия завершается,
а отпечаток запроса сохраняется в `TempData`. После входа браузер возвращается с тем же запросом,
отпечаток совпадает, и код выдаётся без второго показа формы.

---

## Схема базы данных

Auth-сервер хранит данные в общей базе PostgreSQL `janus`, в отдельной схеме `identity`.
В этой же схеме лежат таблицы OpenIddict и история миграций `__EFMigrationsHistory`. Таблицы Identity именуются в стиле
`lower_snake_case`, поддерживают аудит времени (`created_at_utc`, `last_updated_at_utc`)
и мягкое удаление (`is_deleted`, `deleted_at_utc`, `recovered_at_utc`).

Уникальность имени пользователя, адреса электронной почты и имени роли обеспечивается
частичными уникальными индексами с фильтром `not(is_deleted)`: удалённая запись освобождает
своё имя для повторной регистрации, но остаётся в базе для аудита.

```mermaid
erDiagram
    identity_users {
        uuid id PK
        text user_name
        text normalized_user_name
        text email
        text normalized_email
        text password_hash
        bool email_confirmed
        bool is_deleted
    }

    identity_roles {
        uuid id PK
        text name
        text normalized_name
        bool is_deleted
    }

    identity_user_roles {
        uuid id PK
        uuid user_id FK
        uuid role_id FK
        bool is_deleted
    }

    identity_user_claims {
        int id PK
        uuid user_id FK
        text claim_type
        text claim_value
    }

    identity_role_claims {
        int id PK
        uuid role_id FK
        text claim_type
        text claim_value
    }

    identity_user_logins {
        uuid id PK
        uuid user_id FK
        text login_provider
        text provider_key
    }

    identity_user_tokens {
        uuid id PK
        uuid user_id FK
        text login_provider
        text name
        text value
    }

    OpenIddictApplications {
        uuid Id PK
        text ClientId
        text ClientSecret
        text DisplayName
        text RedirectUris
        text Permissions
        text ClientType
    }

    OpenIddictAuthorizations {
        uuid Id PK
        uuid ApplicationId FK
        text Subject
        text Status
        text Scopes
    }

    OpenIddictTokens {
        uuid Id PK
        uuid ApplicationId FK
        uuid AuthorizationId FK
        text Subject
        text Type
        text Status
        text Payload
        timestamptz ExpirationDate
    }

    OpenIddictScopes {
        uuid Id PK
        text Name
        text Resources
    }

    identity_users ||--o{ identity_user_roles : "состоит в"
    identity_roles ||--o{ identity_user_roles : "включает"
    identity_users ||--o{ identity_user_claims : "имеет"
    identity_roles ||--o{ identity_role_claims : "имеет"
    identity_users ||--o{ identity_user_logins : "имеет"
    identity_users ||--o{ identity_user_tokens : "имеет"
    OpenIddictApplications ||--o{ OpenIddictTokens : "выдаёт"
    OpenIddictApplications ||--o{ OpenIddictAuthorizations : "авторизует"
    OpenIddictAuthorizations ||--o{ OpenIddictTokens : "порождает"
```

Ключи ASP.NET Core Data Protection, которыми защищены куки входа и antiforgery-токены, лежат в таблице
`data_protection_keys` отдельной схемы `data_protection` той же базы. У неё собственный контекст
`JanusDataProtectionContext` и собственная история миграций.

Миграции создаются утилитой `MigrationHelp`: она обнаруживает design-time фабрику
`JanusIdentityContextFactory` и размещает результат в сборке
`Janus.Identity.Data.Migrations`.

```bash
pwsh ./run-migrationhelp.ps1
```

---

## Регистрация и первый администратор

### Самостоятельная регистрация

Страница `/register` открыта для всех и находится на сервере авторизации: пароль вводится только там,
где он проверяется, а после регистрации пользователь сразу получает сессию входа. Если страница открыта
из прерванного запроса авторизации, браузер возвращается к нему с адресом из `returnUrl`
и повторно вводить пароль не нужно.

| Угроза | Защита |
|--------|--------|
| Массовое создание учётных записей | Не больше 10 попыток за 10 минут с одного адреса; для IPv6 счёт ведётся на сеть `/64` |
| Получение лишних прав | Новый пользователь не получает ролей |
| Перебор занятых имён и адресов | Отказ одинаков для занятого имени и занятого адреса |
| Чужой адрес почты в качестве имени | Символ `@` в имени пользователя запрещён |
| Слабый пароль | Не менее 12 символов: строчные и заглавные буквы, цифры и другие знаки |

Лимит задаётся секцией `SelfRegistration`:

```json
{
  "SelfRegistration": {
    "PermitLimit": 10,
    "Window": "00:10:00"
  }
}
```

### Первый администратор

Сервер авторизации создаёт администратора при старте, если заданы все три значения секции
`AuthServer:Administrator` и ни одного администратора ещё нет. Учётная запись всегда создаётся новой:
роль не выдаётся тому, кто уже занял это имя или адрес. При отказе приложение запускается,
а причина записывается в журнал.

Локально значения хранятся в секретах AppHost:

```bash
dotnet user-secrets set "Administrator:UserName" "admin" --project src/apps/Janus.AppHost
dotnet user-secrets set "Administrator:Email" "admin@example.com" --project src/apps/Janus.AppHost
dotnet user-secrets set "Administrator:Password" "<пароль>" --project src/apps/Janus.AppHost
```

Остальных администраторов назначает действующий администратор через `Janus.Api.Auth`.

---

## API управления пользователями

`Janus.Api.Auth` — отдельное приложение с доступом к той же схеме `identity`. Оно не выдаёт токены
и не применяет миграции: и то и другое делает только `Janus.Auth`. AppHost запускает API после того,
как сервер авторизации ответит на проверку состояния.

| Запрос | Доступ | Действие |
|--------|--------|----------|
| `GET /api/profile` | Пользователь | Свой профиль |
| `PUT /api/profile` | Пользователь | Смена своего адреса почты |
| `GET /api/users` | Администратор | Список с поиском и страницами |
| `GET /api/users/{id}` | Администратор | Сведения о пользователе |
| `DELETE /api/users/{id}` | Администратор | Мягкое удаление |
| `PUT /api/users/{id}/block` | Администратор | Блокировка |
| `DELETE /api/users/{id}/block` | Администратор | Снятие блокировки |
| `PUT /api/users/{id}/roles/{role}` | Администратор | Назначение роли |
| `DELETE /api/users/{id}/roles/{role}` | Администратор | Снятие роли |
| `GET /api/roles` | Администратор | Список ролей |

Правила доступа:

- Токен должен быть выдан сервером авторизации, адресован ресурсу `janus-auth-api` и содержать область `auth-api`.
  Токен с областью `budget-api` не подходит.
- Блокировка и роль проверяются по базе при каждом запросе, поэтому действуют сразу, не дожидаясь истечения токена.
- Заблокированный пользователь не может войти, получить код и обновить токен.
- Администратор не может удалить, заблокировать или лишить роли самого себя: ответ — 409.

Настройки приложения:

```json
{
  "AuthApi": {
    "Issuer": "https://auth.janus.local",
    "Audience": "janus-auth-api",
    "AllowedOrigins": [ "https://app.janus.local" ]
  }
}
```

Значение `Issuer` должно совпадать с `AuthServer:Issuer`: сервер указывает в токенах именно его,
независимо от адреса, по которому пришёл запрос.

---

## Интеграция с API

API-сервер не хранит пользователей — он только валидирует JWT, выданные auth-сервером.
Взаимодействие происходит через стандартный OIDC Discovery endpoint.

```mermaid
sequenceDiagram
    participant Api as Janus API
    participant Auth as Auth Server

    Note over Api: Старт приложения
    Api->>Auth: GET /.well-known/openid-configuration
    Auth-->>Api: { issuer, jwks_uri, token_endpoint, ... }

    Api->>Auth: GET /.well-known/jwks
    Auth-->>Api: { keys: [ RSA public key ] }

    Note over Api: Кешировать public keys

    Note over Api: Входящий запрос от клиента
    Api->>Api: Validate JWT signature (local, без сети)
    Api->>Api: Проверить iss, aud, exp claims
    Api->>Api: Извлечь sub (userId), roles, scopes
```

Конфигурация в `Program.cs` API-сервера:

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = "https://auth.janus.local";
        options.Audience  = "janus-api";
        options.TokenValidationParameters = new()
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
        };
    });
```

Конфигурация в `Program.cs` Blazor WASM:

```csharp
builder.Services.AddOidcAuthentication(options =>
{
    options.ProviderOptions.Authority    = "https://auth.janus.local";
    options.ProviderOptions.ClientId     = "janus-web";
    options.ProviderOptions.ResponseType = "code";
    options.ProviderOptions.DefaultScopes.Add("budget-api");
});
```

---

## Конфигурация клиентов

Клиенты описываются в конфигурации и регистрируются фоновой службой `OpenIddictSeeder`
при старте приложения. Регистрация идемпотентна: существующие записи обновляются,
отсутствующие создаются.

Адреса из `RedirectUris` публичных клиентов автоматически разрешаются в CORS: Blazor WASM работает
с другого адреса и сам запрашивает документ обнаружения, ключи и токены. Остальным адресам браузер
не даёт читать ответы сервера.

Клиент считается публичным, если у него не задан `ClientSecret`. Для публичного клиента
автоматически включаются поток Authorization Code, обновление токена и обязательный PKCE.
Для конфиденциального клиента включается только поток Client Credentials.

```json
{
  "AuthServer": {
    "Issuer": "https://auth.janus.local",
    "ApiResources": [ "janus-api" ],
    "AuthApiResources": [ "janus-auth-api" ],
    "AccessTokenLifetime": "01:00:00",
    "RefreshTokenLifetime": "30.00:00:00",
    "Clients": [
      {
        "ClientId": "janus-web",
        "DisplayName": "Janus Web",
        "RedirectUris": [
          "https://app.janus.local/authentication/login-callback",
          "https://localhost:5001/authentication/login-callback"
        ],
        "PostLogoutRedirectUris": [
          "https://app.janus.local/authentication/logout-callback"
        ],
        "Scopes": [ "budget-api", "auth-api" ]
      },
      {
        "ClientId": "janus-cli",
        "DisplayName": "Janus CLI",
        "ClientSecret": "<из пользовательских секретов или переменных окружения>",
        "Scopes": [ "budget-api" ]
      }
    ]
  }
}
```

> Секрет конфиденциального клиента не должен храниться в `appsettings.json`.
> Используйте пользовательские секреты (`dotnet user-secrets`), переменные окружения
> или внешнее хранилище секретов.

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| Implicit flow | Не используется — устарел в OAuth 2.1 |
| `client_secret` у Blazor WASM | Отсутствует — браузер не может безопасно хранить секрет; PKCE обязателен |
| Хранение токенов | Управляется фреймворком в памяти браузера — не использовать `localStorage` напрямую (XSS) |
| Обновление страницы | Токены не переживают перезагрузку — пользователь повторно аутентифицируется (можно смягчить через silent refresh) |
| Несколько устройств / вкладок | Каждая сессия получает свой `refresh_token`; отзыв одного не влияет на остальные |
| Шифрование access-токена | Отключено: ресурсный сервер валидирует подпись локально по JWKS без обращения к auth-серверу |
| Сертификаты | В среде разработки используются сертификаты разработки OpenIddict; для рабочей среды требуется настроить загрузку из защищённого хранилища |
| Ключи Data Protection | Лежат в базе в открытом виде: шифрование сертификатом нужно подключить до развёртывания в рабочей среде |
| Применение миграций при старте | Выполняется только в среде разработки; в рабочей среде схема накатывается отдельным шагом развёртывания |
| Подтверждение адреса почты | Письма не отправляются, адрес нового пользователя не проверяется |
| Обратный прокси | Заголовки `X-Forwarded-*` не настроены: за прокси лимит регистрации станет общим для всех клиентов |
| Счётчики попыток регистрации | Хранятся в памяти: у каждого экземпляра приложения свой счёт, перезапуск его сбрасывает |
| Создание ролей | API назначает только существующие роли |
| 2FA | Ввод второго фактора не реализован; пользователю с включённым 2FA вход отклоняется |
| Внешние провайдеры (Google, Apple) | Не реализовано |
| MAUI | Будущее; потребует регистрации отдельного `client_id` с redirect URI `janus://callback` |
| Отдельная схема | Таблицы auth-сервера лежат в схеме `identity` базы `janus` — не смешивать с бизнес-данными |
| gRPC | Не применяется для выдачи токенов: OAuth 2.0 / OIDC — протокол поверх HTTP, а поток Authorization Code требует редиректов браузера |

---

*© Janus Ins & Outs — 2026.*
