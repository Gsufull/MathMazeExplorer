using MathMazeExplorer.Models;
using BCrypt.Net;

namespace MathMazeExplorer.Services;

/// <summary>
/// Клас для збереження та завантаження даних гри, включаючи ініціалізацію початкових даних (seed).
/// </summary>
public class DataStore
{
    private static readonly Lazy<DataStore> _instance = new(() => new());
    public static DataStore Instance => _instance.Value;
    private DataStore() { }

    public JsonDataService<User> Users { get; } = new("users.json");
    public JsonDataService<MazeLevel> Levels { get; } = new("levels.json");
    public JsonDataService<MathPuzzle> Puzzles { get; } = new("puzzles.json");
    public JsonDataService<PuzzlePlacement> Placements { get; } = new("placements.json");
    public JsonDataService<GameSession> Sessions { get; } = new("sessions.json");
    public JsonDataService<UserAchievement> Achievements { get; } = new("achievements.json");
    public JsonDataService<ActionLog> Logs { get; } = new("action_logs.json");

    /// <summary>
    /// Заповнює базу даних початковими користувачами, якщо вони відсутні.
    /// Лабіринти не створюються автоматично — адміністратор генерує їх через Адмін-панель.
    /// </summary>
    public async Task SeedAsync()
    {
        bool hasUsers = await Users.CountAsync() > 0;
        if (!hasUsers) await SeedUsersAsync();
    }

    /// <summary>
    /// Додає демо-користувачів різних вікових категорій та адміністратора.
    /// </summary>
    private async Task SeedUsersAsync()
    {
        var users = new[]
        {
            new User
            {
                Login = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                Role = UserRole.Admin,
                AgeGroup = AgeGroup.Adults,
                TotalScore = 0,
                CreatedAt = DateTime.UtcNow.AddDays(-30)
            },
            new User
            {
                Login = "demo_kids",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("demo123"),
                Role = UserRole.Player,
                AgeGroup = AgeGroup.Kids,
                TotalScore = 155,
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            },
            new User
            {
                Login = "demo_teens",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("demo123"),
                Role = UserRole.Player,
                AgeGroup = AgeGroup.Teens,
                TotalScore = 320,
                CreatedAt = DateTime.UtcNow.AddDays(-7)
            },
            new User
            {
                Login = "demo_adult",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("demo123"),
                Role = UserRole.Player,
                AgeGroup = AgeGroup.Adults,
                TotalScore = 480,
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            }
        };

        foreach (var u in users)
            await Users.SaveAsync(u, x => x.Id == u.Id);
    }
}
