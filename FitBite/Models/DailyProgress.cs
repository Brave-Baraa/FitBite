using SQLite;
using System;

namespace FitBite.Models
{
    public class DailyProgress
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public DateTime Date { get; set; }

        public double ConsumedWaterLiters { get; set; }

        public int StatusColor { get; set; }
    }
}