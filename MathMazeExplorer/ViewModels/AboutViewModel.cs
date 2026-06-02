using MathMazeExplorer.Infrastructure;
using MathMazeExplorer.Services;
using System.Windows.Input;

namespace MathMazeExplorer.ViewModels;

/// <summary>
/// Модель представлення для вікна "Про застосунок", що містить інформацію про версію та середовище.
/// </summary>
public class AboutViewModel : ObservableObject
{
    public string AppVersion    => "1.0.0";
    public string BuildDate     => "2026";
    public string DotNetVersion => Environment.Version.ToString();

    public ICommand BackCommand { get; }

    public AboutViewModel()
    {
        BackCommand = new RelayCommand(() => NavigationService.Instance.GoBack(),
                                        () => NavigationService.Instance.CanGoBack);
    }
}
