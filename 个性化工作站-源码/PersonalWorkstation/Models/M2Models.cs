using System.Collections.ObjectModel;
using System.Windows.Input;

namespace PersonalWorkstation.Models;

/// <summary>月历中的一天，供今日计划的月历视图绑定。</summary>
public sealed class CalendarDay
{
    public string Date { get; init; } = "";
    public int Day { get; init; }
    public bool IsCurrentMonth { get; init; }
    public bool IsToday { get; init; }
    public bool IsSelected { get; set; }
    public bool HasTasks { get; init; }
    public int DoneCount { get; init; }
    public int TotalCount { get; init; }
}

/// <summary>近 7 天完成率中的一天，供自绘柱状图绑定。</summary>
public sealed class DayCompletion
{
    public string Label { get; init; } = "";
    public string Date { get; init; } = "";
    public int Done { get; init; }
    public int Total { get; init; }
    public int Percent => Total == 0 ? 0 : (int)Math.Round(Done * 100.0 / Total);
}

/// <summary>首页卡片上的一个操作按钮。</summary>
public sealed class CardAction
{
    public string Label { get; init; } = "";
    public ICommand Command { get; init; } = null!;
    public object? Parameter { get; init; }
    public bool IsPrimary { get; init; }
}

/// <summary>首页卡片视图模型：标题 + 内容行 + 操作按钮 + 点击跳转目标。</summary>
public sealed class HomeCardVm
{
    public string Key { get; init; } = "";
    public string Title { get; init; } = "";
    public string Glyph { get; init; } = "\uE7C3";
    /// <summary>点击卡片跳转的模块 Key。</summary>
    public string TargetModule { get; init; } = "";
    /// <summary>卡片强调状态：normal / warning / danger / success。</summary>
    public string Tone { get; init; } = "normal";
    public ObservableCollection<string> Lines { get; } = new();
    public ObservableCollection<CardAction> Actions { get; } = new();
}

/// <summary>最近一次删除的任务，用于 5 分钟内撤销。</summary>
public sealed class RecentlyDeletedTask
{
    public string Date { get; init; } = "";
    public PlanTask Task { get; init; } = new();
    public int Index { get; init; }
    public DateTime DeletedAt { get; init; }
}
