# Dtoriki.Blazor.Localization

**Целевая платформа:** [.NET 11](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-11/overview)

**Зависимости:**

- [Microsoft.AspNetCore.Components.Web](https://www.nuget.org/packages/Microsoft.AspNetCore.Components.Web)
- [Microsoft.Extensions.Localization](https://www.nuget.org/packages/Microsoft.Extensions.Localization)

[← Назад к обзору кодовой базы](../../../../../docs/src/README.md)

---

## Содержание

- [Назначение](#назначение)
- [Публичный API](#публичный-api)
- [Инварианты и правила](#инварианты-и-правила)
- [Поведение](#поведение)
- [Сценарии использования](#сценарии-использования)
- [Обработка ошибок](#обработка-ошибок)
- [Ограничения и допущения](#ограничения-и-допущения)
- [Покрытие тестами](#покрытие-тестами)
- [Рекомендации по использованию](#рекомендации-по-использованию)

---

## Назначение

- Меняет язык страницы Blazor без перезагрузки, на сервере и в браузере (WebAssembly): введённые в форму значения сохраняются.
- Запоминает выбор в cookie ASP.NET Core, поэтому следующая страница сразу открывается на нужном языке.
- Переводит уже показанные ошибки формы.

---

## Публичный API

Классы:

- `LanguageProvider` — передаёт содержимому язык страницы и принимает из браузера новый выбор.

- `LocalizedComponentBase` — базовый класс компонентов, которые выводятся заново при смене языка.

- `LocalizedComponentBase<TTexts>` — то же со словарём `Localizer`, который читает файлы типа `TTexts`.

- `ValidationLanguageRefresher` — переводит показанные ошибки полей. Размещается внутри `EditForm`.
  Исключения: `InvalidOperationException`.

- `BlazorLocalizationOptions` — языки, доступные для выбора (`Languages`).

- `DependencyInjection` — метод расширения `AddBlazorLocalization`.

Статические файлы:

- `_content/Dtoriki.Blazor.Localization/language.js` — обрабатывает нажатие на элемент с атрибутом `data-set-language`. Атрибут скрипта `data-languages`
  перечисляет языки страницы: тогда скрипт сам выбирает язык и записывает его в атрибут `lang` элемента `html`.

---

## Инварианты и правила

| Область | Условие | Гарантия |
|---------|---------|----------|
| Доступные языки | Любой выбор | Только языки из `BlazorLocalizationOptions.Languages` |
| Введённые значения | Язык изменён | Сохраняются: компоненты не создаются заново |
| Ошибки полей | Язык изменён | Переводятся только показанные, нетронутые поля не проверяются |
| События страницы | Язык выбран | Обрабатываются с выбранной культурой |
| Незавершённая операция | Язык изменён до её окончания | `Localizer` выводит итог на новом языке |
| Выбор до подключения Blazor | Соединение установлено позже | Применяется при подключении |
| Нет связи с сервером | Язык изменён | Страница открывается заново на выбранном языке |

---

## Поведение

```mermaid
flowchart LR
    Button[Кнопка data-set-language] --> Script[language.js]
    Script -->|cookie| Next[Следующие страницы]
    Script -->|OnLanguageChanged| Provider[LanguageProvider]
    Provider -->|каскадный параметр| Component[LocalizedComponentBase]
    Provider -->|культура событий| Circuit[Соединение Blazor]
```

---

## Сценарии использования

Подключение служб и языков:

```csharp
CultureInfo[] cultures = [CultureInfo.GetCultureInfo("ru"), CultureInfo.GetCultureInfo("en")];

services.AddBlazorLocalization();
services.Configure<BlazorLocalizationOptions>(options => options.Languages = cultures);
```

Скрипт на странице и поставщик языка в корневой разметке:

```html
<script src="_content/Dtoriki.Blazor.Localization/language.js"></script>
```

Для WebAssembly языки перечисляет атрибут, первый действует по умолчанию. Культуру из атрибута `lang` приложение
применяет до первого вывода:

```html
<script src="_content/Dtoriki.Blazor.Localization/language.js" data-languages="ru en"></script>
```

```razor
<LanguageProvider>
    <button type="button" data-set-language="en">English</button>
    @Body
</LanguageProvider>
```

Компонент со словарём. Файлы `PageTexts.resx` и `PageTexts.en.resx` лежат рядом с классом `PageTexts`, ключи заданы константами:

```csharp
public sealed class PageTexts
{
    internal const string TITLE = "Title";
}
```

```razor
@inherits LocalizedComponentBase<PageTexts>

<h1>@Localizer[PageTexts.TITLE]</h1>
```

Форма с переводом показанных ошибок:

```razor
<EditForm Model="Model">
    <DataAnnotationsValidator />
    <ValidationLanguageRefresher />
</EditForm>
```

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| Компонент размещён вне `EditForm` | `ValidationLanguageRefresher` | `InvalidOperationException` |
| На странице нет `language.js` | `LanguageProvider` | Предупреждение в журнале, страница работает |
| Выбран недоступный язык | `LanguageProvider.OnLanguageChanged` | Язык не меняется |
| Соединение со страницей закрыто | `DisposeAsync` | Не выбрасывает |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| Рендеринг | Без перезагрузки язык меняется только в интерактивном режиме |
| WebAssembly | Переводы и правила всех языков загружаются при запуске |
| Компоненты | Текст меняется у наследников `LocalizedComponentBase` и у содержимого, которое они выводят |
| Готовый текст | Строка, прочитанная заранее и сохранённая в поле, не переводится: хранится состояние, а не текст |
| Ошибки формы | Проверяются свойства самой модели, вложенные объекты не просматриваются |
| Выбор | Хранится в браузере один год и не переносится на другие устройства |

---

## Покрытие тестами

Проект `Dtoriki.Blazor.Localization.Tests`:

- Вывод на выбранном языке, сохранение введённого и пропуск недоступного языка.
- Итог операции, начатой до смены языка.
- Культура, с которой обрабатываются события страницы.
- Повторная проверка только полей с ошибкой.

Скрипт `language.js` тестами не покрыт.

---

## Рекомендации по использованию

- Размещать `LanguageProvider` один раз, в корневой разметке.
- Называть язык в переключателе на нём самом: «English», а не «Английский».
- Обращаться к словарю при выводе, а не при инициализации компонента.

---

*© Dtoriki — 2026.*
