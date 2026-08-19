using Microsoft.AspNetCore.Components;
using MPC.Scheduler.Blazor.Models;
using MPC.Scheduler.Blazor.Services;

namespace MPC.Scheduler.Blazor.Components;

/// <summary>
/// Displays a cron expression, optionally converting between UTC and the
/// current user's browser-local time via <see cref="ICronTimeZoneService"/>
/// before rendering.
/// </summary>
public partial class CronExpressionBox
{
    private string _converted = string.Empty;
    private string? _lastCron;
    private CronConversionMode _lastMode;

    [Inject] private ICronTimeZoneService TimeZoneSvc { get; set; } = default!;

    /// <summary>Input cron expression.</summary>
    [Parameter] public string? Cron { get; set; }

    /// <summary>Conversion direction to apply before rendering.</summary>
    [Parameter] public CronConversionMode Mode { get; set; } = CronConversionMode.UtcToLocal;

    /// <summary>Fieldset legend text.</summary>
    [Parameter] public string Legend { get; set; } = "Cron";

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (Cron == _lastCron && Mode == _lastMode)
        {
            return;
        }

        _lastCron = Cron;
        _lastMode = Mode;
        _converted = await ConvertAsync(Cron);
    }

    private async Task<string> ConvertAsync(string? cron)
    {
        if (string.IsNullOrWhiteSpace(cron))
        {
            return string.Empty;
        }

        try
        {
            return Mode switch
            {
                CronConversionMode.UtcToLocal => await TimeZoneSvc.ConvertUtcCronToLocalAsync(cron),
                CronConversionMode.LocalToUtc => await TimeZoneSvc.ConvertLocalCronToUtcAsync(cron),
                _ => cron
            };
        }
        catch
        {
            return cron;
        }
    }
}
