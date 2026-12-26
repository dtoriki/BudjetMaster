# Janus.Mail.Data

**Целевая платформа:** .NET 11

**Зависимости:**

- [Microsoft.EntityFrameworkCore](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore)
- [Dtoriki.Data.Core](../../../core/Dtoriki.Data.Core/docs/README.md)
- [Dtoriki.Data.Npgsql](../../../core/Dtoriki.Data.Npgsql/docs/README.md)
- [Dtoriki.Mail](../../../core/Dtoriki.Mail/docs/README.md)
- [Janus.DataProtection.Data](../../Janus.DataProtection.Data/docs/README.md)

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

- Хранит очередь писем в базе `janus`, в схеме `mail`: письма переживают сбой и перезапуск приложений.
- Шифрует получателя, тему и текст письма и стирает их после обработки.
- Выдаёт каждое письмо только одному обработчику.

---

## Публичный API

Классы:

- `JanusMailContext` — контекст с таблицей `queued_letters` в схеме `mail` (константа `SCHEMA_NAME`).
  Исключения: `ArgumentNullException`, `ObjectDisposedException`, `DbUpdateException`, `DbUpdateConcurrencyException`, `OperationCanceledException`, `InvalidOperationException`.

- `JanusMailDbConnection` — параметры подключения. Имя секции конфигурации по умолчанию — `JanusDb` (константа `SECTION_NAME`).

- `QueuedLetterEntity` — запись очереди: зашифрованное письмо, состояние, число попыток и сроки.

- `QueuedLetterConfiguration` — имена таблицы и столбцов, индекс писем, которые ждут отправки.
  Исключения: `ArgumentNullException`.

- `DependencyInjection` — метод расширения `AddJanusMailQueue`.
  Исключения: `ArgumentNullException`, `ArgumentException`, `InvalidOperationException`.

Интерфейсы:

- `IMailQueueStore` — контракт чтения очереди и записи итогов отправки.

Перечисления:

- `QueuedLetterStatus` — состояние письма: `Pending`, `Sent`, `Failed`.

Records:

- `QueuedLetter` — письмо, взятое в отправку: идентификатор, номер попытки, срок и зашифрованное содержимое.

### Методы

#### AddJanusMailQueue(IConfiguration, string?, RemoteCertificateValidationCallback?)

Регистрирует контекст, реализацию `IMailQueue` для постановки писем и `IMailQueueStore` для их обработки.

**Исключения:**

- `ArgumentNullException` — если конфигурация равна `null`.
- `InvalidOperationException` — если секция конфигурации отсутствует.

---

## Инварианты и правила

| Область | Условие | Гарантия |
|---------|---------|----------|
| Схема | Таблица очереди и `__EFMigrationsHistory` | Размещаются в схеме `mail` |
| Содержимое | Письмо ждёт отправки | Хранится зашифрованным |
| Содержимое | Письмо отправлено или признано неотправленным | Стёрто |
| Закрепление | Письмо взято в отправку | До конца срока его не получит другой обработчик |
| Закрепление | Срок истёк, итога нет | Письмо снова доступно, попытка засчитана |
| Итог | Письмо уже взял другой обработчик | Запись опоздавшего ничего не меняет |
| Журнал | `EnableSensitiveDataLogging` включён | Значения параметров в журнал SQL-команд не попадают |

---

## Поведение

```mermaid
stateDiagram-v2
    [*] --> Pending: EnqueueAsync
    Pending --> Pending: ClaimAsync, RetryAsync
    Pending --> Sent: CompleteAsync
    Pending --> Failed: AbandonAsync
    Sent --> [*]: DeleteCompletedAsync
    Failed --> [*]: DeleteCompletedAsync
```

`ClaimAsync` выбирает письмо и увеличивает номер попытки одним условным обновлением. Если несколько обработчиков
выбрали одно письмо, обновление удаётся только первому, остальные переходят к следующему.

---

## Сценарии использования

Регистрация и постановка письма:

```csharp
services.AddJanusDataProtection(configuration, JanusDataProtectionDefaults.APPLICATION_NAME);
services.AddJanusMailQueue(configuration);
```

```csharp
await mailQueue.EnqueueAsync(letter, cancellationToken);
```

Обработка одного письма:

```csharp
QueuedLetter? queued = await store.ClaimAsync(TimeSpan.FromMinutes(3), cancellationToken);
if (queued is not null)
{
    await mailSender.SendAsync(store.Unprotect(queued), cancellationToken);
    await store.CompleteAsync(queued, cancellationToken);
}
```

---

## Обработка ошибок

| Ситуация | Метод | Поведение |
|----------|-------|-----------|
| Конфигурация равна `null` | `AddJanusMailQueue` | `ArgumentNullException` |
| Секция конфигурации отсутствует | `AddJanusMailQueue` | `InvalidOperationException` |
| База недоступна при постановке письма | Реализация `IMailQueue` | Исключение базы данных, письмо не принято |
| Ключ шифрования недоступен | Реализация `IMailQueueStore` | `CryptographicException` при расшифровке |

---

## Ограничения и допущения

| Область | Ограничение |
|---------|------------|
| Доставка | Не меньше одного раза: при сбое между отправкой и записью итога письмо отправится повторно |
| Транзакция | Постановка письма не входит в транзакцию вызывающего кода |
| Шифрование | Не защищает от того, кому доступны и схема `mail`, и незашифрованные ключи Data Protection |
| Срок закрепления | Должен быть больше времени отправки одного письма |
| СУБД | Только PostgreSQL |

---

## Покрытие тестами

Проект `Janus.Mail.Data.Tests`:

- Шифрование и чтение письма без изменений.
- Закрепление за одним обработчиком, освобождение по сроку и запись опоздавшего.
- Стирание содержимого и удаление старых записей.

---

## Рекомендации по использованию

- Использовать общие ключи и одно имя приложения Data Protection во всех приложениях, работающих с очередью.
- Не записывать в причину неудачи адрес получателя.
- Регулярно вызывать `DeleteCompletedAsync`, чтобы таблица не росла.

---

*© Janus — 2026.*
