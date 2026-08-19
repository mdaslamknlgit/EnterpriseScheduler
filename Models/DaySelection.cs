namespace MPC.Scheduler.Blazor.Models;

/// <summary>
/// Represents day-of-week selections for weekly recurrence patterns.
/// </summary>
public class DaySelection
{
    /// <summary>Gets or sets whether Sunday is selected.</summary>
    public bool Sunday { get; set; }

    /// <summary>Gets or sets whether Monday is selected.</summary>
    public bool Monday { get; set; }

    /// <summary>Gets or sets whether Tuesday is selected.</summary>
    public bool Tuesday { get; set; }

    /// <summary>Gets or sets whether Wednesday is selected.</summary>
    public bool Wednesday { get; set; }

    /// <summary>Gets or sets whether Thursday is selected.</summary>
    public bool Thursday { get; set; }

    /// <summary>Gets or sets whether Friday is selected.</summary>
    public bool Friday { get; set; }

    /// <summary>Gets or sets whether Saturday is selected.</summary>
    public bool Saturday { get; set; }
}
