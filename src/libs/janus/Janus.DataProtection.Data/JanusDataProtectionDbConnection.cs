using Dtoriki.Data.Npgsql.Options;

namespace Janus.DataProtection.Data;

/// <summary>
/// Параметры подключения к базе данных, в которой хранятся ключи защиты данных Janus.
/// </summary>
/// <remarks>
/// Привязывается из секции конфигурации с именем <see cref="SECTION_NAME"/>,
/// если при регистрации не указано иное имя секции.
/// </remarks>
public sealed class JanusDataProtectionDbConnection : PostgresContextOptions
{
    /// <summary>
    /// Имя секции конфигурации и строки подключения, используемое по умолчанию.
    /// </summary>
    public const string SECTION_NAME = "JanusDb";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="JanusDataProtectionDbConnection"/>.
    /// </summary>
    public JanusDataProtectionDbConnection() : base()
    {
    }
}
