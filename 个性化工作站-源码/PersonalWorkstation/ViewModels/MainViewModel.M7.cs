using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using PersonalWorkstation.Models;
using PersonalWorkstation.Services;

namespace PersonalWorkstation.ViewModels;

/// <summary>M7：游戏娱乐 + 全局打磨。</summary>
public sealed partial class MainViewModel
{
    private bool _m7Ready;
    private string _mediaTitle = "", _mediaType = "game", _mediaStatus = "wishlist", _mediaPlatform = "", _mediaRating = "", _mediaPrice = "";
    private string _sessionItemId = "", _sessionDate = "", _sessionMinutes = "30";

    private void InitM7() { _m7Ready = true; RefreshM7(); }

    public void RefreshM7()
    {
        Reload(Data.Entertainment.Library, MediaLibrary);
        Reload(Data.Entertainment.Sessions, MediaSessions);
        RaiseEntertainStats();
    }

    public ObservableCollection<MediaItem> MediaLibrary { get; } = new();
    public ObservableCollection<MediaSession> MediaSessions { get; } = new();

    public string MediaTitle { get => _mediaTitle; set => Set(ref _mediaTitle, value); }
    public string MediaType { get => _mediaType; set => Set(ref _mediaType, value); }
    public string MediaStatus { get => _mediaStatus; set => Set(ref _mediaStatus, value); }
    public string MediaPlatform { get => _mediaPlatform; set => Set(ref _mediaPlatform, value); }
    public string MediaRating { get => _mediaRating; set => Set(ref _mediaRating, value); }
    public string MediaPrice { get => _mediaPrice; set => Set(ref _mediaPrice, value); }
    public string SessionItemId { get => _sessionItemId; set => Set(ref _sessionItemId, value); }
    public string SessionDate { get => _sessionDate; set => Set(ref _sessionDate, value); }
    public string SessionMinutes { get => _sessionMinutes; set => Set(ref _sessionMinutes, value); }

    public IReadOnlyList<KeyValuePair<string, string>> MediaTypes { get; } = new[]
    {
        new KeyValuePair<string, string>("游戏", "game"), new KeyValuePair<string, string>("电影", "movie"),
        new KeyValuePair<string, string>("剧集", "tv"), new KeyValuePair<string, string>("书", "book"),
    };
    public IReadOnlyList<KeyValuePair<string, string>> MediaStatuses { get; } = new[]
    {
        new KeyValuePair<string, string>("想玩", "wishlist"), new KeyValuePair<string, string>("在玩", "playing"),
        new KeyValuePair<string, string>("已通关", "finished"), new KeyValuePair<string, string>("弃坑", "dropped"),
    };
    public string[] BoardColumns { get; } = { "想玩", "在玩", "已通关", "弃坑" };
    public string[] BoardStatusKeys { get; } = { "wishlist", "playing", "finished", "dropped" };

    public ObservableCollection<MediaItem> ColumnWishlist { get; } = new();
    public ObservableCollection<MediaItem> ColumnPlaying { get; } = new();
    public ObservableCollection<MediaItem> ColumnFinished { get; } = new();
    public ObservableCollection<MediaItem> ColumnDropped { get; } = new();

    private void RebuildBoard()
    {
        ColumnWishlist.Clear(); ColumnPlaying.Clear(); ColumnFinished.Clear(); ColumnDropped.Clear();
        foreach (var m in Data.Entertainment.Library)
        {
            switch (m.Status)
            {
                case "playing": ColumnPlaying.Add(m); break;
                case "finished": ColumnFinished.Add(m); break;
                case "dropped": ColumnDropped.Add(m); break;
                default: ColumnWishlist.Add(m); break;
            }
        }
    }

    public int WeekMinutes
    {
        get
        {
            var weekStart = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
            return Data.Entertainment.Sessions.Where(s => DateTime.TryParse(s.Date, out var d) && d >= weekStart).Sum(s => s.Minutes);
        }
    }
    public int MonthMinutes => Data.Entertainment.Sessions.Where(s =>
        !string.IsNullOrEmpty(s.Date) && s.Date.StartsWith(DateTime.Today.ToString("yyyy-MM"))).Sum(s => s.Minutes);
    public int PlayingCount => Data.Entertainment.Library.Count(m => m.Status == "playing");
    public int WishlistCount => Data.Entertainment.Library.Count(m => m.Status == "wishlist");
    public string EntertainStatText => $"本周 {WeekMinutes / 60}小时{WeekMinutes % 60}分 · 本月 {MonthMinutes / 60}小时 · 在玩 {PlayingCount} · 想玩 {WishlistCount}";

    private void RaiseEntertainStats()
    {
        RebuildBoard();
        RebuildTypeStats();
        Raise(nameof(WeekMinutes)); Raise(nameof(MonthMinutes));
        Raise(nameof(PlayingCount)); Raise(nameof(WishlistCount)); Raise(nameof(EntertainStatText));
    }

    public RelayCommand AddMediaCommand => new(() =>
    {
        if (string.IsNullOrWhiteSpace(MediaTitle)) return;
        Data.Entertainment.Library.Add(new MediaItem
        {
            Id = Helper.NewId(), Title = MediaTitle.Trim(), Type = MediaType, Status = MediaStatus,
            Platform = MediaPlatform, Rating = double.TryParse(MediaRating, out var r) ? r : 0,
            Price = MediaPrice,
        });
        MediaTitle = MediaPlatform = MediaRating = MediaPrice = "";
        MarkDirty(); RefreshM7();
    });

    public RelayCommand SetMediaStatusCommand => new(parameter =>
    {
        if (parameter is not object[] arr || arr.Length < 2 || arr[0] is not MediaItem m || arr[1] is not string status) return;
        m.Status = status;
        if (status == "playing" && string.IsNullOrEmpty(m.StartedAt)) m.StartedAt = Helper.Today();
        if (status == "finished" && string.IsNullOrEmpty(m.FinishedAt)) m.FinishedAt = Helper.Today();
        MarkDirty(); RefreshM7();
    });

    public RelayCommand MoveToPlayingCommand => new(parameter =>
    {
        if (parameter is not MediaItem m) return;
        m.Status = "playing";
        if (string.IsNullOrEmpty(m.StartedAt)) m.StartedAt = Helper.Today();
        MarkDirty(); RefreshM7();
    });

    public RelayCommand DeleteMediaCommand => new(parameter =>
    {
        if (parameter is not MediaItem m) return;
        if (MessageBox.Show($"删除「{m.Title}」？相关时长记录会保留。", "确认删除",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        Data.Entertainment.Library.Remove(m);
        MarkDirty(); RefreshM7();
    });

    public RelayCommand AddSessionQuickCommand => new(() =>
    {
        if (string.IsNullOrEmpty(SessionItemId)) return;
        Data.Entertainment.Sessions.Add(new MediaSession
        {
            Id = Helper.NewId(), ItemId = SessionItemId,
            Date = string.IsNullOrEmpty(SessionDate) ? Helper.Today() : SessionDate,
            Minutes = int.TryParse(SessionMinutes, out var min) ? min : 30,
        });
        MarkDirty(); RefreshM7();
    });

    public RelayCommand Add30MinCommand => new(parameter =>
    {
        if (parameter is not MediaItem item) return;
        Data.Entertainment.Sessions.Add(new MediaSession
        {
            Id = Helper.NewId(), ItemId = item.Id, Date = Helper.Today(), Minutes = 30,
        });
        MarkDirty(); RefreshM7();
    });

    public RelayCommand DeleteSessionCommand2 => new(parameter =>
    {
        if (parameter is not MediaSession s) return;
        Data.Entertainment.Sessions.Remove(s);
        MarkDirty(); RefreshM7();
    });

    public string ItemTitleById(string? id) => Data.Entertainment.Library.FirstOrDefault(m => m.Id == id)?.Title ?? "已删除的条目";

    public int TypeMinutes(string type)
    {
        var ids = Data.Entertainment.Library.Where(m => m.Type == type).Select(m => m.Id).ToList();
        return Data.Entertainment.Sessions.Where(s => ids.Contains(s.ItemId)).Sum(s => s.Minutes);
    }

    public sealed class TypeStatVm
    {
        public string TypeName { get; init; } = "";
        public int Minutes { get; init; }
        public int Percent { get; init; }
    }

    public ObservableCollection<TypeStatVm> TypeStats { get; } = new();

    private void RebuildTypeStats()
    {
        TypeStats.Clear();
        var all = new[] { "game", "movie", "tv", "book" };
        var total = all.Sum(TypeMinutes);
        foreach (var t in all)
        {
            var min = TypeMinutes(t);
            TypeStats.Add(new TypeStatVm
            {
                TypeName = t switch { "game" => "游戏", "movie" => "电影", "tv" => "剧集", _ => "书" },
                Minutes = min,
                Percent = total == 0 ? 0 : (int)Math.Round(min * 100.0 / total),
            });
        }
    }
}
