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
    private StaffMember? _resetWaiter;
    private bool _busy;
    private string _message = "";

    public StaffViewModel(EmployeeSession session, Func<string> readPassword, Action clearPassword)
    {
        _session = session;
        _readPassword = readPassword;
        _clearPassword = clearPassword;
        StartResetCommand = new RelayCommand(parameter => SelectResetWaiter((StaffMember)parameter!),
            parameter => CanManage() && parameter is StaffMember);
        CancelResetCommand = new RelayCommand(() => SelectResetWaiter(null), () => CanManage() && IsResetting);
        RefreshCommand = new RelayCommand(async () => await RunAsync(LoadAsync), CanManage);
        CreateWaiterCommand = new RelayCommand(() =>
        {
            var name = NewName.Trim();
            var login = NewLogin.Trim().ToLowerInvariant();
            var password = _readPassword();
            var resetWaiter = _resetWaiter;
            _ = resetWaiter is null
                ? RunAsync(db => CreateWaiterAsync(db, name, login, password))
                : RunAsync(db => ResetPasswordAsync(db, resetWaiter, password));
        }, CanManage);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ICommand RefreshCommand { get; }
    public ICommand CreateWaiterCommand { get; }
    public ICommand StartResetCommand { get; }
    public ICommand CancelResetCommand { get; }
    public IReadOnlyList<StaffMember> Waiters { get; private set; } = [];
    public bool IsResetting => _resetWaiter is not null;
    public bool IsCreating => !IsResetting;
    public string FormTitle => _resetWaiter is null ? "Новый официант" : $"Новый пароль для {_resetWaiter.Login}";
    public string SaveLabel => IsResetting ? "Сохранить пароль" : "Создать аккаунт";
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
        Waiters = await db.Employees.AsNoTracking()
            .Where(employee => db.Roles.Any(role => role.Id == employee.RoleId && role.Name == EmployeeSession.WaiterRole))
            .OrderBy(employee => employee.FullName).ThenBy(employee => employee.Login)
            .Select(employee => new StaffMember(employee.Id, employee.FullName, employee.Login)).ToListAsync();
        Notify(nameof(Waiters));
    }

    private void SelectResetWaiter(StaffMember? waiter)
    {
        _resetWaiter = waiter;
        _clearPassword();
        Message = "";
        Notify(nameof(IsResetting));
        Notify(nameof(IsCreating));
        Notify(nameof(FormTitle));
        Notify(nameof(SaveLabel));
        CommandManager.InvalidateRequerySuggested();
    }

    private async Task ResetPasswordAsync(CafeDbContext db, StaffMember waiter, string password)
    {
        if (!IsValidPassword(password))
            return;

        var hash = await Task.Run(() => EmployeePassword.Hash(password));
        var updated = await db.Employees.Where(employee => employee.Id == waiter.Id
                && db.Roles.Any(role => role.Id == employee.RoleId && role.Name == EmployeeSession.WaiterRole))
            .ExecuteUpdateAsync(setters => setters.SetProperty(employee => employee.PasswordHash, hash));
        SelectResetWaiter(null);
        Message = updated == 1 ? $"Пароль для {waiter.Login} изменён." : "Аккаунт официанта больше недоступен.";
    }

    private async Task CreateWaiterAsync(CafeDbContext db, string name, string login, string password)
    {
        if (name.Length is 0 or > 150 || login.Length is 0 or > 80 || login.Any(char.IsWhiteSpace))
        {
            Message = "Введите имя и логин без пробелов.";
            return;
        }

        if (!IsValidPassword(password))
            return;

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

    private bool IsValidPassword(string password)
    {
        if (password.Length is >= 8 and <= 128 && !string.IsNullOrWhiteSpace(password))
            return true;

        Message = "Пароль должен содержать от 8 до 128 символов.";
        return false;
    }

    private void Notify([CallerMemberName] string? property = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}

public sealed record StaffMember(int Id, string FullName, string Login);
