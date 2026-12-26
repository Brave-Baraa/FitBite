using SQLite;

namespace FitBite.Models
{
    public class DailyProgress
    {
        private double _consumedWaterLiters;
        private int _warningDismissCount;

        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        [Unique]
        public string DateKey { get; set; } = string.Empty;

        public double ConsumedWaterLiters
        {
            get => _consumedWaterLiters;
            set => _consumedWaterLiters = value >= 0 ? value : 0;
        }

        public double TargetCaloriesSnapshot { get; set; }
        public double TargetProteinSnapshot { get; set; }
        public double TargetCarbsSnapshot { get; set; }
        public double TargetFatsSnapshot { get; set; }
        public double TargetWaterLitersSnapshot { get; set; }
        public int StatusCode { get; set; }
        public string SkippedMeals { get; set; } = string.Empty;
        public bool WasCorrectedLate { get; set; }

        public int WarningDismissCount
        {
            get => _warningDismissCount;
            set => _warningDismissCount = value >= 0 ? value : 0;
        }
    }
}