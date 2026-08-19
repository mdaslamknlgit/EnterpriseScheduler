using Cronos;
using NCrontab;

namespace MPC.Scheduler.Blazor.Services;

/// <summary>
/// Default <see cref="ICronExpressionService"/> implementation that supports
/// both 5- and 6-field cron expressions (Azure style with seconds).
/// </summary>
public class CronExpressionService : ICronExpressionService
{
    /// <inheritdoc />
    public string GetCronDescriptionByHumanReadable(string cronExpression)
    {
        if (string.IsNullOrWhiteSpace(cronExpression))
        {
            return "Invalid cron expression";
        }

        try
        {
            // Strip surrounding quotes (single or double) that may come from JSON-encoded values
            cronExpression = cronExpression.Trim().Trim('"', '\'');

            // Normalize Quartz-style '?' (no-specific-value) to standard cron '*'
            cronExpression = cronExpression.Replace('?', '*');

            var parts = cronExpression.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            // Support Azure 5-field by adding seconds
            if (parts.Length == 5)
            {
                cronExpression = $"0 {cronExpression}";
                parts = cronExpression.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            }

            if (parts.Length != 6)
            {
                return "Invalid Azure cron format";
            }

            // Validate
            CrontabSchedule.Parse(
                cronExpression,
                new CrontabSchedule.ParseOptions
                {
                    IncludingSeconds = true
                });

            var minute = parts[1];
            var hour = parts[2];
            var day = parts[3];
            var month = parts[4];
            var week = parts[5];

            var description = new List<string>
            {
                GetTimeDescription(hour, minute)
            };

            // Day
            if (day == "*" && week == "*")
            {
                description.Add("every day");
            }
            else if (day.StartsWith("*/"))
            {
                description.Add($"every {day[2..]} days");
            }
            else if (day.Contains(','))
            {
                description.Add($"on days {day}");
            }
            else if (day != "*")
            {
                description.Add($"on day {day}");
            }
            else if (week != "*")
            {
                description.Add($"every {GetWeekDays(week)}");
            }

            // Month
            if (month.StartsWith("*/"))
            {
                description.Add($"every {month[2..]} months");
            }
            else if (month != "*")
            {
                description.Add($"in {GetMonths(month)}");
            }

            return $"Runs {string.Join(" ", description)}";
        }
        catch
        {
            return "Invalid cron expression";
        }
    }

    /// <inheritdoc />
    public string GetNextOccurrence(string cronExpression, string ianaTimezone)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(cronExpression))
            {
                return string.Empty;
            }

            var parts = cronExpression.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

            // Cronos uses 6-part (with seconds) or 5-part — normalize to 5-part
            var normalizedCron = parts.Length == 6
                ? string.Join(" ", parts.Skip(1))   // drop seconds
                : cronExpression.Trim();

            var expression = CronExpression.Parse(normalizedCron);

            var timezone = TimeZoneInfo.FindSystemTimeZoneById(ianaTimezone);

            var next = expression.GetNextOccurrence(DateTimeOffset.UtcNow, timezone);

            if (next is null)
            {
                return string.Empty;
            }

            var localNext = TimeZoneInfo.ConvertTime(next.Value, timezone);

            return localNext.ToString("MMM dd, yyyy hh:mm tt zzz");
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<DateTimeOffset> GetNextOccurrences(string cronExpression, int count, string ianaTimezone)
    {
        if (string.IsNullOrWhiteSpace(cronExpression) || count <= 0)
        {
            return Array.Empty<DateTimeOffset>();
        }

        try
        {
            var parts = cronExpression.Trim().Trim('"', '\'').Split(' ', StringSplitOptions.RemoveEmptyEntries);

            var normalizedCron = parts.Length == 6
                ? string.Join(" ", parts.Skip(1))
                : string.Join(" ", parts);

            var expression = CronExpression.Parse(normalizedCron);
            var timezone = TimeZoneInfo.FindSystemTimeZoneById(ianaTimezone);

            var results = new List<DateTimeOffset>(count);
            var cursor = DateTimeOffset.UtcNow;

            for (var i = 0; i < count; i++)
            {
                var next = expression.GetNextOccurrence(cursor, timezone);
                if (next is null)
                {
                    break;
                }

                results.Add(next.Value);
                cursor = next.Value.AddSeconds(1);
            }

            return results;
        }
        catch
        {
            return Array.Empty<DateTimeOffset>();
        }
    }

    #region Helper Methods

    private static string GetTimeDescription(string hour, string minute)
    {
        if (hour == "*" && minute == "*")
        {
            return "every minute";
        }

        // Every X minutes: minute = "*/N", hour = "*"
        if (hour == "*" && minute.StartsWith("*/"))
        {
            return $"every {minute[2..]} minutes";
        }

        // Every X hours: hour = "*/N", minute = "0"
        if (hour.StartsWith("*/"))
        {
            var h = hour[2..];
            return minute == "0" || minute == "*"
                ? $"every {h} hours"
                : $"every {h} hours at minute {minute}";
        }

        if (hour == "*")
        {
            return $"every hour at minute {minute}";
        }

        if (hour.Contains(','))
        {
            var times = hour.Split(',')
                            .Select(h => $"{int.Parse(h):00}:{int.Parse(minute):00}");

            return $"at {string.Join(" and ", times)}";
        }

        return $"at {int.Parse(hour):00}:{int.Parse(minute):00}";
    }

    private static string GetWeekDays(string value)
    {
        var map = new Dictionary<string, string>
        {
            ["0"] = "Sunday",
            ["1"] = "Monday",
            ["2"] = "Tuesday",
            ["3"] = "Wednesday",
            ["4"] = "Thursday",
            ["5"] = "Friday",
            ["6"] = "Saturday"
        };

        return string.Join(", ",
            value.Split(',')
                 .Select(x => map.TryGetValue(x, out var d) ? d : x));
    }

    private static string GetMonths(string value)
    {
        var months = new[]
        {
            string.Empty,
            "January","February","March","April","May","June",
            "July","August","September","October","November","December"
        };

        return string.Join(", ",
            value.Split(',')
                 .Select(x => months[int.Parse(x)]));
    }

    #endregion
}
