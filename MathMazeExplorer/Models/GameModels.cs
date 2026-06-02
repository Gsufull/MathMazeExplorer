namespace MathMazeExplorer.Models;

/// <summary>
/// Модель розміщення головоломки на конкретній клітинці рівня лабіринту.
/// </summary>
public class PuzzlePlacement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LevelId { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public Guid PuzzleId { get; set; }
    public bool IsSolved { get; set; }
}

/// <summary>
/// Модель ігрової сесії користувача для збереження поточного прогресу гри та результату.
/// </summary>
public class GameSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid LevelId { get; set; }
    public int CurrentX { get; set; }
    public int CurrentY { get; set; }
    public int MovesCount { get; set; }
    public int CurrentScore { get; set; }
    public double TimeRemaining { get; set; } = 300;
    public bool IsCompleted { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Модель досягнення користувача, отриманого під час проходження лабіринтів.
/// </summary>
public class UserAchievement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime UnlockedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Модель запису дії користувача в системний лог під час гри.
/// </summary>
public class ActionLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public ActionType ActionType { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Details { get; set; } = string.Empty;
}
