using FitBite.Services;

namespace FitBite.Helpers
{
    public sealed class WaterPreset
    {
        public string LabelKey { get; }
        public string VolumeText { get; }
        public double Liters { get; }
        public string ImageName { get; }

        public string DisplayLabel => LocalizationService.Instance[LabelKey];

        public WaterPreset(string labelKey, string volumeText, double liters, string imageName)
        {
            LabelKey = labelKey;
            VolumeText = volumeText;
            Liters = liters;
            ImageName = imageName;
        }

        public static IReadOnlyList<WaterPreset> DefaultPresets { get; } =
        [
            new("Water_SmallCup", "200 ml", 0.20, "water_cup_small.png"),
            new("Water_MediumCup", "250 ml", 0.25, "water_cup_medium.png"),
            new("Water_LargeCup", "350 ml", 0.35, "water_cup_large.png"),
            new("Water_SmallBottle", "500 ml", 0.50, "water_bottle_small.png"),
            new("Water_RegularBottle", "1 L", 1.00, "water_bottle_regular.png"),
            new("Water_LargeBottle", "1.5 L", 1.50, "water_bottle_large.png")
        ];
    }
}