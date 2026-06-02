using MathMazeExplorer.Models;

namespace MathMazeExplorer.Services;

/// <summary>
/// Сервіс авторизації. Використовує спільний DataStore для синхронізації даних.
/// </summary>
public class AuthService
{
    private readonly JsonDataService<User> _users = DataStore.Instance.Users;

    /// <summary>
    /// Виконує вхід користувача за логіном та паролем.
    /// </summary>
    public async Task<User?> LoginAsync(string login, string password)
    {
        var user = await _users.GetByIdAsync(
            u => u.Login.Equals(login, StringComparison.OrdinalIgnoreCase));
        if (user is null) return null;
        return BCrypt.Net.BCrypt.Verify(password, user.PasswordHash) ? user : null;
    }

    /// <summary>
    /// Реєструє нового користувача в системі.
    /// </summary>
    public async Task<(bool Success, string Error)> RegisterAsync(
        string login, string password, AgeGroup group)
    {
        if (string.IsNullOrWhiteSpace(login) || login.Length < 3)
            return (false, "Логін має містити щонайменше 3 символи.");
        if (password.Length < 6)
            return (false, "Пароль має містити щонайменше 6 символів.");

        var existing = await _users.GetByIdAsync(
            u => u.Login.Equals(login, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            return (false, "Користувач з таким логіном вже існує.");

        var user = new User
        {
            Login = login,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = UserRole.Player,
            AgeGroup = group
        };
        await _users.SaveAsync(user, u => u.Id == user.Id);
        return (true, string.Empty);
    }

    /// <summary>
    /// Змінює пароль користувача за його ідентифікатором.
    /// </summary>
    public async Task<bool> ChangePasswordAsync(Guid userId, string newPassword)
    {
        var user = await _users.GetByIdAsync(u => u.Id == userId);
        if (user is null) return false;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await _users.SaveAsync(user, u => u.Id == userId);
        return true;
    }

    public JsonDataService<User> Users => _users;
}
