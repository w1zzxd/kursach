using System.Windows;
using Kurs.Cafe.Models;
using Kurs.Cafe.ViewModels;

namespace Kurs.Cafe.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        var viewModel = new LoginViewModel(ReadPassword, FinishSignIn);
        DataContext = viewModel;
        Loaded += async (_, _) =>
        {
            await viewModel.InitializeAsync();
            LoginField.Focus();
        };
    }

    private string ReadPassword()
    {
        var password = PasswordField.Password;
        PasswordField.Clear();
        return password;
    }

    private void FinishSignIn(EmployeeSession? session)
    {
        if (!IsLoaded)
            return;

        if (session is null)
        {
            PasswordField.Focus();
            return;
        }

        var workspace = new MainWindow(session);
        Application.Current.MainWindow = workspace;
        workspace.Show();
        Close();
    }
}
