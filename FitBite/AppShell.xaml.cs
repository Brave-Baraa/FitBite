using FitBite.Services;

namespace FitBite
{
    public partial class AppShell : Shell
    {
        private readonly LocalizationService _localizationService;

        public AppShell(LocalizationService localizationService)
        {
            InitializeComponent();
            _localizationService = localizationService;

            ApplyFlowDirection();
            _localizationService.LanguageChanged += OnLanguageChanged;
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(ApplyFlowDirection);
        }

        private void ApplyFlowDirection()
        {
            FlowDirection = _localizationService.FlowDirection;
        }
    }
}