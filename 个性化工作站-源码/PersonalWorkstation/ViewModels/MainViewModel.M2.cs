using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using PersonalWorkstation.Models;
using PersonalWorkstation.Services;

namespace PersonalWorkstation.ViewModels;

/// <summary>
/// M2：首页总览 + 今日计划。以 partial 方式挂在主 ViewModel 上，
/// 所有视图继续共享本对象作为 DataContext。
/// </summary>
public sealed partial class MainViewModel
{
    private string _selectedPlanDate = ""; // 由 InitM2 设为今天；构造期先留空，RebuildCalendar 不依赖它
    private string _newTaskTitle = "";
    private string _newTaskPriority = "normal";
    private string _newTaskTag = "生活";
    private string _editingTaskId = "";
    private int _calendarYear = DateTime.Today.Year;
    private int _calendarMonth = DateTime.Today.Month;
    private RecentlyDeletedTask? _lastDeleted;
    private string _reminderText = "";
    private string _newNoteText = "";
    private bool _m2Ready;

    private static readonly string[] TagOptions =
        { "课程", "项目", "刷题", "求职", "竞赛", "技术输出", "健身", "饮食", "娱乐", "生活", "其他" };

    private void InitM2()
    {
        _selectedPlanDate = Helper.Today();
        var today = DateTime.Today;
        _calendarYear = today.Year;
        _calendarMonth = today.Month;
        _m2Ready = true;
        RefreshM2();
    }

    /// <summary>切换模块/标签后调用，保证首页与今日计划的数据是最新的。</summary>
    public void RefreshM2()
    {
        ReloadPlanTasks();
        RebuildCalendar();
        RebuildWeekCompletion();
        RebuildHomeCards();
        RebuildReminder();
    }

    // ── 今日计划：任务清单 ────────────────────────────────────────────

    public ObservableCollection<PlanTask> PlanTasks { get; } = new();

    public string SelectedPlanDate
    {
        get => _selectedPlanDate;
        set
        {
            if (!Set(ref _selectedPlanDate, value)) return;
            if (DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var d))
            {
                _calendarYear = d.Year;
                _calendarMonth = d.Month;
            }
            ReloadPlanTasks();
            RebuildCalendar();
            RebuildWeekCompletion();
            Raise(nameof(PlanDateLabel));
            Raise(nameof(IsViewingToday));
        }
    }

    public string PlanDateLabel
    {
        get
        {
            if (!DateTime.TryParseExact(SelectedPlanDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var d)) return SelectedPlanDate;
            var rel = SelectedPlanDate == Helper.Today() ? "今天"
                : SelectedPlanDate == Helper.Date(DateTime.Today.AddDays(-1)) ? "昨天"
                : SelectedPlanDate == Helper.Date(DateTime.Today.AddDays(1)) ? "明天" : "";
            return $"{d:yyyy年M月d日} {d.ToString("dddd", CultureInfo.GetCultureInfo("zh-CN"))}" +
                   (string.IsNullOrEmpty(rel) ? "" : $"（{rel}）");
        }
    }

    public bool IsViewingToday => SelectedPlanDate == Helper.Today();

    public int PlanDoneCount => PlanTasks.Count(t => t.Done);
    public int PlanTotalCount => PlanTasks.Count;
    public string PlanProgressText => $"{PlanDoneCount}/{PlanTotalCount}";
    public int PlanProgressPercent => PlanTotalCount == 0 ? 0 : (int)Math.Round(PlanDoneCount * 100.0 / PlanTotalCount);

    public string NewTaskTitle
    {
        get => _newTaskTitle;
        set => Set(ref _newTaskTitle, value);
    }

    public string NewTaskPriority
    {
        get => _newTaskPriority;
        set => Set(ref _newTaskPriority, value);
    }

    public string NewTaskTag
    {
        get => _newTaskTag;
        set => Set(ref _newTaskTag, value);
    }

    public string EditingTaskId
    {
        get => _editingTaskId;
        set => Set(ref _editingTaskId, value);
    }

    public IReadOnlyList<KeyValuePair<string, string>> NewTaskPriorities { get; } = new[]
    {
        new KeyValuePair<string, string>("高", "high"),
        new KeyValuePair<string, string>("中", "normal"),
        new KeyValuePair<string, string>("低", "low"),
    };
    public IReadOnlyList<string> TaskTagOptions => TagOptions;

    public string PriorityLabel(string? value) => value switch
    {
        "high" => "高", "low" => "低", _ => "中"
    };

    public RelayCommand AddTaskCommand => new(() =>
    {
        var title = NewTaskTitle.Trim();
        if (string.IsNullOrEmpty(title)) return;
        var list = CurrentPlanList();
        var sort = list.Count == 0 ? 0 : list.Max(t => t.Sort) + 1;
        list.Add(new PlanTask
        {
            Id = Helper.NewId(),
            Title = title,
            Priority = NewTaskPriority,
            Tag = NewTaskTag,
            CreatedAt = Helper.Now(),
            Sort = sort,
        });
        NewTaskTitle = "";
        MarkDirty();
        ReloadPlanTasks();
    });

    public RelayCommand ToggleTaskCommand => new(parameter =>
    {
        if (parameter is not PlanTask task) return;
        task.Done = !task.Done;
        task.DoneAt = task.Done ? Helper.Now() : "";
        MarkDirty();
        RaisePlanStats();
    });

    public RelayCommand DeleteTaskCommand => new(parameter =>
    {
        if (parameter is not PlanTask task) return;
        var list = CurrentPlanList();
        var index = list.IndexOf(task);
        if (index < 0) return;
        _lastDeleted = new RecentlyDeletedTask
        {
            Date = SelectedPlanDate, Task = task, Index = index, DeletedAt = DateTime.Now,
        };
        list.RemoveAt(index);
        MarkDirty();
        ReloadPlanTasks();
        Raise(nameof(CanUndoDelete));
        MessageBox.Show("已删除。5 分钟内可在页面底部点「撤销删除」找回。",
            "已删除", MessageBoxButton.OK, MessageBoxImage.Information);
    });

    public bool CanUndoDelete => _lastDeleted is not null && (DateTime.Now - _lastDeleted.DeletedAt).TotalMinutes <= 5;

    public string UndoDeleteText => _lastDeleted is null
        ? "撤销删除"
        : $"撤销删除（{_lastDeleted.Task.Title}）";

    public RelayCommand UndoDeleteCommand => new(() =>
    {
        if (!CanUndoDelete || _lastDeleted is null) return;
        var target = _lastDeleted;
        if (!Data.Plans.TryGetValue(target.Date, out var list))
        {
            list = new List<PlanTask>();
            Data.Plans[target.Date] = list;
        }
        var index = Math.Min(target.Index, list.Count);
        list.Insert(index, target.Task);
        _lastDeleted = null;
        MarkDirty();
        if (target.Date == SelectedPlanDate) ReloadPlanTasks();
        Raise(nameof(CanUndoDelete));
        Raise(nameof(UndoDeleteText));
    });

    public RelayCommand StartRenameCommand => new(parameter =>
    {
        EditingTaskId = parameter is PlanTask t ? t.Id : "";
    });

    public RelayCommand CommitRenameCommand => new(parameter =>
    {
        if (parameter is not PlanTask task) return;
        var title = task.Title.Trim();
        if (string.IsNullOrEmpty(title))
        {
            ReloadPlanTasks();
        }
        else
        {
            task.Title = title;
            MarkDirty();
        }
        EditingTaskId = "";
    });

    public RelayCommand PostponeTaskCommand => new(parameter =>
    {
        if (parameter is not PlanTask task) return;
        MoveTaskToDate(task, DateTime.ParseExact(SelectedPlanDate, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(1));
    });

    public RelayCommand PostponeAllCommand => new(() =>
    {
        var pending = PlanTasks.Where(t => !t.Done).ToList();
        if (pending.Count == 0) return;
        var next = DateTime.ParseExact(SelectedPlanDate, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(1);
        foreach (var task in pending) MoveTaskToDate(task, next, reload: false);
        MarkDirty();
        ReloadPlanTasks();
        MessageBox.Show($"已把 {pending.Count} 条未完成任务顺延到 {Helper.Date(next)}。",
            "批量顺延", MessageBoxButton.OK, MessageBoxImage.Information);
    });

    public RelayCommand MoveTaskUpCommand => new(parameter => MoveTask(parameter, -1));
    public RelayCommand MoveTaskDownCommand => new(parameter => MoveTask(parameter, 1));

    public RelayCommand PrevDayCommand => new(() =>
        SelectedPlanDate = Helper.Date(DateTime.ParseExact(SelectedPlanDate, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(-1)));

    public RelayCommand NextDayCommand => new(() =>
        SelectedPlanDate = Helper.Date(DateTime.ParseExact(SelectedPlanDate, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(1)));

    public RelayCommand TodayCommand => new(() => SelectedPlanDate = Helper.Today());

    public RelayCommand PullDdlCommand => new(() =>
    {
        var dueSoon = Data.Course.Homeworks
            .Where(h => h.Status is "todo" or "doing" or "tosubmit")
            .Where(h => DateTime.TryParse(h.DueAt, out var d) && d <= DateTime.Today.AddDays(3))
            .OrderBy(h => h.DueAt)
            .ToList();
        if (dueSoon.Count == 0)
        {
            MessageBox.Show("课程与作业里没有 3 天内到期的作业或实验。", "拉取 DDL",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var confirm = MessageBox.Show(
            $"找到 {dueSoon.Count} 条临近 DDL，是否全部加入 {SelectedPlanDate} 的任务清单？\n\n" +
            string.Join("\n", dueSoon.Take(5).Select(h => "· " + h.Title)) +
            (dueSoon.Count > 5 ? "\n……" : ""),
            "拉取 DDL", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        var list = CurrentPlanList();
        var sort = list.Count == 0 ? 0 : list.Max(t => t.Sort) + 1;
        foreach (var hw in dueSoon)
        {
            if (list.Any(t => t.Source == hw.Id)) continue;
            list.Add(new PlanTask
            {
                Id = Helper.NewId(), Title = $"[DDL] {hw.Title}", Priority = "high",
                Tag = "课程", Source = hw.Id, CreatedAt = Helper.Now(), Sort = sort++,
            });
        }
        MarkDirty();
        ReloadPlanTasks();
    });

    private List<PlanTask> CurrentPlanList()
    {
        if (!Data.Plans.TryGetValue(SelectedPlanDate, out var list))
        {
            list = new List<PlanTask>();
            Data.Plans[SelectedPlanDate] = list;
        }
        return list;
    }

    private void MoveTaskToDate(PlanTask task, DateTime target, bool reload = true)
    {
        var from = CurrentPlanList();
        if (!from.Remove(task)) return;
        var toDate = Helper.Date(target);
        if (!Data.Plans.TryGetValue(toDate, out var to))
        {
            to = new List<PlanTask>();
            Data.Plans[toDate] = to;
        }
        task.Sort = to.Count == 0 ? 0 : to.Max(t => t.Sort) + 1;
        to.Add(task);
        MarkDirty();
        if (reload) ReloadPlanTasks();
    }

    private void MoveTask(object? parameter, int delta)
    {
        if (parameter is not PlanTask task) return;
        var list = CurrentPlanList();
        var index = list.IndexOf(task);
        var target = index + delta;
        if (index < 0 || target < 0 || target >= list.Count) return;
        (list[index], list[target]) = (list[target], list[index]);
        for (var i = 0; i < list.Count; i++) list[i].Sort = i;
        MarkDirty();
        ReloadPlanTasks();
    }

    private void ReloadPlanTasks()
    {
        PlanTasks.Clear();
        if (Data.Plans.TryGetValue(SelectedPlanDate, out var list))
        {
            foreach (var t in list.OrderBy(t => t.Sort)) PlanTasks.Add(t);
        }
        RaisePlanStats();
        Raise(nameof(UndoDeleteText));
    }

    private void RaisePlanStats()
    {
        Raise(nameof(PlanDoneCount));
        Raise(nameof(PlanTotalCount));
        Raise(nameof(PlanProgressText));
        Raise(nameof(PlanProgressPercent));
        RebuildCalendar();
        RebuildWeekCompletion();
    }

    // ── 今日计划：月历与完成率 ────────────────────────────────────────

    public ObservableCollection<CalendarDay> CalendarDays { get; } = new();

    public string CalendarTitle => $"{_calendarYear} 年 {_calendarMonth} 月";

    public int MonthTaskCount => Data.Plans
        .Where(kv => kv.Key.StartsWith($"{_calendarYear:0000}-{_calendarMonth:00}-"))
        .Sum(kv => kv.Value.Count);

    public int MonthDoneCount => Data.Plans
        .Where(kv => kv.Key.StartsWith($"{_calendarYear:0000}-{_calendarMonth:00}-"))
        .Sum(kv => kv.Value.Count(t => t.Done));

    public string MonthStatText => MonthTaskCount == 0
        ? "本月暂无任务记录"
        : $"本月 {MonthTaskCount} 条任务，完成 {MonthDoneCount} 条（{Math.Round(MonthDoneCount * 100.0 / MonthTaskCount)}%）";

    public RelayCommand PrevMonthCommand => new(() => ShiftMonth(-1));
    public RelayCommand NextMonthCommand => new(() => ShiftMonth(1));
    public RelayCommand SelectCalendarDayCommand => new(parameter =>
    {
        if (parameter is CalendarDay day && !string.IsNullOrEmpty(day.Date)) SelectedPlanDate = day.Date;
    });

    private void ShiftMonth(int delta)
    {
        var d = new DateTime(_calendarYear, _calendarMonth, 1).AddMonths(delta);
        _calendarYear = d.Year;
        _calendarMonth = d.Month;
        Raise(nameof(CalendarTitle));
        RebuildCalendar();
        Raise(nameof(MonthTaskCount));
        Raise(nameof(MonthDoneCount));
        Raise(nameof(MonthStatText));
    }

    private void RebuildCalendar()
    {
        CalendarDays.Clear();
        var first = new DateTime(_calendarYear, _calendarMonth, 1);
        var offset = ((int)first.DayOfWeek + 6) % 7; // 周一为一周起点
        var start = first.AddDays(-offset);
        var today = Helper.Today();
        for (var i = 0; i < 42; i++)
        {
            var date = start.AddDays(i);
            var key = Helper.Date(date);
            Data.Plans.TryGetValue(key, out var tasks);
            CalendarDays.Add(new CalendarDay
            {
                Date = key,
                Day = date.Day,
                IsCurrentMonth = date.Month == _calendarMonth,
                IsToday = key == today,
                IsSelected = key == SelectedPlanDate,
                HasTasks = tasks is { Count: > 0 },
                DoneCount = tasks?.Count(t => t.Done) ?? 0,
                TotalCount = tasks?.Count ?? 0,
            });
        }
        Raise(nameof(CalendarTitle));
        Raise(nameof(MonthTaskCount));
        Raise(nameof(MonthDoneCount));
        Raise(nameof(MonthStatText));
    }

    public ObservableCollection<DayCompletion> WeekCompletion { get; } = new();

    private void RebuildWeekCompletion()
    {
        WeekCompletion.Clear();
        for (var i = 6; i >= 0; i--)
        {
            var date = DateTime.Today.AddDays(-i);
            var key = Helper.Date(date);
            Data.Plans.TryGetValue(key, out var tasks);
            WeekCompletion.Add(new DayCompletion
            {
                Date = key,
                Label = date.ToString("M/d", CultureInfo.InvariantCulture),
                Done = tasks?.Count(t => t.Done) ?? 0,
                Total = tasks?.Count ?? 0,
            });
        }
    }

    // ── 首页总览 ──────────────────────────────────────────────────────

    public ObservableCollection<HomeCardVm> HomeCards { get; } = new();

    public string ReminderText
    {
        get => _reminderText;
        private set => Set(ref _reminderText, value);
    }

    public string NewNoteText
    {
        get => _newNoteText;
        set => Set(ref _newNoteText, value);
    }

    public RelayCommand OpenModuleCommand => new(parameter =>
    {
        if (parameter is string key) SelectByKey(key);
    });

    public RelayCommand AddNoteCommand => new(() =>
    {
        var text = NewNoteText.Trim();
        if (string.IsNullOrEmpty(text)) return;
        Data.QuickNotes.Add(new QuickNote
        {
            Id = Helper.NewId(), Text = text, CreatedAt = Helper.Now(),
        });
        NewNoteText = "";
        MarkDirty();
        RebuildHomeCards();
    });

    public RelayCommand ToggleNotePinCommand => new(parameter =>
    {
        if (parameter is not QuickNote note) return;
        note.Pinned = !note.Pinned;
        MarkDirty();
        RebuildHomeCards();
    });

    public RelayCommand DeleteNoteCommand => new(parameter =>
    {
        if (parameter is not QuickNote note) return;
        Data.QuickNotes.Remove(note);
        MarkDirty();
        RebuildHomeCards();
    });

    public RelayCommand ToggleHomeTaskCommand => new(parameter =>
    {
        if (parameter is not PlanTask task) return;
        task.Done = !task.Done;
        task.DoneAt = task.Done ? Helper.Now() : "";
        MarkDirty();
        RebuildHomeCards();
        RebuildReminder();
    });

    public RelayCommand MarkDdlSubmittedCommand => new(parameter =>
    {
        if (parameter is not Homework hw) return;
        hw.Status = "submitted";
        hw.SubmittedAt = Helper.Now();
        MarkDirty();
        RebuildHomeCards();
    });

    public RelayCommand AlgoPlusOneCommand => new(() =>
    {
        Data.Algo.Problems.Add(new AlgoProblem
        {
            Id = Helper.NewId(), SolvedDate = Helper.Today(), Status = "solved",
            Title = "首页快速记录", Platform = "LeetCode",
        });
        MarkDirty();
        RebuildHomeCards();
    });

    public RelayCommand FitnessCheckInCommand => new(() =>
    {
        var today = Helper.Today();
        var weekdayNow = (int)DateTime.Today.DayOfWeek is 0 ? 7 : (int)DateTime.Today.DayOfWeek;
        var plan = Data.Fitness.Plan.FirstOrDefault(p => p.Weekday == weekdayNow);
        Data.Fitness.Sessions.Add(new FitnessSession
        {
            Id = Helper.NewId(), Date = today,
            Title = plan?.Title ?? "临时训练", Feeling = "ok",
        });
        MarkDirty();
        RebuildHomeCards();
    });

    public RelayCommand WaterPlusCommand => new(() => AdjustWater(250));
    public RelayCommand WaterMinusCommand => new(() => AdjustWater(-250));

    private void AdjustWater(int delta)
    {
        var key = Helper.Today();
        if (!Data.Diet.Days.TryGetValue(key, out var day))
        {
            day = new DietDay();
            Data.Diet.Days[key] = day;
        }
        day.Water = Math.Max(0, day.Water + delta);
        MarkDirty();
        RebuildHomeCards();
    }

    public RelayCommand HideCardCommand => new(parameter =>
    {
        if (parameter is not string key) return;
        if (!Data.Home.HiddenCards.Contains(key)) Data.Home.HiddenCards.Add(key);
        MarkDirty();
        RebuildHomeCards();
    });

    public RelayCommand MoveCardUpCommand => new(parameter => MoveCard(parameter, -1));
    public RelayCommand MoveCardDownCommand => new(parameter => MoveCard(parameter, 1));

    public RelayCommand ShowAllCardsCommand => new(() =>
    {
        Data.Home.HiddenCards.Clear();
        MarkDirty();
        RebuildHomeCards();
    });

    private void MoveCard(object? parameter, int delta)
    {
        if (parameter is not string key) return;
        var order = Data.Home.CardOrder;
        var index = order.IndexOf(key);
        var target = index + delta;
        if (index < 0 || target < 0 || target >= order.Count) return;
        (order[index], order[target]) = (order[target], order[index]);
        MarkDirty();
        RebuildHomeCards();
    }

    private void RebuildHomeCards()
    {
        HomeCards.Clear();
        var today = Helper.Today();
        Data.Plans.TryGetValue(today, out var todayTasks);
        todayTasks ??= new List<PlanTask>();

        const string cardKeys = "plan,note,course,ddl,project,algo,career,fitness,diet,blog";
        var allKeys = cardKeys.Split(',');
        foreach (var key in Data.Home.CardOrder)
        {
            if (!allKeys.Contains(key)) allKeys = allKeys.Append(key).ToArray();
        }
        Data.Home.CardOrder.Clear();
        Data.Home.CardOrder.AddRange(allKeys);

        foreach (var key in allKeys)
        {
            if (Data.Home.HiddenCards.Contains(key)) continue;
            HomeCards.Add(BuildCard(key, today, todayTasks));
        }
    }

    private HomeCardVm BuildCard(string key, string today, List<PlanTask> todayTasks)
    {
        switch (key)
        {
            case "plan":
            {
                var card = NewCard(key, "今日计划", "\uE787", "plan", "normal");
                var done = todayTasks.Count(t => t.Done);
                card.Lines.Add($"{done}/{todayTasks.Count} 已完成");
                foreach (var t in todayTasks.OrderBy(t => t.Sort).Take(5))
                    card.Actions.Add(new CardAction
                    {
                        Label = (t.Done ? "✓ " : "○ ") + t.Title,
                        Command = ToggleHomeTaskCommand, Parameter = t,
                    });
                if (todayTasks.Count == 0) card.Lines.Add("今天还没有任务，去「今日计划」添加。");
                return card;
            }
            case "note":
            {
                var card = NewCard(key, "快速备忘", "\uE70B", "plan", "normal");
                var notes = Data.QuickNotes.OrderByDescending(n => n.Pinned).ThenByDescending(n => n.CreatedAt).Take(5).ToList();
                if (notes.Count == 0) card.Lines.Add("暂无备忘，在下面输入框记一条。");
                foreach (var n in notes)
                {
                    card.Lines.Add((n.Pinned ? "置顶 · " : "") + n.Text);
                    card.Actions.Add(new CardAction { Label = n.Pinned ? "取消置顶" : "置顶", Command = ToggleNotePinCommand, Parameter = n });
                    card.Actions.Add(new CardAction { Label = "删除", Command = DeleteNoteCommand, Parameter = n });
                }
                return card;
            }
            case "course":
            {
                var card = NewCard(key, "今日课程", "\uE8A5", "course", "normal");
                var slots = TodaySlots();
                if (slots.Count == 0) card.Lines.Add("今天没课");
                foreach (var s in slots)
                {
                    var course = Data.Course.Courses.FirstOrDefault(c => c.Id == s.CourseId);
                    card.Lines.Add($"第{s.PeriodFrom}-{s.PeriodTo}节 · {course?.Name ?? "课程"} · {s.Room}");
                }
                return card;
            }
            case "ddl":
            {
                var soon = Data.Course.Homeworks
                    .Where(h => h.Status is "todo" or "doing" or "tosubmit")
                    .Where(h => DateTime.TryParse(h.DueAt, out var d) && d <= DateTime.Today.AddDays(3))
                    .OrderBy(h => h.DueAt).Take(3).ToList();
                var card = NewCard(key, "DDL 倒计时", "\uE916", "course", soon.Count > 0 ? "warning" : "normal");
                if (soon.Count == 0) card.Lines.Add("3 天内没有到期作业");
                foreach (var h in soon)
                {
                    var days = DateTime.TryParse(h.DueAt, out var d) ? (d.Date - DateTime.Today).Days : -1;
                    card.Lines.Add($"{(days <= 1 ? "⚠ " : "")}{h.Title} · {h.DueAt}");
                    card.Actions.Add(new CardAction { Label = "标记已提交", Command = MarkDdlSubmittedCommand, Parameter = h, IsPrimary = true });
                }
                return card;
            }
            case "project":
            {
                var card = NewCard(key, "项目进度", "\uE943", "project", "normal");
                var active = Data.Project.Projects.Count(p => p.Status == "active");
                var myTasks = Data.Project.Tasks.Count(t => t.Status is "todo" or "doing");
                var milestone = Data.Project.Milestones.Where(m => !m.Done).OrderBy(m => m.DueAt).FirstOrDefault();
                card.Lines.Add($"进行中项目 {active} 个 · 我的待办 {myTasks} 条");
                card.Lines.Add(milestone is null ? "最近里程碑：无" : $"最近里程碑：{milestone.Name}（{milestone.DueAt}）");
                return card;
            }
            case "algo":
            {
                var card = NewCard(key, "刷题打卡", "\uE9D5", "algo", "normal");
                var solvedToday = Data.Algo.Problems.Count(p => p.SolvedDate == today);
                var streak = ComputeStreak();
                var review = Data.Algo.Problems.Count(p => p.Status == "review");
                card.Lines.Add($"今日 {solvedToday} 题 · 连续 {streak} 天 · 待复习 {review} 题");
                card.Actions.Add(new CardAction { Label = "+1 题", Command = AlgoPlusOneCommand, IsPrimary = true });
                return card;
            }
            case "career":
            {
                var card = NewCard(key, "求职提醒", "\uE77B", "career", "normal");
                var todo = Data.Career.Applications.Count(a => a.Status == "sent");
                var written = Data.Career.Applications.Count(a => a.Status == "written");
                var interviewing = Data.Career.Applications.Count(a => a.Status == "interviewing");
                var next = Data.Career.Applications
                    .Where(a => !string.IsNullOrEmpty(a.NextActionDue))
                    .OrderBy(a => a.NextActionDue).FirstOrDefault();
                card.Lines.Add($"待投递 {todo} · 待笔试 {written} · 面试中 {interviewing}");
                card.Lines.Add(next is null ? "最近截止：无" : $"最近截止：{next.NextActionDue} {next.NextAction}");
                return card;
            }
            case "fitness":
            {
                var card = NewCard(key, "健身打卡", "\uEB51", "fitness", "normal");
                var weekday = (int)DateTime.Today.DayOfWeek is 0 ? 7 : (int)DateTime.Today.DayOfWeek;
                var plan = Data.Fitness.Plan.FirstOrDefault(p => p.Weekday == weekday);
                var weekStart = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
                var weekCount = Data.Fitness.Sessions.Count(s => DateTime.TryParse(s.Date, out var d) && d >= weekStart);
                var goal = Data.Fitness.Goals.WeeklySessions;
                card.Lines.Add($"今天：{plan?.Title ?? "未安排"}");
                card.Lines.Add(goal > 0 ? $"本周 {weekCount}/{goal} 次" : $"本周已练 {weekCount} 次");
                card.Actions.Add(new CardAction { Label = "一键打卡", Command = FitnessCheckInCommand, IsPrimary = true });
                return card;
            }
            case "diet":
            {
                var card = NewCard(key, "饮食进度", "\uE7C1", "diet", "normal");
                Data.Diet.Days.TryGetValue(today, out var day);
                var kcal = day?.Meals.Values.SelectMany(m => m).Sum(e => e.Kcal) ?? 0;
                var protein = day?.Meals.Values.SelectMany(m => m).Sum(e => e.Protein) ?? 0;
                var water = day?.Water ?? 0;
                card.Lines.Add($"热量 {kcal:0}/{Data.Diet.Targets.Kcal:0} · 蛋白 {protein:0}/{Data.Diet.Targets.Protein:0}g");
                card.Lines.Add($"饮水 {water}ml");
                card.Actions.Add(new CardAction { Label = "+250ml", Command = WaterPlusCommand });
                card.Actions.Add(new CardAction { Label = "−250ml", Command = WaterMinusCommand });
                return card;
            }
            case "blog":
            {
                var card = NewCard(key, "技术输出", "\uE714", "blog", "normal");
                var pending = Data.Blog.Contents
                    .Where(c => c.Status is "draft" or "ready")
                    .OrderBy(c => c.PlanDate).Take(3).ToList();
                if (pending.Count == 0) card.Lines.Add("暂无待发布内容");
                foreach (var c in pending) card.Lines.Add($"{c.PlanDate} · {c.Title}");
                return card;
            }
            default:
                return NewCard(key, key, "\uE7C3", "", "normal");
        }
    }

    private HomeCardVm NewCard(string key, string title, string glyph, string target, string tone) => new()
    {
        Key = key, Title = title, Glyph = glyph, TargetModule = target, Tone = tone,
    };

    private List<CourseSlot> TodaySlots()
    {
        var weekday = (int)DateTime.Today.DayOfWeek is 0 ? 7 : (int)DateTime.Today.DayOfWeek;
        return Data.Course.Slots.Where(s => s.Weekday == weekday && !s.Cancelled).ToList();
    }

    private int ComputeStreak()
    {
        var streak = 0;
        for (var i = 0; i < 60; i++)
        {
            var key = Helper.Date(DateTime.Today.AddDays(-i));
            if (Data.Algo.Problems.Any(p => p.SolvedDate == key)) streak++;
            else if (i > 0) break;
        }
        return streak;
    }

    private void RebuildReminder()
    {
        var parts = new List<string>();
        var slots = TodaySlots();
        parts.Add(slots.Count == 0 ? "今天没课" : $"今天 {slots.Count} 门课，第一节第 {slots.Min(s => s.PeriodFrom)} 节");

        var todayTasks = Data.Plans.GetValueOrDefault(Helper.Today(), new List<PlanTask>());
        var carried = todayTasks.Count(t => t.DoneAt == "" && !string.IsNullOrEmpty(t.Source));
        if (carried > 0) parts.Add($"昨日顺延 {carried} 条");

        var ddl = Data.Course.Homeworks.Count(h =>
            h.Status is "todo" or "doing" or "tosubmit" &&
            DateTime.TryParse(h.DueAt, out var d) && d <= DateTime.Today.AddDays(3));
        if (ddl > 0) parts.Add($"3 天内 {ddl} 条 DDL");

        var weekday = (int)DateTime.Today.DayOfWeek is 0 ? 7 : (int)DateTime.Today.DayOfWeek;
        var plan = Data.Fitness.Plan.FirstOrDefault(p => p.Weekday == weekday);
        parts.Add(plan is null || plan.Title.Contains("休息") ? "今天休息" : $"今天训练：{plan.Title}");

        ReminderText = parts.Count == 0 ? "今天没有特别要提醒的事" : string.Join("　·　", parts);
    }
}
