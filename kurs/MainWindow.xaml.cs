using System.Windows;
using System.Windows.Threading;
using Kurs.Cafe.Models;
using Kurs.Cafe.ViewModels;
using Kurs.Cafe.Views;

namespace Kurs.Cafe;

public partial class MainWindow : Window
{
    public MainWindow(EmployeeSession session)
    {
        InitializeComponent();
        var viewModel = new CafeViewModel(session, SignOut, StaffPanel.ReadPassword, StaffPanel.ClearPassword, ShowReceipt);
        DataContext = viewModel;
        var orderTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        orderTimer.Tick += async (_, _) => await viewModel.AdvanceDueOrdersAsync();
        Closed += (_, _) => orderTimer.Stop();
        Loaded += async (_, _) =>
        {
            await viewModel.InitializeAsync();
            if (IsLoaded)
                orderTimer.Start();
        };
    }

    private void ShowReceipt(OrderReceipt receipt) => new ReceiptWindow(receipt) { Owner = this }.ShowDialog();

    private void SignOut(bool hasUnsavedOrder)
    {
        if (hasUnsavedOrder && MessageBox.Show(this, "Выйти и сбросить несохранённый заказ?",
                "Смена сотрудника", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        var login = new LoginWindow();
        Application.Current.MainWindow = login;
        login.Show();
        Close();
    }
}
