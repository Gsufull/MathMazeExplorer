using MathMazeExplorer.Infrastructure;
using MathMazeExplorer.Services;
using System.Windows;
using System.Windows.Input;

namespace MathMazeExplorer.ViewModels;

/// <summary>
/// Головна модель представлення додатка, яка відповідає за зміну теми, мови інтерфейсу, показ діалогів та статус завантаження.
/// </summary>
public class MainViewModel : ObservableObject
{
    private static MainViewModel? _current;
    public static MainViewModel Current => _current ?? throw new InvalidOperationException("MainViewModel not initialized.");

    public static event EventHandler? ThemeChanged;
    public static event EventHandler? LanguageChanged;

    private readonly NavigationService _nav = NavigationService.Instance;

    private bool _isDark;
    private string _currentLang = "uk";
    private bool _isGlobalBusy;
    private string? _dialogMessage;

    public NavigationService Navigation => _nav;

    public bool IsDark
    {
        get => _isDark;
        set { Set(ref _isDark, value); ApplyTheme(); }
    }

    public string CurrentLanguage
    {
        get => _currentLang;
        set { Set(ref _currentLang, value); ApplyLanguage(); }
    }

    public bool IsGlobalBusy
    {
        get => _isGlobalBusy;
        set => Set(ref _isGlobalBusy, value);
    }

    public string? DialogMessage
    {
        get => _dialogMessage;
        set => Set(ref _dialogMessage, value);
    }

    public ICommand ToggleThemeCommand    { get; }
    public ICommand SwitchLanguageCommand { get; }
    public ICommand ShowHelpCommand       { get; }
    public ICommand GoBackCommand         { get; }
    public ICommand CloseDialogCommand    { get; }

    public MainViewModel()
    {
        _current = this;

        ToggleThemeCommand    = new RelayCommand(() => IsDark = !IsDark);
        SwitchLanguageCommand = new RelayCommand<string>(lang => CurrentLanguage = lang ?? "uk");
        ShowHelpCommand       = new RelayCommand(ShowHelp);
        GoBackCommand         = new RelayCommand(() => _nav.GoBack(), () => _nav.CanGoBack);
        CloseDialogCommand    = new RelayCommand(() => DialogMessage = null);
    }

    /// <summary>
    /// Показує модальне діалогове вікно з повідомленням.
    /// </summary>
    public void ShowDialog(string message) => DialogMessage = message;

    /// <summary>
    /// Показує глобальний індикатор завантаження.
    /// </summary>
    public void ShowSpinner() => IsGlobalBusy = true;

    /// <summary>
    /// Приховує глобальний індикатор завантаження.
    /// </summary>
    public void HideSpinner() => IsGlobalBusy = false;

    /// <summary>
    /// Змінює поточну тему оформлення додатка (світла/темна) та сповіщає про це.
    /// </summary>
    private void ApplyTheme()
    {
        var merged = Application.Current.Resources.MergedDictionaries;
        var old = merged.FirstOrDefault(d => d.Source?.ToString().Contains("Theme") == true);
        if (old is not null) merged.Remove(old);

        string theme = _isDark ? "DarkTheme" : "LightTheme";
        merged.Add(new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Resources/Themes/{theme}.xaml")
        });

        ThemeChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// Змінює поточну мову локалізації додатка (українська/англійська).
    /// </summary>
    private void ApplyLanguage()
    {
        var merged = Application.Current.Resources.MergedDictionaries;
        var old = merged.FirstOrDefault(d => d.Source?.ToString().Contains("Languages") == true);
        if (old is not null) merged.Remove(old);

        string file = _currentLang == "en" ? "en-US" : "uk-UA";
        merged.Add(new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Resources/Languages/{file}.xaml")
        });

        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// Відображає довідку про керування грою.
    /// </summary>
    private void ShowHelp()
    {
        string helpText = Application.Current.Resources.Contains("Help_Text")
            ? (string)Application.Current.Resources["Help_Text"]
            : "F1 — довідка\nESC — назад\nWASD / ↑↓←→ — рух";
        ShowDialog(helpText);
    }
}
