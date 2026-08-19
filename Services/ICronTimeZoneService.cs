namespace MPC.Scheduler.Blazor.Services;

/// <summary>
/// Converts cron expressions between the current user's browser local time
/// zone (used for display/editing) and UTC (the persisted format consumed by
/// server-side timer triggers). DST is intentionally ignored so the cron
/// literal is stable year-round.
/// </summary>
public interface ICronTimeZoneService
{
    /// <summary>Shifts a cron expression from browser-local to UTC. Called on save.</summary>
    /// <param name="cron">Cron expression in browser-local time.</param>
    /// <returns>Cron expression in UTC.</returns>
    Task<string> ConvertLocalCronToUtcAsync(string cron);

    /// <summary>Shifts a cron expression from UTC to browser-local. Called on load/display.</summary>
    /// <param name="cron">Cron expression in UTC.</param>
    /// <returns>Cron expression in browser-local time.</returns>
    Task<string> ConvertUtcCronToLocalAsync(string cron);
}
