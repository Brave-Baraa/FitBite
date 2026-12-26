using FitBite.ViewModels;

namespace FitBite.Views
{
    public partial class OnboardingPage : ContentPage
    {
        public OnboardingPage(OnboardingPageViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}