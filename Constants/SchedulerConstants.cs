namespace MPC.Scheduler.Blazor.Constants;


public static class SchedulerConstants
{
    // Frequency options
    public const string FREQUENCY_15_MINUTES = "15 minutes";
    public const string FREQUENCY_30_MINUTES = "30 minutes";
    public const string FREQUENCY_1_HOUR = "1 hour";

    // Recurrence patterns
    public const string PATTERN_DAILY = "Daily";
    public const string PATTERN_WEEKLY = "Weekly";
    public const string PATTERN_MONTHLY = "Monthly";
    public const string PATTERN_YEARLY = "Yearly";

    // End types
    public const string END_TYPE_END_BY = "EndBy";
    public const string END_TYPE_END_AFTER = "EndAfter";
    public const string END_TYPE_NO_END = "NoEndDate";

    // Schedule modes
    public const string SCHEDULE_MODE_SINGLE_TIME = "SingleTime";
    public const string SCHEDULE_MODE_MULTIPLE_TIMES = "MultipleTimes";
    public const string SCHEDULE_MODE_EVERY_X_MINUTES = "EveryXMinutes";
    public const string SCHEDULE_MODE_EVERY_X_HOURS = "EveryXHours";
    public const string SCHEDULE_MODE_TIME_RANGE = "TimeRange";
    public const string SCHEDULE_MODE_HOUR_INTERVAL = "HourInterval";

    // Day / Month modes
    public const string DAY_MODE_EVERY_DAY = "EveryDay";
    public const string DAY_MODE_SPECIFIC_WEEKDAYS = "SpecificWeekdays";
    public const string DAY_MODE_SPECIFIC_DAY_OF_MONTH = "SpecificDayOfMonth";

    public const string MONTH_MODE_EVERY_MONTH = "EveryMonth";
    public const string MONTH_MODE_SPECIFIC_MONTHS = "SpecificMonths";

    // Validation limits
    public const int MAX_DAILY_INTERVAL = 31;
    public const int MAX_WEEKLY_INTERVAL = 52;
    public const int MAX_MONTHLY_INTERVAL = 12;
    public const int MAX_YEARLY_INTERVAL = 10;
    public const int MIN_DAY_OF_MONTH = 1;
    public const int MAX_DAY_OF_MONTH = 31;

    // Defaults
    public const int DEFAULT_START_HOUR = 12;
    public const int DEFAULT_START_MINUTE = 0;
    public const int DEFAULT_INTERVAL = 1;
    public const int DEFAULT_OCCURRENCES = 25;
    public const int DEFAULT_END_MONTHS = 1;

    public const int MIN_EXECUTION_TIMES = 2;
    public const int MAX_EXECUTION_TIMES = 4;
    public const int MIN_MINUTES_INTERVAL = 1;
    public const int MAX_MINUTES_INTERVAL = 59;
    public const int MIN_HOURS_INTERVAL = 1;
    public const int MAX_HOURS_INTERVAL = 23;
    public const int DEFAULT_MINUTES_INTERVAL = 30;
    public const int DEFAULT_HOURS_INTERVAL = 1;

    public const int DAY_OF_MONTH_RESET_DELAY_MS = 2000;

    // Validation messages
    public const string MSG_FORM_VALIDATION_FAILED = "Please fix the highlighted fields before submitting.";
    public const string MSG_DAY_OF_MONTH_RANGE = "Day of month must be between {0} and {1}.";
    public const string MSG_WEEKDAYS_REQUIRED = "Please select at least one weekday.";
    public const string MSG_MONTHS_REQUIRED = "Please select at least one month.";

    // Log message templates
    public const string LOG_RECURRENCE_SCHEDULE_CREATED =
        "Recurrence schedule created: Pattern={Pattern}, Interval={Interval}, Days={Days}, Cron={CronExpression}";
    public const string LOG_SUBMITTING_SCHEDULER_APPROVAL =
        "Submitting scheduler approval request. ContextId={ContextId}, Cron={CronExpression}";
    public const string LOG_MAX_EXECUTION_TIMES = "Cannot add more than {MaxTimes} execution times";
    public const string LOG_MIN_EXECUTION_TIMES = "Cannot remove: Multiple Times requires at least {Min} entries";
    public const string LOG_DIALOG_INIT_DEFAULTS = "EnterpriseSchedulerDialog initialized with defaults";
    public const string LOG_DIALOG_INIT_ERROR = "Error initializing EnterpriseSchedulerDialog defaults";
    public const string LOG_LOADING_FROM_CRON = "Loading EnterpriseSchedulerDialog from cron expression: {CronExpression}";
    public const string LOG_LOADED_FROM_CRON = "Successfully loaded EnterpriseSchedulerDialog from cron expression";
    public const string LOG_PARSE_CRON_FAILED = "Failed to parse cron expression, using defaults";
    public const string LOG_LOAD_CRON_ERROR = "Error loading from cron expression, using defaults";
    public const string LOG_VALIDATION_FAILED = "Recurrence schedule validation failed";
    public const string LOG_CREATE_SCHEDULE_ERROR = "Error creating recurrence schedule";
    public const string LOG_APPROVAL_VALIDATION_FAILED = "Recurrence schedule validation failed for approval submission";
    public const string LOG_APPROVAL_SUBMIT_ERROR = "Error submitting recurrence schedule for approval";
    public const string LOG_GENERATE_CRON_ERROR = "Error generating cron expression";
    public const string LOG_INVALID_INTERVAL = "Invalid interval: {Interval}. Must be greater than 0";
    public const string LOG_DAILY_INTERVAL_MAX = "Daily interval {Interval} exceeds maximum of {Max} days (more than 1 year is impractical)";
    public const string LOG_WEEKLY_INTERVAL_MAX = "Weekly interval {Interval} exceeds maximum of {Max} weeks (more than 1 year is impractical)";
    public const string LOG_MONTHLY_INTERVAL_MAX = "Monthly interval {Interval} exceeds maximum of {Max} months (more than 1 year is impractical)";
    public const string LOG_YEARLY_INTERVAL_MAX = "Yearly interval {Interval} exceeds maximum of {Max} years (business cycle limitation)";
    public const string LOG_INVALID_OCCURRENCES = "Invalid occurrences: {Occurrences}. Must be greater than 0";
    public const string LOG_END_DATE_BEFORE_START = "End date {EndDate} must be after start date {StartDate}";
    public const string LOG_WEEKLY_NO_DAY_SELECTED = "Weekly pattern requires at least one day to be selected";
    public const string LOG_DIALOG_CANCELLED = "EnterpriseSchedulerDialog cancelled";
    public const string LOG_DIALOG_CANCEL_ERROR = "Error cancelling EnterpriseSchedulerDialog";
    public const string LOG_DIALOG_CLOSE_ERROR = "Error closing EnterpriseSchedulerDialog";
    public const string LOG_DIALOG_VISIBILITY_CHANGED = "EnterpriseSchedulerDialog visibility changed to: {Visible}";
    public const string LOG_DIALOG_VISIBILITY_ERROR = "Error handling visibility change";
    public const string LOG_PATTERN_CHANGE_ERROR = "Error changing recurrence pattern";
    public const string LOG_REFRESH_STATE_ERROR = "Error refreshing recurrence schedule state";
}
