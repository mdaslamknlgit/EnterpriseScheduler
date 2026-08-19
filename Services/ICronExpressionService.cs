namespace MPC.Scheduler.Blazor.Services;

/// <summary>
/// Provides human-readable descriptions and next-occurrence calculations for cron expressions.
/// </summary>
public interface ICronExpressionService
{
    /// <summary>Returns a human-readable description of a cron expression.</summary>
    /// <param name="cronExpression">The cron expression to describe.</param>
    /// <returns>A human-readable description, or an error message if the input is invalid.</returns>
    string GetCronDescriptionByHumanReadable(string cronExpression);

    /// <summary>Returns the next occurrence of the given cron expression in the specified IANA timezone.</summary>
    /// <param name="cronExpression">The cron expression.</param>
    /// <param name="ianaTimezone">IANA timezone identifier (e.g. "America/New_York").</param>
    /// <returns>Formatted next occurrence timestamp, or an empty string on failure.</returns>
    string GetNextOccurrence(string cronExpression, string ianaTimezone);

    /// <summary>
    /// Returns the next <paramref name="count"/> occurrences of the given cron expression
    /// as <see cref="DateTimeOffset"/> values in the specified IANA timezone. Returns an
    /// empty list on failure.
    /// </summary>
    /// <param name="cronExpression">The cron expression.</param>
    /// <param name="count">Number of occurrences to return.</param>
    /// <param name="ianaTimezone">IANA timezone identifier (e.g. "America/New_York").</param>
    IReadOnlyList<DateTimeOffset> GetNextOccurrences(string cronExpression, int count, string ianaTimezone);
}
