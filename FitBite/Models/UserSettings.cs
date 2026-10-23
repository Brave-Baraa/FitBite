using SQLite;

namespace FitBite.Models
{
    public class UserSettings
    {
        [PrimaryKey]
        public int Id { get; set; }
        public string UserName { get; set; }
        public string ProfileImagePath { get; set; } 
        public double TargetCalories { get; set; }
        public double TargetProtein { get; set; }
        public double TargetCarbs { get; set; }
        public double TargetFats { get; set; }
        public double TargetWaterLiters { get; set; }
        public int EvaluationMode { get; set; }
    }
}