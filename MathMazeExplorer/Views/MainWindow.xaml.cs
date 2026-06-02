using MathMazeExplorer.Services;
using MathMazeExplorer.ViewModels.Auth;
using MathMazeExplorer.Views.Auth;
using MathMazeExplorer.Views.Dashboard;
using System.Windows;

namespace MathMazeExplorer.Views;

public partial class MainWindow : Window
{
    private readonly AuthService _auth = new AuthService();

    public MainWindow()
    {
        InitializeComponent();
        ShowLogin();
    }

    internal void ShowLogin()
    {
        var vm = new LoginViewModel(_auth);
        vm.NavigateRequested += result =>
        {
            if (result is null)
            {
                // null = перейти на реєстрацію
                ShowRegister();
            }
            else if (result == true)
            {
                ShowDashboard();
            }
            else
            {
                ShowDashboard();
            }
        };

        var view = new LoginView();
        view.DataContext = vm;
        NavigationService.Instance.NavigateTo(view, addToHistory: false);
    }

    internal void ShowDashboard()
    {
        NavigationService.Instance.ClearHistory();
        NavigationService.Instance.NavigateTo(new DashboardView(), addToHistory: false);
    }

    internal void ShowRegister()
    {
        var vm = new RegisterViewModel(_auth);
        vm.GoLoginRequested += ShowLogin;

        var view = new RegisterView();
        view.DataContext = vm;
        NavigationService.Instance.NavigateTo(view, addToHistory: false);
    }
}
