using SQLite;
using System;

namespace FitBite.Models
{
    public class MealEntry
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public string MealType { get; set; }
        public string FoodName { get; set; }
        public double ConsumedGrams { get; set; }
        public double TotalCalories { get; set; }
        public double TotalProtein { get; set; }
        public double TotalCarbs { get; set; }
        public double TotalFats { get; set; }
    }
}