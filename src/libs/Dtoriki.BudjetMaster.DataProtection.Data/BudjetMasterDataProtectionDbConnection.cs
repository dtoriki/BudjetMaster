using Dtoriki.Data.Npgsql.Options;

namespace Dtoriki.BudjetMaster.DataProtection.Data;

/// <summary>
/// Параметры подключения к базе данных, в которой хранятся ключи защиты данных BudjetMaster.
/// </summary>
/// <remarks>
/// Привязывается из секции конфигурации с именем <see cref="SECTION_NAME"/>,
/// если при регистрации не указано иное имя секции.
/// </remarks>
public sealed class BudjetMasterDataProtectionDbConnection : PostgresContextOptions
{
    /// <summary>
    /// Имя секции конфигурации и строки подключения, используемое по умолчанию.
    /// </summary>
    public const string SECTION_NAME = "BudjetMasterDb";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="BudjetMasterDataProtectionDbConnection"/>.
    /// </summary>
    public BudjetMasterDataProtectionDbConnection() : base()
    {
    }
}
