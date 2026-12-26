# Dtoriki.Blazor.Localization.Server

**Целевая платформа:** .NET 11

**Зависимости:**

- [Microsoft.AspNetCore.App](https://learn.microsoft.com/aspnet/core/fundamentals/metapackage-app)
- [Dtoriki.Blazor.Localization](../../Dtoriki.Blazor.Localization/docs/README.md)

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

- Подключает смену языка без перезагрузки к страницам Blazor Server.
- Обрабатывает события страницы с культурой, которую выбрал пользователь.

---

## Публичный API

Классы:

- `DependencyInjection` — метод расширения `AddBlazorServerLocalization`.

---

## Инварианты и правила

| Область | Условие | Гарантия |
|---------|---------|----------|
| Доступные языки | Любой выбор | Только языки из `RequestLocalizationOptions.SupportedUICultures` |
| События страницы | Язык выбран | Обрабатываются с выбранной культурой |

---

## Сценарии использования

`UseRequestLocalization` стоит перед `UseRouting`:

```csharp
CultureInfo[] cultures = [CultureInfo.GetCultureInfo("ru"), CultureInfo.GetCultureInfo("en")];

services.AddBlazorServerLocalization();
services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("ru");
    options.SupportedCultures = cultures;
    options.SupportedUICultures = cultures;
});
```

```csharp
app.UseRequestLocalization();
app.UseRouting();
```

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| Языки не настроены | `AddBlazorServerLocalization` | Выбор языка недоступен, страница работает |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| Рендеринг | Без перезагрузки язык меняется только в интерактивном режиме |

---

## Покрытие тестами

Культуру событий страницы проверяют тесты `CircuitCultureHandlerTests` проекта `Dtoriki.Blazor.Localization.Tests`.

---

## Рекомендации по использованию

- Вызывать только `AddBlazorServerLocalization`: `AddBlazorLocalization` он вызывает сам.

---

*© Dtoriki — 2026.*
