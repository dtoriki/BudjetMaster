namespace Dtoriki.Identity.Services.Results;

/// <summary>
/// Представляет результат операции, который в случае успеха содержит значение типа <typeparamref name="TSuccess"/>,
/// а в случае отказа — перечень причин.
/// </summary>
/// <typeparam name="TSuccess">Тип значения успешного результата.</typeparam>
/// <remarks>
/// Тип создаётся только через фабричные методы <see cref="Success(TSuccess)"/> и <see cref="Failure(string[])"/>,
/// что гарантирует инвариант: успешный результат всегда содержит значение и не содержит причин отказа,
/// неуспешный — наоборот.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ArgumentException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class OperationResult<TSuccess>
    where TSuccess : class
{
    private readonly TSuccess? _value;
    private readonly Func<IReadOnlyList<string>> _readReasons;

    /// <summary>
    /// Возвращает <see langword="true"/>, если операция завершилась успешно; иначе <see langword="false"/>.
    /// </summary>
    public bool IsSuccess { get; }

    /// <summary>
    /// Возвращает перечень причин отказа. Для успешного результата коллекция пуста.
    /// </summary>
    public IReadOnlyList<string> Reasons => _readReasons();

    /// <summary>
    /// Возвращает значение успешного результата.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при обращении к значению неуспешного результата.</exception>
    public TSuccess Value
    {
        get
        {
            if (!IsSuccess || _value is null)
            {
                throw new InvalidOperationException(
                    $"Обращение к {nameof(Value)} недопустимо для неуспешного результата. Причины: {string.Join("; ", Reasons)}.");
            }

            return _value;
        }
    }

    private OperationResult(bool isSuccess, TSuccess? value, Func<IReadOnlyList<string>> readReasons)
    {
        IsSuccess = isSuccess;
        _value = value;
        _readReasons = readReasons;
    }

    /// <summary>
    /// Создаёт успешный результат с указанным значением.
    /// </summary>
    /// <param name="value">Значение успешного результата.</param>
    /// <returns>Успешный результат операции.</returns>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="value"/> равен <see langword="null"/>.</exception>
    public static OperationResult<TSuccess> Success(TSuccess value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new OperationResult<TSuccess>(isSuccess: true, value, () => []);
    }

    /// <summary>
    /// Создаёт неуспешный результат с указанными причинами отказа.
    /// </summary>
    /// <param name="reasons">Причины отказа. Должна быть указана хотя бы одна.</param>
    /// <returns>Неуспешный результат операции.</returns>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="reasons"/> равен <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="reasons"/> пуст.</exception>
    public static OperationResult<TSuccess> Failure(params string[] reasons)
    {
        ArgumentNullException.ThrowIfNull(reasons);

        if (reasons.Length == 0)
        {
            throw new ArgumentException("Неуспешный результат должен содержать хотя бы одну причину.", nameof(reasons));
        }

        return new OperationResult<TSuccess>(isSuccess: false, value: null, () => reasons);
    }

    // Причины читаются при каждом обращении, поэтому показанная ошибка меняется вместе с языком страницы.
    internal static OperationResult<TSuccess> Failure(Func<IReadOnlyList<string>> readReasons)
    {
        ArgumentNullException.ThrowIfNull(readReasons);

        return new OperationResult<TSuccess>(isSuccess: false, value: null, readReasons);
    }
}
