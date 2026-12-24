using Dtoriki.Data.Npgsql.Options;

namespace Janus.Identity.Data;

/// <summary>
/// Параметры подключения к базе данных Identity сервера авторизации Janus.
/// </summary>
/// <remarks>
/// Привязывается из секции конфигурации с именем <see cref="SECTION_NAME"/>,
/// если при регистрации не указано иное имя секции.
/// </remarks>
public sealed class JanusIdentityDbConnection : PostgresContextOptions
{
    /// <summary>
    /// Имя секции конфигурации и строки подключения, используемое по умолчанию.
    /// </summary>
    public const string SECTION_NAME = "JanusDb";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="JanusIdentityDbConnection"/>.
    /// </summary>
    public JanusIdentityDbConnection() : base()
    {
    }
}
