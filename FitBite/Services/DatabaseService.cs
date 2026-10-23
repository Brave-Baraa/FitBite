using SQLite;
using FitBite.Models;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace FitBite.Services
{
    public class DatabaseService
    {
        private SQLiteAsyncConnection _db;

        public async Task InitAsync()
        {
            if (_db != null)
                return;

            var databasePath = Path.Combine(FileSystem.AppDataDirectory, "FitBiteLocal.db");
            _db = new SQLiteAsyncConnection(databasePath);

            await _db.CreateTableAsync<FoodItem>();
            await _db.CreateTableAsync<MealEntry>();
            await _db.CreateTableAsync<UserSettings>();
            await _db.CreateTableAsync<DailyProgress>();

            await SeedInitialDataFromJsonAsync();
        }

        private async Task SeedInitialDataFromJsonAsync()
        {
            var count = await _db.Table<FoodItem>().CountAsync();
            if (count == 0)
            {
                try
                {
                    using var stream = await FileSystem.OpenAppPackageFileAsync("initial_foods.json");
                    using var reader = new StreamReader(stream);
                    var json = await reader.ReadToEndAsync();

                    var foods = JsonSerializer.Deserialize<List<FoodItem>>(json);
                    if (foods != null && foods.Count > 0)
                    {
                        await _db.InsertAllAsync(foods);
                    }
                }
                catch
                {
                }
            }
        }
    }
}