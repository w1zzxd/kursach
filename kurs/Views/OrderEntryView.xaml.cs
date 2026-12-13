using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Kurs.Cafe.ViewModels;

namespace Kurs.Cafe.Views;

public partial class OrderEntryView : UserControl
{
    public OrderEntryView() => InitializeComponent();

    private void AddDishOnDoubleClick(object sender, MouseButtonEventArgs args) =>
        ExecuteRowCommand(sender, args, (DataContext as CafeViewModel)?.AddDishCommand);

    private void RemoveDishOnDoubleClick(object sender, MouseButtonEventArgs args) =>
        ExecuteRowCommand(sender, args, (DataContext as CafeViewModel)?.RemoveDishCommand);

    private static void ExecuteRowCommand(object sender, MouseButtonEventArgs args, ICommand? command)
    {
        if (args.ChangedButton != MouseButton.Left || args.OriginalSource is not DependencyObject source
            || sender is not DataGrid grid || ItemsControl.ContainerFromElement(grid, source) is not DataGridRow row)
            return;

        grid.SelectedItem = row.Item;
        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
            args.Handled = true;
        }
    }
}
