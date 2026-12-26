using FitBite.Services;
using FitBite.Views;
using Microsoft.Extensions.DependencyInjection;

namespace FitBite
{
    public partial class App : Application
    {
        public const string OnboardingCompletedKey = "fitbite_onboarding_completed";

        private readonly IServiceProvider _services;

        public App(IServiceProvider services, ThemeService themeService)
        {
            InitializeComponent();
            themeService.ApplySavedTheme();
            _services = services;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var isCompleted = Preferences.Default.Get(OnboardingCompletedKey, false);
            Page startPage = isCompleted
                ? _services.GetRequiredService<AppShell>()
                : _services.GetRequiredService<OnboardingPage>();

            return new Window(startPage);
        }

        public void CompleteOnboarding()
        {
            Preferences.Default.Set(OnboardingCompletedKey, true);

            if (Windows.Count > 0)
            {
                Windows[0].Page = _services.GetRequiredService<AppShell>();
            }
        }
    }
}