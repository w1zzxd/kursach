namespace Kurs.Cafe.Models;

public sealed record EmployeeSession(int Id, string FullName, string RoleName)
{
    public const string WaiterRole = "Официант";
    public const string AdministratorRole = "Администратор";
    public bool CanManageMenu => RoleName == AdministratorRole;
    public string Label => FullName == RoleName ? FullName : $"{FullName} · {RoleName}";
}
