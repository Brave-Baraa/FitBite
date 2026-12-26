using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using FitBite.Helpers;
using FitBite.Services;
using FitBite.ViewModels;
using Microsoft.Maui.Controls.Shapes;

namespace FitBite.Views
{
    public partial class HomePage : ContentPage
    {
        private const string StreakPulseAnimationName = "StreakPulse";
        private const string StreakHaloWaveAnimationName = "StreakHaloWave";
        private const string HeaderFireAnimationName = "HeaderFireFlicker";

        private readonly HomePageViewModel _viewModel;
        private View? _animatedStreakTile;
        private Image? _animatedHaloImage;
        private string _renderedWeekdayCulture = string.Empty;

        public HomePage(HomePageViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = _viewModel;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            try
            {
                await _viewModel.LoadDayCommand.ExecuteAsync(null);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[FitBite] HomePage OnAppearing failed: {ex.Message}");
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            StopAllAnimations();
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(HomePageViewModel.IsBusy) && !_viewModel.IsBusy)
            {
                MainThread.BeginInvokeOnMainThread(RenderCalendarGrid);
            }
        }

        private void RenderWeekdayHeaders()
        {
            var cultureName = CultureInfo.CurrentCulture.Name;
            if (_renderedWeekdayCulture == cultureName && WeekdayHeaderGrid.Children.Count == 7)
                return;

            _renderedWeekdayCulture = cultureName;
            WeekdayHeaderGrid.Children.Clear();

            var names = DateTimeFormatInfo.CurrentInfo.ShortestDayNames;
            for (var col = 0; col < 7; col++)
            {
                var label = new Label
                {
                    Text = names[col],
                    FontSize = 11,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.Gray,
                    HorizontalTextAlignment = TextAlignment.Center
                };
                WeekdayHeaderGrid.Add(label, col, 0);
            }
        }

        private void RenderCalendarGrid()
        {
            StopCalendarAnimations();
            RenderWeekdayHeaders();

            CalendarGrid.Children.Clear();
            CalendarGrid.RowDefinitions.Clear();

            var items = _viewModel.CalendarDays;
            if (items.Count == 0)
            {
                UpdateHeaderFireAnimation();
                return;
            }

            var rowCount = (int)Math.Ceiling(items.Count / 7.0);
            for (var r = 0; r < rowCount; r++)
            {
                CalendarGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            }

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item.IsPlaceholder)
                    continue;

                var row = i / 7;
                var col = i % 7;

                var tile = BuildDayTile(item, out var haloImage);
                CalendarGrid.Add(tile, col, row);

                if (item.IsLatestStreakDay)
                {
                    _animatedStreakTile = tile;
                    _animatedHaloImage = haloImage;
                }
            }

            StartCalendarAnimations();
            UpdateHeaderFireAnimation();
        }

        private Grid BuildDayTile(CalendarDayItem item, out Image? haloImage)
        {
            haloImage = null;

            var bgColor = item.Status switch
            {
                DayStatus.BeforeAppStart => Color.FromArgb("#2A2D34"),
                DayStatus.Future => Color.FromArgb("#1F8E99A4"),
                DayStatus.Green => Color.FromArgb("#2E7D32"),
                DayStatus.Yellow => Color.FromArgb("#D49400"),
                DayStatus.Red => Color.FromArgb("#C62828"),
                _ => Color.FromArgb("#37474F")
            };

            var textColor = item.Status switch
            {
                DayStatus.BeforeAppStart => Color.FromArgb("#686E7A"),
                DayStatus.Future => Color.FromArgb("#8E99A4"),
                _ => Colors.White
            };

            Color borderColor;
            double borderThickness;
            if (item.IsSelected)
            {
                borderColor = Color.FromArgb("#38BDF8");
                borderThickness = 2.2;
            }
            else if (item.IsInActiveStreak)
            {
                borderColor = Colors.Transparent;
                borderThickness = 0;
            }
            else if (item.IsToday)
            {
                borderColor = Color.FromArgb("#90CAF9");
                borderThickness = 1.5;
            }
            else
            {
                borderColor = Color.FromArgb("#22FFFFFF");
                borderThickness = 1.0;
            }

            var contentGrid = new Grid
            {
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            };

            contentGrid.Add(new Label
            {
                Text = item.DayNumber.ToString(CultureInfo.InvariantCulture),
                FontSize = 13,
                FontAttributes = item.IsToday || item.IsSelected ? FontAttributes.Bold : FontAttributes.None,
                TextColor = textColor,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Margin = item.IsInActiveStreak ? new Thickness(0, 0, 0, 4) : Thickness.Zero
            });

            if (item.IsInActiveStreak)
            {
                contentGrid.Add(new Image
                {
                    Source = "streak_fire.png",
                    WidthRequest = 12,
                    HeightRequest = 12,
                    Aspect = Aspect.AspectFit,
                    HorizontalOptions = LayoutOptions.End,
                    VerticalOptions = LayoutOptions.End,
                    Margin = new Thickness(0, 0, 3, 2)
                });
            }

            var innerBorder = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                Stroke = new SolidColorBrush(borderColor),
                StrokeThickness = borderThickness,
                BackgroundColor = bgColor,
                Padding = 0,
                Margin = item.IsInActiveStreak ? new Thickness(2) : Thickness.Zero,
                Content = contentGrid
            };

            var wrapper = new Grid
            {
                BindingContext = item,
                HeightRequest = 44,
                Padding = 0
            };

            wrapper.Add(innerBorder);

            if (item.IsInActiveStreak)
            {
                haloImage = new Image
                {
                    Source = "streak_day_halo.png",
                    Aspect = Aspect.Fill,
                    InputTransparent = true,
                    Opacity = 0.92
                };
                wrapper.Add(haloImage);
            }

            if (item.Status != DayStatus.Future && item.Status != DayStatus.BeforeAppStart)
            {
                var tap = new TapGestureRecognizer();
                tap.Tapped += OnCalendarDayTapped;
                wrapper.GestureRecognizers.Add(tap);
            }

            return wrapper;
        }

        private void StartCalendarAnimations()
        {
            if (_animatedStreakTile is not null)
            {
                var tile = _animatedStreakTile;
                var tilePulse = new Animation();
                tilePulse.Add(0.0, 0.5, new Animation(v => tile.Scale = v, 1.0, 1.05, Easing.SinInOut));
                tilePulse.Add(0.5, 1.0, new Animation(v => tile.Scale = v, 1.05, 1.0, Easing.SinInOut));
                tilePulse.Commit(tile, StreakPulseAnimationName, 16, 1700, repeat: () => true);
            }

            if (_animatedHaloImage is not null)
            {
                var halo = _animatedHaloImage;
                var haloWave = new Animation();
                haloWave.Add(0.0, 0.5, new Animation(v => halo.Opacity = v, 0.65, 1.0, Easing.SinInOut));
                haloWave.Add(0.5, 1.0, new Animation(v => halo.Opacity = v, 1.0, 0.65, Easing.SinInOut));
                haloWave.Add(0.0, 0.5, new Animation(v => halo.Scale = v, 0.98, 1.05, Easing.SinInOut));
                haloWave.Add(0.5, 1.0, new Animation(v => halo.Scale = v, 1.05, 0.98, Easing.SinInOut));
                haloWave.Commit(halo, StreakHaloWaveAnimationName, 16, 1400, repeat: () => true);
            }
        }

        private void StopCalendarAnimations()
        {
            if (_animatedStreakTile is not null)
            {
                _animatedStreakTile.AbortAnimation(StreakPulseAnimationName);
                _animatedStreakTile.Scale = 1.0;
                _animatedStreakTile = null;
            }

            if (_animatedHaloImage is not null)
            {
                _animatedHaloImage.AbortAnimation(StreakHaloWaveAnimationName);
                _animatedHaloImage.Opacity = 0.92;
                _animatedHaloImage.Scale = 1.0;
                _animatedHaloImage = null;
            }
        }

        private void UpdateHeaderFireAnimation()
        {
            StopHeaderFireAnimation();

            if (!_viewModel.HasActiveStreak)
                return;

            var fire = StreakFireImage;
            var flicker = new Animation();
            flicker.Add(0.00, 0.25, new Animation(v => fire.ScaleY = v, 1.00, 1.09, Easing.SinInOut));
            flicker.Add(0.25, 0.55, new Animation(v => fire.ScaleY = v, 1.09, 0.96, Easing.SinInOut));
            flicker.Add(0.55, 0.80, new Animation(v => fire.ScaleY = v, 0.96, 1.06, Easing.SinInOut));
            flicker.Add(0.80, 1.00, new Animation(v => fire.ScaleY = v, 1.06, 1.00, Easing.SinInOut));

            flicker.Add(0.00, 0.30, new Animation(v => fire.ScaleX = v, 1.00, 0.95, Easing.SinInOut));
            flicker.Add(0.30, 0.65, new Animation(v => fire.ScaleX = v, 0.95, 1.04, Easing.SinInOut));
            flicker.Add(0.65, 1.00, new Animation(v => fire.ScaleX = v, 1.04, 1.00, Easing.SinInOut));

            flicker.Add(0.00, 0.33, new Animation(v => fire.Rotation = v, 0.0, -4.5, Easing.SinInOut));
            flicker.Add(0.33, 0.68, new Animation(v => fire.Rotation = v, -4.5, 4.5, Easing.SinInOut));
            flicker.Add(0.68, 1.00, new Animation(v => fire.Rotation = v, 4.5, 0.0, Easing.SinInOut));

            flicker.Add(0.00, 0.50, new Animation(v => fire.TranslationY = v, 0.0, -2.0, Easing.SinInOut));
            flicker.Add(0.50, 1.00, new Animation(v => fire.TranslationY = v, -2.0, 0.0, Easing.SinInOut));

            flicker.Commit(fire, HeaderFireAnimationName, 16, 1600, repeat: () => true);
        }

        private void StopHeaderFireAnimation()
        {
            StreakFireImage.AbortAnimation(HeaderFireAnimationName);
            StreakFireImage.ScaleX = 1.0;
            StreakFireImage.ScaleY = 1.0;
            StreakFireImage.Rotation = 0.0;
            StreakFireImage.TranslationY = 0.0;
        }

        private void StopAllAnimations()
        {
            StopCalendarAnimations();
            StopHeaderFireAnimation();
        }

        private async void OnPreviousMonthClicked(object? sender, EventArgs e)
        {
            await _viewModel.PreviousMonthCommand.ExecuteAsync(null);
            RenderCalendarGrid();
        }

        private async void OnNextMonthClicked(object? sender, EventArgs e)
        {
            await _viewModel.NextMonthCommand.ExecuteAsync(null);
            RenderCalendarGrid();
        }

        private async void OnGoToTodayClicked(object? sender, EventArgs e)
        {
            await _viewModel.GoToTodayCommand.ExecuteAsync(null);
        }

        private async void OnCalendarDayTapped(object? sender, TappedEventArgs e)
        {
            if (sender is BindableObject { BindingContext: CalendarDayItem day })
            {
                await _viewModel.SelectCalendarDayCommand.ExecuteAsync(day);
            }
        }

        private async void OnWaterPresetTapped(object? sender, TappedEventArgs e)
        {
            if (sender is BindableObject { BindingContext: WaterPreset preset })
            {
                await _viewModel.AddWaterPresetCommand.ExecuteAsync(preset);
            }
        }

        private async void OnAddFoodToSectionClicked(object? sender, EventArgs e)
        {
            if (sender is BindableObject { BindingContext: MealSectionGroup group })
            {
                await _viewModel.OpenAddFoodForSectionCommand.ExecuteAsync(group);
            }
        }

        private async void OnToggleSkipMealClicked(object? sender, EventArgs e)
        {
            if (sender is BindableObject { BindingContext: MealSectionGroup group })
            {
                await _viewModel.ToggleSkippedMealCommand.ExecuteAsync(group);
            }
        }

        private async void OnAddSectionClicked(object? sender, EventArgs e)
        {
            var loc = LocalizationService.Instance;
            var result = await DisplayPromptAsync(
                loc["Meal_AddSection"],
                loc["Meal_SectionNamePrompt"],
                accept: loc["Common_Add"],
                cancel: loc["Common_Cancel"]);

            if (result is null)
                return;

            await _viewModel.AddMealSectionCommand.ExecuteAsync(result);
        }

        private async void OnRenameSectionClicked(object? sender, EventArgs e)
        {
            if (sender is not BindableObject { BindingContext: MealSectionGroup group })
                return;

            var loc = LocalizationService.Instance;
            var newName = await DisplayPromptAsync(
                loc["Common_Edit"],
                loc["Meal_SectionNamePrompt"],
                accept: loc["Common_Save"],
                cancel: loc["Common_Cancel"],
                initialValue: group.DisplayTitle);

            if (string.IsNullOrWhiteSpace(newName))
                return;

            await _viewModel.RenameMealSectionCommand.ExecuteAsync((group.Section, newName));
        }

        private async void OnDeleteSectionClicked(object? sender, EventArgs e)
        {
            if (sender is BindableObject { BindingContext: MealSectionGroup group })
            {
                await _viewModel.DeleteMealSectionCommand.ExecuteAsync(group.Section);
            }
        }

        private async void OnDeleteMealEntryClicked(object? sender, EventArgs e)
        {
            if (sender is BindableObject { BindingContext: MealEntryDisplay item })
            {
                await _viewModel.DeleteMealEntryCommand.ExecuteAsync(item);
            }
        }
    }
}