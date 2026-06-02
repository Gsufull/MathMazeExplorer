using MathMazeExplorer.ViewModels.Admin;
using System.Windows.Controls;

namespace MathMazeExplorer.Views.Admin;

public partial class LabyrinthEditorView : UserControl
{
    public LabyrinthEditorView()
    {
        InitializeComponent();
        Unloaded += (_, _) => {
            if (DataContext is LabyrinthEditorViewModel vm)
            {
                vm.Cleanup();
            }
        };
    }

    public LabyrinthEditorView(LabyrinthEditorViewModel vm) : this()
    {
        DataContext = vm;
    }

    public void LoadLevel(Models.MazeLevel level)
    {
        if (DataContext is LabyrinthEditorViewModel vm)
        {
            vm.LoadLevel(level);
        }
    }
}
