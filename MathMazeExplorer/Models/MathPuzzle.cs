namespace MathMazeExplorer.Models;

/// <summary>
/// Представляє модель математичної головоломки, включаючи питання, відповідь та складність.
/// </summary>
public class MathPuzzle
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LevelId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string CorrectAnswer { get; set; } = string.Empty;
    public PuzzleType PuzzleType { get; set; }
    public Difficulty Difficulty { get; set; }
    public int Points { get; set; } = 10;

    /// <summary>
    /// Генерує нове завдання за віковою групою та ідентифікатором рівня.
    /// </summary>
    public static MathPuzzle Generate(AgeGroup group, Guid levelId)
    {
        var rng = new Random();
        return group switch
        {
            AgeGroup.Kids => GenerateArithmetic(rng, levelId, 1, 20, Difficulty.Easy),
            AgeGroup.Teens => rng.Next(2) == 0
                ? GenerateArithmetic(rng, levelId, 10, 100, Difficulty.Medium)
                : GenerateEquation(rng, levelId, Difficulty.Medium),
            _ => GenerateEquation(rng, levelId, Difficulty.Hard)
        };
    }

    /// <summary>
    /// Генерує арифметичне завдання (додавання, віднімання, множення).
    /// </summary>
    private static MathPuzzle GenerateArithmetic(Random rng, Guid levelId, int min, int max, Difficulty diff)
    {
        int a = rng.Next(min, max), b = rng.Next(min, max);
        var ops = new[] { '+', '-', '*' };
        char op = ops[rng.Next(ops.Length)];
        if (op == '-' && b > a) (a, b) = (b, a);
        int answer = op switch { '+' => a + b, '-' => a - b, _ => a * b };
        return new MathPuzzle
        {
            LevelId = levelId, PuzzleType = PuzzleType.Arithmetic, Difficulty = diff,
            QuestionText = $"Скільки буде {a} {op} {b} = ?",
            CorrectAnswer = answer.ToString(), Points = diff switch { Difficulty.Easy => 5, Difficulty.Medium => 10, _ => 20 }
        };
    }

    /// <summary>
    /// Генерує лінійне рівняння типу a*x + b = c.
    /// </summary>
    private static MathPuzzle GenerateEquation(Random rng, Guid levelId, Difficulty diff)
    {
        int a = rng.Next(2, 15), x = rng.Next(1, 20), b = rng.Next(1, 50);
        int result = a * x + b;
        return new MathPuzzle
        {
            LevelId = levelId, PuzzleType = PuzzleType.Equations, Difficulty = diff,
            QuestionText = $"Знайди x: {a}x + {b} = {result}",
            CorrectAnswer = x.ToString(), Points = diff switch { Difficulty.Easy => 10, Difficulty.Medium => 15, _ => 30 }
        };
    }
}
