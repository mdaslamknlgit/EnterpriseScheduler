namespace MPC.Scheduler.Blazor.Models;

/// <summary>
/// Represents a recurrence schedule authored by the user. Consumed by
/// <see cref="Services.CronParserService"/> to produce a cron expression
/// and reconstructed from a cron expression when editing.
/// </summary>
public class RecurrenceSchedule
{
    /// <summary>
    /// Optional consumer-defined context identifier (e.g. the entity id the
    /// schedule belongs to). Renamed from the former CIP-specific "InterfaceId"
    /// to avoid leaking domain naming.
    /// </summary>
    public int ContextId { get; set; }

    /// <summary>Optional consumer-supplied tag payload for round-tripping arbitrary data.</summary>
    public object? Tag { get; set; }

    /// <summary>Gets or sets the start time-of-day for the schedule.</summary>
    public DateTime StartTime { get; set; }

    /// <summary>Gets or sets the display frequency label.</summary>
    public string? Frequency { get; set; }

    /// <summary>Gets or sets the recurrence pattern (Daily, Weekly, Monthly, Yearly).</summary>
    public string? Pattern { get; set; }

    /// <summary>Gets or sets the interval associated with the pattern.</summary>
    public int Interval { get; set; }

    /// <summary>Gets or sets the day of month (1-31) used when applicable.</summary>
    public int DayOfMonth { get; set; } = 1;

    /// <summary>Gets or sets the month number (1-12) used when applicable.</summary>
    public int Month { get; set; } = 1;

    /// <summary>Gets or sets the selected weekday names.</summary>
    public List<string> Days { get; set; } = new();

    /// <summary>Gets or sets the recurrence start date.</summary>
    public DateTime StartDate { get; set; }

    /// <summary>Gets or sets the end-type discriminator.</summary>
    public string? EndType { get; set; }

    /// <summary>Gets or sets the end date when <see cref="EndType"/> is "EndBy".</summary>
    public DateTime? EndDate { get; set; }

    /// <summary>Gets or sets the number of occurrences when <see cref="EndType"/> is "EndAfter".</summary>
    public int? Occurrences { get; set; }

    /// <summary>Gets or sets the list of execution times (Multiple Times mode).</summary>
    public List<DateTime> ExecutionTimes { get; set; } = new();

    /// <summary>Gets or sets the generated cron expression for this schedule.</summary>
    public string? CronExpression { get; set; }

    /// <summary>Gets or sets the schedule mode discriminator.</summary>
    public string ScheduleMode { get; set; } = "SingleTime";

    /// <summary>Gets or sets a list of specific hours.</summary>
    public List<int> Hours { get; set; } = new();

    /// <summary>Gets or sets the start hour for hour-range modes.</summary>
    public int? StartHour { get; set; }

    /// <summary>Gets or sets the end hour for hour-range modes.</summary>
    public int? EndHour { get; set; }

    /// <summary>Gets or sets the minute interval for "Every X Minutes" mode.</summary>
    public int? MinuteInterval { get; set; }

    /// <summary>Gets or sets the hour interval for "Every X Hours" mode.</summary>
    public int? HourInterval { get; set; }

    /// <summary>
    /// "EveryDay", "SpecificWeekdays" or "SpecificDayOfMonth".
    /// Drives the day/dayOfWeek fields of the generated cron.
    /// </summary>
    public string DayMode { get; set; } = "EveryDay";

    /// <summary>
    /// "EveryMonth" or "SpecificMonths". Drives the month field of the generated cron.
    /// </summary>
    public string MonthMode { get; set; } = "EveryMonth";

    /// <summary>Gets or sets the 1..12 selected months when <see cref="MonthMode"/> = "SpecificMonths".</summary>
    public List<int> SelectedMonths { get; set; } = new();
}

/// <summary>Standard recurrence patterns.</summary>
public enum RecurrencePattern
{
    /// <summary>Daily.</summary>
    Daily,

    /// <summary>Weekly.</summary>
    Weekly,

    /// <summary>Monthly.</summary>
    Monthly,

    /// <summary>Yearly.</summary>
    Yearly
}

/// <summary>End-of-range strategy for a recurrence.</summary>
public enum RecurrenceRangeType
{
    /// <summary>No end date.</summary>
    NoEndDate,

    /// <summary>Ends by a specific date.</summary>
    EndByDate,

    /// <summary>Ends after a set number of occurrences.</summary>
    EndAfterOccurrences
}
