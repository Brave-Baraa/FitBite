using SQLite;

namespace FitBite.Models
{
    public class CustomMealSection
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Icon { get; set; } = "🍽️";
        public int SortOrder { get; set; }
    }
}