using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using PersonalWorkstation.Models;
using PersonalWorkstation.Services;

namespace PersonalWorkstation.ViewModels;

/// <summary>M6：健身计划 + 饮食计划。</summary>
public sealed partial class MainViewModel
{
    private bool _m6Ready;
    private string _planWeekday = "1", _planTitle = "", _planExercises = "";
    private string _bodyDate = "", _bodyWeight = "", _bodyFat = "", _bodyWaist = "";
    private string _goalWeight = "", _goalWeekly = "3";
    private string _foodName = "", _foodUnit = "100克", _foodKcal = "", _foodProtein = "", _foodCarb = "", _foodFat = "";
    private string _dietDate = "", _dietMeal = "breakfast", _dietFoodId = "", _dietAmount = "1";
    private string _dietTargetKcal = "2000", _dietTargetProtein = "120", _dietTargetCarb = "230", _dietTargetFat = "65", _dietTargetWater = "2000";

    private void InitM6() { _m6Ready = true; RefreshM6(); }

    public void RefreshM6()
    {
        Reload(Data.Fitness.Plan, FitnessPlans);
        Reload(Data.Fitness.Sessions, FitnessSessions);
        Reload(Data.Fitness.Body, BodyRecords);
        Reload(Data.Diet.Foods, Foods);
        RaiseFitnessStats();
        RaiseDietStats();
    }

    // ── 健身 ──────────────────────────────────────────────────────────
    public ObservableCollection<FitnessDayPlan> FitnessPlans { get; } = new();
    public ObservableCollection<FitnessSession> FitnessSessions { get; } = new();
    public ObservableCollection<BodyRecord> BodyRecords { get; } = new();

    public string PlanWeekday { get => _planWeekday; set => Set(ref _planWeekday, value); }
    public string PlanTitle { get => _planTitle; set => Set(ref _planTitle, value); }
    public string PlanExercises { get => _planExercises; set => Set(ref _planExercises, value); }
    public string BodyDate { get => _bodyDate; set => Set(ref _bodyDate, value); }
    public string BodyWeight { get => _bodyWeight; set => Set(ref _bodyWeight, value); }
    public string BodyFat { get => _bodyFat; set => Set(ref _bodyFat, value); }
    public string BodyWaist { get => _bodyWaist; set => Set(ref _bodyWaist, value); }
    public string GoalWeight { get => _goalWeight; set => Set(ref _goalWeight, value); }
    public string GoalWeekly { get => _goalWeekly; set => Set(ref _goalWeekly, value); }

    public int WeekSessionCount
    {
        get
        {
            var weekStart = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
            return Data.Fitness.Sessions.Count(s => DateTime.TryParse(s.Date, out var d) && d >= weekStart);
        }
    }
    public int WeeklyGoal => int.TryParse(GoalWeekly, out var g) ? g : Data.Fitness.Goals.WeeklySessions;
    public string WeekGoalText => $"本周 {WeekSessionCount}/{WeeklyGoal} 次";
    public string WeightCompare
    {
        get
        {
            var sorted = Data.Fitness.Body.Where(b => b.Weight > 0).OrderByDescending(b => b.Date).ToList();
            if (sorted.Count == 0) return "暂无体重记录";
            var latest = sorted[0];
            var d7 = sorted.FirstOrDefault(b => (DateTime.Parse(latest.Date) - DateTime.Parse(b.Date)).Days >= 7);
            var d30 = sorted.FirstOrDefault(b => (DateTime.Parse(latest.Date) - DateTime.Parse(b.Date)).Days >= 30);
            var parts = new List<string> { $"最新 {latest.Weight:0.#}kg" };
            if (d7 is not null) parts.Add($"7天前 {d7.Weight:0.#}kg（{(latest.Weight - d7.Weight):+#;-#;0}kg）");
            if (d30 is not null) parts.Add($"30天前 {d30.Weight:0.#}kg（{(latest.Weight - d30.Weight):+#;-#;0}kg）");
            return string.Join("　·　", parts);
        }
    }

    private void RaiseFitnessStats()
    {
        Raise(nameof(WeekSessionCount)); Raise(nameof(WeekGoalText)); Raise(nameof(WeightCompare));
    }

    public RelayCommand AddPlanCommand => new(() =>
    {
        if (!int.TryParse(PlanWeekday, out var wd) || wd < 1 || wd > 7) return;
        var exercises = PlanExercises.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line =>
            {
                var parts = line.Split('|');
                return new FitnessExercise
                {
                    Name = parts[0].Trim(),
                    Sets = parts.Length > 1 && int.TryParse(parts[1], out var s) ? s : 3,
                    Reps = parts.Length > 2 ? parts[2].Trim() : "10",
                };
            }).ToList();
        Data.Fitness.Plan.Add(new FitnessDayPlan
        {
            Id = Helper.NewId(), Weekday = wd, Title = PlanTitle.Trim(), Exercises = exercises,
        });
        PlanTitle = PlanExercises = "";
        MarkDirty(); RefreshM6();
    });

    public RelayCommand DeletePlanCommand => new(parameter =>
    {
        if (parameter is not FitnessDayPlan p) return;
        Data.Fitness.Plan.Remove(p);
        MarkDirty(); RefreshM6();
    });

    public RelayCommand CopyPlanCommand => new(parameter =>
    {
        if (parameter is not FitnessDayPlan src) return;
        var targetWd = new[] { 1, 2, 3, 4, 5, 6, 7 }.FirstOrDefault(d => !Data.Fitness.Plan.Any(p => p.Weekday == d && p.Id != src.Id), src.Weekday % 7 + 1);
        if (targetWd < 1 || targetWd > 7) targetWd = src.Weekday % 7 + 1;
        Data.Fitness.Plan.Add(new FitnessDayPlan
        {
            Id = Helper.NewId(), Weekday = targetWd, Title = src.Title,
            Exercises = src.Exercises.Select(e => new FitnessExercise
            {
                Name = e.Name, Sets = e.Sets, Reps = e.Reps, Weight = e.Weight, Note = e.Note,
            }).ToList(),
        });
        MarkDirty(); RefreshM6();
        MessageBox.Show($"已把「{src.Title}」复制到周{targetWd}。", "复制计划", MessageBoxButton.OK, MessageBoxImage.Information);
    });

    public RelayCommand AddBodyCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(BodyDate) || !double.TryParse(BodyWeight, out var w)) return;
        Data.Fitness.Body.Add(new BodyRecord
        {
            Id = Helper.NewId(), Date = BodyDate, Weight = w,
            BodyFat = double.TryParse(BodyFat, out var bf) ? bf : 0,
            Waist = double.TryParse(BodyWaist, out var wa) ? wa : 0,
        });
        BodyDate = BodyWeight = BodyFat = BodyWaist = "";
        MarkDirty(); RefreshM6();
    });

    public RelayCommand DeleteBodyCommand => new(parameter =>
    {
        if (parameter is not BodyRecord b) return;
        Data.Fitness.Body.Remove(b);
        MarkDirty(); RefreshM6();
    });

    public RelayCommand SaveGoalsCommand => new(() =>
    {
        if (double.TryParse(GoalWeight, out var w)) Data.Fitness.Goals.TargetWeight = w;
        if (int.TryParse(GoalWeekly, out var g)) Data.Fitness.Goals.WeeklySessions = g;
        MarkDirty(); RefreshM6();
    });

    public RelayCommand AddSessionCommand => new(() =>
    {
        var weekday = (int)DateTime.Today.DayOfWeek is 0 ? 7 : (int)DateTime.Today.DayOfWeek;
        var plan = Data.Fitness.Plan.FirstOrDefault(p => p.Weekday == weekday);
        Data.Fitness.Sessions.Add(new FitnessSession
        {
            Id = Helper.NewId(), Date = Helper.Today(), Title = plan?.Title ?? "临时训练",
            Logs = plan?.Exercises.Select(e => new FitnessSetLog
            {
                Exercise = e.Name, Sets = e.Sets, Reps = e.Reps, Weight = e.Weight,
            }).ToList() ?? new List<FitnessSetLog>(),
        });
        MarkDirty(); RefreshM6();
        MessageBox.Show("已按今天的计划打卡，可在训练记录里补充实际重量。", "打卡", MessageBoxButton.OK, MessageBoxImage.Information);
    });

    public RelayCommand DeleteSessionCommand => new(parameter =>
    {
        if (parameter is not FitnessSession s) return;
        Data.Fitness.Sessions.Remove(s);
        MarkDirty(); RefreshM6();
    });

    // ── 饮食 ──────────────────────────────────────────────────────────
    public ObservableCollection<FoodItem> Foods { get; } = new();
    public string FoodName { get => _foodName; set => Set(ref _foodName, value); }
    public string FoodUnit { get => _foodUnit; set => Set(ref _foodUnit, value); }
    public string FoodKcal { get => _foodKcal; set => Set(ref _foodKcal, value); }
    public string FoodProtein { get => _foodProtein; set => Set(ref _foodProtein, value); }
    public string FoodCarb { get => _foodCarb; set => Set(ref _foodCarb, value); }
    public string FoodFat { get => _foodFat; set => Set(ref _foodFat, value); }
    public string DietDate { get => _dietDate; set => Set(ref _dietDate, value); }
    public string DietMeal { get => _dietMeal; set => Set(ref _dietMeal, value); }
    public string DietFoodId { get => _dietFoodId; set => Set(ref _dietFoodId, value); }
    public string DietAmount { get => _dietAmount; set => Set(ref _dietAmount, value); }
    public string DietTargetKcal { get => _dietTargetKcal; set => Set(ref _dietTargetKcal, value); }
    public string DietTargetProtein { get => _dietTargetProtein; set => Set(ref _dietTargetProtein, value); }
    public string DietTargetCarb { get => _dietTargetCarb; set => Set(ref _dietTargetCarb, value); }
    public string DietTargetFat { get => _dietTargetFat; set => Set(ref _dietTargetFat, value); }
    public string DietTargetWater { get => _dietTargetWater; set => Set(ref _dietTargetWater, value); }

    public IReadOnlyList<KeyValuePair<string, string>> Meals { get; } = new[]
    {
        new KeyValuePair<string, string>("早餐", "breakfast"),
        new KeyValuePair<string, string>("午餐", "lunch"),
        new KeyValuePair<string, string>("晚餐", "dinner"),
        new KeyValuePair<string, string>("加餐", "snack"),
    };

    private DietDay CurrentDietDay(string? date = null)
    {
        var key = string.IsNullOrEmpty(date) ? (string.IsNullOrEmpty(DietDate) ? Helper.Today() : DietDate) : date;
        if (!Data.Diet.Days.TryGetValue(key, out var day)) { day = new DietDay(); Data.Diet.Days[key] = day; }
        return day;
    }

    public double TodayKcal => CurrentDietDay().Meals.Values.SelectMany(m => m).Sum(e => e.Kcal);
    public double TodayProtein => CurrentDietDay().Meals.Values.SelectMany(m => m).Sum(e => e.Protein);
    public double TodayCarb => CurrentDietDay().Meals.Values.SelectMany(m => m).Sum(e => e.Carb);
    public double TodayFat => CurrentDietDay().Meals.Values.SelectMany(m => m).Sum(e => e.Fat);
    public int TodayWater => CurrentDietDay().Water;
    public int KcalPercent => Data.Diet.Targets.Kcal <= 0 ? 0 : Math.Min(100, (int)Math.Round(TodayKcal * 100 / Data.Diet.Targets.Kcal));
    public int ProteinPercent => Data.Diet.Targets.Protein <= 0 ? 0 : Math.Min(100, (int)Math.Round(TodayProtein * 100 / Data.Diet.Targets.Protein));
    public int WaterPercent => Data.Diet.Targets.Water <= 0 ? 0 : Math.Min(100, (int)Math.Round(TodayWater * 100.0 / Data.Diet.Targets.Water));
    public string DietStatText => $"热量 {TodayKcal:0}/{Data.Diet.Targets.Kcal:0} · 蛋白 {TodayProtein:0}/{Data.Diet.Targets.Protein:0}g · 饮水 {TodayWater}ml";

    public sealed class DietTrendVm
    {
        public string Label { get; init; } = "";
        public double Kcal { get; init; }
        public int Percent { get; init; }
    }

    public ObservableCollection<DietTrendVm> DietTrends { get; } = new();

    private void RebuildDietTrends()
    {
        DietTrends.Clear();
        for (var i = 13; i >= 0; i--)
        {
            var key = Helper.Date(DateTime.Today.AddDays(-i));
            var kcal = Data.Diet.Days.TryGetValue(key, out var day)
                ? day.Meals.Values.SelectMany(m => m).Sum(e => e.Kcal) : 0;
            var target = Data.Diet.Targets.Kcal <= 0 ? 2000 : Data.Diet.Targets.Kcal;
            DietTrends.Add(new DietTrendVm
            {
                Label = DateTime.Today.AddDays(-i).ToString("M/d"),
                Kcal = kcal,
                Percent = Math.Min(100, (int)Math.Round(kcal * 100 / target)),
            });
        }
    }

    private void RaiseDietStats()
    {
        Raise(nameof(TodayKcal)); Raise(nameof(TodayProtein)); Raise(nameof(TodayCarb)); Raise(nameof(TodayFat));
        Raise(nameof(TodayWater)); Raise(nameof(KcalPercent)); Raise(nameof(ProteinPercent)); Raise(nameof(WaterPercent));
        Raise(nameof(DietStatText));
        RebuildDietTrends();
    }

    public RelayCommand AddFoodCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(FoodName)) return;
        Data.Diet.Foods.Add(new FoodItem
        {
            Id = Helper.NewId(), Name = FoodName.Trim(), Unit = FoodUnit,
            Kcal = double.TryParse(FoodKcal, out var k) ? k : 0,
            Protein = double.TryParse(FoodProtein, out var p) ? p : 0,
            Carb = double.TryParse(FoodCarb, out var c) ? c : 0,
            Fat = double.TryParse(FoodFat, out var f) ? f : 0,
        });
        FoodName = FoodKcal = FoodProtein = FoodCarb = FoodFat = "";
        MarkDirty(); RefreshM6();
    });

    public RelayCommand DeleteFoodCommand => new(parameter =>
    {
        if (parameter is not FoodItem f) return;
        Data.Diet.Foods.Remove(f);
        MarkDirty(); RefreshM6();
    });

    public RelayCommand AddDietEntryCommand => new(() =>
    {
        if (string.IsNullOrEmpty(DietFoodId)) return;
        var food = Data.Diet.Foods.FirstOrDefault(f => f.Id == DietFoodId);
        if (food is null) return;
        var amount = double.TryParse(DietAmount, out var a) ? a : 1;
        var day = CurrentDietDay();
        if (!day.Meals.TryGetValue(DietMeal, out var list)) { list = new List<DietEntry>(); day.Meals[DietMeal] = list; }
        list.Add(new DietEntry
        {
            Id = Helper.NewId(), FoodId = food.Id, Name = food.Name, Amount = amount, Unit = food.Unit,
            Kcal = food.Kcal * amount, Protein = food.Protein * amount,
            Carb = food.Carb * amount, Fat = food.Fat * amount,
        });
        MarkDirty(); RefreshM6();
    });

    public RelayCommand DeleteDietEntryCommand => new(parameter =>
    {
        if (parameter is not object[] arr || arr.Length < 2 || arr[0] is not DietEntry e || arr[1] is not string meal) return;
        var day = CurrentDietDay();
        if (day.Meals.TryGetValue(meal, out var list)) list.Remove(e);
        MarkDirty(); RefreshM6();
    });

    public RelayCommand WaterPlusCommand2 => new(() => { CurrentDietDay().Water += 250; MarkDirty(); RefreshM6(); });
    public RelayCommand WaterMinusCommand2 => new(() => { CurrentDietDay().Water = Math.Max(0, CurrentDietDay().Water - 250); MarkDirty(); RefreshM6(); });

    public RelayCommand SaveDietTargetsCommand => new(() =>
    {
        Data.Diet.Targets.Kcal = double.TryParse(DietTargetKcal, out var k) ? k : 2000;
        Data.Diet.Targets.Protein = double.TryParse(DietTargetProtein, out var p) ? p : 120;
        Data.Diet.Targets.Carb = double.TryParse(DietTargetCarb, out var c) ? c : 230;
        Data.Diet.Targets.Fat = double.TryParse(DietTargetFat, out var f) ? f : 65;
        Data.Diet.Targets.Water = int.TryParse(DietTargetWater, out var w) ? w : 2000;
        MarkDirty(); RefreshM6();
    });
}
