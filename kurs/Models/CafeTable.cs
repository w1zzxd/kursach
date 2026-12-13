namespace Kurs.Cafe.Models;

public sealed class CafeTable
{
    public const string AvailableStatus = "Доступен";
    public const string OccupiedStatus = "Занят";

    public int Id { get; set; }
    public int Number { get; set; }
    public int Capacity { get; set; }
    public string Status { get; set; } = AvailableStatus;
    public string Label => $"Стол №{Number} · {Capacity} мест";
}
