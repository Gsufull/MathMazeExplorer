using MathMazeExplorer.Models;

namespace MathMazeExplorer.Infrastructure;

/// <summary>
/// Одинак (Singleton), що зберігає сесію та інформацію про поточного авторизованого користувача.
/// </summary>
public sealed class SessionManager
{
    private static readonly Lazy<SessionManager> _instance = new(() => new SessionManager());
    public static SessionManager Current => _instance.Value;
    private SessionManager() { }

    public User? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser is not null;
    public bool IsAdmin => CurrentUser?.IsAdmin ?? false;

    public void Login(User user) => CurrentUser = user;
    public void Logout() => CurrentUser = null;
}
