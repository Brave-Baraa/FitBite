using SQLite;

namespace FitBite.Models
{
    public class FoodItem
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public double Calories { get; set; }
        public double Protein { get; set; }
        public double Carbs { get; set; }
        public double Fats { get; set; }
        public string ServingUnit { get; set; } = "g";
        public double DefaultServingSize { get; set; } = 100;
        public bool IsCustomMeal { get; set; }
    }
}