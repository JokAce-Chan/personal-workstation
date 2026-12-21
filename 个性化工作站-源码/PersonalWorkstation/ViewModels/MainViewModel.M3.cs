using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using PersonalWorkstation.Models;
using PersonalWorkstation.Services;

namespace PersonalWorkstation.ViewModels;

/// <summary>
/// M3：课程与作业 + 项目实战。partial 挂在主 ViewModel 上。
/// 数据模型已完备，这里只做集合镜像 + 增删改命令 + 联动。
/// </summary>
public sealed partial class MainViewModel
{
    private bool _m3Ready;
    private string _newCourseName = "", _newCourseTeacher = "", _newCourseRoom = "";
    private string _newHomeworkTitle = "", _newHomeworkDue = "", _newHomeworkCourseId = "", _newHomeworkType = "homework";
    private string _newExamTitle = "", _newExamAt = "", _newExamCourseId = "";
    private string _newReviewTitle = "", _newReviewCourseId = "";
    private string _newProjectName = "", _newProjectType = "personal", _newProjectTech = "", _newProjectDeadline = "";
    private string _newMemberName = "", _newMemberStudentNo = "", _newMemberRole = "backend", _newMemberProjectId = "";
    private string _newProjTaskTitle = "", _newProjTaskProjectId = "", _newProjTaskType = "dev", _newProjTaskPriority = "normal", _newProjTaskOwnerId = "";
    private string _newMilestoneName = "", _newMilestoneDue = "", _newMilestoneProjectId = "";
    private string _newMeetingDate = "", _newMeetingConclusion = "", _newMeetingProjectId = "";
    private string _newSnippetTitle = "", _newSnippetCode = "", _newSnippetLang = "", _newSnippetProjectId = "";
    private string _newProjNoteTitle = "", _newProjNoteContent = "", _newProjNoteProjectId = "";

    private void InitM3()
    {
        _m3Ready = true;
        RefreshM3();
    }

    public void RefreshM3()
    {
        Reload<Course>(Data.Course.Courses, Courses);
        Reload<CourseSlot>(Data.Course.Slots, Slots);
        SlotRows.Clear();
        foreach (var s in Data.Course.Slots.OrderBy(s => s.Weekday).ThenBy(s => s.PeriodFrom))
            SlotRows.Add(new SlotRowVm
            {
                Slot = s,
                CourseName = Data.Course.Courses.FirstOrDefault(c => c.Id == s.CourseId)?.Name ?? "未指定课程",
            });
        Reload<Homework>(Data.Course.Homeworks, Homeworks);
        Reload<Exam>(Data.Course.Exams, Exams);
        Reload<ReviewItem>(Data.Course.ReviewItems, ReviewItems);
        Reload<Project>(Data.Project.Projects, Projects);
        Reload<ProjectMember>(Data.Project.Members, Members);
        ProjectRows.Clear();
        foreach (var p in Data.Project.Projects)
            ProjectRows.Add(new ProjectRowVm { Project = p, Progress = ProjectProgress(p.Id) });
        MemberRows.Clear();
        foreach (var m in Data.Project.Members)
            MemberRows.Add(new MemberRowVm
            {
                Member = m,
                Role = m.Role switch
                {
                    "leader" => "组长", "frontend" => "前端", "test" => "测试", "doc" => "文档", _ => "后端"
                },
                ProjectName = Data.Project.Projects.FirstOrDefault(p => p.Id == m.ProjectId)?.Name ?? "公共",
                Load = MemberLoad(m.Id),
            });
        Reload<ProjectTask>(Data.Project.Tasks, ProjectTasks);
        Reload<Milestone>(Data.Project.Milestones, Milestones);
        Reload<MeetingNote>(Data.Project.Meetings, Meetings);
        Reload<CodeSnippet>(Data.Project.Snippets, Snippets);
        Reload<TechNote>(Data.Project.Notes, TechNotes);
        RaiseCourseStats();
        RaiseProjectStats();
    }

    private static void Reload<T>(List<T> source, ObservableCollection<T> target)
    {
        target.Clear();
        foreach (var item in source) target.Add(item);
    }

    // ── 课程与作业：集合 ──────────────────────────────────────────────
    public ObservableCollection<Course> Courses { get; } = new();
    public ObservableCollection<CourseSlot> Slots { get; } = new();
    public ObservableCollection<Homework> Homeworks { get; } = new();
    public ObservableCollection<Exam> Exams { get; } = new();
    public ObservableCollection<ReviewItem> ReviewItems { get; } = new();

    public string NewCourseName { get => _newCourseName; set => Set(ref _newCourseName, value); }
    public string NewCourseTeacher { get => _newCourseTeacher; set => Set(ref _newCourseTeacher, value); }
    public string NewCourseRoom { get => _newCourseRoom; set => Set(ref _newCourseRoom, value); }
    public string NewHomeworkTitle { get => _newHomeworkTitle; set => Set(ref _newHomeworkTitle, value); }
    public string NewHomeworkDue { get => _newHomeworkDue; set => Set(ref _newHomeworkDue, value); }
    public string NewHomeworkCourseId { get => _newHomeworkCourseId; set => Set(ref _newHomeworkCourseId, value); }
    public string NewHomeworkType { get => _newHomeworkType; set => Set(ref _newHomeworkType, value); }
    public string NewExamTitle { get => _newExamTitle; set => Set(ref _newExamTitle, value); }
    public string NewExamAt { get => _newExamAt; set => Set(ref _newExamAt, value); }
    public string NewExamCourseId { get => _newExamCourseId; set => Set(ref _newExamCourseId, value); }
    public string NewReviewTitle { get => _newReviewTitle; set => Set(ref _newReviewTitle, value); }
    public string NewReviewCourseId { get => _newReviewCourseId; set => Set(ref _newReviewCourseId, value); }

    public IReadOnlyList<KeyValuePair<string, string>> HomeworkTypes { get; } = new[]
    {
        new KeyValuePair<string, string>("作业", "homework"),
        new KeyValuePair<string, string>("实验", "lab"),
        new KeyValuePair<string, string>("课程设计", "design"),
        new KeyValuePair<string, string>("报告", "report"),
    };
    public IReadOnlyList<KeyValuePair<string, string>> HomeworkStatuses { get; } = new[]
    {
        new KeyValuePair<string, string>("未开始", "todo"),
        new KeyValuePair<string, string>("进行中", "doing"),
        new KeyValuePair<string, string>("待提交", "tosubmit"),
        new KeyValuePair<string, string>("已提交", "submitted"),
        new KeyValuePair<string, string>("已批改", "graded"),
    };
    public IReadOnlyList<KeyValuePair<string, string>> ExamModes { get; } = new[]
    {
        new KeyValuePair<string, string>("闭卷", "closed"),
        new KeyValuePair<string, string>("开卷", "open"),
        new KeyValuePair<string, string>("机考", "machine"),
        new KeyValuePair<string, string>("大作业", "project"),
    };

    public string CourseNameById(string? id) => Data.Course.Courses.FirstOrDefault(c => c.Id == id)?.Name ?? "未指定课程";

    public RelayCommand AddCourseCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(NewCourseName)) return;
        Data.Course.Courses.Add(new Course
        {
            Id = Helper.NewId(), Name = NewCourseName.Trim(), Teacher = NewCourseTeacher.Trim(),
            Room = NewCourseRoom.Trim(), Term = Data.Settings.CurrentTerm,
        });
        NewCourseName = NewCourseTeacher = NewCourseRoom = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand DeleteCourseCommand => new(parameter =>
    {
        if (parameter is not Course c) return;
        if (MessageBox.Show($"删除课程「{c.Name}」？关联的课表格子也会一起删除。", "确认删除",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        Data.Course.Courses.Remove(c);
        Data.Course.Slots.RemoveAll(s => s.CourseId == c.Id);
        MarkDirty(); RefreshM3();
    });

    public RelayCommand AddSlotCommand => new(parameter =>
    {
        // parameter 携带 "weekday|period"，从课表格子的 + 按钮调用
        var parts = (parameter as string)?.Split('|');
        if (parts is null || parts.Length != 2 || !int.TryParse(parts[0], out var wd) || !int.TryParse(parts[1], out var period))
            return;
        if (string.IsNullOrEmpty(NewHomeworkCourseId)) return;
        var exists = Data.Course.Slots.Any(s => s.Weekday == wd && period >= s.PeriodFrom && period <= s.PeriodTo);
        if (exists)
        {
            MessageBox.Show("这一节已经有课了（时间冲突），请先删除原有格子。", "时间冲突",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Data.Course.Slots.Add(new CourseSlot
        {
            Id = Helper.NewId(), CourseId = NewHomeworkCourseId, Weekday = wd,
            PeriodFrom = period, PeriodTo = period, Room = "",
        });
        MarkDirty(); RefreshM3();
    });

    public RelayCommand ToggleSlotCancelledCommand => new(parameter =>
    {
        if (parameter is not CourseSlot s) return;
        s.Cancelled = !s.Cancelled;
        MarkDirty(); RefreshM3();
    });

    public RelayCommand DeleteSlotCommand => new(parameter =>
    {
        if (parameter is not CourseSlot s) return;
        Data.Course.Slots.Remove(s);
        MarkDirty(); RefreshM3();
    });

    public RelayCommand AddHomeworkCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(NewHomeworkTitle)) return;
        Data.Course.Homeworks.Add(new Homework
        {
            Id = Helper.NewId(), Title = NewHomeworkTitle.Trim(), CourseId = NewHomeworkCourseId,
            Type = NewHomeworkType, DueAt = NewHomeworkDue, Status = "todo", AssignedAt = Helper.Today(),
        });
        NewHomeworkTitle = NewHomeworkDue = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand CycleHomeworkStatusCommand => new(parameter =>
    {
        if (parameter is not Homework h) return;
        h.Status = h.Status switch
        {
            "todo" => "doing", "doing" => "tosubmit", "tosubmit" => "submitted",
            "submitted" => "graded", _ => "todo",
        };
        if (h.Status is "submitted" or "graded" && string.IsNullOrEmpty(h.SubmittedAt)) h.SubmittedAt = Helper.Now();
        MarkDirty(); RefreshM3();
    });

    public RelayCommand DeleteHomeworkCommand => new(parameter =>
    {
        if (parameter is not Homework h) return;
        Data.Course.Homeworks.Remove(h);
        MarkDirty(); RefreshM3();
    });

    public RelayCommand SetHomeworkStatusCommand => new(parameter =>
    {
        if (parameter is not object[] arr || arr.Length < 2 || arr[0] is not Homework h || arr[1] is not string status) return;
        h.Status = status;
        if (status is "submitted" or "graded" && string.IsNullOrEmpty(h.SubmittedAt)) h.SubmittedAt = Helper.Now();
        MarkDirty(); RefreshM3();
    });

    public RelayCommand SaveHomeworkFieldCommand => new(() => { MarkDirty(); RefreshM3(); });

    public RelayCommand AddHomeworkToPlanCommand => new(parameter =>
    {
        if (parameter is not Homework h) return;
        var date = string.IsNullOrWhiteSpace(h.DueAt) ? Helper.Today() : h.DueAt.Split(' ')[0];
        if (!Data.Plans.TryGetValue(date, out var list)) { list = new List<PlanTask>(); Data.Plans[date] = list; }
        if (list.Any(t => t.Source == h.Id)) return;
        list.Add(new PlanTask
        {
            Id = Helper.NewId(), Title = $"[DDL] {h.Title}", Priority = "high", Tag = "课程",
            Source = h.Id, Sort = list.Count, CreatedAt = Helper.Now(),
        });
        MarkDirty();
        MessageBox.Show($"已加入 {date} 的今日计划。", "加入今日计划", MessageBoxButton.OK, MessageBoxImage.Information);
    });

    public RelayCommand AddExamCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(NewExamTitle)) return;
        Data.Course.Exams.Add(new Exam
        {
            Id = Helper.NewId(), Title = NewExamTitle.Trim(), CourseId = NewExamCourseId, ExamAt = NewExamAt,
        });
        NewExamTitle = NewExamAt = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand DeleteExamCommand => new(parameter =>
    {
        if (parameter is not Exam e) return;
        Data.Course.Exams.Remove(e);
        MarkDirty(); RefreshM3();
    });

    public RelayCommand AddReviewCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(NewReviewTitle)) return;
        Data.Course.ReviewItems.Add(new ReviewItem
        {
            Id = Helper.NewId(), Title = NewReviewTitle.Trim(), CourseId = NewReviewCourseId,
        });
        NewReviewTitle = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand ToggleReviewCommand => new(parameter =>
    {
        if (parameter is not ReviewItem r) return;
        r.Mastered = !r.Mastered;
        MarkDirty(); RefreshM3();
    });

    public RelayCommand DeleteReviewCommand => new(parameter =>
    {
        if (parameter is not ReviewItem r) return;
        Data.Course.ReviewItems.Remove(r);
        MarkDirty(); RefreshM3();
    });

    /// <summary>课表格子的展示包装：把 CourseId 翻译成课程名。</summary>
    public sealed class SlotRowVm
    {
        public CourseSlot Slot { get; init; } = new();
        public string CourseName { get; init; } = "";
        public string WeekdayText => $"周{Slot.Weekday}";
        public string PeriodText => Slot.PeriodFrom == Slot.PeriodTo
            ? $"第{Slot.PeriodFrom}节" : $"第{Slot.PeriodFrom}-{Slot.PeriodTo}节";
        public string StatusText => Slot.Cancelled ? "停课" : string.IsNullOrEmpty(Slot.AdjustedTo) ? "正常" : Slot.AdjustedTo;
    }

    public ObservableCollection<SlotRowVm> SlotRows { get; } = new();

    public string NewSlotWeekday { get; set; } = "1";
    public string NewSlotPeriod { get; set; } = "1";

    public RelayCommand AddSlotSimpleCommand => new(() =>
    {
        if (string.IsNullOrEmpty(NewHomeworkCourseId)) { MessageBox.Show("请先选择一门课程。", "添加课表", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        if (!int.TryParse(NewSlotWeekday, out var wd) || !int.TryParse(NewSlotPeriod, out var period)) return;
        var conflict = Data.Course.Slots.Any(s => s.Weekday == wd && period >= s.PeriodFrom && period <= s.PeriodTo);
        if (conflict)
        {
            MessageBox.Show("这一节已经有课了（时间冲突），请先删除原有格子。", "时间冲突", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Data.Course.Slots.Add(new CourseSlot
        {
            Id = Helper.NewId(), CourseId = NewHomeworkCourseId, Weekday = wd,
            PeriodFrom = period, PeriodTo = period,
        });
        MarkDirty(); RefreshM3();
    });

    public RelayCommand ToggleSlotCancelledSimpleCommand => new(parameter =>
    {
        if (parameter is not SlotRowVm row) return;
        row.Slot.Cancelled = !row.Slot.Cancelled;
        MarkDirty(); RefreshM3();
    });

    public RelayCommand DeleteSlotSimpleCommand => new(parameter =>
    {
        if (parameter is not SlotRowVm row) return;
        Data.Course.Slots.Remove(row.Slot);
        MarkDirty(); RefreshM3();
    });

    public int ReviewMasteredCount => Data.Course.ReviewItems.Count(r => r.Mastered);
    public int ReviewTotalCount => Data.Course.ReviewItems.Count;
    public int ReviewPercent => ReviewTotalCount == 0 ? 0 : (int)Math.Round(ReviewMasteredCount * 100.0 / ReviewTotalCount);
    public string ReviewStatText => ReviewTotalCount == 0 ? "暂无复习清单" : $"已掌握 {ReviewMasteredCount}/{ReviewTotalCount}（{ReviewPercent}%）";

    private void RaiseCourseStats() { Raise(nameof(ReviewStatText)); Raise(nameof(ReviewPercent)); }
}
