using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kurs.Cafe.Data;
using Kurs.Cafe.Models;
using Microsoft.EntityFrameworkCore;

namespace Kurs.Cafe.ViewModels;

public sealed class CafeViewModel : INotifyPropertyChanged
{
    private static readonly TimeSpan KitchenDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ServedGracePeriod = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(5);
    private DateTime _nextRefreshUtc;
    private bool _busy = true;
    private string _message = "Подключение к базе данных…";
    private Dish? _dish;
    private CafeTable? _table;
    private HallTableRow? _hallTable;
    private CustomerChoice? _customer;
    private CartLine? _line;
    private IReadOnlyList<OrderRow> _allOrders = [];
    private OrderRow? _selectedOrder;
    private DateTime? _selectedOrderDate;
    private OrderHourChoice _selectedOrderHour;
    private string _orderComment = "";

    public CafeViewModel(EmployeeSession session, Action<bool> signOut,
        Func<string>? readStaffPassword = null, Action? clearStaffPassword = null,
        Action<OrderReceipt>? showReceipt = null)
    {
        Session = session;
        OrderHours = [new(null, "Весь день"), .. Enumerable.Range(0, 24)
            .Select(hour => new OrderHourChoice(hour, $"{hour:00}:00–{hour:00}:59"))];
        _selectedOrderHour = OrderHours[0];
        AddDishCommand = new RelayCommand(AddDish, () => !_busy && SelectedDish is not null);
        RemoveDishCommand = new RelayCommand(RemoveDish, () => !_busy && SelectedLine is not null);
        SaveOrderCommand = new RelayCommand(async () => await RunAsync(SaveOrderAsync),
            () => !_busy && SelectedTable is not null && Cart.Count > 0 && OrderComment.Trim().Length <= Order.CommentLimit);
        RefreshCommand = new RelayCommand(async () => await InitializeAsync(), () => !_busy);
        Menu = new MenuViewModel(session, () => RefreshCommand.Execute(null));
        Staff = new StaffViewModel(session, readStaffPassword ?? (() => ""), clearStaffPassword ?? (() => { }));
        SignOutCommand = new RelayCommand(() => signOut(Cart.Count > 0 || !string.IsNullOrWhiteSpace(OrderComment)), () => !_busy && Menu.IsIdle && Staff.IsIdle);
        AdvanceOrderCommand = new RelayCommand(async () => await RunAsync(() => ChangeStatusAsync(false)),
            () => !_busy && SelectedOrder?.CanAdvance == true);
        ShowReceiptCommand = new RelayCommand(() => showReceipt?.Invoke(SelectedOrder!.CreateReceipt()),
            () => !_busy && showReceipt is not null && SelectedOrder?.CanShowReceipt == true);
        CancelOrderCommand = new RelayCommand(async () => await RunAsync(() => ChangeStatusAsync(true)),
            () => !_busy && SelectedOrder?.IsActive == true);
        ReleaseTableCommand = new RelayCommand(async () => await RunAsync(ReleaseTableAsync),
            () => !_busy && SelectedHallTable?.CanRelease == true);
        SelectTodayCommand = new RelayCommand(() =>
        {
            _selectedOrderDate = DateTime.Today;
            _selectedOrderHour = OrderHours[0];
            Notify(nameof(SelectedOrderDate));
            Notify(nameof(SelectedOrderHour));
            ApplyOrderFilter();
        });
        ClearOrderFilterCommand = new RelayCommand(() =>
        {
            _selectedOrderDate = null;
            _selectedOrderHour = OrderHours[0];
            Notify(nameof(SelectedOrderDate));
            Notify(nameof(SelectedOrderHour));
            ApplyOrderFilter();
        }, () => HasOrderFilter);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public IReadOnlyList<Dish> Dishes { get; private set; } = [];
    public IReadOnlyList<CafeTable> AvailableTables { get; private set; } = [];
    public IReadOnlyList<HallTableRow> HallTables { get; private set; } = [];
    public IReadOnlyList<CustomerChoice> Customers { get; private set; } = [];
    public EmployeeSession Session { get; }
    public MenuViewModel Menu { get; }
    public StaffViewModel Staff { get; }
    public bool IsIdle => !_busy;
    public IReadOnlyList<OrderRow> Orders { get; private set; } = [];
    public IReadOnlyList<OrderHourChoice> OrderHours { get; }
    public IReadOnlyList<CartLine> Cart { get; private set; } = [];
    public ICommand AddDishCommand { get; }
    public ICommand RemoveDishCommand { get; }
    public ICommand SaveOrderCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand SignOutCommand { get; }
    public ICommand AdvanceOrderCommand { get; }
    public ICommand CancelOrderCommand { get; }
    public ICommand ShowReceiptCommand { get; }
    public ICommand ReleaseTableCommand { get; }
    public ICommand SelectTodayCommand { get; }
    public ICommand ClearOrderFilterCommand { get; }

    public int CommentLimit => Order.CommentLimit;
    public string OrderComment { get => _orderComment; set => Set(ref _orderComment, value); }
    public string Message { get => _message; private set => Set(ref _message, value); }
    public Dish? SelectedDish { get => _dish; set => Set(ref _dish, value); }
    public CafeTable? SelectedTable { get => _table; set => Set(ref _table, value); }
    public HallTableRow? SelectedHallTable { get => _hallTable; set => Set(ref _hallTable, value); }
    public CartLine? SelectedLine { get => _line; set => Set(ref _line, value); }
    public OrderRow? SelectedOrder { get => _selectedOrder; set => Set(ref _selectedOrder, value); }
    public bool HasOrderFilter => _selectedOrderDate is not null || _selectedOrderHour.Hour is not null;
    public string OrderFilterSummary => HasOrderFilter
        ? $"Показано: {Orders.Count} из {_allOrders.Count}"
        : $"Всего: {_allOrders.Count}";
    public string EmptyOrdersMessage => Orders.Count > 0 ? ""
        : _selectedOrderDate is not null && _selectedOrderHour.Hour is not null ? "За выбранную дату и час заказов нет"
        : _selectedOrderDate is not null ? "За выбранную дату заказов нет"
        : _selectedOrderHour.Hour is not null ? "За выбранный час заказов нет"
        : "Заказов пока нет";

    public DateTime? SelectedOrderDate
    {
        get => _selectedOrderDate;
        set
        {
            var date = value?.Date;
            if (_selectedOrderDate == date)
                return;
            _selectedOrderDate = date;
            Notify(nameof(SelectedOrderDate));
            ApplyOrderFilter();
        }
    }

    public OrderHourChoice SelectedOrderHour
    {
        get => _selectedOrderHour;
        set
        {
            var hour = value ?? OrderHours[0];
            if (_selectedOrderHour == hour)
                return;
            _selectedOrderHour = hour;
            Notify(nameof(SelectedOrderHour));
            ApplyOrderFilter();
        }
    }
    public CustomerChoice? SelectedCustomer
    {
        get => _customer;
        set
        {
            Set(ref _customer, value);
            Notify(nameof(Total));
        }
    }

    public decimal Total => Order.CalculateTotal(Cart.Sum(line => line.Amount), SelectedCustomer?.DiscountPercent ?? 0);

    public Task InitializeAsync() => RunAsync(async () =>
    {
        await using var db = CafeDbContext.Create();
        await db.Database.MigrateAsync();
        await LoadAsync(db);
        Message = "";
    });

    public Task AdvanceDueOrdersAsync()
    {
        var now = DateTime.UtcNow;
        var kitchenCutoff = now - KitchenDelay;
        var closeCutoff = now - ServedGracePeriod;
        if (_busy || (now < _nextRefreshUtc && !_allOrders.Any(order =>
                (order.Status == OrderStatus.New && order.AcceptedAtUtc <= kitchenCutoff)
                || (order.Status == OrderStatus.Served && order.ServedAtUtc <= closeCutoff))))
            return Task.CompletedTask;

        _nextRefreshUtc = now + RefreshInterval;
        return RunAsync(async () =>
        {
            await using var db = CafeDbContext.Create();
            await LoadAsync(db);
        });
    }

    private void AddDish()
    {
        var dish = SelectedDish!;
        var line = Cart.FirstOrDefault(item => item.DishId == dish.Id);
        if (line is null)
            SetCart([.. Cart, new CartLine(dish.Id, dish.Name, dish.Price, 1)]);
        else
            SetCart(Cart.Select(item => item == line ? item with { Quantity = item.Quantity + 1 } : item).ToArray());
        SelectedLine = Cart.Single(item => item.DishId == dish.Id);
    }

    private void RemoveDish()
    {
        var line = SelectedLine!;
        SetCart(Cart.Where(item => item != line || line.Quantity > 1)
            .Select(item => item == line ? item with { Quantity = item.Quantity - 1 } : item).ToArray());
        SelectedLine = Cart.FirstOrDefault(item => item.DishId == line.DishId);
    }

    private void SetCart(IReadOnlyList<CartLine> cart)
    {
        Cart = cart;
        Notify(nameof(Cart));
        Notify(nameof(Total));
    }

    private async Task LoadAsync(CafeDbContext db)
    {
        var now = DateTime.UtcNow;
        var kitchenCutoff = now - KitchenDelay;
        var closeCutoff = now - ServedGracePeriod;
        await db.Orders.Where(order => order.Status == OrderStatus.New
                && (order.AcceptedAtUtc == null || order.AcceptedAtUtc <= kitchenCutoff))
            .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.Status, OrderStatus.Preparing));
        await db.Orders.Where(order => order.Status == OrderStatus.Served
                && (order.ServedAtUtc == null || order.ServedAtUtc <= closeCutoff))
            .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.Status, OrderStatus.Closed));

        var activeTables = ActiveTableIds(db);

        var dishes = await db.Dishes.AsNoTracking().Include(dish => dish.Category)
            .Where(dish => dish.IsAvailable).OrderBy(dish => dish.Category.Name).ThenBy(dish => dish.Name).ToListAsync();
        var availableTables = await db.CafeTables.AsNoTracking().Where(table => table.Status == CafeTable.AvailableStatus
            && !activeTables.Contains(table.Id)).OrderBy(table => table.Number).ToListAsync();
        var hallTables = await db.CafeTables.AsNoTracking()
            .Where(table => Session.CanManageMenu || table.WaiterId == Session.Id || table.Status == CafeTable.AvailableStatus)
            .OrderBy(table => table.Number)
            .Select(table => new HallTableRow(table.Id, table.Number, table.Capacity, table.Status,
                activeTables.Contains(table.Id), table.Waiter == null ? "—" : table.Waiter.FullName,
                db.Orders.Where(order => order.CafeTableId == table.Id).Max(order => (int?)order.Id))).ToListAsync();
        var customers = await db.Customers.AsNoTracking().OrderBy(customer => customer.FullName).ToListAsync();
        var orders = await db.Orders.AsNoTracking().Include(order => order.CafeTable).Include(order => order.Employee)
            .Include(order => order.Items).ThenInclude(item => item.Dish)
            .Where(order => Session.CanManageMenu || order.EmployeeId == Session.Id
                || (order.CafeTable.WaiterId == Session.Id
                    && order.Status != OrderStatus.Closed && order.Status != OrderStatus.Cancelled))
            .OrderByDescending(order => order.Id).ToListAsync();

        var dishId = SelectedDish?.Id;
        var tableId = SelectedTable?.Id;
        var hallTableId = SelectedHallTable?.Id;
        var customerId = SelectedCustomer?.Id;
        var orderId = SelectedOrder?.Id;

        Dishes = dishes;
        AvailableTables = availableTables;
        HallTables = hallTables;
        Customers = [new(null, "Без карты", 0), .. customers.Select(customer =>
            new CustomerChoice(customer.Id, $"{customer.FullName} · {customer.DiscountPercent:0.##}%", customer.DiscountPercent))];
        _allOrders = orders.Select(order => new OrderRow(order)).ToArray();
        Notify(nameof(Dishes));
        Notify(nameof(AvailableTables));
        Notify(nameof(HallTables));
        Notify(nameof(Customers));
        SelectedDish = Dishes.FirstOrDefault(dish => dish.Id == dishId);
        SelectedTable = AvailableTables.FirstOrDefault(table => table.Id == tableId);
        SelectedHallTable = HallTables.FirstOrDefault(table => table.Id == hallTableId);
        SelectedCustomer = Customers.FirstOrDefault(customer => customer.Id == customerId) ?? Customers[0];
        ApplyOrderFilter(orderId);
        _nextRefreshUtc = DateTime.UtcNow + RefreshInterval;
    }

    private void ApplyOrderFilter(int? preferredOrderId = null)
    {
        var orderId = preferredOrderId ?? SelectedOrder?.Id;
        Orders = _allOrders.Where(order =>
                (_selectedOrderDate is null || order.CreatedAt.Date == _selectedOrderDate.Value.Date)
                && (_selectedOrderHour.Hour is null || order.CreatedAt.Hour == _selectedOrderHour.Hour.Value))
            .ToArray();
        Notify(nameof(Orders));
        Notify(nameof(HasOrderFilter));
        Notify(nameof(OrderFilterSummary));
        Notify(nameof(EmptyOrdersMessage));
        SelectedOrder = Orders.FirstOrDefault(order => order.Id == orderId);
        CommandManager.InvalidateRequerySuggested();
    }

    private async Task SaveOrderAsync()
    {
        await using var db = CafeDbContext.Create();
        var tableId = SelectedTable!.Id;
        var customer = SelectedCustomer;
        var lines = Cart;
        var comment = OrderComment.Trim();
        var dishIds = lines.Select(line => line.DishId).ToArray();
        var availableCount = await db.Dishes.CountAsync(dish => dishIds.Contains(dish.Id) && dish.IsAvailable);
        if (availableCount != dishIds.Length)
        {
            Message = "Одно из блюд больше недоступно. Удалите его из заказа.";
            return;
        }

        var order = new Order
        {
            EmployeeId = Session.Id,
            CafeTableId = tableId,
            CustomerId = customer?.Id,
            Comment = comment.Length == 0 ? null : comment,
            DiscountPercent = customer?.DiscountPercent ?? 0,
            Items = lines.Select(line => new OrderItem
            {
                DishId = line.DishId, DishName = line.Name, Quantity = line.Quantity, UnitPrice = line.UnitPrice
            }).ToList()
        };
        bool reserved;
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            var activeTables = ActiveTableIds(db);
            int? waiterId = Session.CanManageMenu ? null : Session.Id;
            reserved = await db.CafeTables
                .Where(table => table.Id == tableId && table.Status == CafeTable.AvailableStatus
                    && !activeTables.Contains(table.Id))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(table => table.Status, CafeTable.OccupiedStatus)
                    .SetProperty(table => table.WaiterId, waiterId)) == 1;
            if (reserved)
            {
                var acceptedAt = DateTime.UtcNow;
                order.CreatedAt = acceptedAt.ToLocalTime();
                order.AcceptedAtUtc = acceptedAt;
                db.Orders.Add(order);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
        }

        if (!reserved)
        {
            await LoadAsync(db);
            Message = "Столик уже занят. Выберите другой.";
            return;
        }

        SetCart([]);
        OrderComment = "";
        SelectedCustomer = Customers[0];
        Message = $"Заказ №{order.Id} сохранён.";
        await LoadAsync(db);
    }

    private async Task ReleaseTableAsync()
    {
        var selected = SelectedHallTable!;
        await using var db = CafeDbContext.Create();
        var activeTables = ActiveTableIds(db);
        var updated = await AllowedTables(db)
            .Where(table => table.Id == selected.Id && table.Status == CafeTable.OccupiedStatus
                && !activeTables.Contains(table.Id)
                && db.Orders.Where(order => order.CafeTableId == table.Id).Max(order => (int?)order.Id)
                    == selected.LatestOrderId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(table => table.Status, CafeTable.AvailableStatus)
                .SetProperty(table => table.WaiterId, (int?)null));
        await LoadAsync(db);
        Message = updated == 1 ? $"Столик №{selected.Number} свободен." : "Статус столика изменился. Список обновлён.";
    }

    private IQueryable<CafeTable> AllowedTables(CafeDbContext db) =>
        db.CafeTables.Where(table => Session.CanManageMenu || table.WaiterId == Session.Id);

    private static IQueryable<int> ActiveTableIds(CafeDbContext db) =>
        db.Orders.Where(order => order.Status != OrderStatus.Closed && order.Status != OrderStatus.Cancelled)
            .Select(order => order.CafeTableId);

    private async Task ChangeStatusAsync(bool cancel)
    {
        var row = SelectedOrder!;
        var next = cancel ? OrderStatus.Cancelled : OrderStatus.Served;
        var servedAt = next == OrderStatus.Served ? DateTime.UtcNow : row.ServedAtUtc;
        await using var db = CafeDbContext.Create();
        var allowedTables = AllowedTables(db);
        var updated = await db.Orders.Where(order => order.Id == row.Id && order.Status == row.Status
            && allowedTables.Any(table => table.Id == order.CafeTableId))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(order => order.Status, next)
                .SetProperty(order => order.ServedAtUtc, servedAt));
        await LoadAsync(db);
        Message = updated == 1 ? $"Статус заказа №{row.Id} обновлён." : "Заказ уже изменён. Список обновлён.";
    }

    private async Task RunAsync(Func<Task> action)
    {
        _busy = true;
        Notify(nameof(IsIdle));
        CommandManager.InvalidateRequerySuggested();
        try
        {
            await action();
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

    private void Set<T>(ref T field, T value, [CallerMemberName] string? property = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        Notify(property);
        CommandManager.InvalidateRequerySuggested();
    }

    private void Notify(string? property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}

public sealed record CartLine(int DishId, string Name, decimal UnitPrice, int Quantity)
{
    public decimal Amount => UnitPrice * Quantity;
}

public sealed record CustomerChoice(int? Id, string Label, decimal DiscountPercent);

public sealed record OrderHourChoice(int? Hour, string Label);

public sealed record HallTableRow(int Id, int Number, int Capacity, string Status, bool HasActiveOrder, string WaiterName, int? LatestOrderId)
{
    public bool CanRelease => Status == CafeTable.OccupiedStatus && !HasActiveOrder;
    public string StatusLabel => HasActiveOrder ? "Занят, есть заказ"
        : Status == CafeTable.AvailableStatus ? "Свободен" : Status;
}

public sealed class OrderRow(Order order)
{
    public int Id => order.Id;
    public DateTime CreatedAt => order.CreatedAt;
    public int TableNumber => order.CafeTable.Number;
    public string EmployeeName => order.Employee.FullName;
    public string? Comment => order.Comment;
    public decimal Total => order.Total;
    public IReadOnlyList<OrderItem> Items => order.Items;
    public OrderStatus Status => order.Status;
    public DateTime? AcceptedAtUtc => order.AcceptedAtUtc;
    public DateTime? ServedAtUtc => order.ServedAtUtc;
    public bool CanAdvance => Status == OrderStatus.Preparing;
    public bool CanShowReceipt => Status is OrderStatus.Served or OrderStatus.Closed;
    public OrderReceipt CreateReceipt() => new(order);
    public bool IsActive => Status is OrderStatus.New or OrderStatus.Preparing or OrderStatus.Served;
    public string StatusLabel => Status switch
    {
        OrderStatus.New => "Принят",
        OrderStatus.Preparing => "Готовится",
        OrderStatus.Served => "Подан",
        OrderStatus.Closed => "Закрыт",
        OrderStatus.Cancelled => "Отменён",
        _ => ""
    };
}
