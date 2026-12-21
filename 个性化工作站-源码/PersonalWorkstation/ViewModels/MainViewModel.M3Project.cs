using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using PersonalWorkstation.Models;
using PersonalWorkstation.Services;

namespace PersonalWorkstation.ViewModels;

public sealed partial class MainViewModel
{
    // ── 项目实战：集合 ────────────────────────────────────────────────
    public ObservableCollection<Project> Projects { get; } = new();
    public ObservableCollection<ProjectMember> Members { get; } = new();

    /// <summary>项目展示行：带自动计算的进度。</summary>
    public sealed class ProjectRowVm
    {
        public Project Project { get; init; } = new();
        public string Name => Project.Name;
        public string TechStack => Project.TechStack;
        public string DeadlineText => Project.Deadline;
        public int Progress { get; init; }
    }

    /// <summary>成员展示行：带负载统计。</summary>
    public sealed class MemberRowVm
    {
        public ProjectMember Member { get; init; } = new();
        public string Name => Member.Name;
        public string StudentNo => Member.StudentNo;
        public string Role { get; init; } = "";
        public string ProjectName { get; init; } = "";
        public int Load { get; init; }
    }

    public ObservableCollection<ProjectRowVm> ProjectRows { get; } = new();
    public ObservableCollection<MemberRowVm> MemberRows { get; } = new();
    public ObservableCollection<ProjectTask> ProjectTasks { get; } = new();
    public ObservableCollection<Milestone> Milestones { get; } = new();
    public ObservableCollection<MeetingNote> Meetings { get; } = new();
    public ObservableCollection<CodeSnippet> Snippets { get; } = new();
    public ObservableCollection<TechNote> TechNotes { get; } = new();

    public string NewProjectName { get => _newProjectName; set => Set(ref _newProjectName, value); }
    public string NewProjectType { get => _newProjectType; set => Set(ref _newProjectType, value); }
    public string NewProjectTech { get => _newProjectTech; set => Set(ref _newProjectTech, value); }
    public string NewProjectDeadline { get => _newProjectDeadline; set => Set(ref _newProjectDeadline, value); }
    public string NewMemberName { get => _newMemberName; set => Set(ref _newMemberName, value); }
    public string NewMemberStudentNo { get => _newMemberStudentNo; set => Set(ref _newMemberStudentNo, value); }
    public string NewMemberRole { get => _newMemberRole; set => Set(ref _newMemberRole, value); }
    public string NewMemberProjectId { get => _newMemberProjectId; set => Set(ref _newMemberProjectId, value); }
    public string NewProjTaskTitle { get => _newProjTaskTitle; set => Set(ref _newProjTaskTitle, value); }
    public string NewProjTaskProjectId { get => _newProjTaskProjectId; set => Set(ref _newProjTaskProjectId, value); }
    public string NewProjTaskType { get => _newProjTaskType; set => Set(ref _newProjTaskType, value); }
    public string NewProjTaskPriority { get => _newProjTaskPriority; set => Set(ref _newProjTaskPriority, value); }
    public string NewProjTaskOwnerId { get => _newProjTaskOwnerId; set => Set(ref _newProjTaskOwnerId, value); }
    public string NewMilestoneName { get => _newMilestoneName; set => Set(ref _newMilestoneName, value); }
    public string NewMilestoneDue { get => _newMilestoneDue; set => Set(ref _newMilestoneDue, value); }
    public string NewMilestoneProjectId { get => _newMilestoneProjectId; set => Set(ref _newMilestoneProjectId, value); }
    public string NewMeetingDate { get => _newMeetingDate; set => Set(ref _newMeetingDate, value); }
    public string NewMeetingConclusion { get => _newMeetingConclusion; set => Set(ref _newMeetingConclusion, value); }
    public string NewMeetingProjectId { get => _newMeetingProjectId; set => Set(ref _newMeetingProjectId, value); }
    public string NewSnippetTitle { get => _newSnippetTitle; set => Set(ref _newSnippetTitle, value); }
    public string NewSnippetCode { get => _newSnippetCode; set => Set(ref _newSnippetCode, value); }
    public string NewSnippetLang { get => _newSnippetLang; set => Set(ref _newSnippetLang, value); }
    public string NewSnippetProjectId { get => _newSnippetProjectId; set => Set(ref _newSnippetProjectId, value); }
    public string NewProjNoteTitle { get => _newProjNoteTitle; set => Set(ref _newProjNoteTitle, value); }
    public string NewProjNoteContent { get => _newProjNoteContent; set => Set(ref _newProjNoteContent, value); }
    public string NewProjNoteProjectId { get => _newProjNoteProjectId; set => Set(ref _newProjNoteProjectId, value); }

    public IReadOnlyList<KeyValuePair<string, string>> ProjectTypes { get; } = new[]
    {
        new KeyValuePair<string, string>("课程设计", "course"),
        new KeyValuePair<string, string>("小组作业", "group"),
        new KeyValuePair<string, string>("个人", "personal"),
        new KeyValuePair<string, string>("开源", "opensource"),
    };
    public IReadOnlyList<KeyValuePair<string, string>> MemberRoles { get; } = new[]
    {
        new KeyValuePair<string, string>("组长", "leader"),
        new KeyValuePair<string, string>("前端", "frontend"),
        new KeyValuePair<string, string>("后端", "backend"),
        new KeyValuePair<string, string>("测试", "test"),
        new KeyValuePair<string, string>("文档", "doc"),
    };
    public IReadOnlyList<KeyValuePair<string, string>> ProjectTaskTypes { get; } = new[]
    {
        new KeyValuePair<string, string>("需求", "requirement"),
        new KeyValuePair<string, string>("开发", "dev"),
        new KeyValuePair<string, string>("缺陷", "bug"),
        new KeyValuePair<string, string>("文档", "doc"),
        new KeyValuePair<string, string>("想法", "idea"),
    };
    public IReadOnlyList<KeyValuePair<string, string>> ProjectTaskStatuses { get; } = new[]
    {
        new KeyValuePair<string, string>("待办", "todo"),
        new KeyValuePair<string, string>("进行中", "doing"),
        new KeyValuePair<string, string>("已完成", "done"),
    };

    public string ProjectNameById(string? id) => Data.Project.Projects.FirstOrDefault(p => p.Id == id)?.Name ?? "公共";
    public string MemberNameById(string? id) => Data.Project.Members.FirstOrDefault(m => m.Id == id)?.Name ?? "未指派";

    public int ProjectProgress(string projectId)
    {
        var tasks = Data.Project.Tasks.Where(t => t.ProjectId == projectId).ToList();
        if (tasks.Count == 0) return 0;
        return (int)Math.Round(tasks.Count(t => t.Status == "done") * 100.0 / tasks.Count);
    }

    public int MemberLoad(string memberId) => Data.Project.Tasks.Count(t => t.OwnerId == memberId && t.Status != "done");

    public RelayCommand AddProjectCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(NewProjectName)) return;
        Data.Project.Projects.Add(new Project
        {
            Id = Helper.NewId(), Name = NewProjectName.Trim(), Type = NewProjectType,
            TechStack = NewProjectTech, Deadline = NewProjectDeadline, Status = "active",
            CreatedAt = Helper.Now(), UpdatedAt = Helper.Now(),
        });
        NewProjectName = NewProjectTech = NewProjectDeadline = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand DeleteProjectCommand => new(parameter =>
    {
        if (parameter is not Project p) return;
        if (MessageBox.Show($"删除项目「{p.Name}」及其所有待办、里程碑、会议？", "确认删除",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        Data.Project.Projects.Remove(p);
        Data.Project.Tasks.RemoveAll(t => t.ProjectId == p.Id);
        Data.Project.Milestones.RemoveAll(m => m.ProjectId == p.Id);
        Data.Project.Members.RemoveAll(m => m.ProjectId == p.Id);
        Data.Project.Meetings.RemoveAll(m => m.ProjectId == p.Id);
        MarkDirty(); RefreshM3();
    });

    public RelayCommand AddMemberCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(NewMemberName)) return;
        Data.Project.Members.Add(new ProjectMember
        {
            Id = Helper.NewId(), Name = NewMemberName.Trim(), StudentNo = NewMemberStudentNo,
            Role = NewMemberRole, ProjectId = NewMemberProjectId,
        });
        NewMemberName = NewMemberStudentNo = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand DeleteMemberCommand => new(parameter =>
    {
        if (parameter is not ProjectMember m) return;
        Data.Project.Members.Remove(m);
        foreach (var t in Data.Project.Tasks.Where(t => t.OwnerId == m.Id)) t.OwnerId = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand AddProjectTaskCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(NewProjTaskTitle)) return;
        Data.Project.Tasks.Add(new ProjectTask
        {
            Id = Helper.NewId(), Title = NewProjTaskTitle.Trim(), ProjectId = NewProjTaskProjectId,
            Type = NewProjTaskType, Priority = NewProjTaskPriority, OwnerId = NewProjTaskOwnerId,
            Status = "todo", CreatedAt = Helper.Now(),
        });
        NewProjTaskTitle = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand CycleProjectTaskStatusCommand => new(parameter =>
    {
        if (parameter is not ProjectTask t) return;
        t.Status = t.Status switch { "todo" => "doing", "doing" => "done", _ => "todo" };
        if (t.Status == "done" && string.IsNullOrEmpty(t.DoneAt)) t.DoneAt = Helper.Now();
        MarkDirty(); RefreshM3();
    });

    public RelayCommand DeleteProjectTaskCommand => new(parameter =>
    {
        if (parameter is not ProjectTask t) return;
        Data.Project.Tasks.Remove(t);
        MarkDirty(); RefreshM3();
    });

    public RelayCommand AddMilestoneCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(NewMilestoneName)) return;
        Data.Project.Milestones.Add(new Milestone
        {
            Id = Helper.NewId(), Name = NewMilestoneName.Trim(), DueAt = NewMilestoneDue,
            ProjectId = NewMilestoneProjectId,
        });
        NewMilestoneName = NewMilestoneDue = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand ToggleMilestoneCommand => new(parameter =>
    {
        if (parameter is not Milestone m) return;
        m.Done = !m.Done;
        MarkDirty(); RefreshM3();
    });

    public RelayCommand MeetingToTaskCommand => new(parameter =>
    {
        if (parameter is not MeetingNote m) return;
        if (string.IsNullOrWhiteSpace(m.Todos)) { MessageBox.Show("这条会议纪要没有填写待办。", "转为待办", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        var lines = m.Todos.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var added = 0;
        foreach (var line in lines)
        {
            var title = line.Trim().TrimStart('-', '·', ' ');
            if (string.IsNullOrEmpty(title)) continue;
            Data.Project.Tasks.Add(new ProjectTask
            {
                Id = Helper.NewId(), Title = title, ProjectId = m.ProjectId,
                Type = "dev", Priority = "normal", Status = "todo", CreatedAt = Helper.Now(),
            });
            added++;
        }
        MarkDirty(); RefreshM3();
        MessageBox.Show($"已从会议结论生成 {added} 条待办。", "转为待办", MessageBoxButton.OK, MessageBoxImage.Information);
    });

    public RelayCommand AddMeetingCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(NewMeetingConclusion)) return;
        Data.Project.Meetings.Add(new MeetingNote
        {
            Id = Helper.NewId(), Date = NewMeetingDate, Conclusion = NewMeetingConclusion.Trim(),
            ProjectId = NewMeetingProjectId,
        });
        NewMeetingConclusion = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand AddSnippetCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(NewSnippetTitle)) return;
        Data.Project.Snippets.Add(new CodeSnippet
        {
            Id = Helper.NewId(), Title = NewSnippetTitle.Trim(), Code = NewSnippetCode,
            Language = NewSnippetLang, ProjectId = NewSnippetProjectId, CreatedAt = Helper.Now(),
        });
        NewSnippetTitle = NewSnippetCode = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand CopySnippetCommand => new(parameter =>
    {
        if (parameter is not CodeSnippet s) return;
        try { System.Windows.Clipboard.SetText(s.Code); }
        catch { MessageBox.Show("复制到剪贴板失败，请手动选中复制。", "复制", MessageBoxButton.OK, MessageBoxImage.Warning); }
    });

    public RelayCommand DeleteSnippetCommand => new(parameter =>
    {
        if (parameter is not CodeSnippet s) return;
        Data.Project.Snippets.Remove(s);
        MarkDirty(); RefreshM3();
    });

    public RelayCommand AddTechNoteCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(NewProjNoteTitle)) return;
        Data.Project.Notes.Add(new TechNote
        {
            Id = Helper.NewId(), Title = NewProjNoteTitle.Trim(), Content = NewProjNoteContent,
            ProjectId = NewProjNoteProjectId, CreatedAt = Helper.Now(), UpdatedAt = Helper.Now(),
        });
        NewProjNoteTitle = NewProjNoteContent = "";
        MarkDirty(); RefreshM3();
    });

    public RelayCommand DeleteTechNoteCommand => new(parameter =>
    {
        if (parameter is not TechNote n) return;
        Data.Project.Notes.Remove(n);
        MarkDirty(); RefreshM3();
    });

    private void RaiseProjectStats() { }
}
