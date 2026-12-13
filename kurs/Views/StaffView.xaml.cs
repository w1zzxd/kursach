using System.Windows;
using System.Windows.Controls;
using Kurs.Cafe.ViewModels;

namespace Kurs.Cafe.Views;

public partial class StaffView : UserControl
{
    public StaffView() => InitializeComponent();

    public string ReadPassword() => PasswordField.Password;
    public void ClearPassword() => PasswordField.Clear();

    private void LoadStaff(object sender, RoutedEventArgs args)
    {
        if (DataContext is StaffViewModel viewModel && viewModel.RefreshCommand.CanExecute(null))
            viewModel.RefreshCommand.Execute(null);
    }
}
