using MathMazeExplorer.ViewModels.Auth;
using System.Windows.Controls;

namespace MathMazeExplorer.Views.Auth;

public partial class LoginView : UserControl
{
    public LoginView() => InitializeComponent();

    private void PwdBox_PasswordChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel vm)
            vm.Password = PwdBox.Password;
    }
}
