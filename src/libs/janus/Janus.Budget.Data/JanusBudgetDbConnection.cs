using Dtoriki.Data.Npgsql.Options;

namespace Janus.Budget.Data;

/// <summary>
/// Параметры подключения к базе данных с бюджетом Janus.
/// </summary>
public sealed class JanusBudgetDbConnection : PostgresContextOptions
{
    /// <summary>
    /// Имя секции конфигурации и строки подключения, используемое по умолчанию.
    /// </summary>
    public const string SECTION_NAME = "JanusDb";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="JanusBudgetDbConnection"/>.
    /// </summary>
    public JanusBudgetDbConnection() : base()
    {
    }
}
