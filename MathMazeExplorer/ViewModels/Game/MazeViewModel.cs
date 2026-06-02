using MathMazeExplorer.Infrastructure;
using MathMazeExplorer.Models;
using MathMazeExplorer.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace MathMazeExplorer.ViewModels.Game;

/// <summary>
/// Модель представлення для процесу гри в лабіринт, обробки рухів, таймера та розв'язання головоломок.
/// </summary>
public class MazeViewModel : ObservableObject
{
    private readonly DataStore _store = DataStore.Instance;
    private readonly System.Windows.Threading.DispatcherTimer _timer;

    private MazeLevel? _level;
    private GameSession? _session;
    private List<PuzzlePlacement> _placements = [];
    private bool _hasKey;

    private int _playerX, _playerY;
    private int _score, _moves;
    private double _timeRemaining;
    private bool _isCompleted, _isPuzzleLocked;
    private string _statusMessage = string.Empty;
    private MathPuzzle? _currentPuzzle;
    private string _puzzleAnswer = string.Empty;
    private string _puzzleError  = string.Empty;
    private string _hintText     = string.Empty;

    public ObservableCollection<MazeCellViewModel> Cells { get; } = [];
    public int GridColumns { get; private set; }
    public int GridRows    { get; private set; }

    public int PlayerX         { get => _playerX;        private set => Set(ref _playerX, value); }
    public int PlayerY         { get => _playerY;        private set => Set(ref _playerY, value); }
    public int Score           { get => _score;          private set { Set(ref _score, value); RaiseCommandStates(); } }
    public int Moves           { get => _moves;          private set => Set(ref _moves, value); }
    public double TimeRemaining{ get => _timeRemaining;  private set => Set(ref _timeRemaining, value); }
    public bool IsCompleted    { get => _isCompleted;    private set => Set(ref _isCompleted, value); }
    public bool IsPuzzleLocked { get => _isPuzzleLocked; private set { Set(ref _isPuzzleLocked, value); RaiseCommandStates(); } }
    public string StatusMessage{ get => _statusMessage;  private set => Set(ref _statusMessage, value); }
    public MathPuzzle? CurrentPuzzle { get => _currentPuzzle; private set => Set(ref _currentPuzzle, value); }
    public string PuzzleAnswer { get => _puzzleAnswer;   set => Set(ref _puzzleAnswer, value); }
    public string PuzzleError  { get => _puzzleError;    private set => Set(ref _puzzleError, value); }
    public string HintText     { get => _hintText;       private set => Set(ref _hintText, value); }
    public string TimeDisplay  => TimeSpan.FromSeconds(TimeRemaining).ToString(@"mm\:ss");

    public ICommand MoveUpCommand       { get; }
    public ICommand MoveDownCommand     { get; }
    public ICommand MoveLeftCommand     { get; }
    public ICommand MoveRightCommand    { get; }
    public ICommand SubmitAnswerCommand { get; }
    public ICommand SkipPuzzleCommand   { get; }
    public ICommand GetHintCommand      { get; }

    public MazeViewModel()
    {
        MoveUpCommand    = new RelayCommand(() => TryMove(0, -1),  () => !IsPuzzleLocked && !IsCompleted);
        MoveDownCommand  = new RelayCommand(() => TryMove(0, 1),   () => !IsPuzzleLocked && !IsCompleted);
        MoveLeftCommand  = new RelayCommand(() => TryMove(-1, 0),  () => !IsPuzzleLocked && !IsCompleted);
        MoveRightCommand = new RelayCommand(() => TryMove(1, 0),   () => !IsPuzzleLocked && !IsCompleted);
        SubmitAnswerCommand = new RelayCommand(SubmitAnswer, () => IsPuzzleLocked);
        SkipPuzzleCommand   = new RelayCommand(SkipPuzzle,   () => IsPuzzleLocked);
        GetHintCommand      = new RelayCommand(GetHint,      () => IsPuzzleLocked && string.IsNullOrEmpty(HintText) && Score >= 5);

        _timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += OnTimerTick;

        MainViewModel.ThemeChanged += OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        foreach (var cell in Cells)
        {
            cell.RefreshBackground();
        }
    }

    /// <summary>
    /// Завантажує рівень лабіринту та ініціалізує ігрову сесію користувача.
    /// </summary>
    public async Task LoadLevelAsync(MazeLevel level)
    {
        _level = level;
        GridColumns = level.GridWidth;
        GridRows    = level.GridHeight;
        OnPropertyChanged(nameof(GridColumns));
        OnPropertyChanged(nameof(GridRows));

        _placements = await _store.Placements.QueryAsync(p => p.LevelId == level.Id);

        Cells.Clear();
        for (int y = 0; y < level.GridHeight; y++)
        {
            for (int x = 0; x < level.GridWidth; x++)
            {
                char ch = level.GetCell(x, y);
                var cell = new MazeCellViewModel
                {
                    X    = x,
                    Y    = y,
                    Type = MapCharToCell(ch == 'S' ? ' ' : ch)
                };
                Cells.Add(cell);
            }
        }

        var user = SessionManager.Current.CurrentUser!;
        _session = new GameSession
        {
            UserId       = user.Id,
            LevelId      = level.Id,
            CurrentX     = level.StartX,
            CurrentY     = level.StartY,
            TimeRemaining= 300
        };
        await _store.Sessions.SaveAsync(_session, s => s.Id == _session.Id);

        PlayerX = _session.CurrentX;
        PlayerY = _session.CurrentY;
        TimeRemaining = _session.TimeRemaining;
        Score = 0; Moves = 0; _hasKey = false;
        IsCompleted = false; IsPuzzleLocked = false;
        StatusMessage = "Пересувайся за допомогою кнопок або клавіш ↑↓←→";

        GetCell(PlayerX, PlayerY).HasPlayer = true;
        _timer.Start();

        await LogAction(ActionType.Move, $"Рівень розпочато: {level.Name}");
    }

    /// <summary>
    /// Перевіряє можливість та виконує переміщення гравця в заданому напрямку.
    /// </summary>
    private void TryMove(int dx, int dy)
    {
        if (_level is null || IsPuzzleLocked || IsCompleted) return;

        int nx = PlayerX + dx;
        int ny = PlayerY + dy;

        if (nx < 0 || nx >= GridColumns || ny < 0 || ny >= GridRows)
        {
            StatusMessage = "Вийти за межі лабіринту неможливо!";
            return;
        }

        char cell = _level.GetCell(nx, ny);

        if (cell == 'W')
        {
            StatusMessage = "Тут стіна!";
            return;
        }

        if (cell == 'D' && !_hasKey)
        {
            StatusMessage = "Потрібен ключ 🗝 для відкриття дверей!";
            return;
        }

        GetCell(PlayerX, PlayerY).HasPlayer = false;
        PlayerX = nx;
        PlayerY = ny;
        Moves++;

        var target = GetCell(nx, ny);
        target.HasPlayer = true;

        if (cell == 'P')
        {
            var placement = _placements.FirstOrDefault(p => p.X == nx && p.Y == ny && !p.IsSolved);
            if (placement is not null)
            {
                IsPuzzleLocked = true;
                _ = TriggerPuzzleAsync(placement);
            }
            else
            {
                StatusMessage = "Ворота вже відчинені ✅";
                _ = HandleCellInteractionAsync(nx, ny, ' ');
            }
        }
        else
        {
            _ = HandleCellInteractionAsync(nx, ny, cell);
        }
    }

    /// <summary>
    /// Обробяє взаємодію гравця з особливими об'єктами (ключі, двері, фініш).
    /// </summary>
    private async Task HandleCellInteractionAsync(int x, int y, char cell)
    {
        await UpdateSessionAsync();

        switch (cell)
        {
            case 'G':
                await HandleGoalReached();
                break;
            case 'K':
                _hasKey = true;
                _level!.SetCell(x, y, ' ');
                GetCell(x, y).Type = CellType.Empty;
                StatusMessage = "Ключ підібрано 🗝!";
                await LogAction(ActionType.Move, "Підібрано ключ");
                break;
            case 'D':
                _level!.SetCell(x, y, ' ');
                GetCell(x, y).Type = CellType.Empty;
                _hasKey = false;
                StatusMessage = "Двері відчинено 🔓!";
                await LogAction(ActionType.Move, "Двері відчинено");
                break;
            default:
                StatusMessage = $"Крок {Moves}";
                await LogAction(ActionType.Move, $"({x},{y})");
                break;
        }
    }

    /// <summary>
    /// Зупиняє таймер та завантажує головоломку на шляху гравця.
    /// </summary>
    private async Task TriggerPuzzleAsync(PuzzlePlacement placement)
    {
        _timer.Stop();

        await Task.Delay(50);

        var puzzle = await _store.Puzzles.GetByIdAsync(p => p.Id == placement.PuzzleId);
        if (puzzle is null)
        {
            puzzle = MathPuzzle.Generate(SessionManager.Current.CurrentUser!.AgeGroup, _level!.Id);
            await _store.Puzzles.SaveAsync(puzzle, p => p.Id == puzzle.Id);
            placement.PuzzleId = puzzle.Id;
            await _store.Placements.SaveAsync(placement, pl => pl.Id == placement.Id);
        }

        CurrentPuzzle = puzzle;
        PuzzleAnswer  = string.Empty;
        PuzzleError   = string.Empty;
        HintText      = string.Empty;
        StatusMessage  = "🔒 Розв'яжи задачу для продовження!";
    }

    /// <summary>
    /// Перевіряє правильність введеної відповіді та нараховує/знімає очки.
    /// </summary>
    private void SubmitAnswer()
    {
        if (CurrentPuzzle is null) return;

        string trimmed = PuzzleAnswer.Trim();
        if (trimmed.Equals(CurrentPuzzle.CorrectAnswer, StringComparison.OrdinalIgnoreCase))
        {
            int earned = CurrentPuzzle.Points;
            Score += earned;
            UnlockCurrentGate();

            CurrentPuzzle  = null;
            IsPuzzleLocked = false;
            StatusMessage  = $"✅ Правильно! +{earned} очок";
            _timer.Start();
            _ = LogAction(ActionType.SolveAttempt, $"Правильна відповідь. +{earned}");
            _ = UpdateSessionAsync();
        }
        else
        {
            PuzzleError = "❌ Невірно! Спробуй ще раз.";
            Score = Math.Max(0, Score - 2);
            _ = LogAction(ActionType.Fail, $"Невірна відповідь: {trimmed}");
        }
    }

    /// <summary>
    /// Пропускає поточну головоломку із накладенням штрафу на рахунок.
    /// </summary>
    private void SkipPuzzle()
    {
        Score = Math.Max(0, Score - 10);
        IsPuzzleLocked = false;
        CurrentPuzzle  = null;
        StatusMessage  = "⚠️ Пропущено (-10 очок). Ти можеш повернутись і спробувати знову.";
        _timer.Start();
        _ = LogAction(ActionType.Fail, "Головоломку пропущено");
    }

    /// <summary>
    /// Генерує підказку до головоломки в обмін на очки досвіду.
    /// </summary>
    private void GetHint()
    {
        if (CurrentPuzzle is null) return;

        Score = Math.Max(0, Score - 5);

        string ans = CurrentPuzzle.CorrectAnswer.Trim();
        if (double.TryParse(ans, out double num))
        {
            int rounded = (int)Math.Round(num);
            bool isEven = rounded % 2 == 0;
            int minVal = rounded - 3;
            int maxVal = rounded + 3;
            HintText = $"💡 Підказка (-5 очок): Число є {(isEven ? "парним" : "непарним")} і лежить в межах від {minVal} до {maxVal}.";
        }
        else
        {
            HintText = $"💡 Підказка (-5 очок): Відповідь починається на '{ans[0]}' і має довжину {ans.Length} симв.";
        }
        _ = LogAction(ActionType.Fail, "Використано підказку");
        RaiseCommandStates();
    }

    /// <summary>
    /// Відчиняє прохід на карті після правильного розв'язку головоломки.
    /// </summary>
    private void UnlockCurrentGate()
    {
        var placement = _placements.FirstOrDefault(p => p.X == PlayerX && p.Y == PlayerY && !p.IsSolved);
        if (placement is null) return;
        placement.IsSolved = true;
        _level!.SetCell(PlayerX, PlayerY, ' ');
        GetCell(PlayerX, PlayerY).Type = CellType.Empty;
        _ = _store.Placements.SaveAsync(placement, pl => pl.Id == placement.Id);
    }

    /// <summary>
    /// Нараховує фінальні бонуси та фіксує успішне завершення лабіринту.
    /// </summary>
    private async Task HandleGoalReached()
    {
        _timer.Stop();
        IsCompleted = true;

        int timeBonus    = (int)(TimeRemaining / 10);
        int movePenalty  = Moves / 5;
        int finalScore   = Score + _level!.RewardPoints + timeBonus - movePenalty;
        Score = Math.Max(0, finalScore);

        var user = SessionManager.Current.CurrentUser!;
        if (!user.LevelProgress.TryGetValue(_level.Id, out int best) || Score > best)
            user.LevelProgress[_level.Id] = Score;
        user.TotalScore += Score;
        await _store.Users.SaveAsync(user, u => u.Id == user.Id);

        _session!.IsCompleted  = true;
        _session.CurrentScore  = Score;
        await _store.Sessions.SaveAsync(_session, s => s.Id == _session.Id);

        await CheckAchievementsAsync(user);
        await LogAction(ActionType.LevelComplete, $"Фінальний рахунок: {Score}");
        StatusMessage = $"🏆 Рівень пройдено! Рахунок: {Score}";
    }

    /// <summary>
    /// Перевіряє та видає досягнення гравцеві відповідно до його результатів.
    /// </summary>
    private async Task CheckAchievementsAsync(User user)
    {
        var existing = await _store.Achievements.QueryAsync(a => a.UserId == user.Id);
        var titles   = existing.Select(a => a.Title).ToHashSet();

        async Task Grant(string title, string desc)
        {
            if (titles.Contains(title)) return;
            var ach = new UserAchievement { UserId = user.Id, Title = title, Description = desc };
            await _store.Achievements.SaveAsync(ach, a => a.Id == ach.Id);
        }

        if (Score >= 100) await Grant("Сотня!", "Набрати 100+ очок за один рівень");
        if (Moves <= 30)  await Grant("Ефективний шлях", "Пройти рівень менш ніж за 30 кроків");
        if (TimeRemaining >= 200) await Grant("Блискавка ⚡", "Пройти рівень з 200+ секундами запасу");
        if (user.LevelProgress.Count >= 3) await Grant("Дослідник", "Пройти щонайменше 3 рівні");
        if (user.TotalScore >= 500) await Grant("Математичний геній 🧠", "Набрати 500+ очок загалом");
    }

    /// <summary>
    /// Оновлює час сесії щосекунди та зупиняє гру у разі завершення часу.
    /// </summary>
    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (TimeRemaining <= 0)
        {
            _timer.Stop();
            IsCompleted   = true;
            IsPuzzleLocked = false;
            StatusMessage = "⏰ Час вийшов! Спробуй ще раз.";
            return;
        }
        TimeRemaining--;
        OnPropertyChanged(nameof(TimeDisplay));
        _ = UpdateSessionAsync();
    }

    private MazeCellViewModel GetCell(int x, int y) => Cells[y * GridColumns + x];

    private static CellType MapCharToCell(char c) => c switch
    {
        'W' => CellType.Wall,
        'G' => CellType.Goal,
        'P' => CellType.PuzzleGate,
        'K' => CellType.Key,
        'D' => CellType.LockedDoor,
        _   => CellType.Empty
    };

    private async Task UpdateSessionAsync()
    {
        if (_session is null) return;
        _session.CurrentX      = PlayerX;
        _session.CurrentY      = PlayerY;
        _session.MovesCount    = Moves;
        _session.CurrentScore  = Score;
        _session.TimeRemaining = TimeRemaining;
        await _store.Sessions.SaveAsync(_session, s => s.Id == _session.Id);
    }

    private async Task LogAction(ActionType type, string details)
    {
        if (_session is null) return;
        var log = new ActionLog { SessionId = _session.Id, ActionType = type, Details = details };
        await _store.Logs.SaveAsync(log, l => l.Id == log.Id);
    }

    private void RaiseCommandStates()
    {
        (MoveUpCommand    as RelayCommand)?.RaiseCanExecuteChanged();
        (MoveDownCommand  as RelayCommand)?.RaiseCanExecuteChanged();
        (MoveLeftCommand  as RelayCommand)?.RaiseCanExecuteChanged();
        (MoveRightCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (SubmitAnswerCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (SkipPuzzleCommand   as RelayCommand)?.RaiseCanExecuteChanged();
        (GetHintCommand      as RelayCommand)?.RaiseCanExecuteChanged();
    }

    /// <summary>
    /// Обробляє натискання клавіш керування на клавіатурі (стрілки/WASD/Enter/Esc).
    /// </summary>
    public bool HandleKey(System.Windows.Input.Key key)
    {
        if (IsPuzzleLocked)
        {
            if (key == System.Windows.Input.Key.Enter)  { SubmitAnswerCommand.Execute(null); return true; }
            if (key == System.Windows.Input.Key.Escape) { SkipPuzzleCommand.Execute(null); return true; }
            return false;
        }
        switch (key)
        {
            case System.Windows.Input.Key.Up    or System.Windows.Input.Key.W: MoveUpCommand.Execute(null);    return true;
            case System.Windows.Input.Key.Down  or System.Windows.Input.Key.S: MoveDownCommand.Execute(null);  return true;
            case System.Windows.Input.Key.Left  or System.Windows.Input.Key.A: MoveLeftCommand.Execute(null);  return true;
            case System.Windows.Input.Key.Right or System.Windows.Input.Key.D: MoveRightCommand.Execute(null); return true;
        }
        return false;
    }

    /// <summary>
    /// Звільняє ресурси таймера та відписується від подій.
    /// </summary>
    public void Cleanup()
    {
        _timer.Stop();
        MainViewModel.ThemeChanged -= OnThemeChanged;
    }
}
