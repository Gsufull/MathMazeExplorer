using MathMazeExplorer.Infrastructure;
using MathMazeExplorer.Models;
using MathMazeExplorer.Services;
using MathMazeExplorer.ViewModels.Game;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace MathMazeExplorer.ViewModels.Admin;

/// <summary>
/// Модель представлення для візуального редактора рівнів лабіринту.
/// </summary>
public class LabyrinthEditorViewModel : ObservableObject
{
    private readonly DataStore _store = DataStore.Instance;

    private int _gridWidth  = 11;
    private int _gridHeight = 9;
    private string _levelName = string.Empty;
    private AgeGroup _ageGroup = AgeGroup.Kids;
    private int _rewardPoints = 100;
    private string _statusMessage = string.Empty;
    private bool _isBusy;
    private MazeLevel? _editingLevel;

    public ObservableCollection<EditorCellViewModel> GridCells { get; } = [];

    public int GridWidth
    {
        get => _gridWidth;
        set
        {
            int v = Math.Max(5, Math.Min(25, value));
            if (!Set(ref _gridWidth, v)) return;
            RebuildGrid();
        }
    }

    public int GridHeight
    {
        get => _gridHeight;
        set
        {
            int v = Math.Max(5, Math.Min(25, value));
            if (!Set(ref _gridHeight, v)) return;
            RebuildGrid();
        }
    }

    public string LevelName
    {
        get => _levelName;
        set => Set(ref _levelName, value);
    }

    public AgeGroup AgeGroup
    {
        get => _ageGroup;
        set => Set(ref _ageGroup, value);
    }

    public int RewardPoints
    {
        get => _rewardPoints;
        set => Set(ref _rewardPoints, Math.Max(10, value));
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => Set(ref _statusMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => Set(ref _isBusy, value);
    }

    public IEnumerable<AgeGroup> AgeGroupValues { get; } = Enum.GetValues<AgeGroup>();

    public ICommand CellClickCommand  { get; }
    public ICommand SaveLevelCommand  { get; }
    public ICommand ClearGridCommand  { get; }
    public ICommand FillBorderCommand { get; }
    public ICommand NewLevelCommand   { get; }

    public event Action? LevelSaved;

    public LabyrinthEditorViewModel()
    {
        CellClickCommand  = new RelayCommand<EditorCellViewModel>(OnCellClick);
        SaveLevelCommand  = new RelayCommand(async () => await SaveLevelAsync(), CanSave);
        ClearGridCommand  = new RelayCommand(ClearGrid);
        FillBorderCommand = new RelayCommand(FillBorder);
        NewLevelCommand   = new RelayCommand(NewLevel);

        RebuildGrid();
        FillBorder();

        MainViewModel.ThemeChanged += OnThemeChanged;
    }

    /// <summary>
    /// Завантажує існуючий рівень для подальшого редагування в сітці.
    /// </summary>
    public void LoadLevel(MazeLevel level)
    {
        _editingLevel = level;
        _gridWidth    = level.GridWidth;
        _gridHeight   = level.GridHeight;
        LevelName     = level.Name;
        AgeGroup      = level.AgeGroup;
        RewardPoints  = level.RewardPoints;

        OnPropertyChanged(nameof(GridWidth));
        OnPropertyChanged(nameof(GridHeight));

        GridCells.Clear();
        for (int y = 0; y < level.GridHeight; y++)
            for (int x = 0; x < level.GridWidth; x++)
                GridCells.Add(new EditorCellViewModel
                {
                    X        = x,
                    Y        = y,
                    CellChar = level.GetCell(x, y)
                });

        StatusMessage = $"Завантажено рівень: {level.Name}";
    }

    /// <summary>
    /// Ініціалізує параметри для створення нового рівня з чистого аркуша.
    /// </summary>
    private void NewLevel()
    {
        _editingLevel = null;
        LevelName     = string.Empty;
        RewardPoints  = 100;
        AgeGroup      = AgeGroup.Kids;
        _gridWidth    = 11;
        _gridHeight   = 9;
        OnPropertyChanged(nameof(GridWidth));
        OnPropertyChanged(nameof(GridHeight));
        RebuildGrid();
        FillBorder();
        StatusMessage = "Новий рівень. Натисни на клітинки для редагування.";
    }

    /// <summary>
    /// Обробяє натискання на клітинку сітки, змінюючи її тип по колу.
    /// </summary>
    private void OnCellClick(EditorCellViewModel? cell)
    {
        if (cell is null) return;
        cell.CellChar = EditorCellViewModel.NextChar(cell.CellChar);
    }

    /// <summary>
    /// Перевіряє, чи містить рівень обов'язкові точки старту та фінішу.
    /// </summary>
    private bool CanSave()
    {
        bool hasStart  = GridCells.Any(c => c.CellChar == 'S');
        bool hasGoal   = GridCells.Any(c => c.CellChar == 'G');
        return hasStart && hasGoal;
    }

    /// <summary>
    /// Зберігає налаштований рівень лабіринту в спільний файл рівнів.
    /// </summary>
    private async Task SaveLevelAsync()
    {
        IsBusy = true;
        try
        {
            var layoutArr = new char[_gridWidth * _gridHeight];
            int startX = 1, startY = 1, goalX = _gridWidth - 2, goalY = _gridHeight - 2;

            foreach (var cell in GridCells)
            {
                layoutArr[cell.Y * _gridWidth + cell.X] = cell.CellChar;
                if (cell.CellChar == 'S') { startX = cell.X; startY = cell.Y; }
                if (cell.CellChar == 'G') { goalX  = cell.X; goalY  = cell.Y; }
            }

            var level = _editingLevel ?? new MazeLevel { Id = Guid.NewGuid() };
            level.Name        = string.IsNullOrWhiteSpace(LevelName)
                                    ? $"Рівень {DateTime.Now:HH:mm:ss}"
                                    : LevelName.Trim();
            level.AgeGroup    = AgeGroup;
            level.GridWidth   = _gridWidth;
            level.GridHeight  = _gridHeight;
            level.LayoutData  = new string(layoutArr);
            level.StartX      = startX;
            level.StartY      = startY;
            level.GoalX       = goalX;
            level.GoalY       = goalY;
            level.RewardPoints= RewardPoints;

            await _store.Levels.SaveAsync(level, l => l.Id == level.Id);
            _editingLevel = level;
            StatusMessage  = $"✅ Рівень «{level.Name}» збережено!";
            LevelSaved?.Invoke();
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
    /// Перебудовує сітку відповідно до встановлених ширини та висоти.
    /// </summary>
    private void RebuildGrid()
    {
        GridCells.Clear();
        for (int y = 0; y < _gridHeight; y++)
            for (int x = 0; x < _gridWidth; x++)
                GridCells.Add(new EditorCellViewModel { X = x, Y = y, CellChar = ' ' });
    }

    /// <summary>
    /// Заповнює зовнішні межі сітки стінами.
    /// </summary>
    private void FillBorder()
    {
        foreach (var cell in GridCells)
        {
            if (cell.X == 0 || cell.Y == 0 || cell.X == _gridWidth - 1 || cell.Y == _gridHeight - 1)
                cell.CellChar = 'W';
        }
    }

    /// <summary>
    /// Очищає всі внутрішні клітинки лабіринту, залишаючи межі.
    /// </summary>
    private void ClearGrid()
    {
        foreach (var cell in GridCells)
            cell.CellChar = ' ';
        FillBorder();
        StatusMessage = "Сітку очищено.";
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        foreach (var cell in GridCells)
        {
            cell.RefreshBackground();
        }
    }

    public void Cleanup()
    {
        MainViewModel.ThemeChanged -= OnThemeChanged;
    }
}
