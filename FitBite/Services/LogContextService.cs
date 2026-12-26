namespace FitBite.Services
{
    public sealed class LogContextService
    {
        private DateTime _targetDate = DateTime.Today;

        public DateTime TargetDate
        {
            get => _targetDate;
            set => _targetDate = value == default ? DateTime.Today : value.Date;
        }

        public string? TargetMealKey { get; set; }

        public void SetContext(DateTime date, string? mealKey = null)
        {
            TargetDate = date;
            TargetMealKey = mealKey;
        }

        public void ResetToToday()
        {
            TargetDate = DateTime.Today;
            TargetMealKey = null;
        }
    }
}