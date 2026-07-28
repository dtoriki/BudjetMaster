using Dtoriki.Data.Npgsql.Options;

namespace Dtoriki.BudjetMaster.Identity.Data;

/// <summary>
/// Параметры подключения к базе данных Identity сервера авторизации BudjetMaster.
/// </summary>
/// <remarks>
/// Привязывается из секции конфигурации с именем <c>BudjetMasterIdentityDbConnection</c>,
/// если при регистрации не указано иное имя секции.
/// </remarks>
public sealed class BudjetMasterIdentityDbConnection : PostgresContextOptions
{
    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="BudjetMasterIdentityDbConnection"/>.
    /// </summary>
    public BudjetMasterIdentityDbConnection() : base()
    {
    }
}
