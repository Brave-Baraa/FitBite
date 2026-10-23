using SQLite;

namespace FitBite.Models
{
    public class FoodItem
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string NameAr { get; set; } 
        public string NameEn { get; set; } 
        public double Calories { get; set; }
        public double Protein { get; set; }
        public double Carbs { get; set; }
        public double Fats { get; set; }
        public bool IsCustomMeal { get; set; }
    }
}