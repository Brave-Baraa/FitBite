namespace FitBite.Services
{
    public sealed class ThemeService
    {
        private const string ThemePreferenceKey = "fitbite_app_theme";

        public static ThemeService Instance { get; } = new();

        public int CurrentThemeMode { get; private set; }

        private ThemeService()
        {
            CurrentThemeMode = NormalizeMode(Preferences.Default.Get(ThemePreferenceKey, 0));
        }

        public void ApplySavedTheme()
        {
            ApplyToApplication(CurrentThemeMode);
        }

        public void SetTheme(int mode)
        {
            var normalized = NormalizeMode(mode);
            CurrentThemeMode = normalized;
            Preferences.Default.Set(ThemePreferenceKey, normalized);
            ApplyToApplication(normalized);
        }

        private static void ApplyToApplication(int mode)
        {
            if (Application.Current is null)
                return;

            Application.Current.UserAppTheme = mode switch
            {
                1 => AppTheme.Light,
                2 => AppTheme.Dark,
                _ => AppTheme.Unspecified
            };
        }

        private static int NormalizeMode(int mode) => mode is 1 or 2 ? mode : 0;
    }
}