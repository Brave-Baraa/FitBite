using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitBite.Models;
using FitBite.Services;

namespace FitBite.ViewModels
{
    public sealed class FoodItemDisplay
    {
        public FoodItem Food { get; }
        public string DisplayName { get; }
        public double Calories => Food.Calories;
        public double Protein => Food.Protein;
        public double Carbs => Food.Carbs;
        public double Fats => Food.Fats;
        public double DefaultServingSize => Food.DefaultServingSize;
        public string ServingUnit => Food.ServingUnit;
        public bool IsCustomMeal => Food.IsCustomMeal;

        public FoodItemDisplay(FoodItem food, bool isArabic)
        {
            Food = food;
            DisplayName = isArabic
                ? (!string.IsNullOrWhiteSpace(food.NameAr) ? food.NameAr : food.NameEn)
                : (!string.IsNullOrWhiteSpace(food.NameEn) ? food.NameEn : food.NameAr);
        }
    }

    public sealed class MealSectionOption
    {
        public string RawKey { get; }
        public string DisplayName { get; }

        public MealSectionOption(string rawKey, string displayName)
        {
            RawKey = rawKey;
            DisplayName = displayName;
        }
    }

    public partial class AddFoodPageViewModel : ObservableObject
    {
        private readonly DatabaseService _db;
        private readonly LocalizationService _loc;
        private readonly LogContextService _logContext;
        private CancellationTokenSource? _searchDebounceCts;
        private int _editingFoodId;
        private bool _autoLogAfterCreate;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private bool _isLogMode = true;

        [ObservableProperty]
        private bool _isMyFoodsMode;

        [ObservableProperty]
        private DateTime _targetDate = DateTime.Today;

        [ObservableProperty]
        private string _targetDateText = string.Empty;

        [ObservableProperty]
        private bool _isTargetDateEditable = true;

        [ObservableProperty]
        private string _searchQuery = string.Empty;

        [ObservableProperty]
        private bool _showAddMissingFoodOption;

        [ObservableProperty]
        private string _addMissingFoodPromptText = string.Empty;

        [ObservableProperty]
        private bool _showNoResultsLabel;

        [ObservableProperty]
        private FoodItemDisplay? _selectedFood;

        [ObservableProperty]
        private bool _hasSelectedFood;

        [ObservableProperty]
        private MealSectionOption? _selectedSection;

        [ObservableProperty]
        private string _gramsText = "100";

        [ObservableProperty]
        private double _previewCalories;

        [ObservableProperty]
        private double _previewProtein;

        [ObservableProperty]
        private double _previewCarbs;

        [ObservableProperty]
        private double _previewFats;

        [ObservableProperty]
        private bool _isCreateFormVisible;

        [ObservableProperty]
        private string _formTitle = string.Empty;

        [ObservableProperty]
        private string _formSubmitText = string.Empty;

        [ObservableProperty]
        private string _newFoodNameAr = string.Empty;

        [ObservableProperty]
        private string _newFoodNameEn = string.Empty;

        [ObservableProperty]
        private string _newFoodCaloriesText = string.Empty;

        [ObservableProperty]
        private string _newFoodProteinText = string.Empty;

        [ObservableProperty]
        private string _newFoodCarbsText = string.Empty;

        [ObservableProperty]
        private string _newFoodFatsText = string.Empty;

        [ObservableProperty]
        private string _newFoodServingSizeText = "100";

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        public ObservableCollection<FoodItemDisplay> SearchResults { get; } = new();
        public ObservableCollection<MealSectionOption> AvailableSections { get; } = new();

        public AddFoodPageViewModel(DatabaseService db, LocalizationService loc, LogContextService logContext)
        {
            _db = db;
            _loc = loc;
            _logContext = logContext;
        }

        partial void OnSelectedFoodChanged(FoodItemDisplay? value)
        {
            HasSelectedFood = value is not null;
            if (value is not null)
            {
                GramsText = value.DefaultServingSize.ToString(CultureInfo.InvariantCulture);
            }
            RecalculatePreview();
        }

        partial void OnGramsTextChanged(string value) => RecalculatePreview();

        partial void OnSearchQueryChanged(string value)
        {
            _searchDebounceCts?.Cancel();
            _searchDebounceCts?.Dispose();
            _searchDebounceCts = new CancellationTokenSource();
            _ = DebouncedSearchAsync(_searchDebounceCts.Token);
        }

        private async Task DebouncedSearchAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(180, token);
                if (!token.IsCancellationRequested)
                {
                    await SearchInternalAsync();
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        [RelayCommand]
        public async Task InitializeAsync()
        {
            if (IsBusy)
                return;

            IsBusy = true;
            try
            {
                await _db.InitAsync();
                TargetDate = _logContext.TargetDate;
                IsTargetDateEditable = await _db.IsDateEditableAsync(TargetDate);
                TargetDateText = TargetDate.Date == DateTime.Today
                    ? _loc["Home_Today"]
                    : TargetDate.ToString("ddd, dd MMM yyyy", CultureInfo.CurrentCulture);

                StatusMessage = string.Empty;
                await LoadSectionsInternalAsync();
                await SearchInternalAsync();
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void SwitchToLogMode()
        {
            IsLogMode = true;
            IsMyFoodsMode = false;
            IsCreateFormVisible = false;
            StatusMessage = string.Empty;
        }

        [RelayCommand]
        private void SwitchToMyFoodsMode()
        {
            IsLogMode = false;
            IsMyFoodsMode = true;
            SelectedFood = null;
            IsCreateFormVisible = false;
            StatusMessage = string.Empty;
        }

        [RelayCommand]
        private async Task SearchAsync()
        {
            await SearchInternalAsync();
        }

        [RelayCommand]
        private void SelectFood(FoodItemDisplay? food)
        {
            SelectedFood = food;
            StatusMessage = string.Empty;
        }

        [RelayCommand]
        private void StartAddMissingFood()
        {
            _editingFoodId = 0;
            _autoLogAfterCreate = IsLogMode;
            ClearFormFields();

            var query = SearchQuery.Trim();
            if (!string.IsNullOrWhiteSpace(query))
            {
                if (ContainsArabic(query))
                    NewFoodNameAr = query;
                else
                    NewFoodNameEn = query;
            }

            FormTitle = _loc["AddFood_CreateTitle"];
            FormSubmitText = _autoLogAfterCreate ? _loc["AddFood_SaveAndLog"] : _loc["Common_Save"];
            IsCreateFormVisible = true;
            StatusMessage = string.Empty;
        }

        [RelayCommand]
        private void StartCreateFood()
        {
            _editingFoodId = 0;
            _autoLogAfterCreate = IsLogMode;
            ClearFormFields();

            FormTitle = _loc["AddFood_CreateTitle"];
            FormSubmitText = _autoLogAfterCreate ? _loc["AddFood_SaveAndLog"] : _loc["Common_Save"];
            IsCreateFormVisible = true;
            StatusMessage = string.Empty;
        }

        [RelayCommand]
        private void StartEditFood(FoodItemDisplay? item)
        {
            if (item is null)
                return;

            _editingFoodId = item.Food.Id;
            _autoLogAfterCreate = false;

            NewFoodNameAr = item.Food.NameAr;
            NewFoodNameEn = item.Food.NameEn;
            NewFoodCaloriesText = item.Food.Calories.ToString(CultureInfo.InvariantCulture);
            NewFoodProteinText = item.Food.Protein.ToString(CultureInfo.InvariantCulture);
            NewFoodCarbsText = item.Food.Carbs.ToString(CultureInfo.InvariantCulture);
            NewFoodFatsText = item.Food.Fats.ToString(CultureInfo.InvariantCulture);
            NewFoodServingSizeText = item.Food.DefaultServingSize.ToString(CultureInfo.InvariantCulture);

            FormTitle = _loc["AddFood_EditTitle"];
            FormSubmitText = _loc["Common_Save"];
            IsCreateFormVisible = true;
            StatusMessage = string.Empty;
        }

        [RelayCommand]
        private void CancelForm()
        {
            IsCreateFormVisible = false;
            _editingFoodId = 0;
            _autoLogAfterCreate = false;
        }

        [RelayCommand]
        private async Task LogSelectedFoodAsync()
        {
            if (SelectedFood is null || SelectedSection is null || !IsTargetDateEditable)
                return;

            if (!TryParsePositive(GramsText, out var grams))
                return;

            await _db.AddFoodToMealAsync(TargetDate, SelectedSection.RawKey, SelectedFood.Food, grams);
            StatusMessage = _loc["AddFood_LoggedSuccess"];
            SelectedFood = null;
        }

        [RelayCommand]
        private async Task CreateCustomFoodAsync()
        {
            if (string.IsNullOrWhiteSpace(NewFoodNameAr) && string.IsNullOrWhiteSpace(NewFoodNameEn))
                return;

            TryParseNonNegative(NewFoodCaloriesText, out var calories);
            TryParseNonNegative(NewFoodProteinText, out var protein);
            TryParseNonNegative(NewFoodCarbsText, out var carbs);
            TryParseNonNegative(NewFoodFatsText, out var fats);
            var serving = TryParsePositive(NewFoodServingSizeText, out var parsedServing) ? parsedServing : 100;

            var nameAr = string.IsNullOrWhiteSpace(NewFoodNameAr) ? NewFoodNameEn.Trim() : NewFoodNameAr.Trim();
            var nameEn = string.IsNullOrWhiteSpace(NewFoodNameEn) ? NewFoodNameAr.Trim() : NewFoodNameEn.Trim();

            var food = new FoodItem
            {
                Id = _editingFoodId,
                NameAr = nameAr,
                NameEn = nameEn,
                Calories = calories,
                Protein = protein,
                Carbs = carbs,
                Fats = fats,
                DefaultServingSize = serving,
                ServingUnit = "g",
                IsCustomMeal = true
            };

            await _db.SaveFoodAsync(food);

            if (_autoLogAfterCreate && SelectedSection is not null && IsTargetDateEditable)
            {
                await _db.AddFoodToMealAsync(TargetDate, SelectedSection.RawKey, food, serving);
                StatusMessage = _loc["AddFood_LoggedSuccess"];
            }
            else
            {
                StatusMessage = _loc["Settings_SavedSuccess"];
            }

            IsCreateFormVisible = false;
            _editingFoodId = 0;
            _autoLogAfterCreate = false;
            ClearFormFields();
            SearchQuery = string.Empty;

            await SearchInternalAsync();
        }

        [RelayCommand]
        private async Task DeleteFoodAsync(FoodItemDisplay? item)
        {
            if (item is null)
                return;

            await _db.DeleteFoodAsync(item.Food.Id);
            SearchResults.Remove(item);
            if (SelectedFood?.Food.Id == item.Food.Id)
                SelectedFood = null;
        }

        private async Task LoadSectionsInternalAsync()
        {
            var sections = await _db.GetMealSectionsAsync();
            AvailableSections.Clear();

            foreach (var s in sections)
            {
                var display = DatabaseService.IsDefaultSectionKey(s.Name) ? _loc[s.Name] : s.Name;
                AvailableSections.Add(new MealSectionOption(s.Name, display));
            }

            if (!string.IsNullOrWhiteSpace(_logContext.TargetMealKey))
            {
                SelectedSection = AvailableSections.FirstOrDefault(s =>
                    string.Equals(s.RawKey, _logContext.TargetMealKey, StringComparison.Ordinal))
                    ?? AvailableSections.FirstOrDefault();
            }
            else
            {
                SelectedSection ??= AvailableSections.FirstOrDefault();
            }
        }

        private async Task SearchInternalAsync()
        {
            var query = SearchQuery?.Trim() ?? string.Empty;
            var items = await _db.SearchFoodsAsync(query, limit: 100);
            var isArabic = _loc.IsRightToLeft;

            SearchResults.Clear();
            var hasExactMatch = false;
            foreach (var item in items)
            {
                SearchResults.Add(new FoodItemDisplay(item, isArabic));
                if (!string.IsNullOrWhiteSpace(query) &&
                    (string.Equals(item.NameAr, query, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(item.NameEn, query, StringComparison.OrdinalIgnoreCase)))
                {
                    hasExactMatch = true;
                }
            }

            ShowNoResultsLabel = SearchResults.Count == 0;
            ShowAddMissingFoodOption = !string.IsNullOrWhiteSpace(query) && !hasExactMatch;
            AddMissingFoodPromptText = ShowAddMissingFoodOption
                ? string.Format(_loc["AddFood_AddMissingFormat"], query)
                : string.Empty;
        }

        private void ClearFormFields()
        {
            NewFoodNameAr = string.Empty;
            NewFoodNameEn = string.Empty;
            NewFoodCaloriesText = string.Empty;
            NewFoodProteinText = string.Empty;
            NewFoodCarbsText = string.Empty;
            NewFoodFatsText = string.Empty;
            NewFoodServingSizeText = "100";
        }

        private void RecalculatePreview()
        {
            if (SelectedFood is null || !TryParsePositive(GramsText, out var grams))
            {
                PreviewCalories = PreviewProtein = PreviewCarbs = PreviewFats = 0;
                return;
            }

            var baseServing = SelectedFood.DefaultServingSize > 0 ? SelectedFood.DefaultServingSize : 100.0;
            var ratio = grams / baseServing;

            PreviewCalories = Math.Round(SelectedFood.Calories * ratio, 1);
            PreviewProtein = Math.Round(SelectedFood.Protein * ratio, 1);
            PreviewCarbs = Math.Round(SelectedFood.Carbs * ratio, 1);
            PreviewFats = Math.Round(SelectedFood.Fats * ratio, 1);
        }

        private static bool ContainsArabic(string text)
        {
            foreach (var ch in text)
            {
                if (ch >= '\u0600' && ch <= '\u06FF')
                    return true;
            }
            return false;
        }

        private static bool TryParsePositive(string? text, out double result)
        {
            result = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var normalized = text.Trim().Replace(',', '.');
            return double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out result) && result > 0;
        }

        private static bool TryParseNonNegative(string? text, out double result)
        {
            result = 0;
            if (string.IsNullOrWhiteSpace(text))
                return true;

            var normalized = text.Trim().Replace(',', '.');
            return double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out result) && result >= 0;
        }
    }
}