using Microsoft.Extensions.Logging;

namespace MPC.Scheduler.Blazor.Services;

/// <summary>
/// Default <see cref="ICronTimeZoneService"/> implementation that shifts
/// cron expressions using the current browser offset (from
/// <see cref="BrowserTimeZoneContext"/>), falling back to the configured
/// browser offset has been provided (e.g., server prerender).
/// </summary>
public class CronTimeZoneService : ICronTimeZoneService
{
    private readonly ILogger<CronTimeZoneService> _logger;
    private readonly BrowserTimeZoneContext _browserTz;

    /// <summary>Initializes a new instance of <see cref="CronTimeZoneService"/>.</summary>
    /// <param name="logger">Logger.</param>
    /// <param name="browserTz">Per-circuit browser timezone context.</param>
    /// <param name="options">Enterprise scheduler options.</param>
    public CronTimeZoneService(
        ILogger<CronTimeZoneService> logger,
        BrowserTimeZoneContext browserTz)
    {
        _logger = logger;
        _browserTz = browserTz;
    }

    /// <inheritdoc />
    public Task<string> ConvertLocalCronToUtcAsync(string cron)
        => Task.FromResult(Shift(cron, toUtc: true));

    /// <inheritdoc />
    public Task<string> ConvertUtcCronToLocalAsync(string cron)
        => Task.FromResult(Shift(cron, toUtc: false));

    private string Shift(string cron, bool toUtc)
    {
        if (string.IsNullOrWhiteSpace(cron))
        {
            return cron ?? string.Empty;
        }

        int localOffsetMinutes = _browserTz.OffsetMinutes ?? 0;

        // Local -> UTC: subtract offset. UTC -> Local: add offset.
        int offsetMinutes = toUtc ? -localOffsetMinutes : localOffsetMinutes;

        if (offsetMinutes == 0)
        {
            return cron;
        }

        try
        {
            var trimmed = cron.Trim().Trim('"', '\'');
            var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            bool hadSeconds = parts.Length == 6;
            if (parts.Length == 5)
            {
                parts = new[] { "0" }.Concat(parts).ToArray();
            }
            else if (parts.Length != 6)
            {
                return cron;
            }

            if (!TryShiftMinuteHour(parts[1], parts[2], parts[5], offsetMinutes,
                    out var newMinute, out var newHour, out var newDow))
            {
                return cron;
            }

            return hadSeconds
                ? $"{parts[0]} {newMinute} {newHour} {parts[3]} {parts[4]} {newDow}"
                : $"{newMinute} {newHour} {parts[3]} {parts[4]} {newDow}";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cron shift failed for '{Cron}'; returning original.", cron);
            return cron;
        }
    }

    private static bool TryShiftMinuteHour(
        string minuteField,
        string hourField,
        string dowField,
        int offsetMinutes,
        out string newMinute,
        out string newHour,
        out string newDow)
    {
        newMinute = minuteField;
        newHour = hourField;
        newDow = dowField;

        if (minuteField.Contains('*') || minuteField.Contains('/') || minuteField.Contains('-'))
        {
            return false;
        }

        if (hourField.Contains('*') || hourField.Contains('/') || hourField.Contains('-'))
        {
            return false;
        }

        if (!int.TryParse(minuteField, out var minute) || minute < 0 || minute > 59)
        {
            return false;
        }

        var hourList = hourField
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(h => int.TryParse(h, out var v) ? v : -1)
            .ToList();

        if (hourList.Any(h => h < 0 || h > 23))
        {
            return false;
        }

        var shiftedMinutes = minute + (offsetMinutes % 60);
        var extraHourFromMinute = 0;
        if (shiftedMinutes >= 60) { extraHourFromMinute = 1; shiftedMinutes -= 60; }
        else if (shiftedMinutes < 0) { extraHourFromMinute = -1; shiftedMinutes += 60; }

        var hourShift = (offsetMinutes / 60) + extraHourFromMinute;

        var dayShifts = new HashSet<int>();
        var shiftedHours = hourList
            .Select(h =>
            {
                var raw = h + hourShift;
                dayShifts.Add((int)Math.Floor(raw / 24.0));
                return ((raw % 24) + 24) % 24;
            })
            .OrderBy(h => h)
            .Distinct()
            .ToList();

        newMinute = shiftedMinutes.ToString();
        newHour = string.Join(",", shiftedHours);

        if (dayShifts.Count != 1)
        {
            return false;
        }

        var dayDelta = dayShifts.First();
        if (dayDelta != 0 && dowField != "*" && dowField != "?")
        {
            if (dowField.Contains('/') || dowField.Contains('-'))
            {
                return false;
            }

            var dowList = dowField
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(d => int.TryParse(d, out var v) ? v : -1)
                .ToList();

            if (dowList.Any(d => d < 0 || d > 6))
            {
                return false;
            }

            newDow = string.Join(",",
                dowList.Select(d => ((d + dayDelta) % 7 + 7) % 7).OrderBy(d => d).Distinct());
        }

        return true;
    }
}
