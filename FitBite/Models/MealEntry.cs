using System;
using SQLite;

namespace FitBite.Models
{
    public class MealEntry
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        [Indexed]
        public string DateKey { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        [Indexed]
        public string MealType { get; set; } = string.Empty;
        public int FoodItemId { get; set; }
        public string FoodNameAr { get; set; } = string.Empty;
        public string FoodNameEn { get; set; } = string.Empty;
        public double ConsumedGrams { get; set; }
        public double TotalCalories { get; set; }
        public double TotalProtein { get; set; }
        public double TotalCarbs { get; set; }
        public double TotalFats { get; set; }
    }
}