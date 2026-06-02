using MathMazeExplorer.Infrastructure;
using MathMazeExplorer.Models;
using MathMazeExplorer.Services;
using System.Collections;
using System.ComponentModel;
using System.Windows.Input;

namespace MathMazeExplorer.ViewModels.Auth;

/// <summary>
/// Модель представлення для вікна реєстрації нового користувача із перевіркою введених даних.
/// </summary>
public class RegisterViewModel : ObservableObject, INotifyDataErrorInfo
{
    private readonly AuthService _auth;
    private readonly Dictionary<string, List<string>> _errors = new();

    private string _login = string.Empty;
    private string _password = string.Empty;
    private string _confirmPassword = string.Empty;
    private AgeGroup _selectedGroup = AgeGroup.Kids;
    private string _errorMessage = string.Empty;
    private string _successMessage = string.Empty;
    private bool _isBusy;

    public string Login
    {
        get => _login;
        set { Set(ref _login, value); ValidateField("Login", Login.Length >= 3, "Логін має містити мінімум 3 символи"); }
    }

    public string Password
    {
        get => _password;
        set { Set(ref _password, value); ValidateAll(); }
    }

    public string ConfirmPassword
    {
        get => _confirmPassword;
        set { Set(ref _confirmPassword, value); ValidateAll(); }
    }

    public AgeGroup SelectedGroup { get => _selectedGroup; set => Set(ref _selectedGroup, value); }
    public string ErrorMessage { get => _errorMessage; private set => Set(ref _errorMessage, value); }
    public string SuccessMessage { get => _successMessage; private set => Set(ref _successMessage, value); }
    public bool IsBusy { get => _isBusy; private set => Set(ref _isBusy, value); }
    public bool HasSuccessMessage => !string.IsNullOrEmpty(SuccessMessage);

    public IEnumerable<AgeGroup> AgeGroups { get; } = Enum.GetValues<AgeGroup>();

    public ICommand RegisterCommand { get; }
    public ICommand GoLoginCommand { get; }

    public event Action? GoLoginRequested;

    public RegisterViewModel(AuthService auth)
    {
        _auth = auth;
        RegisterCommand = new RelayCommand(async () => await ExecuteRegisterAsync(), () => !IsBusy && !HasErrors);
        GoLoginCommand = new RelayCommand(() => GoLoginRequested?.Invoke());
    }

    /// <summary>
    /// Реєструє користувача в базі даних та перенаправляє на форму входу.
    /// </summary>
    private async Task ExecuteRegisterAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var (success, error) = await _auth.RegisterAsync(Login, Password, SelectedGroup);
            if (!success)
            {
                ErrorMessage = error;
                return;
            }
            SuccessMessage = "✅ Реєстрація успішна! Переходь до входу.";
            OnPropertyChanged(nameof(HasSuccessMessage));
            await Task.Delay(1200);
            GoLoginRequested?.Invoke();
        }
        catch
        {
            ErrorMessage = "Сталася помилка при реєстрації.";
        }
        finally { IsBusy = false; }
    }

    /// <summary>
    /// Перевіряє правильність введеного пароля та його підтвердження.
    /// </summary>
    private void ValidateAll()
    {
        ValidateField("Password", Password.Length >= 6, "Пароль має містити мінімум 6 символів");
        ValidateField("ConfirmPassword", Password == ConfirmPassword, "Паролі не збігаються");
    }

    /// <summary>
    /// Валідує конкретне поле введення та сповіщає систему зв'язування даних про помилку.
    /// </summary>
    private void ValidateField(string field, bool isValid, string errorMsg)
    {
        _errors[field] = isValid ? [] : [errorMsg];
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(field));
        OnPropertyChanged(nameof(HasErrors));
    }

    public bool HasErrors => _errors.Values.Any(e => e.Count > 0);
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;
    public IEnumerable GetErrors(string? name) =>
        name is not null && _errors.TryGetValue(name, out var errs) ? errs : Array.Empty<string>();
}
