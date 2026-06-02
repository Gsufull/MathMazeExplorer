using MathMazeExplorer.Models;

namespace MathMazeExplorer.Services;

/// <summary>
/// Генератор випадкових лабіринтів із розставленням задач, ключів та дверей.
/// </summary>
public static class MazeGenerator
{
    private static readonly Random _rng = new();

    /// <summary>
    /// Структура результату генерації лабіринту.
    /// </summary>
    public record GeneratedMaze(
        MazeLevel Level,
        List<(int X, int Y)> PuzzlePositions,
        List<(int X, int Y)> KeyPositions,
        List<(int X, int Y)> DoorPositions
    );

    /// <summary>
    /// Генерує лабіринт із заданою кількістю головоломок, ключів та дверей.
    /// </summary>
    public static GeneratedMaze Generate(
        string name,
        AgeGroup group,
        int width = 13,
        int height = 11,
        int puzzleCount = 2,
        int keyCount = 1,
        int doorCount = 1)
    {
        if (width % 2 == 0) width++;
        if (height % 2 == 0) height++;

        var grid = new char[width, height];

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                grid[x, y] = 'W';

        int startCellX = 1, startCellY = 1;
        CarvePassages(grid, startCellX, startCellY, width, height);

        grid[startCellX, startCellY] = 'S';

        int goalX = width - 2, goalY = height - 2;
        if (grid[goalX, goalY] == 'W')
        {
            (goalX, goalY) = FindNearestPath(grid, goalX, goalY, width, height);
        }
        grid[goalX, goalY] = 'G';

        var pathCells = CollectPathCells(grid, width, height)
            .Where(c => c != (startCellX, startCellY) && c != (goalX, goalY))
            .OrderBy(_ => _rng.Next())
            .ToList();

        var puzzlePositions = new List<(int X, int Y)>();
        var keyPositions    = new List<(int X, int Y)>();
        var doorPositions   = new List<(int X, int Y)>();

        int placed = 0;
        foreach (var cell in pathCells)
        {
            if (placed >= puzzleCount) break;
            if (IsInteriorCell(cell.Item1, cell.Item2, width, height))
            {
                grid[cell.Item1, cell.Item2] = 'P';
                puzzlePositions.Add(cell);
                placed++;
            }
        }

        var remaining = pathCells
            .Where(c => grid[c.Item1, c.Item2] == ' ')
            .ToList();

        placed = 0;
        foreach (var cell in remaining)
        {
            if (placed >= keyCount) break;
            grid[cell.Item1, cell.Item2] = 'K';
            keyPositions.Add(cell);
            placed++;
        }

        remaining = pathCells
            .Where(c => grid[c.Item1, c.Item2] == ' ')
            .ToList();

        placed = 0;
        foreach (var cell in remaining)
        {
            if (placed >= doorCount) break;
            if (HasAdjacentWalls(grid, cell.Item1, cell.Item2, width, height) >= 2)
            {
                grid[cell.Item1, cell.Item2] = 'D';
                doorPositions.Add(cell);
                placed++;
            }
        }

        var flat = new char[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                flat[y * width + x] = grid[x, y];

        int reward = group switch
        {
            AgeGroup.Kids   => 60,
            AgeGroup.Teens  => 120,
            _               => 220
        };

        var level = new MazeLevel
        {
            Name        = name,
            AgeGroup    = group,
            GridWidth   = width,
            GridHeight  = height,
            LayoutData  = new string(flat),
            StartX      = startCellX,
            StartY      = startCellY,
            GoalX       = goalX,
            GoalY       = goalY,
            RewardPoints= reward
        };

        return new GeneratedMaze(level, puzzlePositions, keyPositions, doorPositions);
    }

    /// <summary>
    /// Рекурсивно створює проходи методом пошуку в глибину (DFS).
    /// </summary>
    private static void CarvePassages(char[,] grid, int cx, int cy, int width, int height)
    {
        grid[cx, cy] = ' ';

        int[] dx = { 0, 0, -2, 2 };
        int[] dy = { -2, 2, 0, 0 };

        var dirs = Enumerable.Range(0, 4).OrderBy(_ => _rng.Next()).ToArray();

        foreach (int d in dirs)
        {
            int nx = cx + dx[d];
            int ny = cy + dy[d];

            if (nx > 0 && nx < width - 1 && ny > 0 && ny < height - 1 && grid[nx, ny] == 'W')
            {
                grid[cx + dx[d] / 2, cy + dy[d] / 2] = ' ';
                CarvePassages(grid, nx, ny, width, height);
            }
        }
    }

    /// <summary>
    /// Знаходить найближчу вільну клітину для точки фінішу.
    /// </summary>
    private static (int, int) FindNearestPath(char[,] grid, int targetX, int targetY, int width, int height)
    {
        for (int radius = 0; radius < Math.Max(width, height); radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int nx = targetX + dx;
                    int ny = targetY + dy;
                    if (nx > 0 && nx < width - 1 && ny > 0 && ny < height - 1 && grid[nx, ny] == ' ')
                        return (nx, ny);
                }
            }
        }
        return (targetX, targetY);
    }

    /// <summary>
    /// Збирає всі вільні прохідні клітини лабіринту.
    /// </summary>
    private static List<(int, int)> CollectPathCells(char[,] grid, int width, int height)
    {
        var cells = new List<(int, int)>();
        for (int y = 1; y < height - 1; y++)
            for (int x = 1; x < width - 1; x++)
                if (grid[x, y] == ' ')
                    cells.Add((x, y));
        return cells;
    }

    private static bool IsInteriorCell(int x, int y, int width, int height)
        => x > 1 && y > 1 && x < width - 2 && y < height - 2;

    /// <summary>
    /// Рахує кількість сусідніх стін навколо клітини.
    /// </summary>
    private static int HasAdjacentWalls(char[,] grid, int x, int y, int width, int height)
    {
        int count = 0;
        int[] dx = { 0, 0, -1, 1 };
        int[] dy = { -1, 1, 0, 0 };
        for (int d = 0; d < 4; d++)
        {
            int nx = x + dx[d], ny = y + dy[d];
            if (nx >= 0 && nx < width && ny >= 0 && ny < height && grid[nx, ny] == 'W')
                count++;
        }
        return count;
    }
}
