namespace ProjectManagement.Infrastructure.Sync;

/// <summary>Bounded exponential backoff used by a future server sync coordinator.</summary>
public static class RetryPolicy
{
    public static TimeSpan GetDelay(int attempt, TimeSpan? maximum = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(attempt);

        var cap = maximum ?? TimeSpan.FromMinutes(5);
        var exponent = Math.Min(attempt, 8);
        var delay = TimeSpan.FromSeconds(Math.Pow(2, exponent));
        return delay <= cap ? delay : cap;
    }
}
