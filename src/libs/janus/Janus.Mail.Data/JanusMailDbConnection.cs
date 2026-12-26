using Dtoriki.Data.Npgsql.Options;

namespace Janus.Mail.Data;

/// <summary>
/// Параметры подключения к базе данных с очередью писем Janus.
/// </summary>
public sealed class JanusMailDbConnection : PostgresContextOptions
{
    /// <summary>
    /// Имя секции конфигурации и строки подключения, используемое по умолчанию.
    /// </summary>
    public const string SECTION_NAME = "JanusDb";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="JanusMailDbConnection"/>.
    /// </summary>
    public JanusMailDbConnection() : base()
    {
    }
}
