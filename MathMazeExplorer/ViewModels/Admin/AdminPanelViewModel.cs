using MathMazeExplorer.Infrastructure;
using MathMazeExplorer.Models;
using MathMazeExplorer.Services;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;

namespace MathMazeExplorer.ViewModels.Admin;

/// <summary>
/// Модель представлення для панелі адміністратора, яка дозволяє керувати користувачами, рівнями та головоломками.
/// </summary>
public class AdminPanelViewModel : ObservableObject
{
    private readonly DataStore _store = DataStore.Instance;

    private ObservableCollection<User>       _users   = [];
    private ObservableCollection<MazeLevel>  _levels  = [];
    private ObservableCollection<MathPuzzle> _puzzles = [];

    private User?       _selectedUser;
    private MazeLevel?  _selectedLevel;
    private MathPuzzle? _selectedPuzzle;

    private string     _userSearch   = string.Empty;
    private string     _levelSearch  = string.Empty;
    private string     _puzzleSearch = string.Empty;

    private AgeGroup?   _userGroupFilter;
    private AgeGroup?   _levelGroupFilter;
    private Difficulty? _diffFilter;

    private int _userPage   = 1, _userTotalPages   = 1;
    private int _levelPage  = 1, _levelTotalPages  = 1;
    private int _puzzlePage = 1, _puzzleTotalPages = 1;
    private int _userPageSize = 10;

    private string _statusMessage = string.Empty;
    private bool   _isBusy;

    private AgeGroup  _newLevelGroup      = AgeGroup.Kids;
    private string    _newLevelName       = string.Empty;
    private int       _newLevelWidth      = 13;
    private int       _newLevelHeight     = 11;
    private int       _newLevelPuzzles    = 2;
    private int       _newLevelKeys       = 1;
    private int       _newLevelDoors      = 1;

    public ObservableCollection<User>       Users   { get => _users;   private set => Set(ref _users, value); }
    public ObservableCollection<MazeLevel>  Levels  { get => _levels;  private set => Set(ref _levels, value); }
    public ObservableCollection<MathPuzzle> Puzzles { get => _puzzles; private set => Set(ref _puzzles, value); }

    public User?       SelectedUser   { get => _selectedUser;  set => Set(ref _selectedUser, value); }
    public MazeLevel?  SelectedLevel  { get => _selectedLevel; set => Set(ref _selectedLevel, value); }
    public MathPuzzle? SelectedPuzzle { get => _selectedPuzzle;set => Set(ref _selectedPuzzle, value); }

    public string UserSearch  { get => _userSearch;  set { Set(ref _userSearch, value);  _ = LoadUsersAsync(); } }
    public string LevelSearch { get => _levelSearch; set { Set(ref _levelSearch, value); _ = LoadLevelsAsync(); } }
    public string PuzzleSearch{ get => _puzzleSearch;set { Set(ref _puzzleSearch, value);_ = LoadPuzzlesAsync(); } }

    public AgeGroup?   UserGroupFilter  { get => _userGroupFilter;  set { Set(ref _userGroupFilter, value);  _ = LoadUsersAsync(); } }
    public AgeGroup?   LevelGroupFilter { get => _levelGroupFilter; set { Set(ref _levelGroupFilter, value); _ = LoadLevelsAsync(); } }
    public Difficulty? DiffFilter       { get => _diffFilter;       set { Set(ref _diffFilter, value);       _ = LoadPuzzlesAsync(); } }

    public int UserPage   { get => _userPage;   private set { Set(ref _userPage, value);   OnPropertyChanged(nameof(UserPageInfo)); } }
    public int LevelPage  { get => _levelPage;  private set { Set(ref _levelPage, value);  OnPropertyChanged(nameof(LevelPageInfo)); } }
    public int PuzzlePage { get => _puzzlePage; private set { Set(ref _puzzlePage, value); OnPropertyChanged(nameof(PuzzlePageInfo)); } }

    public int PageSize { get => _userPageSize; set { Set(ref _userPageSize, value); _ = LoadAllAsync(); } }

    public string UserPageInfo   => $"{UserPage}/{_userTotalPages}";
    public string LevelPageInfo  => $"{LevelPage}/{_levelTotalPages}";
    public string PuzzlePageInfo => $"{PuzzlePage}/{_puzzleTotalPages}";

    public string StatusMessage { get => _statusMessage; private set => Set(ref _statusMessage, value); }
    public bool   IsBusy        { get => _isBusy;        private set => Set(ref _isBusy, value); }

    public AgeGroup NewLevelGroup
    {
        get => _newLevelGroup;
        set => Set(ref _newLevelGroup, value);
    }

    public string NewLevelName
    {
        get => _newLevelName;
        set => Set(ref _newLevelName, value);
    }

    public int NewLevelWidth
    {
        get => _newLevelWidth;
        set => Set(ref _newLevelWidth, value < 9 ? 9 : value % 2 == 0 ? value + 1 : value);
    }

    public int NewLevelHeight
    {
        get => _newLevelHeight;
        set => Set(ref _newLevelHeight, value < 9 ? 9 : value % 2 == 0 ? value + 1 : value);
    }

    public int NewLevelPuzzles
    {
        get => _newLevelPuzzles;
        set => Set(ref _newLevelPuzzles, Math.Clamp(value, 0, 6));
    }

    public int NewLevelKeys
    {
        get => _newLevelKeys;
        set => Set(ref _newLevelKeys, Math.Clamp(value, 0, 3));
    }

    public int NewLevelDoors
    {
        get => _newLevelDoors;
        set => Set(ref _newLevelDoors, Math.Clamp(value, 0, 3));
    }

    private string _newPuzzleQuestion = string.Empty;
    public string NewPuzzleQuestion { get => _newPuzzleQuestion; set => Set(ref _newPuzzleQuestion, value); }
    
    private string _newPuzzleAnswer = string.Empty;
    public string NewPuzzleAnswer { get => _newPuzzleAnswer; set => Set(ref _newPuzzleAnswer, value); }
    
    private int _newPuzzlePoints = 10;
    public int NewPuzzlePoints { get => _newPuzzlePoints; set => Set(ref _newPuzzlePoints, value); }
    
    private Difficulty _newPuzzleDifficulty = Difficulty.Medium;
    public Difficulty NewPuzzleDifficulty { get => _newPuzzleDifficulty; set => Set(ref _newPuzzleDifficulty, value); }

    public IEnumerable<AgeGroup?>  AgeGroupFilters   { get; } = [null, ..Enum.GetValues<AgeGroup>().Cast<AgeGroup?>()];
    public IEnumerable<Difficulty?> DifficultyFilters { get; } = [null, ..Enum.GetValues<Difficulty>().Cast<Difficulty?>()];
    public IEnumerable<AgeGroup>   AgeGroupValues    { get; } = Enum.GetValues<AgeGroup>();
    public IEnumerable<int>        PageSizeOptions   { get; } = [10, 20, 50];

    public ICommand RefreshCommand           { get; }
    public ICommand UserNextPageCommand      { get; }
    public ICommand UserPrevPageCommand      { get; }
    public ICommand LevelNextPageCommand     { get; }
    public ICommand LevelPrevPageCommand     { get; }
    public ICommand PuzzleNextPageCommand    { get; }
    public ICommand PuzzlePrevPageCommand    { get; }
    public ICommand DeleteUserCommand        { get; }
    public ICommand DeleteLevelCommand       { get; }
    public ICommand DeletePuzzleCommand      { get; }
    public ICommand ExportLevelsCommand      { get; }
    public ICommand ImportLevelsCommand      { get; }
    public ICommand GenerateAndAddLevelCommand { get; }
    public ICommand EditLevelInEditorCommand { get; }
    public ICommand EditPuzzleCommand        { get; }
    public ICommand AddPuzzleCommand         { get; }
    public ICommand LogoutCommand            { get; }

    public event Action? LogoutRequested;
    public event Action<MazeLevel>? EditLevelRequested;
    public event Action<MathPuzzle>? EditPuzzleRequested;

    public AdminPanelViewModel()
    {
        RefreshCommand = new RelayCommand(async () => await LoadAllAsync());

        UserNextPageCommand   = new RelayCommand(() => { _userPage++;   _ = LoadUsersAsync(); }, () => _userPage < _userTotalPages);
        UserPrevPageCommand   = new RelayCommand(() => { _userPage--;   _ = LoadUsersAsync(); }, () => _userPage > 1);
        LevelNextPageCommand  = new RelayCommand(() => { _levelPage++;  _ = LoadLevelsAsync(); }, () => _levelPage < _levelTotalPages);
        LevelPrevPageCommand  = new RelayCommand(() => { _levelPage--;  _ = LoadLevelsAsync(); }, () => _levelPage > 1);
        PuzzleNextPageCommand = new RelayCommand(() => { _puzzlePage++; _ = LoadPuzzlesAsync(); }, () => _puzzlePage < _puzzleTotalPages);
        PuzzlePrevPageCommand = new RelayCommand(() => { _puzzlePage--; _ = LoadPuzzlesAsync(); }, () => _puzzlePage > 1);

        DeleteUserCommand   = new RelayCommand(async () => await DeleteUserAsync(),   () => SelectedUser is not null);
        DeleteLevelCommand  = new RelayCommand(async () => await DeleteLevelAsync(),  () => SelectedLevel is not null);
        DeletePuzzleCommand = new RelayCommand(async () => await DeletePuzzleAsync(), () => SelectedPuzzle is not null);

        ExportLevelsCommand       = new RelayCommand(async () => await ExportLevelsAsync());
        ImportLevelsCommand       = new RelayCommand(async () => await ImportLevelsAsync());
        GenerateAndAddLevelCommand= new RelayCommand(async () => await GenerateAndAddLevelAsync());
        
        AddPuzzleCommand = new RelayCommand(async () => await AddPuzzleAsync(), () => !string.IsNullOrWhiteSpace(NewPuzzleQuestion) && !string.IsNullOrWhiteSpace(NewPuzzleAnswer));

        EditLevelInEditorCommand = new RelayCommand(
            () => EditLevelRequested?.Invoke(SelectedLevel!),
            () => SelectedLevel is not null);

        EditPuzzleCommand = new RelayCommand(
            () => EditPuzzleRequested?.Invoke(SelectedPuzzle!),
            () => SelectedPuzzle is not null);

        LogoutCommand = new RelayCommand(() =>
        {
            // Просто повернення на дашборд — сесія залишається активною.
            // Реальний logout (SessionManager.Logout) не викликається.
            LogoutRequested?.Invoke();
        });
    }

    /// <summary>
    /// Одночасно завантажує списки користувачів, рівнів та головоломок.
    /// </summary>
    public async Task LoadAllAsync()
    {
        IsBusy = true;
        try { await Task.WhenAll(LoadUsersAsync(), LoadLevelsAsync(), LoadPuzzlesAsync()); }
        finally { IsBusy = false; }
    }

    /// <summary>
    /// Завантажує та фільтрує список користувачів з урахуванням пошуку, вікової групи та пагінації.
    /// </summary>
    private async Task LoadUsersAsync()
    {
        Func<User, bool> filter = u =>
            (string.IsNullOrEmpty(UserSearch) || u.Login.Contains(UserSearch, StringComparison.OrdinalIgnoreCase)) &&
            (UserGroupFilter is null || u.AgeGroup == UserGroupFilter);

        int total = await _store.Users.CountAsync(filter);
        _userTotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        _userPage = Math.Clamp(_userPage, 1, _userTotalPages);
        OnPropertyChanged(nameof(UserPage)); OnPropertyChanged(nameof(UserPageInfo));

        var data = await _store.Users.QueryAsync(filter, u => u.Login, skip: (_userPage - 1) * PageSize, take: PageSize);
        Users = new ObservableCollection<User>(data);
    }

    /// <summary>
    /// Видаляє вибраного користувача з бази даних.
    /// </summary>
    private async Task DeleteUserAsync()
    {
        if (SelectedUser is null) return;
        await _store.Users.DeleteAsync(u => u.Id == SelectedUser.Id);
        StatusMessage = $"Користувача '{SelectedUser.Login}' видалено.";
        await LoadUsersAsync();
    }

    /// <summary>
    /// Завантажує та фільтрує список рівнів лабіринту.
    /// </summary>
    private async Task LoadLevelsAsync()
    {
        Func<MazeLevel, bool> filter = l =>
            (string.IsNullOrEmpty(LevelSearch) || l.Name.Contains(LevelSearch, StringComparison.OrdinalIgnoreCase)) &&
            (LevelGroupFilter is null || l.AgeGroup == LevelGroupFilter);

        int total = await _store.Levels.CountAsync(filter);
        _levelTotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        _levelPage = Math.Clamp(_levelPage, 1, _levelTotalPages);
        OnPropertyChanged(nameof(LevelPage)); OnPropertyChanged(nameof(LevelPageInfo));

        var data = await _store.Levels.QueryAsync(filter, l => l.Name, skip: (_levelPage - 1) * PageSize, take: PageSize);
        Levels = new ObservableCollection<MazeLevel>(data);
    }

    /// <summary>
    /// Видаляє вибраний рівень та всі пов'язані з ним розташування головоломок.
    /// </summary>
    private async Task DeleteLevelAsync()
    {
        if (SelectedLevel is null) return;
        await _store.Levels.DeleteAsync(l => l.Id == SelectedLevel.Id);
        await _store.Placements.DeleteAsync(p => p.LevelId == SelectedLevel.Id);
        StatusMessage = $"Рівень '{SelectedLevel.Name}' видалено.";
        await LoadLevelsAsync();
    }

    /// <summary>
    /// Автоматично генерує та зберігає новий рівень лабіринту з математичними задачами.
    /// </summary>
    private async Task GenerateAndAddLevelAsync()
    {
        IsBusy = true;
        try
        {
            await Task.Delay(30);

            string finalName = string.IsNullOrWhiteSpace(NewLevelName)
                ? $"Генерований рівень {DateTime.Now:HH:mm:ss}"
                : NewLevelName.Trim();

            var result = MazeGenerator.Generate(
                name:        finalName,
                group:       NewLevelGroup,
                width:       NewLevelWidth,
                height:      NewLevelHeight,
                puzzleCount: NewLevelPuzzles,
                keyCount:    NewLevelKeys,
                doorCount:   NewLevelDoors);

            await _store.Levels.SaveAsync(result.Level, l => l.Id == result.Level.Id);

            foreach (var pos in result.PuzzlePositions)
            {
                var puzzle = MathPuzzle.Generate(NewLevelGroup, result.Level.Id);
                await _store.Puzzles.SaveAsync(puzzle, p => p.Id == puzzle.Id);

                var placement = new PuzzlePlacement
                {
                    LevelId  = result.Level.Id,
                    X        = pos.X,
                    Y        = pos.Y,
                    PuzzleId = puzzle.Id
                };
                await _store.Placements.SaveAsync(placement, pl => pl.Id == placement.Id);
            }

            NewLevelName = string.Empty;
            StatusMessage = $"✅ Рівень «{finalName}» згенеровано та додано. " +
                            $"(Головоломок: {result.PuzzlePositions.Count})";
            _ = LoadLevelsAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Помилка: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Додає нове завдання у перелік питань.
    /// </summary>
    private async Task AddPuzzleAsync()
    {
        try
        {
            var p = new MathPuzzle
            {
                QuestionText = NewPuzzleQuestion.Trim(),
                CorrectAnswer = NewPuzzleAnswer.Trim(),
                Points = NewPuzzlePoints,
                Difficulty = NewPuzzleDifficulty,
                PuzzleType = PuzzleType.Arithmetic,
                LevelId = Guid.Empty
            };
            await _store.Puzzles.SaveAsync(p, x => x.Id == p.Id);
            StatusMessage = $"✅ Питання додано: {p.QuestionText}";
            NewPuzzleQuestion = string.Empty;
            NewPuzzleAnswer = string.Empty;
            _ = LoadPuzzlesAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Помилка: {ex.Message}";
        }
    }

    /// <summary>
    /// Завантажує список доступних математичних головоломок.
    /// </summary>
    private async Task LoadPuzzlesAsync()
    {
        Func<MathPuzzle, bool> filter = p =>
            (string.IsNullOrEmpty(PuzzleSearch) || p.QuestionText.Contains(PuzzleSearch, StringComparison.OrdinalIgnoreCase)) &&
            (DiffFilter is null || p.Difficulty == DiffFilter);

        int total = await _store.Puzzles.CountAsync(filter);
        _puzzleTotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        _puzzlePage = Math.Clamp(_puzzlePage, 1, _puzzleTotalPages);
        OnPropertyChanged(nameof(PuzzlePage)); OnPropertyChanged(nameof(PuzzlePageInfo));

        var data = await _store.Puzzles.QueryAsync(filter, p => p.Difficulty.ToString(), skip: (_puzzlePage - 1) * PageSize, take: PageSize);
        Puzzles = new ObservableCollection<MathPuzzle>(data);
    }

    /// <summary>
    /// Видаляє вибрану головоломку.
    /// </summary>
    private async Task DeletePuzzleAsync()
    {
        if (SelectedPuzzle is null) return;
        await _store.Puzzles.DeleteAsync(p => p.Id == SelectedPuzzle.Id);
        StatusMessage = "Задачу видалено.";
        await LoadPuzzlesAsync();
    }

    /// <summary>
    /// Експортує наявні рівні у вибраний користувачем JSON файл.
    /// </summary>
    private async Task ExportLevelsAsync()
    {
        var dlg = new SaveFileDialog { Filter = "JSON файли|*.json", FileName = "levels_export.json" };
        if (dlg.ShowDialog() != true) return;
        string json = await _store.Levels.ExportJsonAsync();
        await File.WriteAllTextAsync(dlg.FileName, json);
        StatusMessage = "Рівні експортовано.";
    }

    /// <summary>
    /// Імпортує рівні з вибраного JSON файлу та оновлює список.
    /// </summary>
    private async Task ImportLevelsAsync()
    {
        var dlg = new OpenFileDialog { Filter = "JSON файли|*.json" };
        if (dlg.ShowDialog() != true) return;
        string json = await File.ReadAllTextAsync(dlg.FileName);
        await _store.Levels.ImportJsonAsync(json);
        StatusMessage = "Рівні імпортовано.";
        await LoadLevelsAsync();
    }
}
