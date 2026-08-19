namespace MPC.Scheduler.Blazor.Services;

/// <summary>
/// Scoped, per-circuit holder for the current user's browser timezone offset
/// (positive-East, in minutes). Populated once from JS interop at page init
/// and read by <see cref="CronTimeZoneService"/> whenever a cron expression
/// is shifted between local and UTC.
/// </summary>
public class BrowserTimeZoneContext
{
    /// <summary>
    /// Browser UTC offset in minutes (positive-East, i.e. IST = 330, CST = -360).
    /// Null until <see cref="Set"/> is called for the first time.
    /// </summary>
    public int? OffsetMinutes { get; private set; }

    /// <summary>Optional IANA timezone name (e.g. "America/Chicago"). Diagnostic only.</summary>
    public string? TimeZoneId { get; private set; }

    /// <summary>Sets the browser offset and optional IANA timezone identifier.</summary>
    /// <param name="offsetMinutes">Positive-East UTC offset in minutes.</param>
    /// <param name="timeZoneId">Optional IANA timezone identifier.</param>
    public void Set(int offsetMinutes, string? timeZoneId = null)
    {
        OffsetMinutes = offsetMinutes;
        TimeZoneId = timeZoneId;
    }

    /// <summary>
    /// Returns the stored offset, or 0 (UTC = no shift) when the context has
    /// not yet been initialized. Keeps the shift a safe no-op during
    /// server prerender before JS interop has run.
    /// </summary>
    /// <returns>The offset in minutes, or zero if not initialized.</returns>
    public int GetOffsetOrZero() => OffsetMinutes ?? 0;
}
