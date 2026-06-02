using MathMazeExplorer.Services;
using MathMazeExplorer.ViewModels.Admin;
using System.Windows.Controls;

namespace MathMazeExplorer.Views.Admin;

public partial class AdminPanelView : UserControl
{
    public AdminPanelView()
    {
        InitializeComponent();

        var vm = new AdminPanelViewModel();

        // "Вийти" з адмін-панелі → повернення на Dashboard (GoBack).
        // Сесія залишається активною, виходу з системи не відбувається.
        vm.LogoutRequested += () =>
        {
            NavigationService.Instance.GoBack();
        };

        // Коли адмін хоче відредагувати рівень у візуальному редакторі —
        // переходимо на вкладку «Редактор» (індекс 4) та завантажуємо рівень.
        vm.EditLevelRequested += level =>
        {
            AdminTabControl.SelectedIndex = 4;
            EditorView.LoadLevel(level);
        };

        DataContext = vm;
        _ = vm.LoadAllAsync();
    }
}
