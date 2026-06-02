using MathMazeExplorer.Services;
using MathMazeExplorer.ViewModels.Auth;
using MathMazeExplorer.Views.Auth;
using System.Windows.Controls;

namespace MathMazeExplorer.Views.Auth;

public partial class RegisterView : UserControl
{
    public RegisterView() => InitializeComponent();

    private void PwdBox_PasswordChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is RegisterViewModel vm) vm.Password = PwdBox.Password;
    }

    private void ConfirmPwd_PasswordChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is RegisterViewModel vm) vm.ConfirmPassword = ConfirmPwdBox.Password;
    }
}
