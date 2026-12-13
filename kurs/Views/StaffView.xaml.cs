using System.Windows;
using System.Windows.Controls;
using Kurs.Cafe.ViewModels;

namespace Kurs.Cafe.Views;

public partial class StaffView : UserControl
{
    public StaffView() => InitializeComponent();

    public string ReadPassword() => ShowPassword.IsChecked == true ? VisiblePassword.Text : PasswordField.Password;

    public void ClearPassword()
    {
        VisiblePassword.Clear();
        PasswordField.Clear();
        ShowPassword.IsChecked = false;
    }

    private void ClearPasswordOnUnload(object sender, RoutedEventArgs args) => ClearPassword();

    private void ChangePasswordVisibility(object sender, RoutedEventArgs args)
    {
        if (ShowPassword.IsChecked == true)
        {
            VisiblePassword.Text = PasswordField.Password;
            PasswordField.Clear();
            PasswordField.Visibility = Visibility.Collapsed;
            VisiblePassword.Visibility = Visibility.Visible;
            PasswordLabel.Target = VisiblePassword;
        }
        else
        {
            PasswordField.Password = VisiblePassword.Text;
            VisiblePassword.Clear();
                VisiblePassword.Visibility = Visibility.Collapsed;
            PasswordField.Visibility = Visibility.Visible;
            PasswordLabel.Target = PasswordField;
        }
    }

    private void LoadStaff(object sender, RoutedEventArgs args)
    {
        if (DataContext is StaffViewModel viewModel && viewModel.RefreshCommand.CanExecute(null))
            viewModel.RefreshCommand.Execute(null);
    }
}
