# MPC.Scheduler.Blazor

Reusable Blazor scheduler / cron recurrence dialog components and services for Blazor Server applications on **.NET 8**.

Ships an `EnterpriseSchedulerDialog` that authors 5- or 6-field cron expressions with a human-readable preview, timezone-aware display, and an optional approval workflow.

> **Dependency:** the dialog is built on **Telerik UI for Blazor**. Consumers must already have Telerik registered (`AddTelerikBlazor()`) and the Telerik theme referenced.

---

## 1. Install

    dotnet add package MPC.Scheduler.Blazor

## 2. Register services

In `Program.cs`:

    using MPC.Scheduler.Blazor.Extensions;

    builder.Services.AddEnterpriseScheduler();

`AddEnterpriseScheduler(...)` registers the following as **Scoped**:

| Service | Purpose |
|---|---|
| `CronParserService` | Parse cron → `RecurrenceSchedule`. |
| `ICronExpressionService` → `CronExpressionService` | Human-readable descriptions + next occurrence. |
| `ICronTimeZoneService` → `CronTimeZoneService` | Shift cron between browser-local and UTC. |
| `BrowserTimeZoneContext` | Per-circuit browser offset holder (populated by `BrowserTimeZoneInitializer`). |

## 3. Add usings to `_Imports.razor`

    @using MPC.Scheduler.Blazor
    @using MPC.Scheduler.Blazor.Components
    @using MPC.Scheduler.Blazor.Models

## 4. Reference static assets

From the host page (`_Host.cshtml`, `App.razor`, or `index.html`):

    <link href="_content/MPC.Scheduler.Blazor/mpc-scheduler.css" rel="stylesheet" />
    <script src="_content/MPC.Scheduler.Blazor/mpc-scheduler.js"></script>

## 5. Populate the browser timezone

Drop `<BrowserTimeZoneInitializer />` once in a top-level layout (e.g. `MainLayout.razor`). It invokes the packaged JS helpers on first render and populates `BrowserTimeZoneContext` for the current circuit:

    @using MPC.Scheduler.Blazor.Components

    <BrowserTimeZoneInitializer />

---

## Minimum consumer sample

`Pages/Example.razor`:

    @page "/scheduler-example"

    <TelerikButton OnClick="@(() => showDialog = true)">Open Scheduler</TelerikButton>

    <EnterpriseSchedulerDialog @bind-Visible="@showDialog"
                               ExistingCron="@existingCron"
                               ContextId="@entityId"
                               DisplayName="@entityName"
                               OnOkClicked="@HandleOk" />

    @if (!string.IsNullOrEmpty(savedCron))
    {
        <div>Saved cron: <code>@savedCron</code></div>
    }

    @code {
        private bool showDialog;
        private string? existingCron = "0 30 14 ? * 1,3"; // Mon & Wed at 14:30
        private int entityId = 42;
        private string entityName = "My Entity";
        private string? savedCron;

        private void HandleOk(RecurrenceSchedule schedule)
        {
            savedCron = schedule.CronExpression;
            // schedule.ContextId, schedule.Pattern, schedule.Days, etc. available here
        }
    }

---

## `EnterpriseSchedulerDialog` parameters

| Parameter | Type | Default | Description |
|---|---|---|---|
| `Visible` | `bool` | `false` | Controls dialog visibility. Use `@bind-Visible`. |
| `VisibleChanged` | `EventCallback<bool>` | — | Fired when visibility changes. |
| `ExistingCron` | `string?` | `null` | Cron expression to load when the dialog opens. |
| `ContextId` | `int` | `0` | Consumer-defined identifier round-tripped on the returned `RecurrenceSchedule`. |
| `DisplayName` | `string?` | `null` | Shown in the dialog title after "Enterprise Scheduler". |
| `OnOkClicked` | `EventCallback<RecurrenceSchedule>` | — | Fired when the user clicks **Set**. |

---

## Supporting components

- **`<CronHumanReadable Cron="..." Mode="..." Legend="..." />`** — plain-English summary of a cron expression.
- **`<CronExpressionBox Cron="..." Mode="..." Legend="..." />`** — displays the (optionally shifted) cron literal.

Both accept a `CronConversionMode`:

| Mode | Effect |
|---|---|
| `CronConversionMode.None` | Show the cron as-is. |
| `CronConversionMode.UtcToLocal` | Shift a stored UTC cron into the browser's local time for display. |
| `CronConversionMode.LocalToUtc` | Shift a locally-authored cron into UTC (e.g. before persisting). |

---

## License

MIT