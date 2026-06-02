using MathMazeExplorer.Infrastructure;
using System.Windows.Media;

namespace MathMazeExplorer.ViewModels.Game;

/// <summary>
/// Представляє модель клітинки в редакторі лабіринту, що дозволяє змінювати її тип під час редагування.
/// </summary>
public class EditorCellViewModel : ObservableObject
{
    private char _cellChar;

    public int X { get; init; }
    public int Y { get; init; }

    public char CellChar
    {
        get => _cellChar;
        set
        {
            Set(ref _cellChar, value);
            OnPropertyChanged(nameof(Background));
            OnPropertyChanged(nameof(Symbol));
            OnPropertyChanged(nameof(ToolTip));
        }
    }

    public Brush Background => _cellChar switch
    {
        'W' => (System.Windows.Application.Current?.TryFindResource("BorderBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(60, 60, 70)),
        'S' => (System.Windows.Application.Current?.TryFindResource("PrimaryBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(30, 180, 100)),
        'G' => (System.Windows.Application.Current?.TryFindResource("SuccessBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(255, 200, 30)),
        'P' => (System.Windows.Application.Current?.TryFindResource("WarningBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(220, 80, 50)),
        'K' => (System.Windows.Application.Current?.TryFindResource("PrimaryMutedBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(80, 200, 80)),
        'D' => (System.Windows.Application.Current?.TryFindResource("AccentBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(180, 60, 60)),
        _   => (System.Windows.Application.Current?.TryFindResource("SurfaceAltBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(235, 235, 240))
    };

    /// <summary>
    /// Оновлює колір фону клітинки при зміні теми оформлення додатка.
    /// </summary>
    public void RefreshBackground() => OnPropertyChanged(nameof(Background));

    public string Symbol => _cellChar switch
    {
        'W' => "█",
        'S' => "S",
        'G' => "🏁",
        'P' => "❓",
        'K' => "🗝",
        'D' => "🔒",
        _   => ""
    };

    public string ToolTip => _cellChar switch
    {
        'W' => "Стіна",
        'S' => "Старт",
        'G' => "Фініш",
        'P' => "Математичні ворота",
        'K' => "Ключ",
        'D' => "Замкнені двері",
        _   => "Порожньо"
    };

    /// <summary>
    /// Повертає наступний символ типу клітинки при циклічному перемиканні (кліку).
    /// </summary>
    public static char NextChar(char current) => current switch
    {
        ' ' => 'W',
        'W' => 'S',
        'S' => 'G',
        'G' => 'P',
        'P' => 'K',
        'K' => 'D',
        'D' => ' ',
        _   => ' '
    };
}
