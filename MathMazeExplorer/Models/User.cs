using Newtonsoft.Json;

namespace MathMazeExplorer.Models;

/// <summary>
/// Представляє модель користувача системи (гравця або адміністратора) з його прогресом.
/// </summary>
public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Login { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Player;
    public AgeGroup AgeGroup { get; set; } = AgeGroup.Kids;
    public int TotalScore { get; set; }
    public Dictionary<Guid, int> LevelProgress { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public bool IsAdmin => Role == UserRole.Admin;
}
