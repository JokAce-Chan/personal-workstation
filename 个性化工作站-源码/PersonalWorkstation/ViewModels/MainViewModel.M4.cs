using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using PersonalWorkstation.Models;
using PersonalWorkstation.Services;

namespace PersonalWorkstation.ViewModels;

/// <summary>M4：刷题算法 + 实习求职。</summary>
public sealed partial class MainViewModel
{
    private bool _m4Ready;
    private string _algoPlatform = "LeetCode", _algoNumber = "", _algoTitle = "", _algoDifficulty = "medium", _algoTags = "", _algoDate = "";
    private string _topicName = "", _topicTarget = "50";
    private string _companyName = "", _companyIndustry = "", _companyPosition = "", _companyCity = "", _companyPriority = "normal", _companyTimeline = "";
    private string _applyCompanyId = "", _applyPosition = "", _applyChannel = "官网", _applyDate = "", _applyResume = "", _applyNext = "", _applyNextDue = "";
    private string _interviewCompanyId = "", _interviewRound = "1", _interviewDate = "", _interviewMode = "video", _interviewQuestions = "", _interviewAnswers = "", _interviewReflection = "";
    private string _offerCompanyId = "", _offerPosition = "", _offerSalary = "", _offerCity = "", _offerRegular = "", _offerBenefits = "", _offerOnboard = "", _offerReplyDue = "";

    private void InitM4()
    {
        _m4Ready = true;
        RefreshM4();
    }

    public void RefreshM4()
    {
        Reload(Data.Algo.Problems, AlgoProblems);
        Reload(Data.Algo.Topics, AlgoTopics);
        TopicRows.Clear();
        foreach (var t in Data.Algo.Topics)
            TopicRows.Add(new TopicRowVm { Topic = t, Done = TopicDone(t.Name) });
        RebuildReview();
        Reload(Data.Career.Companies, Companies);
        Reload(Data.Career.Applications, Applications);
        ApplicationRows.Clear();
        foreach (var a in Applications.OrderByDescending(a => IsNextActionDue(a)))
            ApplicationRows.Add(new ApplicationRowVm
            {
                App = a,
                CompanyName = CompanyNameById(a.CompanyId),
                IsDue = IsNextActionDue(a),
            });
        Reload(Data.Career.Interviews, Interviews);
        Reload(Data.Career.Offers, Offers);
        OfferRows.Clear();
        foreach (var o in Offers)
            OfferRows.Add(new OfferRowVm { Offer = o, CompanyName = CompanyNameById(o.CompanyId) });
        Reload(Data.Career.Resumes, Resumes);
        RaiseAlgoStats();
    }

    // Reload<T> 复用 M3.cs 中定义的版本

    // ── 刷题算法 ──────────────────────────────────────────────────────
    public ObservableCollection<AlgoProblem> AlgoProblems { get; } = new();
    public ObservableCollection<AlgoTopic> AlgoTopics { get; } = new();
    public ObservableCollection<AlgoProblem> ReviewProblems { get; } = new();

    public string AlgoPlatform { get => _algoPlatform; set => Set(ref _algoPlatform, value); }
    public string AlgoNumber { get => _algoNumber; set => Set(ref _algoNumber, value); }
    public string AlgoTitle { get => _algoTitle; set => Set(ref _algoTitle, value); }
    public string AlgoDifficulty { get => _algoDifficulty; set => Set(ref _algoDifficulty, value); }
    public string AlgoTags { get => _algoTags; set => Set(ref _algoTags, value); }
    public string AlgoDate { get => _algoDate; set => Set(ref _algoDate, value); }
    public string TopicName { get => _topicName; set => Set(ref _topicName, value); }
    public string TopicTarget { get => _topicTarget; set => Set(ref _topicTarget, value); }

    public IReadOnlyList<string> AlgoPlatforms { get; } = new[] { "LeetCode", "洛谷", "牛客", "Codeforces" };
    public IReadOnlyList<KeyValuePair<string, string>> AlgoDifficulties { get; } = new[]
    {
        new KeyValuePair<string, string>("简单", "easy"),
        new KeyValuePair<string, string>("中等", "medium"),
        new KeyValuePair<string, string>("困难", "hard"),
    };
    public IReadOnlyList<KeyValuePair<string, string>> AlgoStatuses { get; } = new[]
    {
        new KeyValuePair<string, string>("未做", "todo"),
        new KeyValuePair<string, string>("已通过", "solved"),
        new KeyValuePair<string, string>("需复习", "review"),
        new KeyValuePair<string, string>("放弃", "dropped"),
    };

    public int TodaySolvedCount => Data.Algo.Problems.Count(p => p.SolvedDate == Helper.Today() && p.Status == "solved");
    public int AlgoStreak { get; private set; }
    public string AlgoStatText => $"今日 {TodaySolvedCount} 题 · 连续 {AlgoStreak} 天 · 需复习 {ReviewProblems.Count} 题";

    private void RaiseAlgoStats()
    {
        AlgoStreak = ComputeAlgoStreak();
        Raise(nameof(TodaySolvedCount));
        Raise(nameof(AlgoStreak));
        Raise(nameof(AlgoStatText));
    }

    private int ComputeAlgoStreak()
    {
        var streak = 0;
        for (var i = 0; i < 90; i++)
        {
            var key = Helper.Date(DateTime.Today.AddDays(-i));
            if (Data.Algo.Problems.Any(p => p.SolvedDate == key && p.Status == "solved")) streak++;
            else if (i > 0) break;
        }
        return streak;
    }

    public RelayCommand AddAlgoProblemCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(AlgoTitle) && string.IsNullOrWhiteSpace(AlgoNumber)) return;
        Data.Algo.Problems.Add(new AlgoProblem
        {
            Id = Helper.NewId(), Platform = AlgoPlatform, Number = AlgoNumber,
            Title = AlgoTitle, Difficulty = AlgoDifficulty,
            Tags = AlgoTags.Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).Where(t => t != "").ToList(),
            SolvedDate = string.IsNullOrEmpty(AlgoDate) ? Helper.Today() : AlgoDate, Status = "solved",
        });
        AlgoNumber = AlgoTitle = AlgoTags = "";
        MarkDirty(); RefreshM4();
    });

    public RelayCommand SetAlgoStatusCommand => new(parameter =>
    {
        if (parameter is not object[] arr || arr.Length < 2 || arr[0] is not AlgoProblem p || arr[1] is not string status) return;
        p.Status = status;
        if (status == "review")
        {
            p.ReviewCount = 1;
            var step = p.ReviewCount switch { 1 => 1, 2 => 3, 3 => 7, _ => 30 };
            p.NextReviewAt = Helper.Date(DateTime.Today.AddDays(step));
        }
        if (status == "solved") p.NextReviewAt = "";
        MarkDirty(); RefreshM4();
    });

    public RelayCommand DeleteAlgoProblemCommand => new(parameter =>
    {
        if (parameter is not AlgoProblem p) return;
        Data.Algo.Problems.Remove(p);
        MarkDirty(); RefreshM4();
    });

    public RelayCommand AddTopicCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(TopicName)) return;
        Data.Algo.Topics.Add(new AlgoTopic
        {
            Id = Helper.NewId(), Name = TopicName.Trim(),
            Target = int.TryParse(TopicTarget, out var t) ? t : 50,
        });
        TopicName = "";
        MarkDirty(); RefreshM4();
    });

    public RelayCommand DeleteTopicCommand => new(parameter =>
    {
        if (parameter is not AlgoTopic t) return;
        Data.Algo.Topics.Remove(t);
        MarkDirty(); RefreshM4();
    });

    public int TopicDone(string name) => Data.Algo.Problems.Count(p => p.Tags.Contains(name) && p.Status == "solved");

    public sealed class TopicRowVm
    {
        public AlgoTopic Topic { get; init; } = new();
        public string Name => Topic.Name;
        public int Done { get; init; }
        public int Target => Topic.Target;
        public int Percent => Target == 0 ? 0 : Math.Min(100, (int)Math.Round(Done * 100.0 / Target));
        public string ProgressText => $"{Done}/{Target}";
        public int Mastery => Topic.Mastery;
    }

    public ObservableCollection<TopicRowVm> TopicRows { get; } = new();

    private void RebuildReview()
    {
        ReviewProblems.Clear();
        foreach (var p in Data.Algo.Problems.Where(p => p.Status == "review").OrderBy(p => p.NextReviewAt))
            ReviewProblems.Add(p);
    }

    public RelayCommand MasterReviewCommand => new(parameter =>
    {
        if (parameter is not AlgoProblem p) return;
        p.Status = "solved";
        p.NextReviewAt = "";
        p.ReviewCount++;
        MarkDirty(); RefreshM4();
        MessageBox.Show("已标记为掌握，移出错题本。", "错题本", MessageBoxButton.OK, MessageBoxImage.Information);
    });

    // ── 实习求职 ──────────────────────────────────────────────────────
    public ObservableCollection<Company> Companies { get; } = new();
    public ObservableCollection<Models.Application> Applications { get; } = new();
    public ObservableCollection<Interview> Interviews { get; } = new();
    public ObservableCollection<Offer> Offers { get; } = new();
    public ObservableCollection<ResumeVersion> Resumes { get; } = new();

    public string CompanyName { get => _companyName; set => Set(ref _companyName, value); }
    public string CompanyIndustry { get => _companyIndustry; set => Set(ref _companyIndustry, value); }
    public string CompanyPosition { get => _companyPosition; set => Set(ref _companyPosition, value); }
    public string CompanyCity { get => _companyCity; set => Set(ref _companyCity, value); }
    public string CompanyPriority { get => _companyPriority; set => Set(ref _companyPriority, value); }
    public string CompanyTimeline { get => _companyTimeline; set => Set(ref _companyTimeline, value); }
    public string ApplyCompanyId { get => _applyCompanyId; set => Set(ref _applyCompanyId, value); }
    public string ApplyPosition { get => _applyPosition; set => Set(ref _applyPosition, value); }
    public string ApplyChannel { get => _applyChannel; set => Set(ref _applyChannel, value); }
    public string ApplyDate { get => _applyDate; set => Set(ref _applyDate, value); }
    public string ApplyResume { get => _applyResume; set => Set(ref _applyResume, value); }
    public string ApplyNext { get => _applyNext; set => Set(ref _applyNext, value); }
    public string ApplyNextDue { get => _applyNextDue; set => Set(ref _applyNextDue, value); }
    public string InterviewCompanyId { get => _interviewCompanyId; set => Set(ref _interviewCompanyId, value); }
    public string InterviewRound { get => _interviewRound; set => Set(ref _interviewRound, value); }
    public string InterviewDate { get => _interviewDate; set => Set(ref _interviewDate, value); }
    public string InterviewMode { get => _interviewMode; set => Set(ref _interviewMode, value); }
    public string InterviewQuestions { get => _interviewQuestions; set => Set(ref _interviewQuestions, value); }
    public string InterviewAnswers { get => _interviewAnswers; set => Set(ref _interviewAnswers, value); }
    public string InterviewReflection { get => _interviewReflection; set => Set(ref _interviewReflection, value); }
    public string OfferCompanyId { get => _offerCompanyId; set => Set(ref _offerCompanyId, value); }
    public string OfferPosition { get => _offerPosition; set => Set(ref _offerPosition, value); }
    public string OfferSalary { get => _offerSalary; set => Set(ref _offerSalary, value); }
    public string OfferCity { get => _offerCity; set => Set(ref _offerCity, value); }
    public string OfferRegular { get => _offerRegular; set => Set(ref _offerRegular, value); }
    public string OfferBenefits { get => _offerBenefits; set => Set(ref _offerBenefits, value); }
    public string OfferOnboard { get => _offerOnboard; set => Set(ref _offerOnboard, value); }
    public string OfferReplyDue { get => _offerReplyDue; set => Set(ref _offerReplyDue, value); }

    public IReadOnlyList<KeyValuePair<string, string>> CareerPriorities { get; } = new[]
    {
        new KeyValuePair<string, string>("高", "high"),
        new KeyValuePair<string, string>("中", "normal"),
        new KeyValuePair<string, string>("低", "low"),
    };
    public IReadOnlyList<string> ApplyChannels { get; } = new[] { "官网", "内推", "BOSS", "牛客", "实习僧" };
    public IReadOnlyList<KeyValuePair<string, string>> ApplyStatuses { get; } = new[]
    {
        new KeyValuePair<string, string>("已投递", "sent"),
        new KeyValuePair<string, string>("待笔试", "written"),
        new KeyValuePair<string, string>("笔试中", "testing"),
        new KeyValuePair<string, string>("面试中", "interviewing"),
        new KeyValuePair<string, string>("已发Offer", "offer"),
        new KeyValuePair<string, string>("感谢信", "rejected"),
    };
    public IReadOnlyList<KeyValuePair<string, string>> InterviewModes { get; } = new[]
    {
        new KeyValuePair<string, string>("电话", "phone"),
        new KeyValuePair<string, string>("视频", "video"),
        new KeyValuePair<string, string>("现场", "onsite"),
    };

    public string CompanyNameById(string? id) => Data.Career.Companies.FirstOrDefault(c => c.Id == id)?.Name ?? "未指定公司";

    public bool IsNextActionDue(Models.Application a)
    {
        if (string.IsNullOrEmpty(a.NextActionDue) || !DateTime.TryParse(a.NextActionDue, out var d)) return false;
        return d.Date <= DateTime.Today;
    }

    public sealed class ApplicationRowVm
    {
        public Models.Application App { get; init; } = new();
        public string CompanyName { get; init; } = "";
        public string Position => App.Position;
        public string Channel => App.Channel;
        public string AppliedAt => App.AppliedAt;
        public string NextAction => App.NextAction;
        public string NextDue => App.NextActionDue;
        public bool IsDue { get; init; }
    }

    public ObservableCollection<ApplicationRowVm> ApplicationRows { get; } = new();

    public sealed class OfferRowVm
    {
        public Offer Offer { get; init; } = new();
        public string CompanyName { get; init; } = "";
        public string Position => Offer.Position;
        public string Salary => Offer.Salary;
        public string City => Offer.City;
        public string Regular => Offer.RegularChance;
        public string Benefits => Offer.Benefits;
        public string Onboard => Offer.OnboardDate;
        public string ReplyDue => Offer.ReplyDeadline;
        public string Status => Offer.Status;
    }

    public ObservableCollection<OfferRowVm> OfferRows { get; } = new();

    public RelayCommand AddCompanyCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(CompanyName)) return;
        Data.Career.Companies.Add(new Company
        {
            Id = Helper.NewId(), Name = CompanyName.Trim(), Industry = CompanyIndustry,
            Position = CompanyPosition, City = CompanyCity, Priority = CompanyPriority, Timeline = CompanyTimeline,
        });
        CompanyName = CompanyIndustry = CompanyPosition = CompanyCity = CompanyTimeline = "";
        MarkDirty(); RefreshM4();
    });

    public RelayCommand DeleteCompanyCommand => new(parameter =>
    {
        if (parameter is not Company c) return;
        Data.Career.Companies.Remove(c);
        MarkDirty(); RefreshM4();
    });

    public RelayCommand AddApplicationCommand => new(() =>
    {
        if (string.IsNullOrEmpty(ApplyCompanyId) && string.IsNullOrWhiteSpace(ApplyPosition)) return;
        Data.Career.Applications.Add(new Models.Application
        {
            Id = Helper.NewId(), CompanyId = ApplyCompanyId, Position = ApplyPosition, Channel = ApplyChannel,
            AppliedAt = string.IsNullOrEmpty(ApplyDate) ? Helper.Today() : ApplyDate,
            ResumeVersion = ApplyResume, Status = "sent", NextAction = ApplyNext, NextActionDue = ApplyNextDue,
        });
        ApplyPosition = ApplyNext = ApplyNextDue = "";
        MarkDirty(); RefreshM4();
    });

    public RelayCommand SetApplicationStatusCommand => new(parameter =>
    {
        if (parameter is not object[] arr || arr.Length < 2 || arr[0] is not Models.Application a || arr[1] is not string status) return;
        a.Status = status;
        MarkDirty(); RefreshM4();
    });

    public RelayCommand DeleteApplicationCommand => new(parameter =>
    {
        if (parameter is not Models.Application a) return;
        Data.Career.Applications.Remove(a);
        MarkDirty(); RefreshM4();
    });

    public RelayCommand AddInterviewCommand => new(() =>
    {
        if (string.IsNullOrEmpty(InterviewCompanyId)) return;
        Data.Career.Interviews.Add(new Interview
        {
            Id = Helper.NewId(), CompanyId = InterviewCompanyId,
            Round = int.TryParse(InterviewRound, out var r) ? r : 1,
            Date = InterviewDate, Mode = InterviewMode, Questions = InterviewQuestions,
            Answers = InterviewAnswers, Reflection = InterviewReflection,
        });
        InterviewQuestions = InterviewAnswers = InterviewReflection = "";
        MarkDirty(); RefreshM4();
    });

    public RelayCommand DeleteInterviewCommand => new(parameter =>
    {
        if (parameter is not Interview i) return;
        Data.Career.Interviews.Remove(i);
        MarkDirty(); RefreshM4();
    });

    public RelayCommand AddOfferCommand => new(() =>
    {
        if (string.IsNullOrEmpty(OfferCompanyId)) return;
        Data.Career.Offers.Add(new Offer
        {
            Id = Helper.NewId(), CompanyId = OfferCompanyId, Position = OfferPosition, Salary = OfferSalary,
            City = OfferCity, RegularChance = OfferRegular, Benefits = OfferBenefits,
            OnboardDate = OfferOnboard, ReplyDeadline = OfferReplyDue, Status = "considering",
        });
        OfferPosition = OfferSalary = OfferCity = OfferRegular = OfferBenefits = OfferOnboard = OfferReplyDue = "";
        MarkDirty(); RefreshM4();
    });

    public RelayCommand DeleteOfferCommand => new(parameter =>
    {
        if (parameter is not Offer o) return;
        Data.Career.Offers.Remove(o);
        MarkDirty(); RefreshM4();
    });

    public RelayCommand SaveCareerFieldCommand => new(() => { MarkDirty(); RefreshM4(); });
}
