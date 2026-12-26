using CommunityToolkit.Maui;
using FitBite.Services;
using FitBite.ViewModels;
using FitBite.Views;
using Microsoft.Extensions.Logging;

namespace FitBite
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            builder.Services.AddSingleton<DatabaseService>();
            builder.Services.AddSingleton<LocalizationService>(_ => LocalizationService.Instance);
            builder.Services.AddSingleton<ThemeService>(_ => ThemeService.Instance);
            builder.Services.AddSingleton<LogContextService>();

            builder.Services.AddSingleton<AppShell>();

            builder.Services.AddTransient<HomePageViewModel>();
            builder.Services.AddTransient<AddFoodPageViewModel>();
            builder.Services.AddTransient<SettingsPageViewModel>();
            builder.Services.AddTransient<OnboardingPageViewModel>();
            builder.Services.AddTransient<OnboardingPage>();
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<AddFoodPage>();
            builder.Services.AddTransient<SettingsPage>();

            return builder.Build();
        }
    }
}