using MathMazeExplorer.Models;
using MathMazeExplorer.Services;
using MathMazeExplorer.ViewModels.Game;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MathMazeExplorer.Views.Game;

public partial class MazeView : UserControl
{
    private MazeViewModel? _vm;

    public MazeView()
    {
        InitializeComponent();
        Loaded += (_, _) => Focus(); // grab keyboard focus
        Unloaded += (_, _) => _vm?.Cleanup();
    }

    public async Task StartAsync(MazeLevel level)
    {
        _vm = new MazeViewModel();
        DataContext = _vm;
        await _vm.LoadLevelAsync(level);
    }

    protected void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.OriginalSource is TextBox) return;
        if (_vm?.HandleKey(e.Key) == true)
        {
            e.Handled = true;
        }
    }

    private void BackToLevels_Click(object sender, RoutedEventArgs e)
    {
        _vm?.Cleanup();
        NavigationService.Instance.GoBack();
    }
}
