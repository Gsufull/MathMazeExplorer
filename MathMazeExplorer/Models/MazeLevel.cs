namespace MathMazeExplorer.Models;

/// <summary>
/// Представляє модель рівня лабіринту із параметрами розміру сітки, початковими точками та макетом розташування елементів.
/// </summary>
public class MazeLevel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public AgeGroup AgeGroup { get; set; } = AgeGroup.Kids;
    public int GridWidth { get; set; } = 10;
    public int GridHeight { get; set; } = 10;
    public string LayoutData { get; set; } = string.Empty;
    public int RewardPoints { get; set; } = 100;
    public int StartX { get; set; }
    public int StartY { get; set; }
    public int GoalX { get; set; }
    public int GoalY { get; set; }

    /// <summary>
    /// Отримує тип клітинки за вказаними координатами.
    /// </summary>
    public char GetCell(int x, int y) =>
        (x < 0 || y < 0 || x >= GridWidth || y >= GridHeight)
            ? 'W'
            : LayoutData[y * GridWidth + x];

    /// <summary>
    /// Змінює значення клітинки у вказаних координатах.
    /// </summary>
    public void SetCell(int x, int y, char value)
    {
        if (x < 0 || y < 0 || x >= GridWidth || y >= GridHeight) return;
        var arr = LayoutData.ToCharArray();
        arr[y * GridWidth + x] = value;
        LayoutData = new string(arr);
    }

    /// <summary>
    /// Створює стандартний макет рівня лабіринту за замовчуванням для обраної вікової категорії.
    /// </summary>
    public static MazeLevel CreateDefault(AgeGroup group)
    {
        const int W = 10, H = 10;
        var layout = new char[W * H];
        Array.Fill(layout, ' ');
        for (int x = 0; x < W; x++) { layout[0 * W + x] = 'W'; layout[(H - 1) * W + x] = 'W'; }
        for (int y = 0; y < H; y++) { layout[y * W + 0] = 'W'; layout[y * W + W - 1] = 'W'; }
        layout[1 * W + 1] = 'S';
        layout[(H - 2) * W + W - 2] = 'G';
        layout[3 * W + 3] = 'P';
        layout[5 * W + 5] = 'P';
        return new MazeLevel
        {
            Name = $"Рівень для {group}",
            AgeGroup = group,
            GridWidth = W, GridHeight = H,
            LayoutData = new string(layout),
            StartX = 1, StartY = 1,
            GoalX = W - 2, GoalY = H - 2,
            RewardPoints = group switch { AgeGroup.Kids => 50, AgeGroup.Teens => 100, _ => 200 }
        };
    }
}
