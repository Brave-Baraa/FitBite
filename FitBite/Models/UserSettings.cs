using SQLite;

namespace FitBite.Models
{
    public class UserSettings
    {
        private double _targetCalories = 2000;
        private double _targetProtein = 120;
        private double _targetCarbs = 220;
        private double _targetFats = 65;
        private double _targetWaterLiters = 4.0;
        private int _bestStreak;

        [PrimaryKey]
        public int Id { get; set; } = 1;
        public string UserName { get; set; } = string.Empty;
        public string ProfileImagePath { get; set; } = string.Empty;
        public string FirstUseDateKey { get; set; } = string.Empty;

        public double TargetCalories
        {
            get => _targetCalories;
            set => _targetCalories = value > 0 ? value : 2000;
        }

        public double TargetProtein
        {
            get => _targetProtein;
            set => _targetProtein = value >= 0 ? value : 120;
        }

        public double TargetCarbs
        {
            get => _targetCarbs;
            set => _targetCarbs = value >= 0 ? value : 220;
        }

        public double TargetFats
        {
            get => _targetFats;
            set => _targetFats = value >= 0 ? value : 65;
        }

        public double TargetWaterLiters
        {
            get => _targetWaterLiters;
            set => _targetWaterLiters = value > 0 ? value : 4.0;
        }

        public int BestStreak
        {
            get => _bestStreak;
            set => _bestStreak = value >= 0 ? value : 0;
        }

        public int EvaluationMode { get; set; }
        public int ThemeMode { get; set; }
        public string LanguageCode { get; set; } = "auto";
    }
}