using MathMazeExplorer.Infrastructure;
using MathMazeExplorer.Models;
using MathMazeExplorer.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace MathMazeExplorer.ViewModels.Game;

/// <summary>
/// Модель представлення для вікна вибору рівнів лабіринту відповідно до вікової групи користувача.
/// </summary>
public class LevelSelectViewModel : ObservableObject
{
    private readonly DataStore _store = DataStore.Instance;
    private ObservableCollection<MazeLevel> _levels = [];
    private MazeLevel? _selectedLevel;
    private bool _isLoading;

    public string UserLogin => SessionManager.Current.CurrentUser?.Login ?? string.Empty;
    public int TotalScore => SessionManager.Current.CurrentUser?.TotalScore ?? 0;

    public ObservableCollection<MazeLevel> Levels
    {
        get => _levels;
        private set
        {
            Set(ref _levels, value);
            OnPropertyChanged(nameof(HasNoLevels));
        }
    }

    public MazeLevel? SelectedLevel
    {
        get => _selectedLevel;
        set
        {
            Set(ref _selectedLevel, value);
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            Set(ref _isLoading, value);
            OnPropertyChanged(nameof(HasNoLevels));
        }
    }

    public bool HasNoLevels => !IsLoading && Levels.Count == 0;

    public ICommand PlayCommand { get; }
    public ICommand LogoutCommand { get; }
    public ICommand BackCommand { get; }

    public event Action<MazeLevel>? LevelSelected;
    public event Action? LogoutRequested;
    public event Action? BackRequested;

    public LevelSelectViewModel()
    {
        PlayCommand = new RelayCommand(
            () => LevelSelected?.Invoke(SelectedLevel!),
            () => SelectedLevel is not null);

        LogoutCommand = new RelayCommand(() =>
        {
            SessionManager.Current.Logout();
            LogoutRequested?.Invoke();
        });

        BackCommand = new RelayCommand(() => BackRequested?.Invoke());
    }

    /// <summary>
    /// Ініціалізує та завантажує список доступних рівнів для гравця.
    /// </summary>
    public async Task InitializeAsync() => await LoadLevelsAsync();

    /// <summary>
    /// Завантажує з бази даних та фільтрує список рівнів за віковою категорією поточного користувача.
    /// </summary>
    private async Task LoadLevelsAsync()
    {
        IsLoading = true;
        try
        {
            var user = SessionManager.Current.CurrentUser;

            // Якщо сесія відсутня — показуємо порожній список без краша.
            if (user is null)
            {
                Levels = [];
                return;
            }

            var all = await _store.Levels.QueryAsync(
                filter: l => l.AgeGroup == user.AgeGroup,
                orderBy: l => l.Name);
            Levels = new ObservableCollection<MazeLevel>(all);
        }
        finally
        {
            IsLoading = false;
        }
    }
}
