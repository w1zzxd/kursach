namespace Kurs.Cafe.Models;

public sealed class Order
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? AcceptedAtUtc { get; set; }
    public DateTime? ServedAtUtc { get; set; }
    public OrderStatus Status { get; set; }
    public const int CommentLimit = 300;
    public string? Comment { get; set; }
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public int CafeTableId { get; set; }
    public CafeTable CafeTable { get; set; } = null!;
    public int? CustomerId { get; set; }
    public decimal DiscountPercent { get; set; }
    public List<OrderItem> Items { get; set; } = [];
    public decimal Total => CalculateTotal(Items.Sum(item => item.Amount), DiscountPercent);

    public static decimal CalculateTotal(decimal subtotal, decimal discountPercent) =>
        Math.Round(subtotal * (1 - discountPercent / 100), 2, MidpointRounding.AwayFromZero);
}
