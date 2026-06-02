using MathMazeExplorer.Infrastructure;
using MathMazeExplorer.Models;
using MathMazeExplorer.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace MathMazeExplorer.ViewModels.Dashboard;

/// <summary>
/// Модель представлення для головної панелі користувача (дашборду), що відображає статистику, лідерів, досягнення та цікаві факти.
/// </summary>
public class DashboardViewModel : ObservableObject
{
    private readonly DataStore _store = DataStore.Instance;

    private int _availableLevels;
    private int _completedLevels;
    private int _playedSessions;
    private int _bestScore;
    private int _lastScore;
    private bool _isBusy;
    private ObservableCollection<UserAchievement> _achievements = [];
    private string _activeSection = "dashboard";
    private string _dailyMathFact = string.Empty;

    public string DailyMathFact
    {
        get => _dailyMathFact;
        private set => Set(ref _dailyMathFact, value);
    }

    public User? CurrentUser => SessionManager.Current.CurrentUser;
    public bool IsAdmin => CurrentUser?.IsAdmin == true;

    public string ActiveSection
    {
        get => _activeSection;
        private set => Set(ref _activeSection, value);
    }

    public int AvailableLevels
    {
        get => _availableLevels;
        private set { Set(ref _availableLevels, value); OnPropertyChanged(nameof(ProgressPercent)); }
    }

    public int CompletedLevels
    {
        get => _completedLevels;
        private set { Set(ref _completedLevels, value); OnPropertyChanged(nameof(ProgressPercent)); }
    }

    public int PlayedSessions
    {
        get => _playedSessions;
        private set => Set(ref _playedSessions, value);
    }

    public int BestScore
    {
        get => _bestScore;
        private set => Set(ref _bestScore, value);
    }

    public int LastScore
    {
        get => _lastScore;
        private set => Set(ref _lastScore, value);
    }

    public int TotalScore => CurrentUser?.TotalScore ?? 0;

    public string RankName => TotalScore switch
    {
        >= 1000 => "🧠 Математичний Геній",
        >= 500  => "🎓 Знавець Лабіринтів",
        >= 100  => "🔍 Дослідник",
        _       => "🌱 Початківець"
    };

    public int ProgressPercent =>
        AvailableLevels == 0 ? 0 : Math.Clamp((int)Math.Round(CompletedLevels * 100.0 / AvailableLevels), 0, 100);

    public bool IsBusy
    {
        get => _isBusy;
        private set => Set(ref _isBusy, value);
    }

    public ObservableCollection<UserAchievement> Achievements
    {
        get => _achievements;
        private set => Set(ref _achievements, value);
    }

    private ObservableCollection<User> _topUsers = [];
    public ObservableCollection<User> TopUsers
    {
        get => _topUsers;
        private set => Set(ref _topUsers, value);
    }

    public ICommand PlayCommand        { get; }
    public ICommand ProfileCommand     { get; }
    public ICommand LeaderboardCommand { get; }
    public ICommand AdminPanelCommand  { get; }
    public ICommand LogoutCommand      { get; }
    public ICommand RefreshCommand     { get; }
    public ICommand AboutAppCommand    { get; }

    public event Action? PlayRequested;
    public event Action? AdminPanelRequested;
    public event Action? LogoutRequested;
    public event Action? LeaderboardRequested;
    public event Action? AboutAppRequested;

    public DashboardViewModel()
    {
        PlayCommand = new RelayCommand(() =>
        {
            ActiveSection = "play";
            PlayRequested?.Invoke();
        });

        ProfileCommand = new RelayCommand(async () =>
        {
            ActiveSection = "profile";
            await LoadStatsAsync();
        });

        LeaderboardCommand = new RelayCommand(() =>
        {
            ActiveSection = "leaderboard";
            LeaderboardRequested?.Invoke();
        });

        AboutAppCommand = new RelayCommand(() => AboutAppRequested?.Invoke());

        AdminPanelCommand = new RelayCommand(
            () =>
            {
                ActiveSection = "admin";
                AdminPanelRequested?.Invoke();
            },
            () => IsAdmin);

        LogoutCommand = new RelayCommand(() =>
        {
            SessionManager.Current.Logout();
            LogoutRequested?.Invoke();
        });

        RefreshCommand = new RelayCommand(async () =>
        {
            ActiveSection = "dashboard";
            await LoadStatsAsync();
        });

        LoadDailyMathFact();
        MainViewModel.LanguageChanged += OnLanguageChanged;
    }

    /// <summary>
    /// Ініціалізує та завантажує актуальну статистику гравця.
    /// </summary>
    public async Task InitializeAsync()
    {
        ActiveSection = "dashboard";
        await LoadStatsAsync();
    }

    /// <summary>
    /// Завантажує прогрес рівнів, ігрові сесії, досягнення та таблицю лідерів з бази даних.
    /// </summary>
    private async Task LoadStatsAsync()
    {
        var user = CurrentUser;
        if (user is null)
        {
            AvailableLevels = 0;
            CompletedLevels = 0;
            PlayedSessions  = 0;
            BestScore       = 0;
            LastScore       = 0;
            return;
        }

        IsBusy = true;
        try
        {
            await Task.Delay(50);

            var levels = await _store.Levels.QueryAsync(l => l.AgeGroup == user.AgeGroup);
            var sessions = await _store.Sessions.QueryAsync(
                s => s.UserId == user.Id,
                orderBy: s => s.StartedAt,
                descending: true);

            var achievements = await _store.Achievements.QueryAsync(a => a.UserId == user.Id);

            AvailableLevels = levels.Count;
            CompletedLevels = sessions.Where(s => s.IsCompleted).Select(s => s.LevelId).Distinct().Count();
            PlayedSessions  = sessions.Count;
            BestScore       = sessions.Count == 0 ? 0 : sessions.Max(s => s.CurrentScore);
            LastScore       = sessions.FirstOrDefault()?.CurrentScore ?? 0;

            Achievements = new ObservableCollection<UserAchievement>(achievements.OrderByDescending(a => a.UnlockedAt));
            OnPropertyChanged(nameof(TotalScore));
            OnPropertyChanged(nameof(RankName));

            var allUsers = await _store.Users.GetAllAsync();
            TopUsers = new ObservableCollection<User>(allUsers.OrderByDescending(u => u.TotalScore).Take(10));
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Завантажує випадковий/щоденний математичний цікавий факт відповідно до мови інтерфейсу.
    /// </summary>
    private void LoadDailyMathFact()
    {
        int day = DateTime.Today.DayOfYear;
        string key = $"MathFact_{day % 10}";
        DailyMathFact = (System.Windows.Application.Current?.TryFindResource(key) as string) ?? "Math is the language of the universe! 🌌";
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        LoadDailyMathFact();
    }

    public void Cleanup()
    {
        MainViewModel.LanguageChanged -= OnLanguageChanged;
    }
}
