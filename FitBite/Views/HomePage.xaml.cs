using FitBite.ViewModels;
using Microsoft.Maui.Controls;

namespace FitBite.Views
{
    public partial class HomePage : ContentPage
    {
        private HomePageViewModel _viewModel;

        public HomePage()
        {
            InitializeComponent();
            _viewModel = new HomePageViewModel();
            BindingContext = _viewModel; // ربط الواجهة بالمخ
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            // الدالة دي بتتنفذ كل مرة تفتح فيها الصفحة، عشان تحدث الأرقام لو ضفت وجبة جديدة
            _viewModel.LoadTodayData();
        }
    }
}