using System.Diagnostics;
using FitBite.ViewModels;

namespace FitBite.Views
{
    public partial class SettingsPage : ContentPage
    {
        private readonly SettingsPageViewModel _viewModel;

        public SettingsPage(SettingsPageViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = _viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            try
            {
                await _viewModel.LoadSettingsCommand.ExecuteAsync(null);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[FitBite] SettingsPage OnAppearing failed: {ex.Message}");
            }
        }
    }
}