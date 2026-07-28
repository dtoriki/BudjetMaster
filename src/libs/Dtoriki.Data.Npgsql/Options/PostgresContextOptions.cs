using Dtoriki.Data.Core.Options;

namespace Dtoriki.Data.Npgsql.Options;

/// <summary>
/// Параметры подключения к PostgreSQL, формирующие строку подключения из отдельных значений.
/// </summary>
/// <remarks>
/// Тип предназначен для привязки из конфигурации: разнесение параметров по свойствам позволяет
/// задавать общую часть в <c>appsettings.json</c>, а специфичную для окружения — в
/// <c>appsettings.{Environment}.json</c>, не дублируя строку подключения целиком.
/// <para>
/// Наследники задают собственное имя секции конфигурации, совпадающее с именем типа,
/// если оно не передано явно при регистрации.
/// </para>
/// </remarks>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
public class PostgresContextOptions : IEfContextConnectionString
{
    private const int MIN_PORT_VALUE = 1;
    private const int MAX_PORT_VALUE = 65535;
    private const int MIN_POOL_SIZE_VALUE = 1;
    private const int MIN_TIMEOUT_VALUE = 0;
    private const int DEFAULT_PORT = 5432;

    private string _host = string.Empty;
    private string _database = string.Empty;
    private string _userName = string.Empty;
    private string _password = string.Empty;

    private int _port = DEFAULT_PORT;
    private int _minPoolSize = MIN_POOL_SIZE_VALUE;
    private int _maxPoolSize = MIN_POOL_SIZE_VALUE;
    private int _timeout;
    private int _commandTimeout;

    /// <summary>
    /// Возвращает или задаёт хост сервера базы данных.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при чтении, если значение не задано.</exception>
    /// <exception cref="ArgumentException">Выбрасывается при установке пустого или пробельного значения.</exception>
    public string Host
    {
        get
        {
            if (string.IsNullOrWhiteSpace(_host))
            {
                throw new InvalidOperationException($"{nameof(Host)} не задан в конфигурации подключения.");
            }

            return _host;
        }

        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(Host));

            _host = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт порт сервера базы данных. Значение по умолчанию — 5432.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение вне диапазона 1–65535.</exception>
    public int Port
    {
        get => _port;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, MIN_PORT_VALUE, nameof(Port));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MAX_PORT_VALUE, nameof(Port));

            _port = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт имя базы данных.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при чтении, если значение не задано.</exception>
    /// <exception cref="ArgumentException">Выбрасывается при установке пустого или пробельного значения.</exception>
    public string Database
    {
        get
        {
            if (string.IsNullOrWhiteSpace(_database))
            {
                throw new InvalidOperationException($"{nameof(Database)} не задана в конфигурации подключения.");
            }

            return _database;
        }

        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(Database));

            _database = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт имя пользователя базы данных.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при чтении, если значение не задано.</exception>
    /// <exception cref="ArgumentException">Выбрасывается при установке пустого или пробельного значения.</exception>
    public string UserName
    {
        get
        {
            if (string.IsNullOrWhiteSpace(_userName))
            {
                throw new InvalidOperationException($"{nameof(UserName)} не задано в конфигурации подключения.");
            }

            return _userName;
        }

        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(UserName));

            _userName = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт пароль пользователя базы данных.
    /// </summary>
    /// <remarks>
    /// Значение не должно храниться в файлах конфигурации, попадающих в систему контроля версий.
    /// Для рабочей среды используйте переменные окружения или внешнее хранилище секретов.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Выбрасывается при чтении, если значение не задано.</exception>
    /// <exception cref="ArgumentException">Выбрасывается при установке пустого или пробельного значения.</exception>
    public string Password
    {
        get
        {
            if (string.IsNullOrWhiteSpace(_password))
            {
                throw new InvalidOperationException($"{nameof(Password)} не задан в конфигурации подключения.");
            }

            return _password;
        }

        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(Password));

            _password = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт режим SSL, например <c>Require</c> или <c>VerifyFull</c>.
    /// Если значение не задано, параметр в строку подключения не добавляется.
    /// </summary>
    public string? SSLMode { get; set; }

    /// <inheritdoc/>
    public bool UseSSL { get; set; }

    /// <summary>
    /// Возвращает или задаёт признак использования пула подключений.
    /// </summary>
    /// <remarks>
    /// При выключенном пуле параметры <see cref="MinPoolSize"/> и <see cref="MaxPoolSize"/>
    /// в строку подключения не попадают.
    /// </remarks>
    public bool UsePooling { get; set; }

    /// <summary>
    /// Возвращает или задаёт минимальный размер пула подключений.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение меньше 1.</exception>
    /// <exception cref="InvalidOperationException">Выбрасывается при чтении, если значение больше <see cref="MaxPoolSize"/>.</exception>
    public int MinPoolSize
    {
        get
        {
            if (_minPoolSize > _maxPoolSize)
            {
                throw new InvalidOperationException($"{nameof(MinPoolSize)} не может превышать {nameof(MaxPoolSize)}.");
            }

            return _minPoolSize;
        }

        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, MIN_POOL_SIZE_VALUE, nameof(MinPoolSize));

            _minPoolSize = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт максимальный размер пула подключений.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение меньше 1.</exception>
    /// <exception cref="InvalidOperationException">Выбрасывается при чтении, если значение меньше <see cref="MinPoolSize"/>.</exception>
    public int MaxPoolSize
    {
        get
        {
            if (_maxPoolSize < _minPoolSize)
            {
                throw new InvalidOperationException($"{nameof(MaxPoolSize)} не может быть меньше {nameof(MinPoolSize)}.");
            }

            return _maxPoolSize;
        }

        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, MIN_POOL_SIZE_VALUE, nameof(MaxPoolSize));

            _maxPoolSize = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт таймаут установки соединения в секундах.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение отрицательное.</exception>
    public int Timeout
    {
        get => _timeout;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, MIN_TIMEOUT_VALUE, nameof(Timeout));

            _timeout = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт таймаут выполнения команды в секундах.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение отрицательное.</exception>
    public int CommandTimeout
    {
        get => _commandTimeout;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, MIN_TIMEOUT_VALUE, nameof(CommandTimeout));

            _commandTimeout = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт признак включения подробностей ошибок провайдера.
    /// </summary>
    /// <remarks>
    /// Подробности содержат значения параметров запроса, поэтому в рабочей среде параметр
    /// следует держать выключенным.
    /// </remarks>
    public bool IncludeErrorDetail { get; set; }

    /// <summary>
    /// Возвращает или задаёт признак логирования чувствительных данных Entity Framework Core.
    /// </summary>
    /// <remarks>
    /// Включение приводит к записи значений параметров запросов в журнал. Допустимо только
    /// в среде разработки.
    /// </remarks>
    public bool EnableSensitiveDataLogging { get; set; }

    /// <summary>
    /// Возвращает или задаёт готовую строку подключения, которая имеет приоритет над параметрами,
    /// заданными отдельными свойствами.
    /// </summary>
    /// <remarks>
    /// Используется для интеграции с .NET Aspire: оркестратор инжектирует полную строку подключения
    /// через переменную окружения <c>ConnectionStrings__&lt;name&gt;</c>, которую <c>IConfiguration</c>
    /// отображает в <c>ConnectionStrings:&lt;name&gt;</c> и которая читается через
    /// <c>IConfiguration.GetConnectionString</c>. Если значение задано, <see cref="Host"/>,
    /// <see cref="Database"/>, <see cref="UserName"/>, <see cref="Password"/> и прочие отдельные
    /// свойства игнорируются при построении <see cref="ConnectionString"/>.
    /// </remarks>
    public string? RawConnectionString { get; set; }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">Выбрасывается, если не заданы обязательные параметры подключения и <see cref="RawConnectionString"/> равен <see langword="null"/>.</exception>
    public virtual string ConnectionString => RawConnectionString ?? BuildConnectionString();

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="PostgresContextOptions"/>.
    /// </summary>
    public PostgresContextOptions()
    {
    }

    private string BuildConnectionString() =>
        $"Host={Host};"
        + $"Port={Port};"
        + (string.IsNullOrWhiteSpace(SSLMode) ? string.Empty : $"SSL Mode={SSLMode};")
        + $"Database={Database};"
        + $"Username={UserName};"
        + $"Password={Password};"
        + (UsePooling ? $"Pooling=true;MinPoolSize={MinPoolSize};MaxPoolSize={MaxPoolSize};" : "Pooling=false;")
        + $"Timeout={Timeout};"
        + $"CommandTimeout={CommandTimeout};"
        + (IncludeErrorDetail ? "Include Error Detail=true;" : string.Empty);
}
