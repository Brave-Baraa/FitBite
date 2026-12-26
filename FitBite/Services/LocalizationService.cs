using System.ComponentModel;
using System.Globalization;
using FitBite.Resources.Strings;

namespace FitBite.Services
{
    public sealed class LocalizationService : INotifyPropertyChanged
    {
        private const string LanguagePreferenceKey = "fitbite_app_language";

        public static LocalizationService Instance { get; } = new();

        private readonly string _systemLanguage;
        private CultureInfo _currentCulture = new("en");

        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler? LanguageChanged;

        public string CurrentLanguageMode { get; private set; } = "auto";
        public string ActiveLanguageCode { get; private set; } = "en";
        public bool IsRightToLeft => ActiveLanguageCode == "ar";
        public FlowDirection FlowDirection => IsRightToLeft
            ? FlowDirection.RightToLeft
            : FlowDirection.LeftToRight;

        private LocalizationService()
        {
            _systemLanguage = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
                .ToLowerInvariant();

            var savedMode = Preferences.Default.Get(LanguagePreferenceKey, "auto");
            ApplyLanguage(savedMode, notify: false);
        }

        public string this[string key]
        {
            get
            {
                if (string.IsNullOrWhiteSpace(key))
                    return string.Empty;

                return AppResources.ResourceManager.GetString(key, _currentCulture) ?? key;
            }
        }

        public void SetLanguage(string mode)
        {
            var normalized = NormalizeMode(mode);
            Preferences.Default.Set(LanguagePreferenceKey, normalized);
            ApplyLanguage(normalized, notify: true);
        }

        private void ApplyLanguage(string mode, bool notify)
        {
            CurrentLanguageMode = NormalizeMode(mode);

            ActiveLanguageCode = CurrentLanguageMode switch
            {
                "ar" => "ar",
                "en" => "en",
                _ => _systemLanguage == "ar" ? "ar" : "en"
            };

            _currentCulture = new CultureInfo(ActiveLanguageCode);

            CultureInfo.DefaultThreadCurrentCulture = _currentCulture;
            CultureInfo.DefaultThreadCurrentUICulture = _currentCulture;
            Thread.CurrentThread.CurrentCulture = _currentCulture;
            Thread.CurrentThread.CurrentUICulture = _currentCulture;
            AppResources.Culture = _currentCulture;

            if (notify)
            {
                // إرسال null بيحدّث كل الـ Indexer Bindings وخصائص الـ FlowDirection مرة واحدة
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
                LanguageChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private static string NormalizeMode(string? mode)
        {
            return mode?.Trim().ToLowerInvariant() switch
            {
                "ar" => "ar",
                "en" => "en",
                _ => "auto"
            };
        }
    }
}