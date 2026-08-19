using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using MPC.Scheduler.Blazor.Services;

namespace MPC.Scheduler.Blazor.Components;

/// <summary>
/// Renders nothing. On first render it calls JS interop to capture the
/// browser's UTC offset and IANA timezone id, then populates
/// <see cref="BrowserTimeZoneContext"/> for the current circuit. Place a
/// single instance in a top-level layout (e.g. <c>MainLayout.razor</c>).
/// </summary>
public partial class BrowserTimeZoneInitializer : ComponentBase
{
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private BrowserTimeZoneContext BrowserTz { get; set; } = default!;
    [Inject] private ILogger<BrowserTimeZoneInitializer> Logger { get; set; } = default!;

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || BrowserTz.OffsetMinutes.HasValue)
        {
            return;
        }

        try
        {
            var offsetMinutes = await JS.InvokeAsync<int>("getLocalTimeZoneOffsetMinutes");
            var tzName = await JS.InvokeAsync<string>("getLocalTimeZoneName");
            BrowserTz.Set(offsetMinutes, tzName);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Failed to initialize BrowserTimeZoneContext from JS interop.");
        }
    }
}
