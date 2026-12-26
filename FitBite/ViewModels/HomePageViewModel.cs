using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitBite.Helpers;
using FitBite.Models;
using FitBite.Services;

namespace FitBite.ViewModels
{
    public sealed class MealEntryDisplay
    {
        public MealEntry Entry { get; }
        public string DisplayName { get; }
        public double ConsumedGrams => Entry.ConsumedGrams;
        public double TotalCalories => Entry.TotalCalories;
        public double TotalProtein => Entry.TotalProtein;
        public double TotalCarbs => Entry.TotalCarbs;
        public double TotalFats => Entry.TotalFats;

        public MealEntryDisplay(MealEntry entry, bool isArabic)
        {
            Entry = entry;
            DisplayName = isArabic
                ? (!string.IsNullOrWhiteSpace(entry.FoodNameAr) ? entry.FoodNameAr : entry.FoodNameEn)
                : (!string.IsNullOrWhiteSpace(entry.FoodNameEn) ? entry.FoodNameEn : entry.FoodNameAr);
        }
    }

    public sealed class MealSectionGroup
    {
        public CustomMealSection Section { get; }
        public string Icon => Section.Icon;
        public string DisplayTitle { get; }
        public bool IsDefaultMeal { get; }
        public bool CanEditOrDelete { get; }
        public bool IsSkipped { get; }
        public bool HasEntries => Entries.Count > 0;
        public double SectionCalories { get; }
        public double SectionProtein { get; }
        public double SectionCarbs { get; }
        public double SectionFats { get; }
        public ObservableCollection<MealEntryDisplay> Entries { get; }

        public MealSectionGroup(
            CustomMealSection section,
            string displayTitle,
            bool isDefaultMeal,
            bool isSkipped,
            IEnumerable<MealEntryDisplay> entries)
        {
            Section = section;
            DisplayTitle = displayTitle;
            IsDefaultMeal = isDefaultMeal;
            CanEditOrDelete = !isDefaultMeal;
            IsSkipped = isSkipped;
            Entries = new ObservableCollection<MealEntryDisplay>(entries);
            SectionCalories = Math.Round(Entries.Sum(e => e.TotalCalories), 1);
            SectionProtein = Math.Round(Entries.Sum(e => e.TotalProtein), 1);
            SectionCarbs = Math.Round(Entries.Sum(e => e.TotalCarbs), 1);
            SectionFats = Math.Round(Entries.Sum(e => e.TotalFats), 1);
        }
    }

    public partial class HomePageViewModel : ObservableObject
    {
        private const double MaxSingleWaterEntryLiters = 5.0;

        private readonly DatabaseService _db;
        private readonly LocalizationService _loc;
        private readonly LogContextService _logContext;
        private readonly Dictionary<string, Stack<double>> _waterHistoryByDate = new(StringComparer.Ordinal);
        private string _loadedLanguageCode = string.Empty;
        private DateTime? _pendingWarningDate;
        private string? _pendingWarningDateKey;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private DateTime _selectedDate = DateTime.Today;

        [ObservableProperty]
        private DateTime _displayedMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);

        [ObservableProperty]
        private string _displayedMonthTitle = string.Empty;

        [ObservableProperty]
        private bool _canGoToNextMonth;

        [ObservableProperty]
        private bool _isSelectedDateEditable = true;

        [ObservableProperty]
        private bool _showReadOnlyNotice;

        [ObservableProperty]
        private bool _showCorrectedLateNotice;

        [ObservableProperty]
        private int _currentStreak;

        [ObservableProperty]
        private int _bestStreak;

        [ObservableProperty]
        private StreakVisualState _streakState;

        [ObservableProperty]
        private bool _hasActiveStreak;

        [ObservableProperty]
        private bool _isStreakBroken;

        [ObservableProperty]
        private string _streakTitleText = string.Empty;

        [ObservableProperty]
        private string _streakSubtitleText = string.Empty;

        [ObservableProperty]
        private bool _hasPendingWarning;

        [ObservableProperty]
        private string _pendingWarningText = string.Empty;

        [ObservableProperty]
        private double _consumedCalories;

        [ObservableProperty]
        private double _targetCalories = 2000;

        [ObservableProperty]
        private double _remainingCalories = 2000;

        [ObservableProperty]
        private double _caloriesProgress;

        [ObservableProperty]
        private double _consumedProtein;

        [ObservableProperty]
        private double _targetProtein = 120;

        [ObservableProperty]
        private double _proteinProgress;

        [ObservableProperty]
        private double _consumedCarbs;

        [ObservableProperty]
        private double _targetCarbs = 220;

        [ObservableProperty]
        private double _carbsProgress;

        [ObservableProperty]
        private double _consumedFats;

        [ObservableProperty]
        private double _targetFats = 65;

        [ObservableProperty]
        private double _fatsProgress;

        [ObservableProperty]
        private double _consumedWaterLiters;

        [ObservableProperty]
        private double _targetWaterLiters = 4.0;

        [ObservableProperty]
        private double _waterProgress;

        [ObservableProperty]
        private string _customWaterAmountText = string.Empty;

        [ObservableProperty]
        private bool _isWaterUnitMilliliters = true;

        [ObservableProperty]
        private bool _canUndoWater;

        [ObservableProperty]
        private string _lastWaterUndoLabel = string.Empty;

        [ObservableProperty]
        private string _waterErrorMessage = string.Empty;

        [ObservableProperty]
        private IReadOnlyList<WaterPreset> _waterPresets = WaterPreset.DefaultPresets;

        public ObservableCollection<CalendarDayItem> CalendarDays { get; } = new();
        public ObservableCollection<MealSectionGroup> MealSections { get; } = new();

        public HomePageViewModel(DatabaseService db, LocalizationService loc, LogContextService logContext)
        {
            _db = db;
            _loc = loc;
            _logContext = logContext;
        }

        [RelayCommand]
        public async Task LoadDayAsync()
        {
            if (IsBusy)
                return;

            IsBusy = true;
            try
            {
                if (_loadedLanguageCode != _loc.ActiveLanguageCode)
                {
                    _loadedLanguageCode = _loc.ActiveLanguageCode;
                    WaterPresets = WaterPreset.DefaultPresets.ToList();
                }

                await _db.InitAsync();

                var firstUseDate = await _db.GetFirstUseDateAsync();
                IsSelectedDateEditable = DatabaseService.CanEditDate(SelectedDate, firstUseDate);
                ShowReadOnlyNotice = !IsSelectedDateEditable && SelectedDate.Date >= firstUseDate.Date && SelectedDate.Date <= DateTime.Today;

                var progress = await _db.GetOrCreateDailyProgressAsync(SelectedDate);
                var sections = await _db.GetMealSectionsAsync();
                var entries = await _db.GetMealsForDateAsync(SelectedDate);
                var skippedMeals = DatabaseService.ParseSkippedMeals(progress.SkippedMeals);

                ShowCorrectedLateNotice = progress.WasCorrectedLate;
                WaterErrorMessage = string.Empty;

                TargetCalories = progress.TargetCaloriesSnapshot;
                TargetProtein = progress.TargetProteinSnapshot;
                TargetCarbs = progress.TargetCarbsSnapshot;
                TargetFats = progress.TargetFatsSnapshot;
                TargetWaterLiters = progress.TargetWaterLitersSnapshot;
                ConsumedWaterLiters = progress.ConsumedWaterLiters;
                WaterProgress = CalculateProgress(ConsumedWaterLiters, TargetWaterLiters);

                double totalCal = 0, totalPro = 0, totalCarb = 0, totalFat = 0;
                foreach (var item in entries)
                {
                    totalCal += item.TotalCalories;
                    totalPro += item.TotalProtein;
                    totalCarb += item.TotalCarbs;
                    totalFat += item.TotalFats;
                }

                ConsumedCalories = Math.Round(totalCal, 1);
                ConsumedProtein = Math.Round(totalPro, 1);
                ConsumedCarbs = Math.Round(totalCarb, 1);
                ConsumedFats = Math.Round(totalFat, 1);

                RemainingCalories = Math.Round(TargetCalories - ConsumedCalories, 1);
                CaloriesProgress = CalculateProgress(ConsumedCalories, TargetCalories);
                ProteinProgress = CalculateProgress(ConsumedProtein, TargetProtein);
                CarbsProgress = CalculateProgress(ConsumedCarbs, TargetCarbs);
                FatsProgress = CalculateProgress(ConsumedFats, TargetFats);

                var isArabic = _loc.IsRightToLeft;
                var grouped = entries.GroupBy(e => e.MealType)
                    .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

                MealSections.Clear();
                foreach (var section in sections)
                {
                    var isDefault = DatabaseService.IsDefaultSectionKey(section.Name);
                    var title = isDefault ? _loc[section.Name] : section.Name;
                    var isSkipped = isDefault && skippedMeals.Contains(section.Name);

                    var sectionEntries = grouped.TryGetValue(section.Name, out var list)
                        ? list.Select(e => new MealEntryDisplay(e, isArabic))
                        : Enumerable.Empty<MealEntryDisplay>();

                    MealSections.Add(new MealSectionGroup(section, title, isDefault, isSkipped, sectionEntries));
                }

                UpdateWaterUndoState();
                await LoadCalendarInternalAsync();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadCalendarInternalAsync()
        {
            var summary = await _db.GetMonthCalendarSummaryAsync(
                DisplayedMonth.Year,
                DisplayedMonth.Month,
                SelectedDate);

            DisplayedMonthTitle = DisplayedMonth.ToString("MMMM yyyy", CultureInfo.CurrentCulture);
            var currentMonthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            CanGoToNextMonth = DisplayedMonth < currentMonthStart;

            CurrentStreak = summary.CurrentStreak;
            BestStreak = summary.BestStreak;
            StreakState = summary.StreakState;
            HasActiveStreak = summary.StreakState == StreakVisualState.Active;
            IsStreakBroken = summary.StreakState == StreakVisualState.Broken;

            if (HasActiveStreak)
            {
                StreakTitleText = string.Format(_loc["Streak_ActiveFormat"], CurrentStreak);
                StreakSubtitleText = string.Format(_loc["Streak_BestFormat"], BestStreak);
            }
            else if (IsStreakBroken)
            {
                StreakTitleText = string.Format(_loc["Streak_BestFormat"], BestStreak);
                StreakSubtitleText = _loc["Streak_BrokenMessage"];
            }
            else
            {
                StreakTitleText = "0";
                StreakSubtitleText = _loc["Streak_StartHint"];
            }

            _pendingWarningDateKey = summary.PendingWarningDateKey;
            _pendingWarningDate = summary.PendingWarningDate;
            HasPendingWarning = _pendingWarningDate.HasValue && !string.IsNullOrWhiteSpace(_pendingWarningDateKey);

            PendingWarningText = HasPendingWarning && _pendingWarningDate.HasValue
                ? string.Format(_loc["Calendar_WarningFormat"], _pendingWarningDate.Value.ToString("ddd, dd MMM", CultureInfo.CurrentCulture))
                : string.Empty;

            CalendarDays.Clear();
            foreach (var day in summary.Days)
            {
                CalendarDays.Add(day);
            }
        }

        [RelayCommand]
        private async Task PreviousDayAsync()
        {
            SelectedDate = SelectedDate.AddDays(-1);
            DisplayedMonth = new DateTime(SelectedDate.Year, SelectedDate.Month, 1);
            await LoadDayAsync();
        }

        [RelayCommand]
        private async Task NextDayAsync()
        {
            if (SelectedDate.Date >= DateTime.Today)
                return;

            SelectedDate = SelectedDate.AddDays(1);
            DisplayedMonth = new DateTime(SelectedDate.Year, SelectedDate.Month, 1);
            await LoadDayAsync();
        }

        [RelayCommand]
        private async Task GoToTodayAsync()
        {
            SelectedDate = DateTime.Today;
            DisplayedMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            await LoadDayAsync();
        }

        [RelayCommand]
        private async Task PreviousMonthAsync()
        {
            DisplayedMonth = DisplayedMonth.AddMonths(-1);
            await LoadCalendarInternalAsync();
        }

        [RelayCommand]
        private async Task NextMonthAsync()
        {
            var currentMonthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            if (DisplayedMonth >= currentMonthStart)
                return;

            DisplayedMonth = DisplayedMonth.AddMonths(1);
            await LoadCalendarInternalAsync();
        }

        [RelayCommand]
        private async Task SelectCalendarDayAsync(CalendarDayItem? day)
        {
            if (day is null || day.IsPlaceholder || day.Status == DayStatus.Future || day.Status == DayStatus.BeforeAppStart)
                return;

            SelectedDate = day.Date;
            await LoadDayAsync();
        }

        [RelayCommand]
        private async Task OpenWarningDayAsync()
        {
            if (!_pendingWarningDate.HasValue)
                return;

            SelectedDate = _pendingWarningDate.Value;
            DisplayedMonth = new DateTime(SelectedDate.Year, SelectedDate.Month, 1);
            await LoadDayAsync();
        }

        [RelayCommand]
        private async Task DismissWarningAsync()
        {
            if (string.IsNullOrWhiteSpace(_pendingWarningDateKey))
                return;

            await _db.DismissWarningAsync(_pendingWarningDateKey);
            HasPendingWarning = false;
        }

        [RelayCommand]
        private async Task AddWaterPresetAsync(WaterPreset? preset)
        {
            if (preset is null || !IsSelectedDateEditable)
                return;

            WaterErrorMessage = string.Empty;
            await ApplyWaterAdditionAsync(preset.Liters);
        }

        [RelayCommand]
        private async Task AddCustomWaterAsync()
        {
            if (!IsSelectedDateEditable || string.IsNullOrWhiteSpace(CustomWaterAmountText))
                return;

            var normalized = CustomWaterAmountText.Trim().Replace(',', '.');
            if (!double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var value) || value <= 0)
                return;

            var liters = IsWaterUnitMilliliters ? value / 1000.0 : value;
            if (liters > MaxSingleWaterEntryLiters)
            {
                WaterErrorMessage = _loc["Water_MaxLimitError"];
                return;
            }

            WaterErrorMessage = string.Empty;
            await ApplyWaterAdditionAsync(Math.Round(liters, 3));
            CustomWaterAmountText = string.Empty;
        }

        private async Task ApplyWaterAdditionAsync(double liters)
        {
            var updated = await _db.AddWaterAsync(SelectedDate, liters);
            ConsumedWaterLiters = updated.ConsumedWaterLiters;
            WaterProgress = CalculateProgress(ConsumedWaterLiters, TargetWaterLiters);

            var key = DatabaseService.FormatDateKey(SelectedDate);
            if (!_waterHistoryByDate.TryGetValue(key, out var stack))
            {
                stack = new Stack<double>();
                _waterHistoryByDate[key] = stack;
            }
            stack.Push(liters);
            UpdateWaterUndoState();
        }

        [RelayCommand]
        private async Task UndoLastWaterAsync()
        {
            if (!IsSelectedDateEditable)
                return;

            var key = DatabaseService.FormatDateKey(SelectedDate);
            if (!_waterHistoryByDate.TryGetValue(key, out var stack) || stack.Count == 0)
                return;

            var lastLiters = stack.Pop();
            var updated = await _db.AddWaterAsync(SelectedDate, -lastLiters);
            ConsumedWaterLiters = updated.ConsumedWaterLiters;
            WaterProgress = CalculateProgress(ConsumedWaterLiters, TargetWaterLiters);
            UpdateWaterUndoState();
        }

        [RelayCommand]
        private async Task RemoveWaterAsync(double liters)
        {
            if (!IsSelectedDateEditable || liters <= 0)
                return;

            var updated = await _db.AddWaterAsync(SelectedDate, -liters);
            ConsumedWaterLiters = updated.ConsumedWaterLiters;
            WaterProgress = CalculateProgress(ConsumedWaterLiters, TargetWaterLiters);
        }

        [RelayCommand]
        private async Task ToggleSkippedMealAsync(MealSectionGroup? group)
        {
            if (group is null || !group.IsDefaultMeal || !IsSelectedDateEditable)
                return;

            await _db.ToggleSkippedMealAsync(SelectedDate, group.Section.Name);
            await LoadDayAsync();
        }

        [RelayCommand]
        private async Task OpenAddFoodForSectionAsync(MealSectionGroup? group)
        {
            if (!IsSelectedDateEditable)
                return;

            _logContext.SetContext(SelectedDate, group?.Section.Name);
            await Shell.Current.GoToAsync("//AddFoodPage");
        }

        [RelayCommand]
        private async Task AddMealSectionAsync(string? customName)
        {
            if (!IsSelectedDateEditable)
                return;

            var snackPrefix = _loc["Meal_SnackSingle"];
            await _db.AddMealSectionAsync(customName, snackPrefix);
            await LoadDayAsync();
        }

        [RelayCommand]
        private async Task RenameMealSectionAsync((CustomMealSection Section, string NewName) args)
        {
            await _db.RenameMealSectionAsync(args.Section, args.NewName);
            await LoadDayAsync();
        }

        [RelayCommand]
        private async Task DeleteMealSectionAsync(CustomMealSection? section)
        {
            if (section is null)
                return;

            await _db.DeleteMealSectionAsync(section);
            await LoadDayAsync();
        }

        [RelayCommand]
        private async Task DeleteMealEntryAsync(MealEntryDisplay? item)
        {
            if (item is null || !IsSelectedDateEditable)
                return;

            await _db.DeleteMealEntryAsync(item.Entry.Id);
            await LoadDayAsync();
        }

        private void UpdateWaterUndoState()
        {
            var key = DatabaseService.FormatDateKey(SelectedDate);
            if (_waterHistoryByDate.TryGetValue(key, out var stack) && stack.Count > 0 && IsSelectedDateEditable)
            {
                var last = stack.Peek();
                CanUndoWater = true;
                var amountText = last < 1.0
                    ? $"{Math.Round(last * 1000)} {_loc["Unit_Milliliter"]}"
                    : $"{last:0.##} {_loc["Unit_Liter"]}";
                LastWaterUndoLabel = $"{_loc["Water_Undo"]} ({amountText})";
            }
            else
            {
                CanUndoWater = false;
                LastWaterUndoLabel = _loc["Water_Undo"];
            }
        }

        private static double CalculateProgress(double consumed, double target)
        {
            if (target <= 0)
                return 0;

            return Math.Clamp(consumed / target, 0, 1);
        }
    }
}