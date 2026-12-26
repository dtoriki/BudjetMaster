# Dtoriki.Mail

**Целевая платформа:** [.NET 11](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-11/overview)

**Зависимости:**

- [MailKit](https://www.nuget.org/packages/MailKit)
- [Microsoft.Extensions.Localization](https://www.nuget.org/packages/Microsoft.Extensions.Localization)
- [Microsoft.Extensions.Options.ConfigurationExtensions](https://www.nuget.org/packages/Microsoft.Extensions.Options.ConfigurationExtensions)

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

- Отправляет письма через любой сервер SMTP, адрес и способ шифрования которого заданы в настройках.
- Задаёт контракт очереди, через который код ставит письмо в отправку, не дожидаясь почтового сервера.
- Отделяет содержимое письма от его оформления.

---

## Публичный API

Классы:

- `SmtpMailSender` — отправка одного письма по SMTP.
  Исключения: `ArgumentNullException`, `OperationCanceledException`, `ParseException`, `SmtpCommandException`, `SmtpProtocolException`, `AuthenticationException`, `SslHandshakeException`, `IOException`.

- `PlainMailLayout` — оформление без фирменного стиля.
  Исключения: `ArgumentNullException`.

- `MailOptions` — параметры сервера и отправителя. Имя секции — `Mail`.

- `DependencyInjection` — метод расширения `AddSmtpMailSender`.

Интерфейсы:

- `IMailSender` — контракт немедленной отправки.

- `IMailQueue` — контракт постановки письма в очередь.

- `IMailLayout` — контракт оформления: превращает содержимое письма в разметку HTML.

Records:

- `MailContent` — заголовок, тексты, надпись на кнопке и ссылка письма.

- `MailLetter` — получатель, тема, текст, разметка и срок, после которого письмо бесполезно.

---

## Инварианты и правила

| Область | Условие | Гарантия |
|---------|---------|----------|
| Настройки | Не заданы сервер или отправитель | Приложение не запускается |
| Настройки | Задано имя для входа | Допустимы только `StartTls` и `SslOnConnect`: пароль не уходит открыто |
| Отправка | Сервер не отвечает дольше `Timeout` | Отправка прерывается с исключением |
| Оформление | Значения `MailContent` содержат разметку | Экранируются |
| Оформление | Действует русский или английский язык | Язык разметки и пояснение к ссылке совпадают с ним |
| Очередь | Постановка завершилась без исключения | Письмо принято к отправке |

---

## Сценарии использования

Подключение и немедленная отправка:

```csharp
services.AddSmtpMailSender(configuration);
```

```csharp
MailLetter letter = new("user@example.com", "Тема", "Текст", "<p>Текст</p>");
await mailSender.SendAsync(letter, cancellationToken);
```

Постановка в очередь письма, которое через час станет бесполезным:

```csharp
MailLetter letter = new("user@example.com", "Тема", "Текст", "<p>Текст</p>", TimeSpan.FromHours(1));
await mailQueue.EnqueueAsync(letter, cancellationToken);
```

Настройки сервера с входом по паролю:

```json
{
  "Mail": {
    "Host": "smtp.example.com",
    "Port": 587,
    "Security": "StartTls",
    "UserName": "<имя>",
    "Password": "<из переменных окружения или хранилища секретов>",
    "FromAddress": "noreply@example.com",
    "FromName": "Example"
  }
}
```

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| Письмо равно `null` | `SmtpMailSender.SendAsync` | `ArgumentNullException` |
| Сервер отклонил письмо | `SmtpMailSender.SendAsync` | `SmtpCommandException` |
| Адрес получателя неверен | `SmtpMailSender.SendAsync` | `ParseException` |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| Очередь | Библиотека задаёт только контракт `IMailQueue`, реализацию регистрирует приложение |
| Повторы | `SmtpMailSender` делает одну попытку |
| Срок письма | `SmtpMailSender` не проверяет `Lifetime`, это делает обработчик очереди |
| Соединение | Для каждого письма открывается новое соединение |
| Доставка | Успех означает, что письмо принял сервер SMTP, а не что оно дошло до ящика |

---

## Покрытие тестами

Проект `Dtoriki.Mail.Tests`:

- Состав сообщения и защита от подстановки заголовков через тему.
- Проверка настроек.

---

## Рекомендации по использованию

- Экранировать значения, которые подставляются в `HtmlBody`.
- Давать пользователю способ запросить письмо ещё раз: доставку до ящика не гарантирует ни один сервер.
- Хранить `Password` вне файлов `appsettings`.

---

*© Dtoriki — 2026.*
