using Microsoft.AspNetCore.Components;
using MPC.Scheduler.Blazor.Models;
using MPC.Scheduler.Blazor.Services;

namespace MPC.Scheduler.Blazor.Components;

/// <summary>
/// Displays a human-readable description of a cron expression, optionally
/// converting between UTC and browser-local time (via
/// <see cref="ICronTimeZoneService"/>) before generating the description.
/// </summary>
public partial class CronHumanReadable
{
    private string _description = string.Empty;
    private string? _lastCron;
    private CronConversionMode _lastMode;

    [Inject] private ICronTimeZoneService TimeZoneSvc { get; set; } = default!;
    [Inject] private ICronExpressionService CronDescriptionSvc { get; set; } = default!;

    /// <summary>Cron expression to describe.</summary>
    [Parameter] public string? Cron { get; set; }

    /// <summary>Conversion direction to apply before describing. Defaults to UTC ? Local.</summary>
    [Parameter] public CronConversionMode Mode { get; set; } = CronConversionMode.UtcToLocal;

    /// <summary>Fieldset legend text.</summary>
    [Parameter] public string Legend { get; set; } = "Human Readable";

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (Cron == _lastCron && Mode == _lastMode)
        {
            return;
        }

        _lastCron = Cron;
        _lastMode = Mode;

        if (string.IsNullOrWhiteSpace(Cron))
        {
            _description = string.Empty;
            return;
        }

        try
        {
            var converted = Mode switch
            {
                CronConversionMode.UtcToLocal => await TimeZoneSvc.ConvertUtcCronToLocalAsync(Cron),
                CronConversionMode.LocalToUtc => await TimeZoneSvc.ConvertLocalCronToUtcAsync(Cron),
                _ => Cron
            };

            _description = CronDescriptionSvc.GetCronDescriptionByHumanReadable(converted);
        }
        catch
        {
            _description = string.Empty;
        }
    }
}
