using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using FitBite.Helpers;
using FitBite.Models;
using SQLite;

namespace FitBite.Services
{
    public sealed class DatabaseService
    {
        private const SQLiteOpenFlags Flags =
            SQLiteOpenFlags.ReadWrite |
            SQLiteOpenFlags.Create |
            SQLiteOpenFlags.SharedCache;

        public const double CalorieOverflowTolerance = 250.0;
        public const double GracePeriodHours = 48.0;
        public const int MaxWarningDismissals = 5;
        private const string FoodsSeedVersionPreferenceKey = "fitbite_foods_seed_version";
        private const int CurrentFoodsSeedVersion = 1;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private static readonly string[] RequiredDefaultMealKeys =
        [
            "Meal_Breakfast",
            "Meal_Lunch",
            "Meal_Dinner"
        ];

        private static readonly HashSet<string> DefaultSectionKeys = new(RequiredDefaultMealKeys, StringComparer.Ordinal);

        private readonly SemaphoreSlim _initLock = new(1, 1);
        private SQLiteAsyncConnection? _db;

        private sealed class MealSummaryRow
        {
            public string DateKey { get; set; } = string.Empty;
            public string MealType { get; set; } = string.Empty;
            public double TotalCalories { get; set; }
        }

        public static string FormatDateKey(DateTime date) =>
            date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public static bool TryParseDateKey(string? dateKey, out DateTime date) =>
            DateTime.TryParseExact(dateKey, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

        public static bool IsDefaultSectionKey(string name) => DefaultSectionKeys.Contains(name);

        public static HashSet<string> ParseSkippedMeals(string? csv)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(csv))
                return set;

            foreach (var part in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                set.Add(part);
            }

            return set;
        }

        public static bool CanEditDate(DateTime date, DateTime firstUseDate)
        {
            var target = date.Date;
            var today = DateTime.Today;

            if (target > today || target < firstUseDate.Date)
                return false;

            if (target == today)
                return true;

            var hoursSinceDayEnded = (DateTime.Now - target.AddDays(1)).TotalHours;
            return hoursSinceDayEnded <= GracePeriodHours;
        }

        public async Task InitAsync()
        {
            if (_db is not null)
                return;

            await _initLock.WaitAsync();
            try
            {
                if (_db is not null)
                    return;

                var databasePath = Path.Combine(FileSystem.AppDataDirectory, "FitBiteLocal.db");
                var connection = new SQLiteAsyncConnection(databasePath, Flags);

                await connection.CreateTableAsync<FoodItem>();
                await connection.CreateTableAsync<MealEntry>();
                await connection.CreateTableAsync<UserSettings>();
                await connection.CreateTableAsync<DailyProgress>();
                await connection.CreateTableAsync<CustomMealSection>();

                await SeedUserSettingsAsync(connection);
                await SeedDefaultMealSectionsAsync(connection);
                await SeedInitialFoodsFromJsonAsync(connection);

                _db = connection;
            }
            finally
            {
                _initLock.Release();
            }
        }

        private async Task<SQLiteAsyncConnection> GetDbAsync()
        {
            if (_db is null)
                await InitAsync();

            return _db!;
        }

        private static async Task SeedUserSettingsAsync(SQLiteAsyncConnection db)
        {
            var todayKey = FormatDateKey(DateTime.Today);
            var existing = await db.FindAsync<UserSettings>(1);
            if (existing is null)
            {
                await db.InsertAsync(new UserSettings
                {
                    Id = 1,
                    FirstUseDateKey = todayKey
                });
                return;
            }

            if (string.IsNullOrWhiteSpace(existing.FirstUseDateKey))
            {
                existing.FirstUseDateKey = todayKey;
                await db.UpdateAsync(existing);
            }
        }

        private static async Task SeedDefaultMealSectionsAsync(SQLiteAsyncConnection db)
        {
            var count = await db.Table<CustomMealSection>().CountAsync();
            if (count > 0)
                return;

            var defaults = new List<CustomMealSection>(3)
            {
                new() { Name = "Meal_Breakfast", Icon = "🍳", SortOrder = 1 },
                new() { Name = "Meal_Lunch", Icon = "🍽️", SortOrder = 2 },
                new() { Name = "Meal_Dinner", Icon = "🥗", SortOrder = 3 }
            };

            await db.InsertAllAsync(defaults);
        }

        private static async Task SeedInitialFoodsFromJsonAsync(SQLiteAsyncConnection db)
        {
            var savedVersion = Preferences.Default.Get(FoodsSeedVersionPreferenceKey, 0);
            var existingBuiltInCount = await db.Table<FoodItem>()
                .Where(f => !f.IsCustomMeal)
                .CountAsync();

            if (savedVersion >= CurrentFoodsSeedVersion && existingBuiltInCount > 0)
                return;

            try
            {
                using var stream = await FileSystem.OpenAppPackageFileAsync("initial_foods.json");
                using var reader = new StreamReader(stream);
                var json = await reader.ReadToEndAsync();

                var incomingFoods = JsonSerializer.Deserialize<List<FoodItem>>(json, JsonOptions);
                if (incomingFoods is null || incomingFoods.Count == 0)
                    return;

                var existingBuiltIn = await db.Table<FoodItem>()
                    .Where(f => !f.IsCustomMeal)
                    .ToListAsync();

                var existingByEn = new Dictionary<string, FoodItem>(StringComparer.OrdinalIgnoreCase);
                var existingByAr = new Dictionary<string, FoodItem>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in existingBuiltIn)
                {
                    if (!string.IsNullOrWhiteSpace(item.NameEn))
                        existingByEn.TryAdd(item.NameEn.Trim(), item);

                    if (!string.IsNullOrWhiteSpace(item.NameAr))
                        existingByAr.TryAdd(item.NameAr.Trim(), item);
                }

                var matchedIds = new HashSet<int>();

                await db.RunInTransactionAsync(conn =>
                {
                    foreach (var incoming in incomingFoods)
                    {
                        var nameEn = incoming.NameEn?.Trim() ?? string.Empty;
                        var nameAr = incoming.NameAr?.Trim() ?? string.Empty;
                        var servingSize = incoming.DefaultServingSize > 0 ? incoming.DefaultServingSize : 100;
                        var servingUnit = string.IsNullOrWhiteSpace(incoming.ServingUnit) ? "g" : incoming.ServingUnit.Trim();

                        FoodItem? match = null;
                        if (!string.IsNullOrWhiteSpace(nameEn) && existingByEn.TryGetValue(nameEn, out var enMatch))
                            match = enMatch;
                        else if (!string.IsNullOrWhiteSpace(nameAr) && existingByAr.TryGetValue(nameAr, out var arMatch))
                            match = arMatch;

                        if (match is not null)
                        {
                            match.NameAr = nameAr;
                            match.NameEn = nameEn;
                            match.Calories = incoming.Calories;
                            match.Protein = incoming.Protein;
                            match.Carbs = incoming.Carbs;
                            match.Fats = incoming.Fats;
                            match.DefaultServingSize = servingSize;
                            match.ServingUnit = servingUnit;
                            match.IsCustomMeal = false;
                            conn.Update(match);
                            matchedIds.Add(match.Id);
                        }
                        else
                        {
                            incoming.NameAr = nameAr;
                            incoming.NameEn = nameEn;
                            incoming.DefaultServingSize = servingSize;
                            incoming.ServingUnit = servingUnit;
                            incoming.IsCustomMeal = false;
                            conn.Insert(incoming);
                        }
                    }

                    foreach (var oldItem in existingBuiltIn)
                    {
                        if (!matchedIds.Contains(oldItem.Id))
                        {
                            conn.Delete(oldItem);
                        }
                    }
                });

                Preferences.Default.Set(FoodsSeedVersionPreferenceKey, CurrentFoodsSeedVersion);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[FitBite] SeedInitialFoodsFromJsonAsync failed: {ex.Message}");
            }
        }

        public async Task<UserSettings> GetSettingsAsync()
        {
            var db = await GetDbAsync();
            var settings = await db.FindAsync<UserSettings>(1);
            if (settings is not null)
            {
                if (string.IsNullOrWhiteSpace(settings.FirstUseDateKey))
                {
                    settings.FirstUseDateKey = FormatDateKey(DateTime.Today);
                    await db.UpdateAsync(settings);
                }
                return settings;
            }

            settings = new UserSettings
            {
                Id = 1,
                FirstUseDateKey = FormatDateKey(DateTime.Today)
            };
            await db.InsertAsync(settings);
            return settings;
        }

        public async Task SaveSettingsAsync(UserSettings settings)
        {
            var db = await GetDbAsync();
            settings.Id = 1;
            if (string.IsNullOrWhiteSpace(settings.FirstUseDateKey))
                settings.FirstUseDateKey = FormatDateKey(DateTime.Today);

            await db.InsertOrReplaceAsync(settings);

            var todayKey = FormatDateKey(DateTime.Today);
            var today = await db.Table<DailyProgress>()
                .Where(p => p.DateKey == todayKey)
                .FirstOrDefaultAsync();

            if (today is not null)
            {
                today.TargetCaloriesSnapshot = settings.TargetCalories;
                today.TargetProteinSnapshot = settings.TargetProtein;
                today.TargetCarbsSnapshot = settings.TargetCarbs;
                today.TargetFatsSnapshot = settings.TargetFats;
                today.TargetWaterLitersSnapshot = settings.TargetWaterLiters;
                await db.UpdateAsync(today);
            }
        }

        public async Task<DateTime> GetFirstUseDateAsync()
        {
            var settings = await GetSettingsAsync();
            return TryParseDateKey(settings.FirstUseDateKey, out var parsed)
                ? parsed.Date
                : DateTime.Today;
        }

        public async Task<bool> IsDateEditableAsync(DateTime date)
        {
            var firstUse = await GetFirstUseDateAsync();
            return CanEditDate(date, firstUse);
        }

        public async Task<DailyProgress> GetOrCreateDailyProgressAsync(DateTime date)
        {
            var db = await GetDbAsync();
            var dateKey = FormatDateKey(date);

            var progress = await db.Table<DailyProgress>()
                .Where(p => p.DateKey == dateKey)
                .FirstOrDefaultAsync();

            if (progress is not null)
                return progress;

            var settings = await GetSettingsAsync();
            progress = new DailyProgress
            {
                DateKey = dateKey,
                ConsumedWaterLiters = 0,
                TargetCaloriesSnapshot = settings.TargetCalories,
                TargetProteinSnapshot = settings.TargetProtein,
                TargetCarbsSnapshot = settings.TargetCarbs,
                TargetFatsSnapshot = settings.TargetFats,
                TargetWaterLitersSnapshot = settings.TargetWaterLiters,
                StatusCode = 0
            };

            try
            {
                await db.InsertAsync(progress);
                return progress;
            }
            catch (SQLiteException)
            {
                return await db.Table<DailyProgress>()
                    .Where(p => p.DateKey == dateKey)
                    .FirstAsync();
            }
        }

        public async Task<DailyProgress> AddWaterAsync(DateTime date, double litersDelta)
        {
            var db = await GetDbAsync();
            var progress = await GetOrCreateDailyProgressAsync(date);

            var updated = Math.Round(progress.ConsumedWaterLiters + litersDelta, 3);
            progress.ConsumedWaterLiters = Math.Max(0, updated);

            await db.UpdateAsync(progress);
            return progress;
        }

        public async Task<DailyProgress> ResetWaterAsync(DateTime date)
        {
            var db = await GetDbAsync();
            var progress = await GetOrCreateDailyProgressAsync(date);

            progress.ConsumedWaterLiters = 0;
            await db.UpdateAsync(progress);
            return progress;
        }

        public async Task<DailyProgress> ToggleSkippedMealAsync(DateTime date, string mealKey)
        {
            var db = await GetDbAsync();
            var progress = await GetOrCreateDailyProgressAsync(date);
            var skipped = ParseSkippedMeals(progress.SkippedMeals);

            if (!skipped.Add(mealKey))
            {
                skipped.Remove(mealKey);
            }

            progress.SkippedMeals = string.Join(",", skipped);
            if (date.Date < DateTime.Today)
            {
                progress.WasCorrectedLate = true;
            }

            await db.UpdateAsync(progress);
            return progress;
        }

        public async Task DismissWarningAsync(string dateKey)
        {
            if (!TryParseDateKey(dateKey, out var date))
                return;

            var db = await GetDbAsync();
            var progress = await GetOrCreateDailyProgressAsync(date);
            progress.WarningDismissCount += 1;
            await db.UpdateAsync(progress);
        }

        public async Task<MonthCalendarSummary> GetMonthCalendarSummaryAsync(int year, int month, DateTime selectedDate)
        {
            var db = await GetDbAsync();
            var settings = await GetSettingsAsync();
            var today = DateTime.Today;
            var firstUseDate = TryParseDateKey(settings.FirstUseDateKey, out var parsedFirst)
                ? parsedFirst.Date
                : today;

            var firstKey = FormatDateKey(firstUseDate);
            var todayKey = FormatDateKey(today);

            var allProgress = await db.QueryAsync<DailyProgress>(
                "SELECT * FROM DailyProgress WHERE DateKey >= ? AND DateKey <= ?",
                firstKey, todayKey);

            var progressMap = allProgress.ToDictionary(p => p.DateKey, StringComparer.Ordinal);

            var mealSummaries = await db.QueryAsync<MealSummaryRow>(
                "SELECT DateKey, MealType, SUM(TotalCalories) AS TotalCalories FROM MealEntry WHERE DateKey >= ? AND DateKey <= ? GROUP BY DateKey, MealType",
                firstKey, todayKey);

            var caloriesByDay = new Dictionary<string, double>(StringComparer.Ordinal);
            var loggedMealsByDay = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            foreach (var row in mealSummaries)
            {
                caloriesByDay[row.DateKey] = caloriesByDay.TryGetValue(row.DateKey, out var currentCal)
                    ? currentCal + row.TotalCalories
                    : row.TotalCalories;

                if (!loggedMealsByDay.TryGetValue(row.DateKey, out var mealSet))
                {
                    mealSet = new HashSet<string>(StringComparer.Ordinal);
                    loggedMealsByDay[row.DateKey] = mealSet;
                }
                mealSet.Add(row.MealType);
            }

            var statusByDate = new Dictionary<string, DayStatus>(StringComparer.Ordinal);
            var historicalMaxStreak = 0;
            var runningStreak = 0;

            for (var cursor = firstUseDate; cursor <= today; cursor = cursor.AddDays(1))
            {
                var key = FormatDateKey(cursor);
                progressMap.TryGetValue(key, out var progress);

                var targetCal = progress is not null && progress.TargetCaloriesSnapshot > 0
                    ? progress.TargetCaloriesSnapshot
                    : settings.TargetCalories;

                var consumedCal = caloriesByDay.TryGetValue(key, out var c) ? c : 0;
                loggedMealsByDay.TryGetValue(key, out var loggedMeals);
                var skippedMeals = ParseSkippedMeals(progress?.SkippedMeals);

                DayStatus status;
                if (consumedCal > targetCal + CalorieOverflowTolerance)
                {
                    status = DayStatus.Red;
                }
                else
                {
                    var allDefaultMealsCovered = true;
                    foreach (var reqKey in RequiredDefaultMealKeys)
                    {
                        var hasEntry = loggedMeals is not null && loggedMeals.Contains(reqKey);
                        var isSkipped = skippedMeals.Contains(reqKey);
                        if (!hasEntry && !isSkipped)
                        {
                            allDefaultMealsCovered = false;
                            break;
                        }
                    }

                    if (allDefaultMealsCovered)
                        status = DayStatus.Green;
                    else if (cursor == today)
                        status = DayStatus.InProgress;
                    else
                        status = DayStatus.Yellow;
                }

                statusByDate[key] = status;

                if (status == DayStatus.Green)
                {
                    runningStreak++;
                    if (runningStreak > historicalMaxStreak)
                        historicalMaxStreak = runningStreak;
                }
                else if (cursor < today || status == DayStatus.Red)
                {
                    runningStreak = 0;
                }
            }

            var activeStreakKeys = new HashSet<string>(StringComparer.Ordinal);
            string? latestStreakKey = null;

            var streakStart = today;
            if (statusByDate.TryGetValue(todayKey, out var todayStatus) && todayStatus == DayStatus.InProgress)
            {
                streakStart = today.AddDays(-1);
            }

            var chain = new List<string>();
            for (var cursor = streakStart; cursor >= firstUseDate; cursor = cursor.AddDays(-1))
            {
                var key = FormatDateKey(cursor);
                if (statusByDate.TryGetValue(key, out var st) && st == DayStatus.Green)
                {
                    chain.Add(key);
                }
                else
                {
                    break;
                }
            }

            var currentStreak = chain.Count >= 2 ? chain.Count : 0;
            if (currentStreak >= 2)
            {
                latestStreakKey = chain[0];
                foreach (var key in chain)
                    activeStreakKeys.Add(key);
            }

            var bestStreak = Math.Max(settings.BestStreak, Math.Max(historicalMaxStreak, currentStreak));
            if (bestStreak != settings.BestStreak)
            {
                settings.BestStreak = bestStreak;
                await db.UpdateAsync(settings);
            }

            var streakState = currentStreak >= 2
                ? StreakVisualState.Active
                : (bestStreak >= 2 ? StreakVisualState.Broken : StreakVisualState.None);

            string? pendingWarningKey = null;
            DateTime? pendingWarningDate = null;

            for (var offset = 1; offset <= 3; offset++)
            {
                var candidate = today.AddDays(-offset);
                if (candidate < firstUseDate)
                    break;

                if (!CanEditDate(candidate, firstUseDate))
                    continue;

                var key = FormatDateKey(candidate);
                if (statusByDate.TryGetValue(key, out var st) && st == DayStatus.Yellow)
                {
                    progressMap.TryGetValue(key, out var prog);
                    if ((prog?.WarningDismissCount ?? 0) < MaxWarningDismissals)
                    {
                        pendingWarningKey = key;
                        pendingWarningDate = candidate;
                        break;
                    }
                }
            }

            var firstOfMonth = new DateTime(year, month, 1);
            var daysInMonth = DateTime.DaysInMonth(year, month);
            var leadingEmpty = (int)firstOfMonth.DayOfWeek;
            var selectedKey = FormatDateKey(selectedDate);
            var days = new List<CalendarDayItem>(leadingEmpty + daysInMonth);

            for (var i = 0; i < leadingEmpty; i++)
            {
                days.Add(new CalendarDayItem { IsPlaceholder = true });
            }

            for (var day = 1; day <= daysInMonth; day++)
            {
                var date = new DateTime(year, month, day);
                var key = FormatDateKey(date);
                progressMap.TryGetValue(key, out var prog);

                DayStatus status;
                if (date > today)
                    status = DayStatus.Future;
                else if (date < firstUseDate)
                    status = DayStatus.BeforeAppStart;
                else
                    status = statusByDate.TryGetValue(key, out var st) ? st : DayStatus.Yellow;

                days.Add(new CalendarDayItem
                {
                    Date = date,
                    DateKey = key,
                    DayNumber = day,
                    IsPlaceholder = false,
                    IsToday = date == today,
                    IsSelected = key == selectedKey,
                    Status = status,
                    IsInActiveStreak = activeStreakKeys.Contains(key),
                    IsLatestStreakDay = key == latestStreakKey,
                    CanEdit = CanEditDate(date, firstUseDate),
                    WasCorrectedLate = prog?.WasCorrectedLate ?? false,
                    TotalCalories = Math.Round(caloriesByDay.TryGetValue(key, out var c) ? c : 0, 1),
                    TargetCalories = prog is not null && prog.TargetCaloriesSnapshot > 0
                        ? prog.TargetCaloriesSnapshot
                        : settings.TargetCalories
                });
            }

            return new MonthCalendarSummary
            {
                Days = days,
                CurrentStreak = currentStreak,
                BestStreak = bestStreak,
                StreakState = streakState,
                PendingWarningDateKey = pendingWarningKey,
                PendingWarningDate = pendingWarningDate
            };
        }

        public async Task<List<CustomMealSection>> GetMealSectionsAsync()
        {
            var db = await GetDbAsync();
            return await db.Table<CustomMealSection>()
                .OrderBy(s => s.SortOrder)
                .ThenBy(s => s.Id)
                .ToListAsync();
        }

        public async Task<CustomMealSection> AddMealSectionAsync(string? customName, string defaultSnackPrefix)
        {
            var db = await GetDbAsync();
            var existing = await GetMealSectionsAsync();

            string finalName;
            if (!string.IsNullOrWhiteSpace(customName))
            {
                finalName = customName.Trim();
            }
            else
            {
                var existingNames = new HashSet<string>(
                    existing.Select(s => s.Name),
                    StringComparer.OrdinalIgnoreCase);

                var nextNumber = 1;
                while (existingNames.Contains($"{defaultSnackPrefix} {nextNumber}"))
                {
                    nextNumber++;
                }

                finalName = $"{defaultSnackPrefix} {nextNumber}";
            }

            var nextOrder = existing.Count > 0 ? existing.Max(s => s.SortOrder) + 1 : 1;

            var section = new CustomMealSection
            {
                Name = finalName,
                Icon = "🍎",
                SortOrder = nextOrder
            };

            await db.InsertAsync(section);
            return section;
        }

        public async Task RenameMealSectionAsync(CustomMealSection section, string newName)
        {
            var trimmed = newName?.Trim();
            if (string.IsNullOrWhiteSpace(trimmed) || string.Equals(section.Name, trimmed, StringComparison.Ordinal))
                return;

            var db = await GetDbAsync();
            var oldName = section.Name;

            await db.RunInTransactionAsync(conn =>
            {
                section.Name = trimmed;
                conn.Update(section);
                conn.Execute("UPDATE MealEntry SET MealType = ? WHERE MealType = ?", trimmed, oldName);
            });
        }

        public async Task DeleteMealSectionAsync(CustomMealSection section)
        {
            if (DefaultSectionKeys.Contains(section.Name))
                return;

            var db = await GetDbAsync();
            await db.DeleteAsync(section);
        }

        public async Task<List<FoodItem>> GetAllFoodsAsync(int limit = 200)
        {
            var db = await GetDbAsync();
            return await db.QueryAsync<FoodItem>(
                "SELECT * FROM FoodItem ORDER BY IsCustomMeal DESC, NameEn ASC, NameAr ASC LIMIT ?",
                limit);
        }

        public async Task<List<FoodItem>> SearchFoodsAsync(string? query, int limit = 100)
        {
            if (string.IsNullOrWhiteSpace(query))
                return await GetAllFoodsAsync(limit);

            var db = await GetDbAsync();
            var pattern = $"%{query.Trim()}%";

            return await db.QueryAsync<FoodItem>(
                "SELECT * FROM FoodItem WHERE NameAr LIKE ? OR NameEn LIKE ? ORDER BY IsCustomMeal DESC, NameEn ASC LIMIT ?",
                pattern, pattern, limit);
        }

        public async Task<int> SaveFoodAsync(FoodItem food)
        {
            var db = await GetDbAsync();
            if (food.DefaultServingSize <= 0)
                food.DefaultServingSize = 100;

            if (food.Id > 0)
                return await db.UpdateAsync(food);

            return await db.InsertAsync(food);
        }

        public async Task<int> DeleteFoodAsync(int foodId)
        {
            var db = await GetDbAsync();
            return await db.DeleteAsync<FoodItem>(foodId);
        }

        public async Task<List<MealEntry>> GetMealsForDateAsync(DateTime date)
        {
            var db = await GetDbAsync();
            var dateKey = FormatDateKey(date);

            return await db.Table<MealEntry>()
                .Where(m => m.DateKey == dateKey)
                .OrderBy(m => m.Timestamp)
                .ToListAsync();
        }

        public async Task<MealEntry> AddFoodToMealAsync(
            DateTime date,
            string mealType,
            FoodItem food,
            double consumedGrams)
        {
            var db = await GetDbAsync();
            var progress = await GetOrCreateDailyProgressAsync(date);

            var progressDirty = false;
            var skipped = ParseSkippedMeals(progress.SkippedMeals);
            if (skipped.Remove(mealType))
            {
                progress.SkippedMeals = string.Join(",", skipped);
                progressDirty = true;
            }

            if (date.Date < DateTime.Today && !progress.WasCorrectedLate)
            {
                progress.WasCorrectedLate = true;
                progressDirty = true;
            }

            if (progressDirty)
            {
                await db.UpdateAsync(progress);
            }

            var safeGrams = Math.Max(0, consumedGrams);
            var baseServing = food.DefaultServingSize > 0 ? food.DefaultServingSize : 100.0;
            var ratio = safeGrams / baseServing;

            var entry = new MealEntry
            {
                DateKey = FormatDateKey(date),
                Timestamp = DateTime.Now,
                MealType = mealType,
                FoodItemId = food.Id,
                FoodNameAr = food.NameAr,
                FoodNameEn = food.NameEn,
                ConsumedGrams = Math.Round(safeGrams, 1),
                TotalCalories = Math.Round(food.Calories * ratio, 1),
                TotalProtein = Math.Round(food.Protein * ratio, 1),
                TotalCarbs = Math.Round(food.Carbs * ratio, 1),
                TotalFats = Math.Round(food.Fats * ratio, 1)
            };

            await db.InsertAsync(entry);
            return entry;
        }

        public async Task UpdateMealEntryGramsAsync(MealEntry entry, double newGrams)
        {
            if (newGrams <= 0 || entry.ConsumedGrams <= 0)
                return;

            var db = await GetDbAsync();
            var ratio = newGrams / entry.ConsumedGrams;

            entry.ConsumedGrams = Math.Round(newGrams, 1);
            entry.TotalCalories = Math.Round(entry.TotalCalories * ratio, 1);
            entry.TotalProtein = Math.Round(entry.TotalProtein * ratio, 1);
            entry.TotalCarbs = Math.Round(entry.TotalCarbs * ratio, 1);
            entry.TotalFats = Math.Round(entry.TotalFats * ratio, 1);

            await db.UpdateAsync(entry);
        }

        public async Task<int> DeleteMealEntryAsync(int entryId)
        {
            var db = await GetDbAsync();
            return await db.DeleteAsync<MealEntry>(entryId);
        }
    }
}