namespace Kurs.Cafe.Models;

public sealed class Customer
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public required string Phone { get; set; }
    public decimal DiscountPercent { get; set; }
}
