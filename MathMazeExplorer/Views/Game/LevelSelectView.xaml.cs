using MathMazeExplorer.Services;
using MathMazeExplorer.ViewModels.Game;
using System.Windows.Controls;

namespace MathMazeExplorer.Views.Game;

public partial class LevelSelectView : UserControl
{
    public LevelSelectView()
    {
        InitializeComponent();

        var vm = new LevelSelectViewModel();

        vm.LevelSelected += async level =>
        {
            var gameView = new MazeView();
            NavigationService.Instance.NavigateTo(gameView);
            await gameView.StartAsync(level);
        };

        vm.LogoutRequested += () =>
        {
            NavigationService.Instance.ClearHistory();
            if (System.Windows.Application.Current.MainWindow is Views.MainWindow mainWindow)
                mainWindow.ShowLogin();
        };

        vm.BackRequested += () =>
        {
            NavigationService.Instance.GoBack();
        };

        DataContext = vm;
        _ = vm.InitializeAsync();
    }
}
