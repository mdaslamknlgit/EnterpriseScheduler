namespace MPC.Scheduler.Blazor.Models;

/// <summary>
/// Direction to apply when a cron display component receives an input expression.
/// </summary>
public enum CronConversionMode
{
    /// <summary>Do not convert; display the cron expression as-is.</summary>
    None = 0,

    /// <summary>Convert stored UTC cron to browser-local time for display.</summary>
    UtcToLocal = 1,

    /// <summary>Convert browser-local cron to UTC (e.g. before persisting).</summary>
    LocalToUtc = 2
}
