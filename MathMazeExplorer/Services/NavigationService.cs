using MathMazeExplorer.Infrastructure;
using System.Windows.Controls;

namespace MathMazeExplorer.Services;

/// <summary>
/// Сервіс навігації, що керує відображенням та історією переходів між сторінками (UserControl) у додатку.
/// </summary>
public class NavigationService : ObservableObject
{
    private static readonly Lazy<NavigationService> _instance = new(() => new());
    public static NavigationService Instance => _instance.Value;
    private NavigationService() { }

    private UserControl? _currentView;
    public UserControl? CurrentView
    {
        get => _currentView;
        private set => Set(ref _currentView, value);
    }

    private readonly Stack<UserControl> _history = new();

    /// <summary>
    /// Переходить на вказане вікно та додає попереднє до історії переглядів за потреби.
    /// </summary>
    public void NavigateTo(UserControl view, bool addToHistory = true)
    {
        if (_currentView is not null && addToHistory)
            _history.Push(_currentView);
        CurrentView = view;
    }

    /// <summary>
    /// Повертає на попередній екран з історії навігації.
    /// </summary>
    public void GoBack()
    {
        if (_history.TryPop(out var prev))
            CurrentView = prev;
    }

    public bool CanGoBack => _history.Count > 0;

    /// <summary>
    /// Очищає історію переходів.
    /// </summary>
    public void ClearHistory() => _history.Clear();
}
