using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using MPC.Scheduler.Blazor.Models;
using MPC.Scheduler.Blazor.Services;
using Telerik.Blazor.Components;
using Constant = MPC.Scheduler.Blazor.Constants.SchedulerConstants;

namespace MPC.Scheduler.Blazor.Components;

/// <summary>
/// Dialog component for configuring enterprise scheduling patterns.
/// </summary>
public partial class EnterpriseSchedulerDialog
{
    /// <summary>Controls the visibility of the dialog.</summary>
    [Parameter]
    public bool Visible { get; set; }

    /// <summary>Event callback invoked when the dialog visibility changes.</summary>
    [Parameter]
    public EventCallback<bool> VisibleChanged { get; set; }

    /// <summary>Existing cron expression to load when dialog opens.</summary>
    [Parameter]
    public string? ExistingCron { get; set; } = null;

    /// <summary>Consumer-defined context identifier (e.g. entity id being scheduled).</summary>
    [Parameter]
    public int ContextId { get; set; }

    /// <summary>Consumer-defined display name shown in the dialog title.</summary>
    [Parameter]
    public string? DisplayName { get; set; }

    /// <summary>Event callback invoked when OK is clicked with the recurrence schedule.</summary>
    [Parameter]
    public EventCallback<RecurrenceSchedule> OnOkClicked { get; set; }

    private string OriginalCronExpression = string.Empty;
    private bool HasUserModifiedSchedule = false;

    /// <summary>Gets the currently generated cron expression.</summary>
    public string? GeneratedCronExpression { get; set; } = string.Empty;

    [Inject] private ILogger<EnterpriseSchedulerDialog> Logger { get; set; } = default!;
    [Inject] private CronParserService CronParser { get; set; } = default!;
    [Inject] private ICronExpressionService CronExpressionService { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    private string _dayOfMonthError = string.Empty;
    private CancellationTokenSource? _dayOfMonthResetCts;
    private string _weekdaysError = string.Empty;
    private string _monthsError = string.Empty;
    private string _validationSummary = string.Empty;
    private string _minutesIntervalError = string.Empty;

    private int? _browserOffsetMinutes;
    private string _browserTimeZoneId = string.Empty;

    /// <summary>UTC-equivalent of the currently authored cron, for display only.</summary>
    private string StoredCronUtc { get; set; } = string.Empty;

    private string CronDescription = string.Empty;

    private DateTime startTime = DateTime.Today.AddHours(Constant.DEFAULT_START_HOUR).AddMinutes(Constant.DEFAULT_START_MINUTE);

    private List<string> frequencyOptions = [Constant.FREQUENCY_15_MINUTES, Constant.FREQUENCY_30_MINUTES, Constant.FREQUENCY_1_HOUR];

    private List<KeyValuePair<string, string>> scheduleModeOptions =
    [
        new(Constant.SCHEDULE_MODE_EVERY_X_MINUTES, "Every X Minutes"),
        new(Constant.SCHEDULE_MODE_EVERY_X_HOURS, "Every X Hours"),
        new(Constant.SCHEDULE_MODE_SINGLE_TIME, "Single Time"),
        new(Constant.SCHEDULE_MODE_MULTIPLE_TIMES, "Multiple Times")
    ];

    private string selectedFrequency = Constant.FREQUENCY_30_MINUTES;

    private List<KeyValuePair<string, string>> dayModeOptions =
    [
        new(Constant.DAY_MODE_EVERY_DAY,             "Every day"),
        new(Constant.DAY_MODE_SPECIFIC_WEEKDAYS,     "Specific day of the week"),
        new(Constant.DAY_MODE_SPECIFIC_DAY_OF_MONTH, "Specific day of the month")
    ];

    private List<KeyValuePair<string, string>> monthModeOptions =
    [
        new(Constant.MONTH_MODE_EVERY_MONTH,     "Every month"),
        new(Constant.MONTH_MODE_SPECIFIC_MONTHS, "Specific month")
    ];

    private static readonly IReadOnlyList<MonthBinding> MonthsOfYear =
    [
        new(1,  "Jan"), new(2,  "Feb"), new(3,  "Mar"), new(4,  "Apr"),
        new(5,  "May"), new(6,  "Jun"), new(7,  "Jul"), new(8,  "Aug"),
        new(9,  "Sep"), new(10, "Oct"), new(11, "Nov"), new(12, "Dec")
    ];

    private static readonly HashSet<int> _monthsWithout31 = new() { 2, 4, 6, 9, 11 };
    private const int _feb = 2;

    private sealed record MonthBinding(int Number, string Name);

    private bool IsMonthSelected(int m) => Schedule.SelectedMonths?.Contains(m) == true;

    private List<KeyValuePair<string, string>> patternOptions =
    [
        new(Constant.PATTERN_DAILY,   "Every Day"),
        new(Constant.PATTERN_WEEKLY,  "Days of Week"),
        new(Constant.PATTERN_MONTHLY, "Day of Month")
    ];

    private RecurrenceSchedule Schedule { get; set; }
        = new()
        {
            Pattern = Constant.PATTERN_WEEKLY,
            Interval = Constant.DEFAULT_INTERVAL,
            DayMode = Constant.DAY_MODE_EVERY_DAY,
            MonthMode = Constant.MONTH_MODE_EVERY_MONTH
        };

    private DaySelection days = new();

    private DateTime startDate = DateTime.Today;

    private List<string> endOptions = [Constant.END_TYPE_END_BY, Constant.END_TYPE_END_AFTER, Constant.END_TYPE_NO_END];

    private string endType = Constant.END_TYPE_END_BY;
    private DateTime endDate = DateTime.Today.AddMonths(Constant.DEFAULT_END_MONTHS);
    private int occurrences = Constant.DEFAULT_OCCURRENCES;

    private bool hasInitialized = false;
    private bool wasVisible = false;

    private List<int> multipleTimeOptions =
    [
        0, 1, 2, 3, 4, 5,
        6, 7, 8, 9, 10, 11,
        12, 13, 14, 15, 16, 17,
        18, 19, 20, 21, 22, 23
    ];

    private List<int> hourIntervalOptions = [1, 2, 3, 4, 6, 8, 12];

    private static readonly IReadOnlyList<DayBinding> DaysOfWeek =
    [
        new("Sunday",    d => d.Sunday,    (d, v) => d.Sunday    = v),
        new("Monday",    d => d.Monday,    (d, v) => d.Monday    = v),
        new("Tuesday",   d => d.Tuesday,   (d, v) => d.Tuesday   = v),
        new("Wednesday", d => d.Wednesday, (d, v) => d.Wednesday = v),
        new("Thursday",  d => d.Thursday,  (d, v) => d.Thursday  = v),
        new("Friday",    d => d.Friday,    (d, v) => d.Friday    = v),
        new("Saturday",  d => d.Saturday,  (d, v) => d.Saturday  = v)
    ];

    private sealed record DayBinding(
        string Name,
        Func<DaySelection, bool> GetValue,
        Action<DaySelection, bool> SetValue);

    private TelerikDialog? DialogRef;

    #region Controls Events

    private async Task OnScheduleModeChangedAsync(string value)
    {
        Schedule.ScheduleMode = value;

        Schedule.Pattern = Constant.PATTERN_DAILY;
        Schedule.Interval = Constant.DEFAULT_INTERVAL;
        Schedule.DayOfMonth = 1;
        Schedule.Month = 1;
        days = new DaySelection();

        Schedule.DayMode = Constant.DAY_MODE_EVERY_DAY;
        Schedule.MonthMode = Constant.MONTH_MODE_EVERY_MONTH;
        Schedule.SelectedMonths = new List<int>();

        switch (value)
        {
            case Constant.SCHEDULE_MODE_SINGLE_TIME:
                startTime = DateTime.Today.AddHours(23).AddMinutes(30);
                Schedule.ExecutionTimes = new List<DateTime> { startTime };
                break;

            case Constant.SCHEDULE_MODE_MULTIPLE_TIMES:
                Schedule.ExecutionTimes = new List<DateTime>
                {
                    DateTime.Today,
                    DateTime.Today.AddHours(12)
                };
                NormalizeExecutionTimes();
                break;

            case Constant.SCHEDULE_MODE_EVERY_X_MINUTES:
                Schedule.MinuteInterval = Constant.DEFAULT_MINUTES_INTERVAL;
                break;

            case Constant.SCHEDULE_MODE_EVERY_X_HOURS:
                Schedule.HourInterval = Constant.DEFAULT_HOURS_INTERVAL;
                break;
        }

        GenerateCron();
        await InvokeAsync(StateHasChanged);
        DialogRef?.Refresh();
    }

    private async Task OnMinutesIntervalChanged(int? value)
    {
        if (!value.HasValue)
        {
            _minutesIntervalError = $"Minute interval is required (allowed range: {Constant.MIN_MINUTES_INTERVAL}-{Constant.MAX_MINUTES_INTERVAL}).";
            await InvokeAsync(StateHasChanged);
            return;
        }

        Schedule.MinuteInterval = value.Value;

        if (value.Value < Constant.MIN_MINUTES_INTERVAL ||
            value.Value > Constant.MAX_MINUTES_INTERVAL)
        {
            _minutesIntervalError = $"Minute interval must be between {Constant.MIN_MINUTES_INTERVAL} and {Constant.MAX_MINUTES_INTERVAL}.";
            RenderKey++;
            await InvokeAsync(StateHasChanged);
            return;
        }

        _minutesIntervalError = string.Empty;
        await RefreshScheduleStateAsync();
    }

    private async Task OnHoursIntervalChanged(int? value)
    {
        if (value.HasValue && hourIntervalOptions.Contains(value.Value))
        {
            Schedule.HourInterval = value.Value;
            await RefreshScheduleStateAsync();
        }
    }

    private async Task OnDayModeChangedAsync(string value)
    {
        Schedule.DayMode = value;

        if (value == Constant.DAY_MODE_EVERY_DAY)
        {
            days = new DaySelection();
            Schedule.Days = new List<string>();
            Schedule.DayOfMonth = 1;
            _weekdaysError = string.Empty;
            _dayOfMonthError = string.Empty;
        }
        else if (value == Constant.DAY_MODE_SPECIFIC_WEEKDAYS)
        {
            Schedule.DayOfMonth = 1;
            _dayOfMonthError = string.Empty;
        }
        else if (value == Constant.DAY_MODE_SPECIFIC_DAY_OF_MONTH)
        {
            days = new DaySelection();
            Schedule.Days = new List<string>();
            if (Schedule.DayOfMonth < Constant.MIN_DAY_OF_MONTH ||
                Schedule.DayOfMonth > Constant.MAX_DAY_OF_MONTH)
            {
                Schedule.DayOfMonth = Constant.MIN_DAY_OF_MONTH;
            }
            _weekdaysError = string.Empty;
            _dayOfMonthError = string.Empty;
        }

        _validationSummary = string.Empty;
        await RefreshScheduleStateAsync();
    }

    private async Task OnMonthModeChangedAsync(string value)
    {
        Schedule.MonthMode = value;

        if (value == Constant.MONTH_MODE_EVERY_MONTH)
        {
            Schedule.SelectedMonths = new List<int>();
            _monthsError = string.Empty;
        }
        else if (value == Constant.MONTH_MODE_SPECIFIC_MONTHS &&
                 (Schedule.SelectedMonths == null || Schedule.SelectedMonths.Count == 0))
        {
            Schedule.SelectedMonths = new List<int>();
        }

        _validationSummary = string.Empty;
        await RefreshScheduleStateAsync();
    }

    private async Task OnMonthToggled(int monthNumber, bool isSelected)
    {
        Schedule.SelectedMonths ??= new List<int>();

        if (isSelected)
        {
            if (!Schedule.SelectedMonths.Contains(monthNumber))
            {
                Schedule.SelectedMonths.Add(monthNumber);
                Schedule.SelectedMonths = Schedule.SelectedMonths.OrderBy(m => m).ToList();
            }
        }
        else
        {
            Schedule.SelectedMonths.Remove(monthNumber);
        }

        if (Schedule.SelectedMonths.Count > 0)
        {
            _monthsError = string.Empty;
            _validationSummary = string.Empty;
        }

        DialogRef?.Refresh();
        await RefreshScheduleStateAsync();
    }

    private async Task OnDayOfMonthValueChanged(int? value)
    {
        Schedule.DayOfMonth = value ?? 0;

        if (!value.HasValue ||
            value.Value < Constant.MIN_DAY_OF_MONTH ||
            value.Value > Constant.MAX_DAY_OF_MONTH)
        {
            _dayOfMonthError = string.Format(
                Constant.MSG_DAY_OF_MONTH_RANGE,
                Constant.MIN_DAY_OF_MONTH,
                Constant.MAX_DAY_OF_MONTH);
            DialogRef?.Refresh();
            await InvokeAsync(StateHasChanged);

            _dayOfMonthResetCts?.Cancel();
            _dayOfMonthResetCts?.Dispose();
            _dayOfMonthResetCts = new CancellationTokenSource();
            var token = _dayOfMonthResetCts.Token;

            try
            {
                await Task.Delay(Constant.DAY_OF_MONTH_RESET_DELAY_MS, token);
            }
            catch (TaskCanceledException)
            {
                return;
            }

            if (token.IsCancellationRequested)
            {
                return;
            }

            Schedule.DayOfMonth = Constant.MIN_DAY_OF_MONTH;
            _dayOfMonthError = string.Empty;
            await RefreshScheduleStateAsync();
            return;
        }

        _dayOfMonthResetCts?.Cancel();
        _dayOfMonthError = string.Empty;
        EvaluateDayMonthCombination();
        await RefreshScheduleStateAsync();
    }

    private bool EvaluateDayMonthCombination()
    {
        if (Schedule.DayMode != Constant.DAY_MODE_SPECIFIC_DAY_OF_MONTH ||
            Schedule.MonthMode != Constant.MONTH_MODE_SPECIFIC_MONTHS ||
            Schedule.SelectedMonths is not { Count: > 0 })
        {
            return true;
        }

        var day = Schedule.DayOfMonth;
        var badMonths = Schedule.SelectedMonths
            .Where(m => (day == 31 && _monthsWithout31.Contains(m))
                     || (day == 30 && m == _feb)
                     || (day == 29 && m == _feb))
            .ToList();

        if (badMonths.Count == 0)
        {
            _monthsError = string.Empty;
            return true;
        }

        var willEverFire = Schedule.SelectedMonths.Except(badMonths).Any();
        var monthNames = string.Join(
            ", ",
            badMonths.Select(m => System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(m)));

        if (!willEverFire)
        {
            _monthsError = $"Day {day} does not exist in {monthNames}. This schedule will never run.";
        }
        else if (day == 29 && badMonths.Contains(_feb))
        {
            _monthsError = "Feb 29 fires only on leap years. Uncheck Feb or pick a different day.";
        }
        else
        {
            _monthsError = $"Day {day} does not exist in {monthNames}. Uncheck those months or pick a different day.";
        }

        return false;
    }

    private void NormalizeExecutionTimes()
    {
        if (Schedule.ExecutionTimes == null || Schedule.ExecutionTimes.Count == 0)
        {
            return;
        }

        Schedule.ExecutionTimes = Schedule.ExecutionTimes
            .GroupBy(t => new { t.Hour, t.Minute })
            .Select(g => g.First())
            .OrderBy(t => t.Hour)
            .ThenBy(t => t.Minute)
            .ToList();
    }

    #endregion

    #region Private Functions

    private async Task AddExecutionTime()
    {
        if (Schedule.ExecutionTimes.Count >= Constant.MAX_EXECUTION_TIMES)
        {
            Logger.LogWarning(Constant.LOG_MAX_EXECUTION_TIMES, Constant.MAX_EXECUTION_TIMES);
            return;
        }

        var existingKeys = Schedule.ExecutionTimes
            .Select(t => t.Hour * 60 + t.Minute)
            .ToHashSet();

        DateTime seed = Schedule.ExecutionTimes.Any()
            ? Schedule.ExecutionTimes.Last().AddHours(1)
            : DateTime.Today.AddHours(9);

        int guard = 0;
        while (existingKeys.Contains(seed.Hour * 60 + seed.Minute) && guard++ < 24)
        {
            seed = seed.AddHours(1);
        }

        Schedule.ExecutionTimes.Add(seed);
        NormalizeExecutionTimes();
        GenerateCron();
        RenderKey++;

        await InvokeAsync(StateHasChanged);
        DialogRef?.Refresh();
    }

    private void RemoveExecutionTime(int index)
    {
        if (Schedule.ScheduleMode == Constant.SCHEDULE_MODE_MULTIPLE_TIMES &&
            Schedule.ExecutionTimes.Count <= Constant.MIN_EXECUTION_TIMES)
        {
            Logger.LogWarning(Constant.LOG_MIN_EXECUTION_TIMES, Constant.MIN_EXECUTION_TIMES);
            return;
        }

        Schedule.ExecutionTimes.RemoveAt(index);
        NormalizeExecutionTimes();
        GenerateCron();
        RenderKey++;

        StateHasChanged();
        DialogRef?.Refresh();
    }

    #endregion

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ExistingCron = ExistingCron?.Trim().Trim('"', '\'');

        if (Visible && !wasVisible)
        {
            hasInitialized = false;
            wasVisible = true;

            GeneratedCronExpression = ExistingCron;
            OriginalCronExpression = ExistingCron ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(ExistingCron))
            {
                LoadFromCronExpression(ExistingCron);
            }
            else
            {
                InitializeDefaults();
            }

            hasInitialized = true;
        }
        else if (!Visible && wasVisible)
        {
            wasVisible = false;
        }
    }

    private void InitializeDefaults()
    {
        try
        {
            Schedule.ExecutionTimes = [DateTime.Today.AddHours(9)];

            startTime = DateTime.Today.AddHours(Constant.DEFAULT_START_HOUR).AddMinutes(Constant.DEFAULT_START_MINUTE);
            startDate = DateTime.Today;
            endDate = DateTime.Today.AddMonths(Constant.DEFAULT_END_MONTHS);
            occurrences = Constant.DEFAULT_OCCURRENCES;
            selectedFrequency = Constant.FREQUENCY_30_MINUTES;
            Schedule.Interval = Constant.DEFAULT_INTERVAL;
            Schedule.Pattern = Constant.PATTERN_WEEKLY;
            endType = Constant.END_TYPE_END_BY;
            days = new DaySelection();
            Schedule.ScheduleMode = Constant.SCHEDULE_MODE_SINGLE_TIME;
            Schedule.MinuteInterval = 30;
            Schedule.HourInterval = null;
            Schedule.StartHour = null;
            Schedule.EndHour = null;
            Schedule.Hours = new List<int>();
            Schedule.Month = 1;
            Schedule.DayOfMonth = 1;
            Schedule.DayMode = Constant.DAY_MODE_EVERY_DAY;
            Schedule.MonthMode = Constant.MONTH_MODE_EVERY_MONTH;
            Schedule.SelectedMonths = new List<int>();

            Logger.LogInformation(Constant.LOG_DIALOG_INIT_DEFAULTS);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, Constant.LOG_DIALOG_INIT_ERROR);
        }
    }

    private void LoadFromCronExpression(string cronExpression)
    {
        try
        {
            Logger.LogInformation(Constant.LOG_LOADING_FROM_CRON, cronExpression);

            var schedule = CronParser.ParseCronToSchedule(cronExpression);

            if (schedule is not null)
            {
                startTime = schedule.StartTime;
                selectedFrequency = schedule.Frequency ?? Constant.FREQUENCY_30_MINUTES;
                Schedule.Pattern = schedule.Pattern ?? Constant.PATTERN_WEEKLY;
                Schedule.Interval = schedule.Interval;
                startDate = schedule.StartDate;
                endType = schedule.EndType ?? Constant.END_TYPE_END_BY;
                endDate = schedule.EndDate ?? DateTime.Today.AddMonths(Constant.DEFAULT_END_MONTHS);
                occurrences = schedule.Occurrences ?? Constant.DEFAULT_OCCURRENCES;
                Schedule.ScheduleMode = schedule.ScheduleMode;

                Schedule.MinuteInterval = schedule.MinuteInterval;
                Schedule.HourInterval = schedule.HourInterval;

                if (!scheduleModeOptions.Any(o => o.Key == Schedule.ScheduleMode))
                {
                    Schedule.ScheduleMode = Constant.SCHEDULE_MODE_SINGLE_TIME;
                }
                Schedule.Month = schedule.Month;
                Schedule.DayOfMonth = schedule.DayOfMonth;

                Schedule.DayMode = string.IsNullOrEmpty(schedule.DayMode) ? Constant.DAY_MODE_EVERY_DAY : schedule.DayMode;
                Schedule.MonthMode = string.IsNullOrEmpty(schedule.MonthMode) ? Constant.MONTH_MODE_EVERY_MONTH : schedule.MonthMode;
                Schedule.SelectedMonths = schedule.SelectedMonths ?? new List<int>();

                Schedule.ExecutionTimes = schedule.ExecutionTimes?.Any() == true
                    ? schedule.ExecutionTimes
                    : new List<DateTime> { schedule.StartTime };

                PopulateDaysFromSchedule(schedule.Days);
                CronDescription = CronExpressionService.GetCronDescriptionByHumanReadable(ExistingCron ?? string.Empty);

                RenderKey++;
                Logger.LogInformation(Constant.LOG_LOADED_FROM_CRON);
            }
            else
            {
                Logger.LogWarning(Constant.LOG_PARSE_CRON_FAILED);
                InitializeDefaults();
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, Constant.LOG_LOAD_CRON_ERROR);
            InitializeDefaults();
        }
    }

    private void PopulateDaysFromSchedule(List<string> scheduleDays)
    {
        days = new DaySelection();

        if (scheduleDays is null || scheduleDays.Count == 0)
        {
            return;
        }

        foreach (var day in scheduleDays)
        {
            switch (day)
            {
                case "Sunday": days.Sunday = true; break;
                case "Monday": days.Monday = true; break;
                case "Tuesday": days.Tuesday = true; break;
                case "Wednesday": days.Wednesday = true; break;
                case "Thursday": days.Thursday = true; break;
                case "Friday": days.Friday = true; break;
                case "Saturday": days.Saturday = true; break;
            }
        }
    }

    private async Task OnOk()
    {
        try
        {
            if (!ValidateSchedule())
            {
                Logger.LogWarning(Constant.LOG_VALIDATION_FAILED);
                RenderKey++;
                await InvokeAsync(StateHasChanged);
                DialogRef?.Refresh();
                return;
            }

            var model = BuildRecurrenceModel();
            model.CronExpression = CronParser.ConvertScheduleToCron(model);

            Logger.LogInformation(Constant.LOG_RECURRENCE_SCHEDULE_CREATED,
                model.Pattern, model.Interval, string.Join(",", model.Days), model.CronExpression);

            if (OnOkClicked.HasDelegate)
            {
                await OnOkClicked.InvokeAsync(model);
            }

            await CloseDialog();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, Constant.LOG_CREATE_SCHEDULE_ERROR);
        }
    }

    private RecurrenceSchedule BuildRecurrenceModel() => new()
    {
        ContextId = ContextId,
        StartTime = startTime,
        Frequency = selectedFrequency ?? Constant.FREQUENCY_30_MINUTES,
        Pattern = Schedule.Pattern ?? Constant.PATTERN_WEEKLY,
        Interval = Schedule.Interval,
        StartDate = startDate,
        EndType = endType ?? Constant.END_TYPE_END_BY,
        EndDate = endType == Constant.END_TYPE_END_BY ? endDate : null,
        Occurrences = endType == Constant.END_TYPE_END_AFTER ? occurrences : null,
        Days = GetSelectedDays(),
        ScheduleMode = Schedule.ScheduleMode,
        Hours = Schedule.Hours,
        StartHour = Schedule.StartHour,
        EndHour = Schedule.EndHour,
        MinuteInterval = Schedule.MinuteInterval,
        HourInterval = Schedule.HourInterval,
        ExecutionTimes = Schedule.ExecutionTimes,
        Month = Schedule.Month,
        DayOfMonth = Schedule.DayOfMonth,
        DayMode = Schedule.DayMode,
        MonthMode = Schedule.MonthMode,
        SelectedMonths = Schedule.SelectedMonths
    };

    /// <summary>Converts the current recurrence schedule to a cron expression.</summary>
    /// <returns>Cron expression string.</returns>
    public string GetCronExpression()
    {
        try
        {
            var model = BuildRecurrenceModel();
            return CronParser.ConvertScheduleToCron(model);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, Constant.LOG_GENERATE_CRON_ERROR);
            return string.Empty;
        }
    }

    private bool ValidateSchedule()
    {
        if (Schedule.Interval <= 0)
        {
            Logger.LogWarning(Constant.LOG_INVALID_INTERVAL, Schedule.Interval);
            return false;
        }

        switch (Schedule.Pattern)
        {
            case Constant.PATTERN_DAILY when Schedule.Interval > Constant.MAX_DAILY_INTERVAL:
                Logger.LogWarning(Constant.LOG_DAILY_INTERVAL_MAX, Schedule.Interval, Constant.MAX_DAILY_INTERVAL);
                return false;

            case Constant.PATTERN_WEEKLY when Schedule.Interval > Constant.MAX_WEEKLY_INTERVAL:
                Logger.LogWarning(Constant.LOG_WEEKLY_INTERVAL_MAX, Schedule.Interval, Constant.MAX_WEEKLY_INTERVAL);
                return false;

            case Constant.PATTERN_MONTHLY when Schedule.Interval > Constant.MAX_MONTHLY_INTERVAL:
                Logger.LogWarning(Constant.LOG_MONTHLY_INTERVAL_MAX, Schedule.Interval, Constant.MAX_MONTHLY_INTERVAL);
                return false;

            case Constant.PATTERN_YEARLY when Schedule.Interval > Constant.MAX_YEARLY_INTERVAL:
                Logger.LogWarning(Constant.LOG_YEARLY_INTERVAL_MAX, Schedule.Interval, Constant.MAX_YEARLY_INTERVAL);
                return false;
        }

        if (Schedule.DayMode == Constant.DAY_MODE_SPECIFIC_WEEKDAYS && !HasAnyDaySelected())
        {
            _weekdaysError = Constant.MSG_WEEKDAYS_REQUIRED;
            Logger.LogWarning(Constant.LOG_WEEKLY_NO_DAY_SELECTED);
            return false;
        }

        if (Schedule.DayMode == Constant.DAY_MODE_SPECIFIC_DAY_OF_MONTH &&
        Schedule.MonthMode == Constant.MONTH_MODE_SPECIFIC_MONTHS &&
        Schedule.SelectedMonths is { Count: > 0 })
        {
            var day = Schedule.DayOfMonth;
            var badMonths = Schedule.SelectedMonths
                .Where(m => (day == 31 && _monthsWithout31.Contains(m))
                         || (day == 30 && m == _feb)
                         || (day == 29 && m == _feb))
                .ToList();

            if (badMonths.Count > 0)
            {
                var willEverFire = Schedule.SelectedMonths.Except(badMonths).Any();
                var monthNames = string.Join(
                    ", ",
                    badMonths.Select(m => System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(m)));

                if (!willEverFire)
                {
                    _monthsError = $"Day {day} does not exist in {monthNames}. This schedule will never run.";
                }
                else if (day == 29 && badMonths.Contains(_feb))
                {
                    _monthsError = "Feb 29 fires only on leap years. Uncheck Feb or pick a different day.";
                }
                else
                {
                    _monthsError = $"Day {day} does not exist in {monthNames}. Uncheck those months or pick a different day.";
                }

                return false;
            }
        }

        if (Schedule.MonthMode == Constant.MONTH_MODE_SPECIFIC_MONTHS &&
            (Schedule.SelectedMonths == null || Schedule.SelectedMonths.Count == 0))
        {
            _monthsError = Constant.MSG_MONTHS_REQUIRED;
            DialogRef?.Refresh();
            return false;
        }

        if (Schedule.DayMode == Constant.DAY_MODE_SPECIFIC_DAY_OF_MONTH &&
            Schedule.MonthMode == Constant.MONTH_MODE_SPECIFIC_MONTHS &&
            Schedule.SelectedMonths is { Count: > 0 })
        {
            var day = Schedule.DayOfMonth;
            var badMonths = Schedule.SelectedMonths
                .Where(m => (day == 31 && _monthsWithout31.Contains(m))
                         || (day == 30 && m == _feb)
                         || (day == 29 && m == _feb))
                .ToList();

            if (badMonths.Count > 0)
            {
                var willEverFire = Schedule.SelectedMonths.Except(badMonths).Any();
                var monthNames = string.Join(
                    ", ",
                    badMonths.Select(m => System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(m)));

                if (!willEverFire)
                {
                    _monthsError = $"Day {day} does not exist in {monthNames}. This schedule will never run.";
                    return false;   // ← blocks only when nothing ever fires
                }

                _monthsError = day == 29 && badMonths.Contains(_feb)
                    ? "Feb 29 fires only on leap years."
                    : $"Day {day} does not exist in {monthNames}; the schedule will skip those months.";

                DialogRef?.Refresh();
                return false;
            }
        }

        return true;
    }

    private bool HasAnyDaySelected()
    {
        return days.Sunday || days.Monday || days.Tuesday || days.Wednesday ||
               days.Thursday || days.Friday || days.Saturday;
    }

    private List<string> GetSelectedDays()
    {
        var dayMap = new Dictionary<string, bool>
        {
            ["Sunday"] = days.Sunday,
            ["Monday"] = days.Monday,
            ["Tuesday"] = days.Tuesday,
            ["Wednesday"] = days.Wednesday,
            ["Thursday"] = days.Thursday,
            ["Friday"] = days.Friday,
            ["Saturday"] = days.Saturday
        };

        return dayMap.Where(d => d.Value).Select(d => d.Key).ToList();
    }

    private async Task OnCancel()
    {
        try
        {
            Logger.LogInformation(Constant.LOG_DIALOG_CANCELLED);
            await CloseDialog();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, Constant.LOG_DIALOG_CANCEL_ERROR);
        }
    }

    /// <summary>Increment to force a component re-render.</summary>
    protected int RenderKey { get; set; }

    private bool IsMultipleTimesMode => Schedule.ScheduleMode == Constant.SCHEDULE_MODE_MULTIPLE_TIMES;
    private bool IsEveryXMinutesMode => Schedule.ScheduleMode == Constant.SCHEDULE_MODE_EVERY_X_MINUTES;
    private bool IsEveryXHoursMode => Schedule.ScheduleMode == Constant.SCHEDULE_MODE_EVERY_X_HOURS;
    private bool IsSingleTimeMode => Schedule.ScheduleMode == Constant.SCHEDULE_MODE_SINGLE_TIME;

    private string DialogTitle =>
        string.IsNullOrWhiteSpace(DisplayName)
            ? "Enterprise Scheduler"
            : $"Enterprise Scheduler - {DisplayName}";

    private async Task CloseDialog()
    {
        try
        {
            if (VisibleChanged.HasDelegate)
            {
                await VisibleChanged.InvokeAsync(false);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, Constant.LOG_DIALOG_CLOSE_ERROR);
        }
    }

    private async Task OnVisibleChanged(bool value)
    {
        try
        {
            Logger.LogInformation(Constant.LOG_DIALOG_VISIBILITY_CHANGED, value);

            if (VisibleChanged.HasDelegate)
            {
                await VisibleChanged.InvokeAsync(value);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, Constant.LOG_DIALOG_VISIBILITY_ERROR);
        }
    }

    private async Task OnPatternChanged(string value)
    {
        try
        {
            Schedule.Pattern = value;
            await RefreshScheduleStateAsync(true);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, Constant.LOG_PATTERN_CHANGE_ERROR);
        }
    }

    private async Task OnStartTimeChanged(DateTime? value)
    {
        if (value.HasValue)
        {
            startTime = value.Value;
            await RefreshScheduleStateAsync();
        }
    }

    private async Task OnWeekDayChanged()
    {
        if (HasAnyDaySelected())
        {
            _weekdaysError = string.Empty;
            _validationSummary = string.Empty;
        }

        if (Schedule.SelectedMonths.Count > 0)
        {
            _monthsError = string.Empty;
            _validationSummary = string.Empty;
        }
        GenerateCron();
        await InvokeAsync(StateHasChanged);
        DialogRef?.Refresh();
    }

    private void GenerateCron()
    {
        var model = new RecurrenceSchedule
        {
            ContextId = ContextId,
            StartTime = startTime,
            Frequency = selectedFrequency,
            Pattern = Schedule.Pattern,
            Interval = Schedule.Interval,
            StartDate = startDate,
            EndType = endType,
            EndDate = endType == Constant.END_TYPE_END_BY ? endDate : null,
            Occurrences = endType == Constant.END_TYPE_END_AFTER ? occurrences : null,
            Days = GetSelectedDays(),
            Month = Schedule.Month,
            DayOfMonth = Schedule.DayOfMonth,
            ScheduleMode = Schedule.ScheduleMode,
            ExecutionTimes = Schedule.ExecutionTimes,
            MinuteInterval = Schedule.MinuteInterval,
            HourInterval = Schedule.HourInterval,
            DayMode = Schedule.DayMode,
            MonthMode = Schedule.MonthMode,
            SelectedMonths = Schedule.SelectedMonths
        };

        model.CronExpression = CronParser.ConvertScheduleToCron(model);

        GeneratedCronExpression = model.CronExpression;
        ExistingCron = GeneratedCronExpression;

        CronDescription = CronExpressionService.GetCronDescriptionByHumanReadable(GeneratedCronExpression);

        HasUserModifiedSchedule = true;
    }

    private async Task RefreshScheduleStateAsync(bool resetPatternState = false)
    {
        try
        {
            HasUserModifiedSchedule = true;
            if (resetPatternState)
            {
                ResetPatternSpecificState();
            }

            GenerateCron();
            DialogRef?.Refresh();
            await InvokeAsync(StateHasChanged);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, Constant.LOG_REFRESH_STATE_ERROR);
        }
    }

    private void ResetPatternSpecificState()
    {
        switch (Schedule.Pattern)
        {
            case Constant.PATTERN_DAILY:
                days = new DaySelection();
                Schedule.Interval = Constant.DEFAULT_INTERVAL;
                break;

            case Constant.PATTERN_WEEKLY:
                Schedule.Interval = Constant.DEFAULT_INTERVAL;
                break;

            case Constant.PATTERN_MONTHLY:
                days = new DaySelection();
                Schedule.Interval = Constant.DEFAULT_INTERVAL;
                Schedule.DayOfMonth = 1;
                break;

            case Constant.PATTERN_YEARLY:
                days = new DaySelection();
                Schedule.Interval = Constant.DEFAULT_INTERVAL;
                Schedule.Month = 1;
                Schedule.DayOfMonth = 1;
                break;
        }
    }
}
