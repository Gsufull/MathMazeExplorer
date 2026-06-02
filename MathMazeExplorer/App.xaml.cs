using MathMazeExplorer.Services;
using System.Windows;

namespace MathMazeExplorer;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Seed default data if first run
        await DataStore.Instance.SeedAsync();

        // Safe initialization after database is seeded
        var mainWindow = new Views.MainWindow();
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
    }
}
