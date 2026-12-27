using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AI_ZT_G.UI.Infrastructure;
using AIZTG.Data;
using AIZTG.Data.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class DocumentManagementViewModel : ViewModelBase, IAdminPage
{
    private readonly IServiceScopeFactory _scopes;
    private readonly INotificationService _notifications;

    public DocumentManagementViewModel(IServiceScopeFactory scopes, INotificationService notifications)
    {
        _scopes = scopes;
        _notifications = notifications;
        Sensitivities = new ObservableCollection<ClearanceLevel>(Enum.GetValues<ClearanceLevel>());
    }

    public ObservableCollection<DocumentAdminRow> Documents { get; } = new();
    public ObservableCollection<DepartmentRow> Departments { get; } = new();
    public ObservableCollection<ClearanceLevel> Sensitivities { get; }

    [ObservableProperty] private DocumentAdminRow? _selectedDocument;
    [ObservableProperty] private string _editTitle = string.Empty;
    [ObservableProperty] private ClearanceLevel _editSensitivity;
    [ObservableProperty] private DepartmentRow? _editDepartment;
    [ObservableProperty] private bool _isBusy;

    partial void OnSelectedDocumentChanged(DocumentAdminRow? value)
    {
        if (value is null) { EditTitle = string.Empty; EditDepartment = null; return; }
        EditTitle        = value.Title;
        EditSensitivity  = value.Sensitivity;
        EditDepartment   = Departments.FirstOrDefault(d => d.Id == value.OwnerDepartmentId);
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

            var docs = await db.Documents.AsNoTracking()
                .Include(d => d.OwnerDepartment)
                .OrderBy(d => d.Title)
                .Select(d => new DocumentAdminRow(
                    d.Id, d.Title, d.Sensitivity,
                    d.OwnerDepartmentId, d.OwnerDepartment.Name, d.CreatedAtUtc))
                .ToListAsync(ct);
            Documents.Clear();
            foreach (var d in docs) Documents.Add(d);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task NewAsync(CancellationToken ct = default)
    {
        if (Departments.Count == 0) { _notifications.ShowWarning("New", "No departments available"); return; }

        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var doc = new Document
        {
            Title             = "New document",
            Sensitivity       = ClearanceLevel.Internal,
            OwnerDepartmentId = Departments[0].Id,
            CreatedAtUtc      = DateTime.UtcNow
        };
        db.Documents.Add(doc);
        await db.SaveChangesAsync(ct);
        _notifications.ShowSuccess("Document created", doc.Title);
        await LoadAsync(ct);
        SelectedDocument = Documents.FirstOrDefault(d => d.Id == doc.Id);
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken ct = default)
    {
        if (SelectedDocument is null || EditDepartment is null) return;
        if (string.IsNullOrWhiteSpace(EditTitle)) { _notifications.ShowError("Save", "Title required"); return; }

        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var doc = await db.Documents.FirstOrDefaultAsync(d => d.Id == SelectedDocument.Id, ct);
        if (doc is null) { _notifications.ShowError("Save", "Document not found"); return; }

        doc.Title             = EditTitle.Trim();
        doc.Sensitivity       = EditSensitivity;
        doc.OwnerDepartmentId = EditDepartment.Id;

        await db.SaveChangesAsync(ct);
        _notifications.ShowSuccess("Document updated", doc.Title);
        await LoadAsync(ct);
    }

    [RelayCommand]
    private async Task DeleteAsync(CancellationToken ct = default)
    {
        if (SelectedDocument is null) return;
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var doc = await db.Documents.FirstOrDefaultAsync(d => d.Id == SelectedDocument.Id, ct);
        if (doc is null) return;
        var title = doc.Title;
        db.Documents.Remove(doc);
        await db.SaveChangesAsync(ct);
        _notifications.ShowWarning("Document deleted", title);
        SelectedDocument = null;
        await LoadAsync(ct);
    }
}

public sealed record DocumentAdminRow(
    int Id, string Title, ClearanceLevel Sensitivity,
    int OwnerDepartmentId, string OwnerDepartmentName, DateTime CreatedAtUtc);
