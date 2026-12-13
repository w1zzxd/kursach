using System.Windows;
using System.Windows.Controls;
using Kurs.Cafe.ViewModels;

namespace Kurs.Cafe.Views;

public partial class MenuView : UserControl
{
    public MenuView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is MenuViewModel menu && menu.Categories.Count == 0)
                menu.RefreshCommand.Execute(null);
        };
    }

    private void KeepSavedAvailability(object sender, RoutedEventArgs args)
    {
        if (sender is CheckBox checkBox)
            checkBox.GetBindingExpression(CheckBox.IsCheckedProperty)?.UpdateTarget();
    }
}
