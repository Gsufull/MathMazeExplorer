using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MathMazeExplorer.Infrastructure;

/// <summary>
/// Базовий клас для об'єктів MVVM, що підтримують сповіщення про зміну властивостей (INotifyPropertyChanged).
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }
}
