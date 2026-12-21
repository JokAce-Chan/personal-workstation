using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using PersonalWorkstation.Models;
using PersonalWorkstation.Services;

namespace PersonalWorkstation.ViewModels;

/// <summary>M5：竞赛与证书 + 技术输出。</summary>
public sealed partial class MainViewModel
{
    private bool _m5Ready;
    private string _raceName = "", _raceLevel = "school", _raceType = "algorithm", _raceRegister = "", _raceAt = "", _raceMembers = "", _raceAward = "", _raceNote = "";
    private string _certName = "", _certCategory = "", _certRegister = "", _certExamAt = "", _certScore = "", _certNo = "";
    private string _contentTitle = "", _contentStatus = "idea", _contentPlanDate = "", _contentOutline = "";
    private string _ideaText = "", _ideaTags = "";
    private string _platformName = "";

    private void InitM5() { _m5Ready = true; RefreshM5(); }

    public void RefreshM5()
    {
        Reload(Data.Contest.Contests, Contests);
        Reload(Data.Contest.Certifications, Certifications);
        CertRows.Clear();
        foreach (var cert in Certifications.OrderBy(c => c.ExamAt))
        {
            var due = !string.IsNullOrEmpty(cert.RegisterAt) && DateTime.TryParse(cert.RegisterAt, out var rd)
                && rd.Date >= DateTime.Today && rd.Date <= DateTime.Today.AddDays(7) && cert.Status == "toregister";
            CertRows.Add(new CertRowVm
            {
                Cert = cert,
                StatusText = cert.Status switch
                {
                    "toregister" => "待报名", "registered" => "已报名", "taken" => "已考",
                    "passed" => "已通过", "failed" => "未通过", _ => cert.Status,
                },
                RegisterDue = due,
            });
        }
        Reload(Data.Blog.Platforms, Platforms);
        Reload(Data.Blog.Contents, BlogContents);
        Reload(Data.Blog.Ideas, BlogIdeas);
        RaiseBlogStats();
    }

    // ── 竞赛与证书 ────────────────────────────────────────────────────
    public ObservableCollection<Contest> Contests { get; } = new();
    public ObservableCollection<Certification> Certifications { get; } = new();

    public string RaceName { get => _raceName; set => Set(ref _raceName, value); }
    public string RaceLevel { get => _raceLevel; set => Set(ref _raceLevel, value); }
    public string RaceType { get => _raceType; set => Set(ref _raceType, value); }
    public string RaceRegister { get => _raceRegister; set => Set(ref _raceRegister, value); }
    public string RaceAt { get => _raceAt; set => Set(ref _raceAt, value); }
    public string RaceMembers { get => _raceMembers; set => Set(ref _raceMembers, value); }
    public string RaceAward { get => _raceAward; set => Set(ref _raceAward, value); }
    public string RaceNote { get => _raceNote; set => Set(ref _raceNote, value); }
    public string CertName { get => _certName; set => Set(ref _certName, value); }
    public string CertCategory { get => _certCategory; set => Set(ref _certCategory, value); }
    public string CertRegister { get => _certRegister; set => Set(ref _certRegister, value); }
    public string CertExamAt { get => _certExamAt; set => Set(ref _certExamAt, value); }
    public string CertScore { get => _certScore; set => Set(ref _certScore, value); }
    public string CertNo { get => _certNo; set => Set(ref _certNo, value); }

    public IReadOnlyList<KeyValuePair<string, string>> ContestLevels { get; } = new[]
    {
        new KeyValuePair<string, string>("校赛", "school"), new KeyValuePair<string, string>("省赛", "provincial"),
        new KeyValuePair<string, string>("国赛", "national"), new KeyValuePair<string, string>("国际", "international"),
    };
    public IReadOnlyList<KeyValuePair<string, string>> ContestTypes { get; } = new[]
    {
        new KeyValuePair<string, string>("算法", "algorithm"), new KeyValuePair<string, string>("建模", "modeling"),
        new KeyValuePair<string, string>("创新", "innovation"), new KeyValuePair<string, string>("应用", "application"),
    };
    public IReadOnlyList<KeyValuePair<string, string>> ContestStatuses { get; } = new[]
    {
        new KeyValuePair<string, string>("备赛中", "preparing"), new KeyValuePair<string, string>("已参赛", "joined"),
        new KeyValuePair<string, string>("已出成绩", "resultout"),
    };
    public IReadOnlyList<KeyValuePair<string, string>> CertStatuses { get; } = new[]
    {
        new KeyValuePair<string, string>("待报名", "toregister"), new KeyValuePair<string, string>("已报名", "registered"),
        new KeyValuePair<string, string>("已考", "taken"), new KeyValuePair<string, string>("已通过", "passed"),
        new KeyValuePair<string, string>("未通过", "failed"),
    };

    public sealed class CertRowVm
    {
        public Certification Cert { get; init; } = new();
        public string Name => Cert.Name;
        public string Category => Cert.Category;
        public string ExamAt => Cert.ExamAt;
        public string RegisterAt => Cert.RegisterAt;
        public string StatusText { get; init; } = "";
        public bool RegisterDue { get; init; }
    }

    public ObservableCollection<CertRowVm> CertRows { get; } = new();

    public RelayCommand AddContestCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(RaceName)) return;
        Data.Contest.Contests.Add(new Contest
        {
            Id = Helper.NewId(), Name = RaceName.Trim(), Level = RaceLevel, Type = RaceType,
            RegisterAt = RaceRegister, RaceAt = RaceAt, Members = RaceMembers, Status = "preparing", Note = RaceNote,
        });
        RaceName = RaceRegister = RaceAt = RaceMembers = RaceAward = RaceNote = "";
        MarkDirty(); RefreshM5();
    });

    public RelayCommand SetContestStatusCommand => new(parameter =>
    {
        if (parameter is not object[] arr || arr.Length < 2 || arr[0] is not Contest c || arr[1] is not string s) return;
        c.Status = s;
        MarkDirty(); RefreshM5();
    });

    public RelayCommand SaveContestFieldCommand => new(() => { MarkDirty(); RefreshM5(); });
    public RelayCommand DeleteContestCommand => new(parameter =>
    {
        if (parameter is not Contest c) return;
        Data.Contest.Contests.Remove(c);
        MarkDirty(); RefreshM5();
    });

    public RelayCommand AddCertCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(CertName)) return;
        Data.Contest.Certifications.Add(new Certification
        {
            Id = Helper.NewId(), Name = CertName.Trim(), Category = CertCategory,
            RegisterAt = CertRegister, ExamAt = CertExamAt, Status = "toregister",
        });
        CertName = CertCategory = CertRegister = CertExamAt = CertScore = CertNo = "";
        MarkDirty(); RefreshM5();
    });

    public RelayCommand SetCertStatusCommand => new(parameter =>
    {
        if (parameter is not object[] arr || arr.Length < 2 || arr[0] is not Certification cert || arr[1] is not string s) return;
        cert.Status = s;
        MarkDirty(); RefreshM5();
    });

    public RelayCommand SaveCertFieldCommand => new(() => { MarkDirty(); RefreshM5(); });
    public RelayCommand DeleteCertCommand => new(parameter =>
    {
        if (parameter is not Certification c) return;
        Data.Contest.Certifications.Remove(c);
        MarkDirty(); RefreshM5();
    });

    // ── 技术输出 ──────────────────────────────────────────────────────
    public ObservableCollection<string> Platforms { get; } = new();
    public ObservableCollection<BlogContent> BlogContents { get; } = new();
    public ObservableCollection<BlogIdea> BlogIdeas { get; } = new();

    public string ContentTitle { get => _contentTitle; set => Set(ref _contentTitle, value); }
    public string ContentStatus { get => _contentStatus; set => Set(ref _contentStatus, value); }
    public string ContentPlanDate { get => _contentPlanDate; set => Set(ref _contentPlanDate, value); }
    public string ContentOutline { get => _contentOutline; set => Set(ref _contentOutline, value); }
    public string IdeaText { get => _ideaText; set => Set(ref _ideaText, value); }
    public string IdeaTags { get => _ideaTags; set => Set(ref _ideaTags, value); }
    public string PlatformName { get => _platformName; set => Set(ref _platformName, value); }

    public IReadOnlyList<KeyValuePair<string, string>> BlogStatuses { get; } = new[]
    {
        new KeyValuePair<string, string>("想法", "idea"), new KeyValuePair<string, string>("草稿", "draft"),
        new KeyValuePair<string, string>("待发布", "ready"), new KeyValuePair<string, string>("已发布", "published"),
        new KeyValuePair<string, string>("放弃", "dropped"),
    };

    public int MonthPublished => Data.Blog.Contents.Count(c => c.Status == "published" &&
        !string.IsNullOrEmpty(c.PublishDate) && c.PublishDate.StartsWith(DateTime.Today.ToString("yyyy-MM")));
    public int TotalReads => Data.Blog.Contents.Sum(c => c.Reads);
    public int AvgReads => MonthPublished == 0 ? 0 : (int)Math.Round(TotalReads * 1.0 / Data.Blog.Contents.Count(c => c.Status == "published"));
    public int MaxReads => Data.Blog.Contents.Count(c => c.Status == "published") == 0 ? 0 : Data.Blog.Contents.Where(c => c.Status == "published").Max(c => c.Reads);
    public string BlogStatText => $"本月发布 {MonthPublished} 篇 · 总阅读 {TotalReads} · 平均 {AvgReads} · 最高 {MaxReads}";

    private void RaiseBlogStats()
    {
        Raise(nameof(MonthPublished)); Raise(nameof(TotalReads));
        Raise(nameof(AvgReads)); Raise(nameof(MaxReads)); Raise(nameof(BlogStatText));
    }

    public RelayCommand AddPlatformCommand => new(() =>
    {
        var name = PlatformName.Trim();
        if (string.IsNullOrEmpty(name) || Data.Blog.Platforms.Contains(name)) return;
        Data.Blog.Platforms.Add(name);
        PlatformName = "";
        MarkDirty(); RefreshM5();
    });

    public RelayCommand DeletePlatformCommand => new(parameter =>
    {
        if (parameter is not string p) return;
        Data.Blog.Platforms.Remove(p);
        foreach (var c in Data.Blog.Contents) c.Platforms.Remove(p);
        MarkDirty(); RefreshM5();
    });

    public RelayCommand AddContentCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(ContentTitle)) return;
        Data.Blog.Contents.Add(new BlogContent
        {
            Id = Helper.NewId(), Title = ContentTitle.Trim(), Status = ContentStatus,
            PlanDate = ContentPlanDate, Outline = ContentOutline, CreatedAt = Helper.Now(),
        });
        ContentTitle = ContentPlanDate = ContentOutline = "";
        MarkDirty(); RefreshM5();
    });

    public RelayCommand SetContentStatusCommand => new(parameter =>
    {
        if (parameter is not object[] arr || arr.Length < 2 || arr[0] is not BlogContent c || arr[1] is not string s) return;
        c.Status = s;
        if (s == "published" && string.IsNullOrEmpty(c.PublishDate)) c.PublishDate = Helper.Today();
        MarkDirty(); RefreshM5();
    });

    public RelayCommand SaveBlogFieldCommand => new(() => { MarkDirty(); RefreshM5(); });
    public RelayCommand DeleteContentCommand => new(parameter =>
    {
        if (parameter is not BlogContent c) return;
        Data.Blog.Contents.Remove(c);
        MarkDirty(); RefreshM5();
    });

    public RelayCommand AddIdeaCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(IdeaText)) return;
        Data.Blog.Ideas.Add(new BlogIdea
        {
            Id = Helper.NewId(), Text = IdeaText.Trim(),
            Tags = IdeaTags.Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).Where(t => t != "").ToList(),
            CreatedAt = Helper.Now(),
        });
        IdeaText = "";
        MarkDirty(); RefreshM5();
    });

    public RelayCommand IdeaToContentCommand => new(parameter =>
    {
        if (parameter is not BlogIdea idea) return;
        Data.Blog.Contents.Add(new BlogContent
        {
            Id = Helper.NewId(), Title = idea.Text, Status = "idea",
            Tags = new List<string>(idea.Tags), Outline = idea.Text, CreatedAt = Helper.Now(),
        });
        Data.Blog.Ideas.Remove(idea);
        MarkDirty(); RefreshM5();
        MessageBox.Show("已转为内容，可在「内容排期」里继续编辑。", "灵感转内容", MessageBoxButton.OK, MessageBoxImage.Information);
    });

    public RelayCommand DeleteIdeaCommand => new(parameter =>
    {
        if (parameter is not BlogIdea i) return;
        Data.Blog.Ideas.Remove(i);
        MarkDirty(); RefreshM5();
    });
}
