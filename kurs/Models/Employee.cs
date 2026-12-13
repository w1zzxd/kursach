namespace Kurs.Cafe.Models;

public sealed class Employee
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public required string Login { get; set; }
    public required string PasswordHash { get; set; }
    public int RoleId { get; set; }
}
