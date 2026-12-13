namespace Kurs.Cafe.Models;

public sealed class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int DishId { get; set; }
    public Dish Dish { get; set; } = null!;
    public string? DishName { get; set; }
    public string DisplayName => DishName ?? Dish.Name;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount => UnitPrice * Quantity;
}
