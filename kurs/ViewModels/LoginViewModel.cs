using System.ComponentModel;
using System.Security.Cryptography;
using System.Windows.Input;
using Kurs.Cafe.Data;
using Kurs.Cafe.Models;
using Microsoft.EntityFrameworkCore;

namespace Kurs.Cafe.ViewModels;

public sealed class LoginViewModel : INotifyPropertyChanged
{
    private bool _canSubmit;
    private string _message = "Подготовка базы данных…";

    public LoginViewModel(Func<string> readPassword, Action<EmployeeSession?> afterSignIn)
    {
        SignInCommand = new RelayCommand(async () => afterSignIn(await SignInAsync(readPassword())),
            () => CanSubmit);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ICommand SignInCommand { get; }
    public string Login { get; set; } = "";

    public bool CanSubmit
    {
        get => _canSubmit;
        private set
        {
            _canSubmit = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanSubmit)));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string Message
    {
        get => _message;
        private set
        {
            _message = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Message)));
        }
    }

    public async Task InitializeAsync()
    {
        try
        {
            await using var db = CafeDbContext.Create();
            await db.Database.MigrateAsync();
            Message = "";
        }
        catch (Exception error)
        {
            Message = $"Ошибка базы данных. {error.GetBaseException().Message}";
        }
        finally
        {
            CanSubmit = true;
        }
    }

    public async Task<EmployeeSession?> SignInAsync(string password)
    {
        if (!CanSubmit)
            return null;

        var login = Login.Trim();
        if (login.Length == 0 || password.Length == 0)
        {
            Message = "Введите логин и пароль.";
            return null;
        }

        CanSubmit = false;
        Message = "Проверка данных…";
        try
        {
            await using var db = CafeDbContext.Create();
            await db.Database.MigrateAsync();
            var account = await (
                from employee in db.Employees
                join role in db.Roles on employee.RoleId equals role.Id
                where employee.Login == login
                select new { employee.Id, employee.FullName, employee.PasswordHash, RoleName = role.Name }
            ).SingleOrDefaultAsync();

            var matches = await Task.Run(() => VerifyPassword(password,
                account?.PasswordHash ?? CafeInitialData.EmployeePasswordHash));
            if (account is not null && matches)
            {
                Message = "";
                return new EmployeeSession(account.Id, account.FullName, account.RoleName);
            }

            Message = "Неверный логин или пароль.";
            return null;
        }
        catch (Exception error)
        {
            Message = $"Ошибка базы данных. {error.GetBaseException().Message}";
            return null;
        }
        finally
        {
            CanSubmit = true;
        }
    }

    private static bool VerifyPassword(string password, string storedHash)
    {
        if (storedHash.Length != 97 || storedHash[32] != ':')
            return false;

        Span<byte> salt = stackalloc byte[16];
        Span<byte> expected = stackalloc byte[32];
        if (Convert.FromHexString(storedHash.AsSpan(0, 32), salt, out _, out _) != System.Buffers.OperationStatus.Done
            || Convert.FromHexString(storedHash.AsSpan(33), expected, out _, out _) != System.Buffers.OperationStatus.Done)
            return false;

        Span<byte> actual = stackalloc byte[32];
        Rfc2898DeriveBytes.Pbkdf2(password.AsSpan(), salt, actual, 600_000, HashAlgorithmName.SHA256);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
