using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitBite.Models;
using FitBite.Services;

namespace FitBite.ViewModels
{
    public partial class SettingsPageViewModel : ObservableObject
    {
        private readonly DatabaseService _db;
        private readonly LocalizationService _loc;
        private readonly ThemeService _theme;
        private UserSettings _currentSettings = new();

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private string _userName = string.Empty;

        [ObservableProperty]
        private string _targetCaloriesText = "2000";

        [ObservableProperty]
        private string _targetProteinText = "120";

        [ObservableProperty]
        private string _targetCarbsText = "220";

        [ObservableProperty]
        private string _targetFatsText = "65";

        [ObservableProperty]
        private string _targetWaterLitersText = "4";

        [ObservableProperty]
        private int _evaluationMode;

        [ObservableProperty]
        private int _themeMode;

        [ObservableProperty]
        private string _selectedLanguageCode = "auto";

        [ObservableProperty]
        private bool _isHowToUseExpanded;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        public SettingsPageViewModel(DatabaseService db, LocalizationService loc, ThemeService theme)
        {
            _db = db;
            _loc = loc;
            _theme = theme;
        }

        [RelayCommand]
        public async Task LoadSettingsAsync()
        {
            if (IsBusy)
                return;

            IsBusy = true;
            try
            {
                await _db.InitAsync();
                _currentSettings = await _db.GetSettingsAsync();

                UserName = _currentSettings.UserName;
                TargetCaloriesText = _currentSettings.TargetCalories.ToString(CultureInfo.InvariantCulture);
                TargetProteinText = _currentSettings.TargetProtein.ToString(CultureInfo.InvariantCulture);
                TargetCarbsText = _currentSettings.TargetCarbs.ToString(CultureInfo.InvariantCulture);
                TargetFatsText = _currentSettings.TargetFats.ToString(CultureInfo.InvariantCulture);
                TargetWaterLitersText = _currentSettings.TargetWaterLiters.ToString(CultureInfo.InvariantCulture);
                EvaluationMode = _currentSettings.EvaluationMode;
                ThemeMode = _theme.CurrentThemeMode;
                SelectedLanguageCode = _loc.CurrentLanguageMode;
                StatusMessage = string.Empty;
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void ChangeLanguage(string? mode)
        {
            if (string.IsNullOrWhiteSpace(mode))
                return;

            SelectedLanguageCode = mode;
            _loc.SetLanguage(mode);
        }

        [RelayCommand]
        private void ChangeTheme(string? modeText)
        {
            if (!int.TryParse(modeText, out var mode))
                return;

            ThemeMode = mode;
            _theme.SetTheme(mode);
        }

        [RelayCommand]
        private void ToggleHowToUse()
        {
            IsHowToUseExpanded = !IsHowToUseExpanded;
        }

        [RelayCommand]
        private async Task SaveSettingsAsync()
        {
            if (IsBusy)
                return;

            IsBusy = true;
            try
            {
                _currentSettings.UserName = UserName.Trim();
                _currentSettings.TargetCalories = ParseOrFallback(TargetCaloriesText, _currentSettings.TargetCalories);
                _currentSettings.TargetProtein = ParseOrFallback(TargetProteinText, _currentSettings.TargetProtein);
                _currentSettings.TargetCarbs = ParseOrFallback(TargetCarbsText, _currentSettings.TargetCarbs);
                _currentSettings.TargetFats = ParseOrFallback(TargetFatsText, _currentSettings.TargetFats);
                _currentSettings.TargetWaterLiters = ParseOrFallback(TargetWaterLitersText, _currentSettings.TargetWaterLiters);
                _currentSettings.EvaluationMode = EvaluationMode;
                _currentSettings.ThemeMode = ThemeMode;
                _currentSettings.LanguageCode = SelectedLanguageCode;

                await _db.SaveSettingsAsync(_currentSettings);
                _theme.SetTheme(ThemeMode);

                if (!string.Equals(_loc.CurrentLanguageMode, SelectedLanguageCode, StringComparison.OrdinalIgnoreCase))
                {
                    _loc.SetLanguage(SelectedLanguageCode);
                }

                StatusMessage = _loc["Settings_SavedSuccess"];
            }
            finally
            {
                IsBusy = false;
            }
        }

        private static double ParseOrFallback(string? text, double fallback)
        {
            if (string.IsNullOrWhiteSpace(text))
                return fallback;

            var normalized = text.Trim().Replace(',', '.');
            return double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) && parsed > 0
                ? parsed
                : fallback;
        }
    }
}