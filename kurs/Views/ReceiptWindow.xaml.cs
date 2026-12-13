using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Printing;
using System.Windows.Media;
using Kurs.Cafe.Models;
using Kurs.Cafe.ViewModels;

namespace Kurs.Cafe.Views;

public partial class ReceiptWindow : Window
{
    private static readonly CultureInfo ReceiptCulture = CultureInfo.GetCultureInfo("ru-RU");

    public ICommand PrintReceiptCommand { get; }

    public ReceiptWindow(OrderReceipt receipt)
    {
        InitializeComponent();
        Preview.Document = CreateDocument(receipt);
        PrintReceiptCommand = new RelayCommand(() => PrintReceipt(receipt));
        DataContext = this;
    }

    private void PrintReceipt(OrderReceipt receipt)
    {
        try
        {
            var dialog = new PrintDialog();
            if (dialog.ShowDialog() != true)
                return;

            var document = CreateDocument(receipt);
            var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
            paginator.PageSize = new Size(dialog.PrintableAreaWidth, dialog.PrintableAreaHeight);
            dialog.PrintDocument(paginator, $"Чек заказа №{receipt.Number}");
        }
        catch (PrintSystemException)
        {
            MessageBox.Show(this, "Проверьте принтер и попробуйте ещё раз.", "Печать чека",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static FlowDocument CreateDocument(OrderReceipt receipt)
    {
        var document = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 14,
            PagePadding = new Thickness(22),
            ColumnWidth = double.PositiveInfinity
        };
        document.Blocks.Add(new Paragraph(new Bold(new Run($"Чек заказа №{receipt.Number}"))) { FontSize = 23 });
        document.Blocks.Add(new Paragraph(new Run(
            $"{receipt.CreatedAt.ToString("g", ReceiptCulture)}\nСтолик №{receipt.TableNumber}\nСотрудник: {receipt.EmployeeName}")));
        if (!string.IsNullOrWhiteSpace(receipt.Comment))
            document.Blocks.Add(new Paragraph(new Run($"Комментарий: {receipt.Comment}")));

        var table = new Table { CellSpacing = 0 };
        table.Columns.Add(new TableColumn { Width = new GridLength(5, GridUnitType.Star) });
        table.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
        table.Columns.Add(new TableColumn { Width = new GridLength(2, GridUnitType.Star) });
        table.Columns.Add(new TableColumn { Width = new GridLength(2, GridUnitType.Star) });
        var rows = new TableRowGroup();
        rows.Rows.Add(CreateRow(true, "Блюдо", "Кол.", "Цена", "Сумма"));
        foreach (var line in receipt.Lines)
            rows.Rows.Add(CreateRow(false, line.Name, line.Quantity.ToString(), Money(line.UnitPrice), Money(line.Amount)));
        table.RowGroups.Add(rows);
        document.Blocks.Add(table);
        document.Blocks.Add(new Paragraph(new Run(
            $"Сумма: {Money(receipt.Subtotal)} ₽\nСкидка {receipt.DiscountPercent:0.##}%: {Money(receipt.Discount)} ₽"))
            { TextAlignment = TextAlignment.Right });
        document.Blocks.Add(new Paragraph(new Bold(new Run($"Итого: {Money(receipt.Total)} ₽")))
            { FontSize = 18, TextAlignment = TextAlignment.Right });
        return document;
    }

    private static TableRow CreateRow(bool heading, params string[] values)
    {
        var row = new TableRow();
        for (var index = 0; index < values.Length; index++)
        {
            var paragraph = new Paragraph(new Run(values[index]))
                { TextAlignment = index == 0 ? TextAlignment.Left : TextAlignment.Right };
            row.Cells.Add(new TableCell(paragraph)
            {
                Padding = new Thickness(3, 5, 3, 5),
                FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal,
                BorderBrush = Brushes.LightGray,
                BorderThickness = new Thickness(0, 0, 0, 1)
            });
        }
        return row;
    }

    private static string Money(decimal amount) => amount.ToString("N2", ReceiptCulture);
}
