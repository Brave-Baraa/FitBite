using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FitBite.Services;

namespace FitBite.ViewModels
{
    public partial class OnboardingPageViewModel : ObservableObject
    {
        private readonly DatabaseService _db;
        private readonly LocalizationService _loc;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private string _selectedLanguageCode = "ar";

        [ObservableProperty]
        private string _userName = string.Empty;

        [ObservableProperty]
        private string _selectedGender = "male";

        [ObservableProperty]
        private string _ageText = string.Empty;

        [ObservableProperty]
        private string _weightText = string.Empty;

        [ObservableProperty]
        private string _heightText = string.Empty;

        [ObservableProperty]
        private string _selectedActivity = "moderate";

        [ObservableProperty]
        private string _selectedGoal = "cut";

        [ObservableProperty]
        private string _targetCaloriesText = string.Empty;

        [ObservableProperty]
        private string _targetProteinText = string.Empty;

        [ObservableProperty]
        private string _targetCarbsText = string.Empty;

        [ObservableProperty]
        private string _targetFatsText = string.Empty;

        [ObservableProperty]
        private string _targetWaterLitersText = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasError))]
        private string _errorMessage = string.Empty;

        public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

        private bool IsArabic => string.Equals(SelectedLanguageCode, "ar", StringComparison.OrdinalIgnoreCase);

        public FlowDirection PageFlowDirection => IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

        public string TitleText => IsArabic ? "أهلاً بك في FitBite" : "Welcome to FitBite";
        public string SubtitleText => IsArabic ? "حدد أهدافك اليومية الأول عشان تبدأ صح" : "Set up your daily targets to get started";
        public string LanguageLabel => IsArabic ? "اللغة" : "Language";
        public string NameLabel => IsArabic ? "الاسم (اختياري)" : "Name (Optional)";
        public string NamePlaceholder => IsArabic ? "اكتب اسمك" : "Enter your name";

        public string CalculatorTitle => IsArabic ? "حاسبة الأهداف السريعة (اختياري)" : "Quick Target Calculator (Optional)";
        public string CalculatorHint => IsArabic ? "دخل بياناتك واضغط احسب، أو اكتب أهدافك تحت مباشرة" : "Enter your stats to auto-fill, or type targets below directly";
        public string GenderLabel => IsArabic ? "النوع" : "Gender";
        public string MaleLabel => IsArabic ? "ذكر" : "Male";
        public string FemaleLabel => IsArabic ? "أنثى" : "Female";
        public string AgeLabel => IsArabic ? "السن" : "Age";
        public string WeightLabel => IsArabic ? "الوزن (كجم)" : "Weight (kg)";
        public string HeightLabel => IsArabic ? "الطول (سم)" : "Height (cm)";
        public string ActivityLabel => IsArabic ? "مستوى النشاط" : "Activity Level";
        public string ActivityLowLabel => IsArabic ? "خفيف" : "Light";
        public string ActivityModerateLabel => IsArabic ? "متوسط" : "Moderate";
        public string ActivityHighLabel => IsArabic ? "عالي" : "Active";
        public string GoalLabel => IsArabic ? "هدفك" : "Goal";
        public string GoalCutLabel => IsArabic ? "تنشيف" : "Cut";
        public string GoalMaintainLabel => IsArabic ? "ثبات" : "Maintain";
        public string GoalBulkLabel => IsArabic ? "تضخيم" : "Bulk";
        public string CalculateButtonText => IsArabic ? "احسب أهدافي" : "Calculate Targets";

        public string TargetsTitle => IsArabic ? "أهدافك اليومية (إلزامي)" : "Daily Targets (Required)";
        public string CaloriesLabel => IsArabic ? "السعرات اليومية (سعر)" : "Daily Calories (kcal)";
        public string ProteinLabel => IsArabic ? "البروتين (جم)" : "Protein (g)";
        public string CarbsLabel => IsArabic ? "الكارب (جم)" : "Carbs (g)";
        public string FatsLabel => IsArabic ? "الدهون (جم)" : "Fats (g)";
        public string WaterLabel => IsArabic ? "المياه اليومية (لتر)" : "Daily Water (L)";
        public string StartButtonText => IsArabic ? "حفظ والبدء" : "Save & Start";

        public OnboardingPageViewModel(DatabaseService db, LocalizationService loc)
        {
            _db = db;
            _loc = loc;

            var savedMode = _loc.CurrentLanguageMode;
            if (string.Equals(savedMode, "ar", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(savedMode, "en", StringComparison.OrdinalIgnoreCase))
            {
                _selectedLanguageCode = savedMode.ToLowerInvariant();
            }
            else
            {
                _selectedLanguageCode = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ar", StringComparison.OrdinalIgnoreCase)
                    ? "ar"
                    : "en";
            }
        }

        [RelayCommand]
        private void ChangeLanguage(string? mode)
        {
            if (string.IsNullOrWhiteSpace(mode))
                return;

            SelectedLanguageCode = mode;
            _loc.SetLanguage(mode);
            ErrorMessage = string.Empty;
            NotifyLanguageChanged();
        }

        [RelayCommand]
        private void SelectGender(string? gender)
        {
            if (!string.IsNullOrWhiteSpace(gender))
                SelectedGender = gender;
        }

        [RelayCommand]
        private void SelectActivity(string? activity)
        {
            if (!string.IsNullOrWhiteSpace(activity))
                SelectedActivity = activity;
        }

        [RelayCommand]
        private void SelectGoal(string? goal)
        {
            if (!string.IsNullOrWhiteSpace(goal))
                SelectedGoal = goal;
        }

        [RelayCommand]
        private void CalculateTargets()
        {
            ErrorMessage = string.Empty;

            if (!TryParseNumber(AgeText, out var age) || age < 10 || age > 100 ||
                !TryParseNumber(WeightText, out var weight) || weight < 25 || weight > 300 ||
                !TryParseNumber(HeightText, out var height) || height < 100 || height > 250)
            {
                ErrorMessage = IsArabic
                    ? "من فضلك أدخل السن والوزن والطول بأرقام صحيحة عشان نحسبلك أهدافك."
                    : "Please enter valid age, weight, and height to calculate targets.";
                return;
            }

            var bmr = SelectedGender == "female"
                ? (10 * weight) + (6.25 * height) - (5 * age) - 161
                : (10 * weight) + (6.25 * height) - (5 * age) + 5;

            var multiplier = SelectedActivity switch
            {
                "low" => 1.375,
                "high" => 1.725,
                _ => 1.55
            };

            var tdee = bmr * multiplier;
            var calories = SelectedGoal switch
            {
                "cut" => Math.Max(1200, tdee - 400),
                "bulk" => tdee + 300,
                _ => tdee
            };

            calories = Math.Round(calories);

            var protein = Math.Round(Math.Min(weight * 1.8, (calories * 0.40) / 4.0));
            var fats = Math.Round((calories * 0.25) / 9.0);
            var carbs = Math.Max(0, Math.Round((calories - (protein * 4.0) - (fats * 9.0)) / 4.0));

            var waterExtra = SelectedActivity switch
            {
                "high" => 0.5,
                "moderate" => 0.3,
                _ => 0.0
            };
            var water = Math.Round(Math.Clamp((weight * 0.035) + waterExtra, 2.0, 5.0), 1);

            TargetCaloriesText = calories.ToString("0", CultureInfo.InvariantCulture);
            TargetProteinText = protein.ToString("0", CultureInfo.InvariantCulture);
            TargetCarbsText = carbs.ToString("0", CultureInfo.InvariantCulture);
            TargetFatsText = fats.ToString("0", CultureInfo.InvariantCulture);
            TargetWaterLitersText = water.ToString("0.#", CultureInfo.InvariantCulture);
        }

        [RelayCommand]
        private async Task CompleteSetupAsync()
        {
            if (IsBusy)
                return;

            ErrorMessage = string.Empty;

            if (!TryParseNumber(TargetCaloriesText, out var calories) || calories < 500 || calories > 10000)
            {
                ErrorMessage = IsArabic
                    ? "أدخل هدف السعرات اليومية بشكل صحيح (مثلاً 2000)."
                    : "Enter a valid daily calorie target (e.g. 2000).";
                return;
            }

            if (!TryParseNumber(TargetProteinText, out var protein) || protein < 0 || protein > 1000 ||
                !TryParseNumber(TargetCarbsText, out var carbs) || carbs < 0 || carbs > 1500 ||
                !TryParseNumber(TargetFatsText, out var fats) || fats < 0 || fats > 500)
            {
                ErrorMessage = IsArabic
                    ? "تأكد من إدخال قيم صحيحة للبروتين والكارب والدهون."
                    : "Please enter valid values for protein, carbs, and fats.";
                return;
            }

            if (!TryParseNumber(TargetWaterLitersText, out var water) || water < 0.5 || water > 15)
            {
                ErrorMessage = IsArabic
                    ? "أدخل هدف المياه اليومي باللتر بشكل صحيح (مثلاً 3)."
                    : "Enter a valid daily water target in liters (e.g. 3).";
                return;
            }

            IsBusy = true;
            try
            {
                await _db.InitAsync();
                var settings = await _db.GetSettingsAsync();

                settings.UserName = UserName.Trim();
                settings.TargetCalories = calories;
                settings.TargetProtein = protein;
                settings.TargetCarbs = carbs;
                settings.TargetFats = fats;
                settings.TargetWaterLiters = water;
                settings.LanguageCode = SelectedLanguageCode;

                await _db.SaveSettingsAsync(settings);
                _loc.SetLanguage(SelectedLanguageCode);

                if (Application.Current is App app)
                {
                    app.CompleteOnboarding();
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        private static bool TryParseNumber(string? text, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var normalized = NormalizeDigits(text.Trim()).Replace(',', '.');
            return double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
        }

        private static string NormalizeDigits(string input)
        {
            var chars = input.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (chars[i] >= '٠' && chars[i] <= '٩')
                    chars[i] = (char)('0' + (chars[i] - '٠'));
                else if (chars[i] >= '۰' && chars[i] <= '۹')
                    chars[i] = (char)('0' + (chars[i] - '۰'));
            }
            return new string(chars);
        }

        private void NotifyLanguageChanged()
        {
            OnPropertyChanged(nameof(PageFlowDirection));
            OnPropertyChanged(nameof(TitleText));
            OnPropertyChanged(nameof(SubtitleText));
            OnPropertyChanged(nameof(LanguageLabel));
            OnPropertyChanged(nameof(NameLabel));
            OnPropertyChanged(nameof(NamePlaceholder));
            OnPropertyChanged(nameof(CalculatorTitle));
            OnPropertyChanged(nameof(CalculatorHint));
            OnPropertyChanged(nameof(GenderLabel));
            OnPropertyChanged(nameof(MaleLabel));
            OnPropertyChanged(nameof(FemaleLabel));
            OnPropertyChanged(nameof(AgeLabel));
            OnPropertyChanged(nameof(WeightLabel));
            OnPropertyChanged(nameof(HeightLabel));
            OnPropertyChanged(nameof(ActivityLabel));
            OnPropertyChanged(nameof(ActivityLowLabel));
            OnPropertyChanged(nameof(ActivityModerateLabel));
            OnPropertyChanged(nameof(ActivityHighLabel));
            OnPropertyChanged(nameof(GoalLabel));
            OnPropertyChanged(nameof(GoalCutLabel));
            OnPropertyChanged(nameof(GoalMaintainLabel));
            OnPropertyChanged(nameof(GoalBulkLabel));
            OnPropertyChanged(nameof(CalculateButtonText));
            OnPropertyChanged(nameof(TargetsTitle));
            OnPropertyChanged(nameof(CaloriesLabel));
            OnPropertyChanged(nameof(ProteinLabel));
            OnPropertyChanged(nameof(CarbsLabel));
            OnPropertyChanged(nameof(FatsLabel));
            OnPropertyChanged(nameof(WaterLabel));
            OnPropertyChanged(nameof(StartButtonText));
        }
    }
}