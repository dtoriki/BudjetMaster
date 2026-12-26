# Janus.Mud

**Целевая платформа:** .NET 11

**Зависимости:**

- [MudBlazor](https://www.nuget.org/packages/MudBlazor)
- [Dtoriki.Blazor.Localization](../../../core/Dtoriki.Blazor.Localization/docs/README.md)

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

- Задаёт цвета и шрифт Janus для светлой и тёмной тем MudBlazor.
- Переключает тему и хранит выбор в браузере.
- Выводит переключатель языка страницы и меню профиля.
- Переводит подписи, которые MudBlazor добавляет сам.
- Содержит каркас страниц входа и регистрации с анимированным рисунком.
- Содержит значки страницы для вкладки браузера и главного экрана.

---

## Публичный API

Классы:

- `AuthenticationFrame` — каркас страницы на весь экран: рисунок, логотип, название, место для формы (`ChildContent`), строка под карточкой (`Footer`), переключатели языка и темы.

- `JanusFlow` — рисунок: доходы стекаются к кругу Janus, расходы расходятся из него.

- `JanusLanguageSwitch` — переключатель языка: по кнопке на каждый язык из `BlazorLocalizationOptions.Languages`.

- `JanusProfileMenu` — меню профиля: имя, адрес, переключатели темы и языка и действия страницы (`ChildContent`).

- `JanusThemeProvider` — подключает тему MudBlazor и CSS-переменные, передаёт содержимому выбранный режим.
  Исключения: `JSException`.

- `JanusThemeSwitch` — переключатель светлой, системной и тёмной темы.
  Исключения: `JSException`.

- `JanusPalette` — цвета одной темы. Готовые наборы — `Light` и `Dark`.

- `JanusTheme` — тема MudBlazor (`Theme`) и правила CSS с цветами обеих тем (`CssVariables`).

- `DependencyInjection` — метод расширения `AddJanusMud`: службы MudBlazor и перевод его подписей.

Перечисления:

- `JanusThemeMode` — режим темы: `System`, `Light`, `Dark`.

Статические файлы:

- `_content/Janus.Mud/janus-theme.js` — применяет сохранённую тему до первой отрисовки.

- `_content/Janus.Mud/janus.css` — шрифт Golos Text и оформление компонентов.

- `_content/Janus.Mud/janus-flow.js` — модуль рисунка, его загружает `JanusFlow`.

- `_content/Janus.Mud/favicon.svg` и `favicon-32.png` — значок вкладки: векторный и растровый 32×32 с прозрачным фоном.

- `_content/Janus.Mud/apple-touch-icon.png` — значок 180×180 на тёмном фоне для главного экрана iPhone и iPad.

---

## Инварианты и правила

| Область | Условие | Гарантия |
|---------|---------|----------|
| Цвета | Любая тема | Заданы только в `JanusPalette` |
| Режим темы | Выбор не сделан | Действует тема операционной системы |
| Режим темы | Выбор сделан | Сохраняется после перезагрузки и передаётся в другие вкладки |
| Язык | Любой язык страницы | Кнопка языка названа на нём самом |
| Меню профиля | Нажата Esc или место вне меню | Меню закрывается |
| Рисунок | Ширина окна до 900 px | Полоса высотой 250 px вверху страницы |
| Рисунок | Включено уменьшение движения | Один неподвижный кадр |
| Рисунок | Вкладка скрыта или компонент удалён | Анимация остановлена |
| Карточка | `MudPaper` на верхнем уровне `ChildContent` | Фон, рамку и отступы задаёт каркас |
| Шрифт | Любая страница | Загружается из библиотеки, без внешних запросов |

```mermaid
flowchart LR
    Script[janus-theme.js] -->|data-janus-theme| Css[CSS-переменные]
    Provider[JanusThemeProvider] --> Css
    Script -->|действующая тема| Provider
    Switch[JanusThemeSwitch] --> Provider
    Css --> Flow[JanusFlow]
```

---

## Сценарии использования

Регистрация служб:

```csharp
services.AddLocalization();
services.AddJanusMud();
```

Подключение файлов в `head` страницы. Скрипт темы стоит перед стилями и загружается без `defer`:

```html
<script src="_content/Janus.Mud/janus-theme.js"></script>
<link rel="stylesheet" href="_content/MudBlazor/MudBlazor.min.css" />
<link rel="stylesheet" href="_content/Janus.Mud/janus.css" />
<link rel="icon" type="image/png" sizes="32x32" href="_content/Janus.Mud/favicon-32.png" />
<link rel="icon" type="image/svg+xml" href="_content/Janus.Mud/favicon.svg" />
<link rel="apple-touch-icon" href="_content/Janus.Mud/apple-touch-icon.png" />
```

Тема и язык в корневой разметке. Подключение языка описано в документации
[Dtoriki.Blazor.Localization](../../../core/Dtoriki.Blazor.Localization/docs/README.md#сценарии-использования):

```razor
<LanguageProvider>
    <JanusThemeProvider>
        @Body
    </JanusThemeProvider>
</LanguageProvider>
```

Меню профиля с действием страницы:

```razor
<JanusProfileMenu Name="@name" Email="@email">
    <button type="button" @onclick="SignOut">Выйти</button>
</JanusProfileMenu>
```

Страница в каркасе:

```razor
<AuthenticationFrame>
    <ChildContent>
        <MudPaper>
            <MudText Typo="Typo.h5" HtmlTag="h2">Вход в систему</MudText>
        </MudPaper>
    </ChildContent>
    <Footer>
        Нет учётной записи? <MudLink Href="/register">Зарегистрироваться</MudLink>
    </Footer>
</AuthenticationFrame>
```

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| На странице нет `janus-theme.js` | `JanusThemeProvider.SetModeAsync` | `JSException` |
| Рисунок не удалось запустить | `JanusFlow` | Предупреждение в журнале, страница работает |
| Соединение со страницей закрыто | `DisposeAsync` | Не выбрасывает |
| Хранилище браузера недоступно | `JanusThemeProvider.SetModeAsync` | Тема меняется до закрытия страницы |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| Рендеринг | Рисунок и переключатели работают только в интерактивном режиме |
| Каркас | Занимает весь экран, поэтому размещается вне контейнеров с отступами |
| Шрифт | Содержит кириллицу и латиницу, остальные символы выводит системный шрифт |
| Режим темы | Хранится отдельно для каждого адреса сайта |
| Лицензия шрифта | SIL Open Font License 1.1, текст — в `wwwroot/fonts/LICENSE.txt` |

---

## Покрытие тестами

Разметку каркаса и переключателей, смену режима и правила CSS проверяют тесты `AuthenticationFrameTests`,
`JanusLanguageSwitchTests`, `JanusThemeSwitchTests`, `JanusThemeProviderTests` и `JanusThemeTests`,
меню профиля и перевод подписей MudBlazor — `JanusProfileMenuTests` и `JanusMudLocalizerTests`. Рисование на холсте тестами не покрыто.

---

## Рекомендации по использованию

- Размещать `JanusThemeProvider` один раз, в корневой разметке.
- Менять цвета только в `JanusPalette`.
- Брать цвета в стилях страниц из переменных `--janus-*` и `--mud-palette-*`.

---

*© Janus — 2026.*
