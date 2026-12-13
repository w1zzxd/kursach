using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kurs.Cafe.Data;
using Kurs.Cafe.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Kurs.Cafe.ViewModels;

public sealed class StaffViewModel : INotifyPropertyChanged
{
    private readonly EmployeeSession _session;
    private readonly Func<string> _readPassword;
    private readonly Action _clearPassword;
    private readonly Action _assignmentChanged;
    private StaffTable? _selectedTable;
    private WaiterChoice? _selectedWaiter;
    private bool _busy;
    private string _message = "";

    public StaffViewModel(EmployeeSession session, Func<string> readPassword, Action clearPassword, Action assignmentChanged)
    {
        _session = session;
        _readPassword = readPassword;
        _clearPassword = clearPassword;
        _assignmentChanged = assignmentChanged;
        AssignTableCommand = new RelayCommand(async () => await RunAsync(AssignTableAsync),
            () => CanManage() && SelectedTable?.CanAssign == true && SelectedWaiter is not null
                && SelectedTable.WaiterId != SelectedWaiter.Id);
        RefreshCommand = new RelayCommand(async () => await RunAsync(LoadAsync), CanManage);
        CreateWaiterCommand = new RelayCommand(() =>
        {
            var name = NewName.Trim();
            var login = NewLogin.Trim().ToLowerInvariant();
            var password = _readPassword();
            _ = RunAsync(db => CreateWaiterAsync(db, name, login, password));
        }, CanManage);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ICommand RefreshCommand { get; }
    public ICommand CreateWaiterCommand { get; }
    public ICommand AssignTableCommand { get; }
    public IReadOnlyList<StaffMember> Waiters { get; private set; } = [];
    public IReadOnlyList<StaffTable> Tables { get; private set; } = [];
    public IReadOnlyList<WaiterChoice> WaiterChoices { get; private set; } = [];
    public StaffTable? SelectedTable
    {
        get => _selectedTable;
        set
        {
            _selectedTable = value;
            SelectedWaiter = value is null ? null : WaiterChoices.FirstOrDefault(waiter => waiter.Id == value.WaiterId);
            Notify();
        }
    }
    public WaiterChoice? SelectedWaiter
    {
        get => _selectedWaiter;
        set
        {
            _selectedWaiter = value;
            Notify();
            CommandManager.InvalidateRequerySuggested();
        }
    }
    public string NewName { get; set; } = "";
    public string NewLogin { get; set; } = "";
    public bool IsIdle => !_busy;
    public string Message { get => _message; private set { _message = value; Notify(); } }

    private bool CanManage() => IsIdle && _session.CanManageMenu;

    private async Task RunAsync(Func<CafeDbContext, Task> action)
    {
        if (!CanManage())
            return;

        _busy = true;
        Notify(nameof(IsIdle));
        CommandManager.InvalidateRequerySuggested();
        try
        {
            await using var db = CafeDbContext.Create();
            var isAdmin = await db.Employees.AnyAsync(employee => employee.Id == _session.Id
                && db.Roles.Any(role => role.Id == employee.RoleId && role.Name == EmployeeSession.AdministratorRole));
            if (isAdmin)
                await action(db);
            else
                Message = "Этот раздел доступен только администратору.";
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            Message = "Такой логин уже есть.";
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

    private async Task LoadAsync(CafeDbContext db)
    {
        var tableId = SelectedTable?.Id;
        Waiters = await db.Employees.AsNoTracking()
            .Where(employee => db.Roles.Any(role => role.Id == employee.RoleId && role.Name == EmployeeSession.WaiterRole))
            .OrderBy(employee => employee.FullName).ThenBy(employee => employee.Login)
            .Select(employee => new StaffMember(employee.Id, employee.FullName, employee.Login)).ToListAsync();
        WaiterChoices = [new(null, "Не назначен"), .. Waiters.Select(waiter => new WaiterChoice(waiter.Id, waiter.FullName))];
        Tables = await db.CafeTables.AsNoTracking().OrderBy(table => table.Number)
            .Select(table => new StaffTable(table.Id, table.Number, table.WaiterId,
                table.Waiter == null ? "Не назначен" : table.Waiter.FullName,
                table.Status == CafeTable.AvailableStatus && !db.Orders.Any(order => order.CafeTableId == table.Id
                    && order.Status != OrderStatus.Closed && order.Status != OrderStatus.Cancelled)))
            .ToListAsync();
        Notify(nameof(Waiters));
        Notify(nameof(WaiterChoices));
        Notify(nameof(Tables));
        SelectedTable = Tables.FirstOrDefault(table => table.Id == tableId);
    }

    private async Task AssignTableAsync(CafeDbContext db)
    {
        var table = SelectedTable!;
        var waiterId = SelectedWaiter!.Id;
        var updated = await db.CafeTables.Where(current => current.Id == table.Id
                && current.WaiterId == table.WaiterId && current.Status == CafeTable.AvailableStatus
                && !db.Orders.Any(order => order.CafeTableId == current.Id
                    && order.Status != OrderStatus.Closed && order.Status != OrderStatus.Cancelled)
                && (waiterId == null || db.Employees.Any(employee => employee.Id == waiterId
                    && db.Roles.Any(role => role.Id == employee.RoleId && role.Name == EmployeeSession.WaiterRole))))
            .ExecuteUpdateAsync(setters => setters.SetProperty(current => current.WaiterId, waiterId));
        await LoadAsync(db);
        Message = updated == 1 ? $"Назначение столика №{table.Number} сохранено." : "Столик изменился. Список обновлён.";
        if (updated == 1)
            _assignmentChanged();
    }

    private async Task CreateWaiterAsync(CafeDbContext db, string name, string login, string password)
    {
        if (name.Length is 0 or > 150 || login.Length is 0 or > 80 || login.Any(char.IsWhiteSpace))
        {
            Message = "Введите имя и логин без пробелов.";
            return;
        }

        if (password.Length is < 8 or > 128 || string.IsNullOrWhiteSpace(password))
        {
            Message = "Пароль должен содержать от 8 до 128 символов.";
            return;
        }

        if (await db.Employees.AnyAsync(employee => employee.Login == login))
        {
            Message = "Такой логин уже есть.";
            return;
        }

        var roleId = await db.Roles.Where(role => role.Name == EmployeeSession.WaiterRole)
            .Select(role => role.Id).SingleAsync();
        var hash = await Task.Run(() => EmployeePassword.Hash(password));
        db.Employees.Add(new Employee { FullName = name, Login = login, PasswordHash = hash, RoleId = roleId });
        await db.SaveChangesAsync();

        NewName = "";
        NewLogin = "";
        _clearPassword();
        Notify(nameof(NewName));
        Notify(nameof(NewLogin));
        await LoadAsync(db);
        Message = $"Создан аккаунт {login}.";
    }

    private void Notify([CallerMemberName] string? property = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}

public sealed record StaffMember(int Id, string FullName, string Login);

public sealed record WaiterChoice(int? Id, string Name);

public sealed record StaffTable(int Id, int Number, int? WaiterId, string WaiterName, bool CanAssign)
{
    public string Label => $"Столик №{Number} — {WaiterName}";
}
