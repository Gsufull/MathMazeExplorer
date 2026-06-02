using MathMazeExplorer.Infrastructure;
using MathMazeExplorer.Models;
using MathMazeExplorer.Services;
using System.Collections;
using System.ComponentModel;
using System.Windows.Input;

namespace MathMazeExplorer.ViewModels.Auth;

/// <summary>
/// Модель представлення для вікна входу користувача в систему з підтримкою валідації.
/// </summary>
public class LoginViewModel : ObservableObject, INotifyDataErrorInfo
{
    private readonly AuthService _auth;
    private readonly Dictionary<string, List<string>> _errors = new();

    private string _login = string.Empty;
    private string _password = string.Empty;
    private string _errorMessage = string.Empty;
    private bool _isBusy;

    public string Login
    {
        get => _login;
        set { Set(ref _login, value); ClearErrors(); }
    }

    public string Password
    {
        get => _password;
        set { Set(ref _password, value); ClearErrors(); }
    }

    public string ErrorMessage { get => _errorMessage; private set => Set(ref _errorMessage, value); }
    public bool IsBusy { get => _isBusy; private set => Set(ref _isBusy, value); }

    public ICommand LoginCommand { get; }
    public ICommand GoRegisterCommand { get; }

    public event Action<bool?>? NavigateRequested;

    public LoginViewModel(AuthService auth)
    {
        _auth = auth;
        LoginCommand = new RelayCommand(async () => await ExecuteLoginAsync(), () => !IsBusy);
        GoRegisterCommand = new RelayCommand(() => NavigateRequested?.Invoke(null));
    }

    /// <summary>
    /// Виконує перевірку облікових даних користувача та здійснює вхід у систему.
    /// </summary>
    private async Task ExecuteLoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Введи логін та пароль.";
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var user = await _auth.LoginAsync(Login, Password);
            if (user is null)
            {
                ErrorMessage = "Невірний логін або пароль.";
                return;
            }
            SessionManager.Current.Login(user);
            NavigateRequested?.Invoke(user.IsAdmin);
        }
        catch
        {
            ErrorMessage = "Сталася помилка. Спробуй ще раз.";
        }
        finally { IsBusy = false; }
    }

    private void ClearErrors()
    {
        ErrorMessage = string.Empty;
    }

    public bool HasErrors => false;
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;
    public IEnumerable GetErrors(string? propertyName) => Array.Empty<string>();
}
