namespace FitBite.Helpers
{
    public enum DayStatus
    {
        BeforeAppStart = 0,
        Future = 1,
        InProgress = 2,
        Green = 3,
        Yellow = 4,
        Red = 5
    }

    public enum StreakVisualState
    {
        None = 0,
        Active = 1,
        Broken = 2
    }

    public sealed class CalendarDayItem
    {
        public DateTime Date { get; set; }
        public string DateKey { get; set; } = string.Empty;
        public int DayNumber { get; set; }
        public bool IsPlaceholder { get; set; }
        public bool IsToday { get; set; }
        public bool IsSelected { get; set; }
        public DayStatus Status { get; set; }
        public bool IsInActiveStreak { get; set; }
        public bool IsLatestStreakDay { get; set; }
        public bool CanEdit { get; set; }
        public bool WasCorrectedLate { get; set; }
        public double TotalCalories { get; set; }
        public double TargetCalories { get; set; }
    }

    public sealed class MonthCalendarSummary
    {
        public List<CalendarDayItem> Days { get; set; } = new();
        public int CurrentStreak { get; set; }
        public int BestStreak { get; set; }
        public StreakVisualState StreakState { get; set; }
        public string? PendingWarningDateKey { get; set; }
        public DateTime? PendingWarningDate { get; set; }
    }
}