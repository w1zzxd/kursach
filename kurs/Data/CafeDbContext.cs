using Kurs.Cafe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Kurs.Cafe.Data;

public sealed class CafeDbContext(DbContextOptions<CafeDbContext> options) : DbContext(options)
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<CafeTable> CafeTables => Set<CafeTable>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Dish> Dishes => Set<Dish>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public static CafeDbContext Create()
    {
        var connectionString = Environment.GetEnvironmentVariable("CAFE_SQL_CONNECTION")
            ?? @"Server=(localdb)\MSSQLLocalDB;Database=KursCafeOrders;Integrated Security=True;TrustServerCertificate=True;";
        return new CafeDbContext(new DbContextOptionsBuilder<CafeDbContext>()
            .UseSqlServer(connectionString)
            .Options);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Role>().Property(role => role.Name).HasMaxLength(80);
        model.Entity<Role>().HasIndex(role => role.Name).IsUnique();
        model.Entity<Employee>().Property(employee => employee.FullName).HasMaxLength(150);
        model.Entity<Employee>().Property(employee => employee.Login).HasMaxLength(80);
        model.Entity<Employee>().Property(employee => employee.PasswordHash).HasMaxLength(255);
        model.Entity<Employee>().HasIndex(employee => employee.Login).IsUnique();
        model.Entity<Employee>().HasOne<Role>().WithMany().HasForeignKey(employee => employee.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        model.Entity<CafeTable>().HasIndex(table => table.Number).IsUnique();
        model.Entity<CafeTable>().HasOne(table => table.Waiter).WithMany()
            .HasForeignKey(table => table.WaiterId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<CafeTable>().Property(table => table.Status).HasMaxLength(32);
        model.Entity<CafeTable>().ToTable(table => table.HasCheckConstraint(
            "CK_CafeTables_Capacity", "[Capacity] > 0 AND [Number] > 0"));
        model.Entity<Customer>().Property(customer => customer.FullName).HasMaxLength(150);
        model.Entity<Customer>().Property(customer => customer.Phone).HasMaxLength(32);
        model.Entity<Customer>().Property(customer => customer.DiscountPercent).HasPrecision(5, 2);
        model.Entity<Customer>().ToTable(table => table.HasCheckConstraint(
            "CK_Customers_Discount", "[DiscountPercent] BETWEEN 0 AND 100"));

        model.Entity<Category>().Property(category => category.Name).HasMaxLength(80);
        model.Entity<Dish>().Property(dish => dish.Name).HasMaxLength(120);
        model.Entity<Dish>().Property(dish => dish.Price).HasPrecision(12, 2);
        model.Entity<Dish>().HasOne(dish => dish.Category).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Dish>().ToTable(table => table.HasCheckConstraint("CK_Dishes_Price", "[Price] >= 0"));

        model.Entity<Order>().Property(order => order.Status).HasConversion<string>().HasMaxLength(16);
        model.Entity<Order>().Property(order => order.Comment).HasMaxLength(Order.CommentLimit);
        model.Entity<Order>().Property(order => order.DiscountPercent).HasPrecision(5, 2);
        model.Entity<Order>().HasOne(order => order.Employee).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Order>().HasOne(order => order.CafeTable).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Order>().HasOne<Customer>().WithMany().HasForeignKey(order => order.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);
        model.Entity<Order>().ToTable(table => table.HasCheckConstraint(
            "CK_Orders_Discount", "[DiscountPercent] BETWEEN 0 AND 100"));
        model.Entity<Order>().HasIndex(order => order.CafeTableId).IsUnique()
            .HasFilter("[Status] IN ('New', 'Preparing', 'Served')");

        model.Entity<OrderItem>().Property(item => item.DishName).HasMaxLength(120);
        model.Entity<OrderItem>().Property(item => item.UnitPrice).HasPrecision(12, 2);
        model.Entity<OrderItem>().HasOne(item => item.Dish).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<OrderItem>().HasIndex(item => new { item.OrderId, item.DishId }).IsUnique();
        model.Entity<OrderItem>().ToTable(table => table.HasCheckConstraint(
            "CK_OrderItems_QuantityAndPrice", "[Quantity] > 0 AND [UnitPrice] >= 0"));

        CafeInitialData.Configure(model);
    }
}

public sealed class CafeDbContextFactory : IDesignTimeDbContextFactory<CafeDbContext>
{
    public CafeDbContext CreateDbContext(string[] args) => CafeDbContext.Create();
}
