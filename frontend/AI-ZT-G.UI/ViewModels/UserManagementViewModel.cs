using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AI_ZT_G.UI.Infrastructure;
using AIZTG.Core.Security;
using AIZTG.Data;
using AIZTG.Data.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class UserManagementViewModel : ViewModelBase, IAdminPage
{
    private readonly IServiceScopeFactory _scopes;
    private readonly INotificationService _notifications;

    public UserManagementViewModel(IServiceScopeFactory scopes, INotificationService notifications)
    {
        _scopes = scopes;
        _notifications = notifications;
        Roles      = new ObservableCollection<EmployeeRole>(Enum.GetValues<EmployeeRole>());
        Clearances = new ObservableCollection<ClearanceLevel>(Enum.GetValues<ClearanceLevel>());
    }

    public ObservableCollection<EmployeeRow> Users { get; } = new();
    public ObservableCollection<DepartmentRow> Departments { get; } = new();
    public ObservableCollection<EmployeeRole> Roles { get; }
    public ObservableCollection<ClearanceLevel> Clearances { get; }

    [ObservableProperty] private EmployeeRow? _selectedUser;
    [ObservableProperty] private EmployeeRole _editRole;
    [ObservableProperty] private ClearanceLevel _editClearance;
    [ObservableProperty] private DepartmentRow? _editDepartment;
    [ObservableProperty] private bool _editIsActive;
    [ObservableProperty] private bool _isBusy;

    // Reset-password panel
    [ObservableProperty] private bool _isResettingPassword;
    [ObservableProperty] private string _resetPassword = string.Empty;

    // Create-user panel
    [ObservableProperty] private bool _isCreating;
    [ObservableProperty] private string _newUsername = string.Empty;
    [ObservableProperty] private string _newFullName = string.Empty;
    [ObservableProperty] private string _newPassword = string.Empty;
    [ObservableProperty] private EmployeeRole _newRole = EmployeeRole.Employee;
    [ObservableProperty] private ClearanceLevel _newClearance = ClearanceLevel.Internal;
    [ObservableProperty] private DepartmentRow? _newDepartment;

    partial void OnSelectedUserChanged(EmployeeRow? value)
    {
        IsResettingPassword = false;
        ResetPassword = string.Empty;
        if (value is null) return;
        EditRole       = value.Role;
        EditClearance  = value.Clearance;
        EditDepartment = Departments.FirstOrDefault(d => d.Id == value.DepartmentId);
        EditIsActive   = value.IsActive;
    }

    public void OnActivated(string username) { _ = LoadAsync(); }

    [RelayCommand]
    public async Task LoadAsync(CancellationToken ct = default)
    {
        IsBusy = true;
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var depts = await db.Departments.AsNoTracking()
                .OrderBy(d => d.Name)
                .Select(d => new DepartmentRow(d.Id, d.Code, d.Name))
                .ToListAsync(ct);
            Departments.Clear();
            foreach (var d in depts) Departments.Add(d);
            NewDepartment ??= Departments.FirstOrDefault();

            var users = await db.Employees.AsNoTracking()
                .Include(e => e.Department)
                .OrderBy(e => e.Username)
                .Select(e => new EmployeeRow(
                    e.Id, e.Username, e.FullName, e.Role, e.ClearanceLevel,
                    e.DepartmentId, e.Department.Name, e.IsActive))
                .ToListAsync(ct);
            Users.Clear();
            foreach (var u in users) Users.Add(u);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken ct = default)
    {
        if (SelectedUser is null || EditDepartment is null) return;
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var emp = await db.Employees.FirstOrDefaultAsync(e => e.Id == SelectedUser.Id, ct);
        if (emp is null) { _notifications.ShowError("Save", "User not found"); return; }

        emp.Role           = EditRole;
        emp.ClearanceLevel = EditClearance;
        emp.DepartmentId   = EditDepartment.Id;
        emp.IsActive       = EditIsActive;

        await db.SaveChangesAsync(ct);
        _notifications.ShowSuccess("User updated", emp.Username);
        await LoadAsync(ct);
    }

    [RelayCommand]
    private async Task ToggleActiveAsync(CancellationToken ct = default)
    {
        if (SelectedUser is null) return;
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var emp = await db.Employees.FirstOrDefaultAsync(e => e.Id == SelectedUser.Id, ct);
        if (emp is null) return;
        emp.IsActive = !emp.IsActive;
        await db.SaveChangesAsync(ct);
        _notifications.ShowInfo("Account", $"{emp.Username}: {(emp.IsActive ? "active" : "disabled")}");
        await LoadAsync(ct);
    }

    [RelayCommand]
    private void StartResetPassword()
    {
        if (SelectedUser is null) return;
        IsResettingPassword = true;
        ResetPassword = string.Empty;
    }

    [RelayCommand]
    private void CancelResetPassword()
    {
        IsResettingPassword = false;
        ResetPassword = string.Empty;
    }

    [RelayCommand]
    private async Task ApplyResetPasswordAsync(CancellationToken ct = default)
    {
        if (SelectedUser is null) return;
        if (ResetPassword.Length < 8)
        {
            _notifications.ShowError("Password reset", "Password must be at least 8 characters");
            return;
        }

        await using var scope = _scopes.CreateAsyncScope();
        var admin = scope.ServiceProvider.GetRequiredService<IUserAdminService>();
        var ok = await admin.ResetPasswordAsync(SelectedUser.Id, ResetPassword, ct);
        if (ok)
        {
            _notifications.ShowSuccess("Password reset", $"{SelectedUser.Username} — new credential active");
            IsResettingPassword = false;
            ResetPassword = string.Empty;
        }
        else
        {
            _notifications.ShowError("Password reset", "User not found");
        }
    }

    [RelayCommand]
    private void StartCreate()
    {
        IsCreating = true;
        NewUsername = string.Empty;
        NewFullName = string.Empty;
        NewPassword = string.Empty;
        NewRole = EmployeeRole.Employee;
        NewClearance = ClearanceLevel.Internal;
        NewDepartment ??= Departments.FirstOrDefault();
    }

    [RelayCommand]
    private void CancelCreate()
    {
        IsCreating = false;
    }

    [RelayCommand]
    private async Task ApplyCreateAsync(CancellationToken ct = default)
    {
        if (NewDepartment is null) { _notifications.ShowError("Create", "Department required"); return; }
        if (string.IsNullOrWhiteSpace(NewUsername) || NewUsername.Length < 3)
            { _notifications.ShowError("Create", "Username must be at least 3 characters"); return; }
        if (string.IsNullOrWhiteSpace(NewFullName))
            { _notifications.ShowError("Create", "Full name required"); return; }
        if (NewPassword.Length < 8)
            { _notifications.ShowError("Create", "Password must be at least 8 characters"); return; }

        await using var scope = _scopes.CreateAsyncScope();
        var admin = scope.ServiceProvider.GetRequiredService<IUserAdminService>();
        var req = new CreateUserRequest(
            NewUsername.Trim(), NewPassword, NewFullName.Trim(),
            NewRole, NewClearance, NewDepartment.Id);
        try
        {
            var newId = await admin.CreateAsync(req, ct);
            _notifications.ShowSuccess("User created", $"{req.Username} (id={newId})");
            IsCreating = false;
            await LoadAsync(ct);
            SelectedUser = Users.FirstOrDefault(u => u.Id == newId);
        }
        catch (InvalidOperationException ex)
        {
            _notifications.ShowError("Create failed", ex.Message);
        }
        catch (ArgumentException ex)
        {
            _notifications.ShowError("Create failed", ex.Message);
        }
    }
}

public sealed record EmployeeRow(
    int Id, string Username, string FullName,
    EmployeeRole Role, ClearanceLevel Clearance,
    int DepartmentId, string DepartmentName, bool IsActive);

public sealed record DepartmentRow(int Id, string Code, string Name)
{
    public override string ToString() => $"{Name} ({Code})";
}
