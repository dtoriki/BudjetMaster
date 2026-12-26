namespace Dtoriki.Testing;

// Время идёт только по команде теста, поэтому сроки и паузы проверяются без ожидания.
internal sealed class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow()
    {
        return _now;
    }

    public void Advance(TimeSpan period)
    {
        _now += period;
    }
}
