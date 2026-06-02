using MathMazeExplorer.Infrastructure;
using MathMazeExplorer.Models;
using System.Windows.Media;

namespace MathMazeExplorer.ViewModels.Game;

/// <summary>
/// Представляє окрему клітинку в сітці лабіринту з інформацією про її колір та символ.
/// </summary>
public class MazeCellViewModel : ObservableObject
{
    private CellType _type;
    private bool _hasPlayer;

    public int X { get; init; }
    public int Y { get; init; }

    public CellType Type
    {
        get => _type;
        set { Set(ref _type, value); OnPropertyChanged(nameof(Background)); OnPropertyChanged(nameof(Symbol)); }
    }

    public bool HasPlayer
    {
        get => _hasPlayer;
        set { Set(ref _hasPlayer, value); OnPropertyChanged(nameof(Background)); OnPropertyChanged(nameof(Symbol)); }
    }

    public Brush Background => (_hasPlayer, _type) switch
    {
        (true, _)                    => (System.Windows.Application.Current?.TryFindResource("PrimaryBrush") as Brush) ?? Brushes.DodgerBlue,
        (_, CellType.Wall)           => (System.Windows.Application.Current?.TryFindResource("BorderBrush") as Brush) ?? Brushes.DimGray,
        (_, CellType.Goal)           => (System.Windows.Application.Current?.TryFindResource("SuccessBrush") as Brush) ?? Brushes.Gold,
        (_, CellType.PuzzleGate)     => (System.Windows.Application.Current?.TryFindResource("WarningBrush") as Brush) ?? Brushes.OrangeRed,
        (_, CellType.Key)            => (System.Windows.Application.Current?.TryFindResource("PrimaryMutedBrush") as Brush) ?? Brushes.LimeGreen,
        (_, CellType.LockedDoor)     => (System.Windows.Application.Current?.TryFindResource("AccentBrush") as Brush) ?? Brushes.Crimson,
        _                            => (System.Windows.Application.Current?.TryFindResource("SurfaceAltBrush") as Brush) ?? Brushes.WhiteSmoke
    };

    /// <summary>
    /// Оновлює колір фону клітинки при зміні теми оформлення.
    /// </summary>
    public void RefreshBackground() => OnPropertyChanged(nameof(Background));

    public string Symbol => (_hasPlayer, _type) switch
    {
        (true, _)                => "🧑",
        (_, CellType.Goal)       => "🏁",
        (_, CellType.PuzzleGate) => "❓",
        (_, CellType.Key)        => "🗝",
        (_, CellType.LockedDoor) => "🔒",
        (_, CellType.Wall)       => "",
        _                        => ""
    };
}
