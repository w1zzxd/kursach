namespace Kurs.Cafe.Models;

public sealed class OrderReceipt(Order order)
{
    public int Number { get; } = order.Id;
    public DateTime CreatedAt { get; } = order.CreatedAt;
    public int TableNumber { get; } = order.CafeTable.Number;
    public string EmployeeName { get; } = order.Employee.FullName;
    public string? Comment { get; } = order.Comment;
    public IReadOnlyList<ReceiptLine> Lines { get; } = order.Items.OrderBy(item => item.Id)
        .Select(item => new ReceiptLine(item.DisplayName, item.Quantity, item.UnitPrice)).ToArray();
    public decimal DiscountPercent { get; } = order.DiscountPercent;
    public decimal Subtotal => Lines.Sum(line => line.Amount);
    public decimal Total => Order.CalculateTotal(Subtotal, DiscountPercent);
    public decimal Discount => Subtotal - Total;
}

public sealed record ReceiptLine(string Name, int Quantity, decimal UnitPrice)
{
    public decimal Amount => Quantity * UnitPrice;
}
