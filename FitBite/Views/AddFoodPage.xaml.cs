using System.Diagnostics;
using FitBite.Services;
using FitBite.ViewModels;

namespace FitBite.Views
{
    public partial class AddFoodPage : ContentPage
    {
        private readonly AddFoodPageViewModel _viewModel;

        public AddFoodPage(AddFoodPageViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = _viewModel;
            MealSectionPicker.ItemDisplayBinding = new Binding(nameof(MealSectionOption.DisplayName));
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            try
            {
                await _viewModel.InitializeCommand.ExecuteAsync(null);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[FitBite] AddFoodPage OnAppearing failed: {ex.Message}");
            }
        }

        private void OnLogFoodItemTapped(object? sender, TappedEventArgs e)
        {
            if (sender is BindableObject { BindingContext: FoodItemDisplay item })
            {
                _viewModel.SelectFoodCommand.Execute(item);
            }
        }

        private void OnClearSelectedFoodClicked(object? sender, EventArgs e)
        {
            _viewModel.SelectFoodCommand.Execute(null);
        }

        private void OnEditFoodClicked(object? sender, EventArgs e)
        {
            if (sender is BindableObject { BindingContext: FoodItemDisplay item })
            {
                _viewModel.StartEditFoodCommand.Execute(item);
            }
        }

        private async void OnDeleteFoodClicked(object? sender, EventArgs e)
        {
            if (sender is not BindableObject { BindingContext: FoodItemDisplay item })
                return;

            var loc = LocalizationService.Instance;
            var confirm = await DisplayAlertAsync(
                loc["Common_Delete"],
                item.DisplayName,
                loc["Common_Delete"],
                loc["Common_Cancel"]);

            if (!confirm)
                return;

            await _viewModel.DeleteFoodCommand.ExecuteAsync(item);
        }
    }
}