using Kurs.Cafe.Models;
using Microsoft.EntityFrameworkCore;

namespace Kurs.Cafe.Data;

internal static class CafeInitialData
{
    public const string EmployeePasswordHash =
        "0A0D2E6BA2F2BBBC93AEB84AF229CF17:F1057B629FE5356EBB22DE7590CE66CD58FE07A321AAD7C2CAD40BE216E58920";

    public static void Configure(ModelBuilder model)
    {
        model.Entity<Role>().HasData(new Role { Id = 1, Name = "Официант" });
        model.Entity<Employee>().HasData(new Employee
        {
            Id = 1, RoleId = 1, FullName = "Официант", Login = "off", PasswordHash = EmployeePasswordHash
        });
        model.Entity<CafeTable>().HasData(
            new CafeTable { Id = 1, Number = 1, Capacity = 2 },
            new CafeTable { Id = 2, Number = 2, Capacity = 4 },
            new CafeTable { Id = 3, Number = 3, Capacity = 4 },
            new CafeTable { Id = 4, Number = 4, Capacity = 6 });
        model.Entity<Customer>().HasData(new Customer
        {
            Id = 1, FullName = "Гость с картой кафе", Phone = "0000000000", DiscountPercent = 10
        });
        model.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Горячее" },
            new Category { Id = 2, Name = "Напитки" },
            new Category { Id = 3, Name = "Десерты" });
        model.Entity<Dish>().HasData(
            new Dish { Id = 1, CategoryId = 1, Name = "Паста с грибами", Price = 420, IsAvailable = true },
            new Dish { Id = 2, CategoryId = 1, Name = "Крем-суп из тыквы", Price = 310, IsAvailable = true },
            new Dish { Id = 3, CategoryId = 2, Name = "Капучино", Price = 190, IsAvailable = true },
            new Dish { Id = 4, CategoryId = 2, Name = "Облепиховый чай", Price = 240, IsAvailable = true },
            new Dish { Id = 5, CategoryId = 3, Name = "Чизкейк", Price = 290, IsAvailable = true });
    }

}
