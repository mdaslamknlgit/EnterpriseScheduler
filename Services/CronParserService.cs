using Microsoft.Extensions.Logging;
using MPC.Scheduler.Blazor.Models;
using Constant = MPC.Scheduler.Blazor.Constants.SchedulerConstants;

namespace MPC.Scheduler.Blazor.Services;

/// <summary>
/// Service for parsing and converting cron expressions to <see cref="RecurrenceSchedule"/>
/// instances and vice versa.
/// </summary>
public class CronParserService
{
    private readonly ILogger<CronParserService> _logger;

    /// <summary>Initializes a new instance of <see cref="CronParserService"/>.</summary>
    /// <param name="logger">Logger.</param>
    public CronParserService(ILogger<CronParserService> logger)
    {
        _logger = logger;
    }

    /// <summary>Parses a cron expression and converts it to a <see cref="RecurrenceSchedule"/>.</summary>
    /// <param name="cronExpression">The cron expression to parse (5 or 6 fields).</param>
    /// <returns>Populated schedule, or <c>null</c> on failure.</returns>
    public RecurrenceSchedule? ParseCronToSchedule(string? cronExpression)
    {
        if (string.IsNullOrWhiteSpace(cronExpression))
        {
            _logger.LogWarning("Empty or null cron expression provided");
            return null;
        }

        try
        {
            cronExpression = cronExpression
                .Trim()
                .Trim('"', '\'', '\\')
                .Replace("\\\"", string.Empty)
                .Replace("\"", string.Empty);

            var parts = cronExpression
                .Trim()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 5)
            {
                cronExpression = $"0 {cronExpression}";
                parts = cronExpression.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            }

            if (parts.Length != 6)
            {
                _logger.LogWarning(
                    "Invalid cron expression format: {CronExpression}. Expected 5 or 6 parts",
                    cronExpression);
                return null;
            }

            var schedule = new RecurrenceSchedule
            {
                StartDate = DateTime.Today,
                EndType = "NoEndDate"
            };

            ParseTime(parts, schedule);
            ParsePattern(parts, schedule);

            _logger.LogInformation("Successfully parsed cron expression: {CronExpression}", cronExpression);
            return schedule;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error parsing cron expression: {CronExpression}", cronExpression);
            return null;
        }
    }

    /// <summary>Converts a <see cref="RecurrenceSchedule"/> to a cron expression.</summary>
    /// <param name="schedule">The schedule to convert.</param>
    /// <returns>A 6-field cron expression.</returns>
    public string ConvertScheduleToCron(RecurrenceSchedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        try
        {
            if (schedule.ScheduleMode == Constant.SCHEDULE_MODE_EVERY_X_MINUTES &&
                schedule.MinuteInterval.HasValue &&
                schedule.MinuteInterval.Value >= 1 &&
                schedule.MinuteInterval.Value <= 59)
            {
                var m = schedule.MinuteInterval.Value;
                var everyMinCron = m == 1 ? "0 * * * * *" : $"0 */{m} * * * *";

                _logger.LogInformation("Converted schedule to cron: {CronExpression}", everyMinCron);
                return everyMinCron;
            }

            if (schedule.ScheduleMode == Constant.SCHEDULE_MODE_EVERY_X_HOURS &&
                schedule.HourInterval.HasValue &&
                schedule.HourInterval.Value >= 1 &&
                schedule.HourInterval.Value <= 23)
            {
                var h = schedule.HourInterval.Value;
                var everyHrCron = $"0 0 */{h} * * *";

                _logger.LogInformation("Converted schedule to cron: {CronExpression}", everyHrCron);
                return everyHrCron;
            }

            var second = "0";
            var minute = schedule.StartTime.Minute.ToString();
            var hour = schedule.StartTime.Hour.ToString();

            if (schedule.ScheduleMode == "MultipleTimes" &&
                schedule.ExecutionTimes is { Count: > 0 })
            {
                var hours = schedule.ExecutionTimes
                    .Select(t => t.Hour)
                    .Distinct()
                    .OrderBy(h => h)
                    .ToList();

                minute = schedule.ExecutionTimes.First().Minute.ToString();
                hour = string.Join(",", hours);
            }

            var dayOfMonth = "*";
            var month = "*";
            var dayOfWeek = "*";

            bool useNewModes =
                !string.IsNullOrEmpty(schedule.DayMode) ||
                !string.IsNullOrEmpty(schedule.MonthMode);

            if (useNewModes)
            {
                switch (schedule.DayMode)
                {
                    case Constant.DAY_MODE_SPECIFIC_WEEKDAYS:
                        dayOfMonth = "?";
                        dayOfWeek = ConvertDaysToCron(schedule.Days);
                        break;

                    case Constant.DAY_MODE_SPECIFIC_DAY_OF_MONTH:
                        dayOfMonth = schedule.DayOfMonth > 0 ? schedule.DayOfMonth.ToString() : "1";
                        dayOfWeek = "?";
                        break;

                    case Constant.DAY_MODE_EVERY_DAY:
                    default:
                        dayOfMonth = "*";
                        dayOfWeek = "*";
                        break;
                }

                if (schedule.MonthMode == Constant.MONTH_MODE_SPECIFIC_MONTHS &&
                    schedule.SelectedMonths is { Count: > 0 })
                {
                    month = string.Join(",", schedule.SelectedMonths.Distinct().OrderBy(mm => mm));
                }
                else
                {
                    month = "*";
                }

                if (dayOfMonth != "*" && dayOfMonth != "?" &&
                    dayOfWeek != "*" && dayOfWeek != "?")
                {
                    dayOfMonth = "?";
                }
            }
            else
            {
                dayOfWeek = "?";
                switch (schedule.Pattern)
                {
                    case "Daily":
                        if (schedule.Interval > 1)
                        {
                            dayOfMonth = $"*/{schedule.Interval}";
                            dayOfWeek = "?";
                        }
                        else
                        {
                            dayOfMonth = "*";
                            dayOfWeek = "*";
                        }
                        break;

                    case "Weekly":
                        dayOfMonth = "?";
                        dayOfWeek = ConvertDaysToCron(schedule.Days);
                        break;

                    case "Monthly":
                        dayOfMonth = schedule.DayOfMonth.ToString();
                        month = schedule.Interval > 1 ? $"*/{schedule.Interval}" : "*";
                        dayOfWeek = "?";
                        break;

                    case "Yearly":
                        dayOfMonth = schedule.DayOfMonth > 0 ? schedule.DayOfMonth.ToString() : schedule.StartDate.Day.ToString();
                        month = schedule.Month > 0 ? schedule.Month.ToString() : schedule.StartDate.Month.ToString();
                        dayOfWeek = "?";
                        break;
                }
            }

            var cronExpression = $"{second} {minute} {hour} {dayOfMonth} {month} {dayOfWeek}";
            _logger.LogInformation("Converted schedule to cron: {CronExpression}", cronExpression);
            return cronExpression;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error converting schedule to cron expression");
            throw;
        }
    }

    #region Private Parsing Helpers

    private void ParseTime(string[] parts, RecurrenceSchedule schedule)
    {
        string minutePart = parts[1];
        string hourPart = parts[2];

        schedule.ExecutionTimes = new List<DateTime>();

        if (hourPart == "*" && (minutePart == "*" || minutePart.StartsWith("*/")))
        {
            schedule.ScheduleMode = Constant.SCHEDULE_MODE_EVERY_X_MINUTES;

            int interval = 1;
            if (minutePart.StartsWith("*/") && int.TryParse(minutePart[2..], out int parsedInterval))
            {
                interval = parsedInterval;
            }

            schedule.MinuteInterval = interval;
            schedule.StartTime = DateTime.Today;
            ParseFrequency(parts, schedule);
            return;
        }

        if (hourPart.StartsWith("*/"))
        {
            schedule.ScheduleMode = Constant.SCHEDULE_MODE_EVERY_X_HOURS;

            int hourInterval = 1;
            if (int.TryParse(hourPart[2..], out int parsedHourInterval))
            {
                hourInterval = parsedHourInterval;
            }

            schedule.HourInterval = hourInterval;
            schedule.StartTime = DateTime.Today;
            ParseFrequency(parts, schedule);
            return;
        }

        int minute = int.TryParse(NormalizeCronPart(minutePart), out int parsedMinute) ? parsedMinute : 0;

        if (hourPart.Contains(','))
        {
            schedule.ScheduleMode = Constant.SCHEDULE_MODE_MULTIPLE_TIMES;

            foreach (string hourValue in hourPart.Split(','))
            {
                if (int.TryParse(hourValue, out int parsedHour))
                {
                    schedule.ExecutionTimes.Add(
                        DateTime.Today.AddHours(parsedHour).AddMinutes(minute));
                }
            }

            if (schedule.ExecutionTimes.Count > 0)
            {
                schedule.StartTime = schedule.ExecutionTimes.First();
            }
        }
        else
        {
            schedule.ScheduleMode = Constant.SCHEDULE_MODE_SINGLE_TIME;

            int hour = int.TryParse(NormalizeCronPart(hourPart), out int parsedHour) ? parsedHour : 0;
            var executionTime = DateTime.Today.AddHours(hour).AddMinutes(minute);

            schedule.StartTime = executionTime;
            schedule.ExecutionTimes.Add(executionTime);
        }

        ParseFrequency(parts, schedule);
    }

    private static string NormalizeCronPart(string cronPart)
    {
        if (string.IsNullOrWhiteSpace(cronPart))
        {
            return "0";
        }

        if (cronPart.Contains(','))
        {
            return cronPart.Split(',')[0];
        }

        if (cronPart.Contains('-'))
        {
            return cronPart.Split('-')[0];
        }

        if (cronPart.StartsWith("*/"))
        {
            return "0";
        }

        if (cronPart.Contains('/'))
        {
            return cronPart.Split('/')[0];
        }

        if (cronPart == "*")
        {
            return "0";
        }

        return cronPart;
    }

    private static void ParseFrequency(string[] parts, RecurrenceSchedule schedule)
    {
        var minute = parts[1];

        if (minute.Contains('/'))
        {
            var intervalPart = minute.Split('/')[1];
            if (int.TryParse(intervalPart, out int intervalMinutes))
            {
                schedule.Frequency = intervalMinutes switch
                {
                    15 => Constant.FREQUENCY_15_MINUTES,
                    30 => Constant.FREQUENCY_30_MINUTES,
                    60 => Constant.FREQUENCY_1_HOUR,
                    _ => Constant.FREQUENCY_30_MINUTES
                };
            }
            else
            {
                schedule.Frequency = Constant.FREQUENCY_30_MINUTES;
            }
        }
        else
        {
            schedule.Frequency = Constant.FREQUENCY_30_MINUTES;
        }
    }

    private static void ParsePattern(string[] parts, RecurrenceSchedule schedule)
    {
        var dayOfMonth = parts[3];
        var month = parts[4];
        var dayOfWeek = parts[5];

        if (dayOfWeek != "*" && dayOfWeek != "?")
        {
            schedule.DayMode = Constant.DAY_MODE_SPECIFIC_WEEKDAYS;
            ParseWeeklyPattern(dayOfWeek, schedule);
        }
        else if (dayOfMonth != "*" && dayOfMonth != "?")
        {
            schedule.DayMode = Constant.DAY_MODE_SPECIFIC_DAY_OF_MONTH;
            if (int.TryParse(dayOfMonth.Split(',')[0], out int day))
            {
                schedule.DayOfMonth = day;
            }
        }
        else
        {
            schedule.DayMode = Constant.DAY_MODE_EVERY_DAY;
        }

        if (month != "*" && month != "?")
        {
            schedule.MonthMode = Constant.MONTH_MODE_SPECIFIC_MONTHS;
            schedule.SelectedMonths = month
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s.Trim(), out var n) ? n : 0)
                .Where(n => n >= 1 && n <= 12)
                .Distinct()
                .OrderBy(n => n)
                .ToList();

            if (int.TryParse(month.Split(',')[0], out int firstMonth))
            {
                schedule.Month = firstMonth;
            }
        }
        else
        {
            schedule.MonthMode = Constant.MONTH_MODE_EVERY_MONTH;
            schedule.SelectedMonths = new List<int>();
        }

        if ((dayOfWeek == "*" || dayOfWeek == "?") &&
            (dayOfMonth == "*" || dayOfMonth == "?") &&
            month == "*")
        {
            schedule.Pattern = Constant.PATTERN_DAILY;
            schedule.Interval = 1;
        }
        else if (dayOfWeek != "*" && dayOfWeek != "?")
        {
            schedule.Pattern = Constant.PATTERN_WEEKLY;
            schedule.Interval = 1;
        }
        else if (dayOfMonth != "*" && dayOfMonth != "?")
        {
            schedule.Pattern = Constant.PATTERN_MONTHLY;
            schedule.Interval = 1;
        }
        else if (month != "*")
        {
            schedule.Pattern = Constant.PATTERN_YEARLY;
            schedule.Interval = 1;
        }
        else
        {
            schedule.Pattern = Constant.PATTERN_DAILY;
            schedule.Interval = 1;
        }
    }

    private static void ParseWeeklyPattern(string dayOfWeek, RecurrenceSchedule schedule)
    {
        schedule.Days = new List<string>();

        if (dayOfWeek.Contains('/'))
        {
            var intervalPart = dayOfWeek.Split('/');
            schedule.Interval = intervalPart.Length > 1 && int.TryParse(intervalPart[1], out int interval)
                ? interval
                : 1;
        }
        else
        {
            schedule.Interval = 1;
        }

        foreach (var day in dayOfWeek.Split(','))
        {
            var cleanDay = day.Trim().Split('/')[0];

            switch (cleanDay.ToUpper())
            {
                case "0":
                case "7":
                case "SUN": schedule.Days.Add("Sunday"); break;
                case "1":
                case "MON": schedule.Days.Add("Monday"); break;
                case "2":
                case "TUE": schedule.Days.Add("Tuesday"); break;
                case "3":
                case "WED": schedule.Days.Add("Wednesday"); break;
                case "4":
                case "THU": schedule.Days.Add("Thursday"); break;
                case "5":
                case "FRI": schedule.Days.Add("Friday"); break;
                case "6":
                case "SAT": schedule.Days.Add("Saturday"); break;
            }
        }

        if (schedule.Days.Count == 0)
        {
            schedule.Days.Add("Monday");
        }
    }

    private static string ConvertDaysToCron(List<string> days)
    {
        if (days is null || days.Count == 0)
        {
            return "*";
        }

        var cronDays = new List<string>();

        foreach (var day in days)
        {
            switch (day)
            {
                case "Sunday": cronDays.Add("0"); break;
                case "Monday": cronDays.Add("1"); break;
                case "Tuesday": cronDays.Add("2"); break;
                case "Wednesday": cronDays.Add("3"); break;
                case "Thursday": cronDays.Add("4"); break;
                case "Friday": cronDays.Add("5"); break;
                case "Saturday": cronDays.Add("6"); break;
            }
        }

        return cronDays.Count > 0 ? string.Join(",", cronDays) : "*";
    }

    #endregion
}
