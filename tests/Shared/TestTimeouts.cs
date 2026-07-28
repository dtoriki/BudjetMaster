namespace Dtoriki.Testing;

/*
 * Предельное время выполнения одного теста в миллисекундах для [Fact(Timeout = ...)] и [Theory(Timeout = ...)].
 * По истечении времени тест помечается упавшим, а TestContext.Current.CancellationToken отменяется.
 */
internal static class TestTimeouts
{
    // Тесты, работающие только с объектами в памяти.
    public const int UNIT = 10_000;

    // Тесты, работающие с базой SQLite и службами Identity.
    public const int DATABASE = 30_000;
}
