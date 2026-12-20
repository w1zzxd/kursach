using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kurs.Cafe.Data;
using Kurs.Cafe.Models;
using Microsoft.EntityFrameworkCore;

namespace Kurs.Cafe.ViewModels;

public sealed class MenuViewModel(EmployeeSession session, Action menuChanged) : INotifyPropertyChanged
{
    private bool _busy;
    private Dish? _selectedDish;
    private string _message = "";
    private string _name = "";
    private string _price = "";
    private Category? _category;
    private static readonly CultureInfo PriceCulture = CultureInfo.GetCultureInfo("ru-RU");

    public event PropertyChangedEventHandler? PropertyChanged;
    public IReadOnlyList<Dish> Dishes { get; private set; } = [];
    public IReadOnlyList<Category> Categories { get; private set; } = [];

    public ICommand NewDishCommand => field ??= new RelayCommand(() => SelectedDish = null, CanEdit);
    public ICommand SaveDishCommand => field ??= new RelayCommand(async () => await RunAsync(SaveAsync), CanEdit);
    public ICommand RefreshCommand => field ??= new RelayCommand(async () => await RunAsync(async db =>
    {
        var selected = SelectedDish;
        var draft = (Name, Price, CategoryId: Category?.Id);
        var hasDraft = Name != (selected?.Name ?? "")
            || Price != (selected?.Price.ToString("0.00", PriceCulture) ?? "")
            || Category?.Id != selected?.CategoryId;
        await LoadAsync(db, selected?.Id);
        if (hasDraft && (selected is null || SelectedDish is not null))
        {
            Name = draft.Name;
            Price = draft.Price;
            Category = Categories.FirstOrDefault(category => category.Id == draft.CategoryId);
        }
        Message = "";
    }), CanEdit);

    public ICommand ToggleAvailabilityCommand => field ??= new RelayCommand(
        async parameter => await RunAsync(db => ToggleAvailabilityAsync(db, (Dish)parameter!)),
        parameter => CanEdit() && parameter is Dish);

    public string Message { get => _message; private set => Set(ref _message, value); }
    public string Name { get => _name; set => Set(ref _name, value); }
    public string Price { get => _price; set => Set(ref _price, value); }
    public Category? Category { get => _category; set => Set(ref _category, value); }
    public bool IsIdle => !_busy;

    public Dish? SelectedDish
    {
        get => _selectedDish;
        set
        {
            Set(ref _selectedDish, value);
            Name = value?.Name ?? "";
            Price = value?.Price.ToString("0.00", PriceCulture) ?? "";
            Category = Categories.FirstOrDefault(category => category.Id == value?.CategoryId);
        }
    }

    private bool CanEdit() => !_busy && session.CanManageMenu;

    private async Task RunAsync(Func<CafeDbContext, Task> action)
    {
        if (!CanEdit())
            return;

        _busy = true;
        Notify(nameof(IsIdle));
        CommandManager.InvalidateRequerySuggested();
        try
        {
            await using var db = CafeDbContext.Create();
            var canManageMenu = await (
                from employee in db.Employees
                join role in db.Roles on employee.RoleId equals role.Id
                where employee.Id == session.Id && role.Name == EmployeeSession.AdministratorRole
                select employee.Id
            ).AnyAsync();
            if (!canManageMenu)
            {
                Message = "Требуется роль администратора.";
                return;
            }

            await action(db);
        }
        catch (Exception error)
        {
            Message = $"Ошибка базы данных. {error.GetBaseException().Message}";
        }
        finally
        {
            _busy = false;
            Notify(nameof(IsIdle));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private async Task LoadAsync(CafeDbContext db, int? selectedId)
    {
        Categories = await db.Categories.AsNoTracking().OrderBy(category => category.Name).ToListAsync();
        Dishes = await db.Dishes.AsNoTracking().Include(dish => dish.Category)
            .OrderBy(dish => dish.Category.Name).ThenBy(dish => dish.Name).ToListAsync();
        Notify(nameof(Categories));
        Notify(nameof(Dishes));
        SelectedDish = Dishes.FirstOrDefault(dish => dish.Id == selectedId);
    }

    private async Task ToggleAvailabilityAsync(CafeDbContext db, Dish dish)
    {
        var selectedId = SelectedDish?.Id;
        var draft = (Name, Price, CategoryId: Category?.Id);
        var available = !dish.IsAvailable;
        var updated = await db.Dishes.Where(item => item.Id == dish.Id && item.IsAvailable == dish.IsAvailable)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.IsAvailable, available));
        await LoadAsync(db, selectedId);
        Name = draft.Name;
        Price = draft.Price;
        Category = Categories.FirstOrDefault(category => category.Id == draft.CategoryId);
        menuChanged();
        Message = updated == 0 ? "Список меню обновлён." : available ? "Блюдо в продаже." : "Блюдо снято с продажи.";
    }

    private async Task SaveAsync(CafeDbContext db)
    {
        var name = Name.Trim();
        if (name.Length is 0 or > 120 || Category is null)
        {
            Message = "Укажите название блюда и выберите категорию.";
            return;
        }

        if (!decimal.TryParse(Price.Trim().Replace('.', ','), NumberStyles.AllowDecimalPoint,
                PriceCulture, out var price) || price < 0 || price > 9_999_999_999.99m
            || price != Math.Round(price, 2))
        {
            Message = "Введите цену с двумя знаками после запятой или меньше.";
            return;
        }

        var dish = SelectedDish is null ? new Dish { Name = name, IsAvailable = true } : await db.Dishes.FindAsync(SelectedDish.Id);
        if (dish is null)
        {
            await LoadAsync(db, null);
            Message = "Блюдо больше не существует.";
            return;
        }

        dish.Name = name;
        dish.CategoryId = Category.Id;
        dish.Price = price;
        if (dish.Id == 0)
            db.Dishes.Add(dish);

        await db.SaveChangesAsync();
        menuChanged();
        await LoadAsync(db, dish.Id);
        Message = "Блюдо сохранено.";
    }

    private void Set<T>(ref T fieldValue, T value, [CallerMemberName] string? property = null)
    {
        fieldValue = value;
        Notify(property);
    }

    private void Notify(string? property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
