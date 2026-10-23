using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FitBite.ViewModels
{
    public class HomePageViewModel : INotifyPropertyChanged
    {
        // === السعرات ===
        private double _consumedCalories;
        public double ConsumedCalories
        {
            get => _consumedCalories;
            set { _consumedCalories = value; OnPropertyChanged(); OnPropertyChanged(nameof(CalorieProgress)); }
        }

        private double _targetCalories = 2000;
        public double TargetCalories
        {
            get => _targetCalories;
            set { _targetCalories = value; OnPropertyChanged(); OnPropertyChanged(nameof(CalorieProgress)); }
        }

        public double CalorieProgress => TargetCalories > 0 ? ConsumedCalories / TargetCalories : 0;

        // === المياه ===
        private double _consumedWater;
        public double ConsumedWater
        {
            get => _consumedWater;
            set { _consumedWater = value; OnPropertyChanged(); OnPropertyChanged(nameof(WaterProgress)); }
        }

        private double _targetWater = 4; // لتر
        public double TargetWater
        {
            get => _targetWater;
            set { _targetWater = value; OnPropertyChanged(); OnPropertyChanged(nameof(WaterProgress)); }
        }

        public double WaterProgress => TargetWater > 0 ? ConsumedWater / TargetWater : 0;

        // === الماكروز المستهلكة ===
        private double _consumedProtein;
        public double ConsumedProtein { get => _consumedProtein; set { _consumedProtein = value; OnPropertyChanged(); } }

        private double _consumedCarbs;
        public double ConsumedCarbs { get => _consumedCarbs; set { _consumedCarbs = value; OnPropertyChanged(); } }

        private double _consumedFats;
        public double ConsumedFats { get => _consumedFats; set { _consumedFats = value; OnPropertyChanged(); } }

        public HomePageViewModel()
        {
            LoadTodayData();
        }

        public void LoadTodayData()
        {
            // مكان مؤقت لحد ما نكتب كود الـ SQLite اللي بيسحب الداتا الحقيقية من الجداول اللي عملتها
            ConsumedCalories = 1450;
            TargetCalories = 2500;

            ConsumedWater = 1.5;
            TargetWater = 4.0;

            ConsumedProtein = 95;
            ConsumedCarbs = 130;
            ConsumedFats = 45;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
