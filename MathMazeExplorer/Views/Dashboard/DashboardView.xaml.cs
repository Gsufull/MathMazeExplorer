using MathMazeExplorer.Services;
using MathMazeExplorer.ViewModels.Dashboard;
using MathMazeExplorer.Views.Admin;
using MathMazeExplorer.Views.Game;
using System.ComponentModel;
using System.Windows.Controls;

namespace MathMazeExplorer.Views.Dashboard;

public partial class DashboardView : UserControl
{
    private DashboardViewModel _vm = null!;

    public DashboardView()
    {
        InitializeComponent();

        _vm = new DashboardViewModel();

        _vm.PlayRequested += () =>
        {
            NavigationService.Instance.NavigateTo(new LevelSelectView());
        };
        _vm.AdminPanelRequested += () =>
        {
            NavigationService.Instance.NavigateTo(new AdminPanelView());
        };
        _vm.AboutAppRequested += () =>
        {
            NavigationService.Instance.NavigateTo(new AboutView());
        };
        _vm.LogoutRequested += () =>
        {
            NavigationService.Instance.ClearHistory();
            if (System.Windows.Application.Current.MainWindow is MainWindow mainWindow)
                mainWindow.ShowLogin();
        };

        DataContext = _vm;
        _ = _vm.InitializeAsync();

        // Коли цей Dashboard стає знову активним після GoBack() —
        // оновлюємо статистику щоб показати актуальні дані.
        NavigationService.Instance.PropertyChanged += OnNavigationChanged;
        Unloaded += (_, _) =>
        {
            NavigationService.Instance.PropertyChanged -= OnNavigationChanged;
            _vm.Cleanup();
        };
    }

    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NavigationService.CurrentView)
            && NavigationService.Instance.CurrentView == this)
        {
            _ = _vm.InitializeAsync();
        }
    }
}

