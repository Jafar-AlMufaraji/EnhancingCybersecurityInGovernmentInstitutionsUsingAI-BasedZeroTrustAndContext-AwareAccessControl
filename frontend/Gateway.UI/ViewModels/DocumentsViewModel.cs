using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AI_ZT_G.UI.Infrastructure;
using AIZTG.Core.Models;
using AIZTG.Core.Security;
using AIZTG.Core.ZeroTrust;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class DocumentsViewModel : ViewModelBase
{
    private readonly IServiceScopeFactory _scopes;
    private readonly INavigationService _nav;
    private readonly INotificationService _notifications;

    private int _employeeId;
    private SessionToken? _session;
    private byte[]? _pickedBytes;

    public DocumentsViewModel(
        IServiceScopeFactory scopes,
        INavigationService nav,
        INotificationService notifications)
    {
        _scopes = scopes;
        _nav = nav;
        _notifications = notifications;
        Sensitivities = new ObservableCollection<ClearanceLevel>(Enum.GetValues<ClearanceLevel>());
        NewDocSensitivity = ClearanceLevel.Internal;
    }

    public ObservableCollection<DocumentRow> Documents { get; } = new();
    public ObservableCollection<ClearanceLevel> Sensitivities { get; }
    public ObservableCollection<ScanStepRow> ScanRows { get; } = new();

    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _sessionIdShort = string.Empty;
    [ObservableProperty] private string _employeeClearance = string.Empty;
    [ObservableProperty] private string _employeeDepartment = string.Empty;
    [ObservableProperty] private DocumentRow? _selectedDocument;
    [ObservableProperty] private bool _isBusy;

    [ObservableProperty] private bool _decisionVisible;
    [ObservableProperty] private bool _decisionAllow;
    [ObservableProperty] private bool _decisionMfa;
    [ObservableProperty] private bool _decisionDeny;
    [ObservableProperty] private string _decisionText = string.Empty;
    [ObservableProperty] private string _decisionMessage = string.Empty;
    [ObservableProperty] private string _decisionReasoning = string.Empty;
    [ObservableProperty] private double _decisionTrustScore;
    [ObservableProperty] private bool _hasTrustScore;

    [ObservableProperty] private bool _uploadPanelOpen;
    [ObservableProperty] private string _uploadFileName = string.Empty;
    [ObservableProperty] private string _uploadFileSizeText = string.Empty;
    [ObservableProperty] private bool _scanInProgress;
    [ObservableProperty] private bool _verdictVisible;
    [ObservableProperty] private bool _verdictClean;
    [ObservableProperty] private bool _verdictSuspicious;
    [ObservableProperty] private bool _verdictMalicious;
    [ObservableProperty] private string _verdictFindings = string.Empty;
    [ObservableProperty] private bool _uploadFormVisible;
    [ObservableProperty] private string _newDocTitle = string.Empty;
    [ObservableProperty] private ClearanceLevel _newDocSensitivity;
    [ObservableProperty] private bool _submitBusy;

    public void Initialize(SessionToken session, string username)
    {
        _session = session;
        _employeeId = session.EmployeeId;
        Username = username;
        SessionIdShort = session.SessionId.ToString("N")[..8] + "...";
    }

    partial void OnSelectedDocumentChanged(DocumentRow? value)
    {
        ResetDecision();
        if (value is null) return;
        _ = EvaluateAsync(value);
    }

    [RelayCommand]
    public async Task LoadAsync(CancellationToken ct = default)
    {
        IsBusy = true;
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var emp = await db.Employees.AsNoTracking().Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.Id == _employeeId, ct);
            if (emp is null) return;
            EmployeeClearance = emp.ClearanceLevel.ToString();
            EmployeeDepartment = emp.Department.Name;

            var rows = await db.Documents.AsNoTracking().Include(d => d.OwnerDepartment)
                .OrderBy(d => d.Title)
                .Select(d => new DocumentRow(d.Id, d.Title, d.Sensitivity, d.OwnerDepartment.Name, d.OwnerDepartmentId, d.CreatedAtUtc))
                .ToListAsync(ct);
            Documents.Clear();
            foreach (var r in rows) Documents.Add(r);
        }
        finally { IsBusy = false; }
    }

    private async Task EvaluateAsync(DocumentRow doc, CancellationToken ct = default)
    {
        if (_session is null) return;
        await using var scope = _scopes.CreateAsyncScope();
        var pep = scope.ServiceProvider.GetRequiredService<IPolicyEnforcementPoint>();
        var ctx = new AccessContext(
            EmployeeId: _employeeId, Username: Username,
            ClientIp: LocalIp.Get(), DeviceFingerprint: DeviceFingerprint.Current(),
            DeviceId: null, TimestampUtc: DateTime.UtcNow, UserAgent: "Documents/1.0",
            ResourceType: ResourceType.Document, ResourceId: doc.Id);
        var result = await pep.EvaluateAsync(ctx, ct);
        var score = result.Decision.Breakdown.Final;
        DecisionTrustScore = score; HasTrustScore = true;
        DecisionReasoning = result.Decision.Breakdown.Reasoning; DecisionVisible = true;
        switch (result.Kind)
        {
            case AccessDecisionKind.Allow:
                DecisionAllow = true; DecisionMfa = false; DecisionDeny = false;
                DecisionText = "Allow";
                DecisionMessage = $"Access granted — {doc.Title} ({doc.Sensitivity})";
                _notifications.ShowSuccess("Document opened", $"{doc.Title} · trust {score:F1}");
                break;
            case AccessDecisionKind.Mfa:
                DecisionAllow = false; DecisionMfa = true; DecisionDeny = false;
                DecisionText = "MFA required";
                DecisionMessage = "Elevated sensitivity — OTP required to open this document.";
                _notifications.ShowWarning("Step-up required", $"{doc.Title} · trust {score:F1}");
                break;
            case AccessDecisionKind.Deny:
                DecisionAllow = false; DecisionMfa = false; DecisionDeny = true;
                DecisionText = "Deny";
                DecisionMessage = result.DenyMessage ?? "Access denied by policy";
                _notifications.ShowError("Access denied", $"{doc.Title} · trust {score:F1}");
                break;
        }
    }

    private void ResetDecision()
    {
        DecisionVisible = false; DecisionAllow = false; DecisionMfa = false; DecisionDeny = false;
        DecisionText = ""; DecisionMessage = ""; DecisionReasoning = "";
        DecisionTrustScore = 0; HasTrustScore = false;
    }

    [RelayCommand]
    private async Task PickFileAsync(IStorageProvider? storage)
    {
        if (storage is null) return;
        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            Title = "Pick a document to scan + upload"
        });
        if (files.Count == 0) return;
        var file = files[0];

        await using var stream = await file.OpenReadAsync();
        using var mem = new MemoryStream();
        await stream.CopyToAsync(mem);
        _pickedBytes = mem.ToArray();

        UploadFileName = file.Name;
        UploadFileSizeText = FormatSize(_pickedBytes.Length);
        NewDocTitle = Path.GetFileNameWithoutExtension(file.Name);
        UploadPanelOpen = true;
        _ = RunScanAsync();
    }

    private async Task RunScanAsync(CancellationToken ct = default)
    {
        if (_pickedBytes is null) return;
        ResetScanState();
        ScanInProgress = true;
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var scanner = scope.ServiceProvider.GetRequiredService<IDocumentScanner>();

            var collected = new List<ScanStep>();
            ScanRows.Add(new ScanStepRow("Running…", null, IsRunning: true));

            await foreach (var step in scanner.ScanStreamAsync(_pickedBytes, UploadFileName, ct))
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    var idx = ScanRows.Count - 1;
                    ScanRows[idx] = ToRow(step);
                    ScanRows.Add(new ScanStepRow("Running…", null, IsRunning: true));
                });
                collected.Add(step);
                // Without this pacing the heuristic scanner (< 5 ms total) would snap all 6 rows in at once.
                await Task.Delay(350, ct);
            }

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (ScanRows.Count > 0 && ScanRows[^1].IsRunning)
                    ScanRows.RemoveAt(ScanRows.Count - 1);
                ApplyVerdict(scanner.Aggregate(collected));
            });
        }
        finally { ScanInProgress = false; }
    }

    private void ApplyVerdict(ScanVerdict v)
    {
        VerdictVisible = true;
        VerdictClean = v.Level == ScanLevel.Clean;
        VerdictSuspicious = v.Level == ScanLevel.Suspicious;
        VerdictMalicious = v.Level == ScanLevel.Malicious;
        VerdictFindings = v.Findings.Count == 0 ? "No findings" : string.Join(" · ", v.Findings);
        UploadFormVisible = VerdictClean;
        if (!VerdictClean) _ = PersistBlockedAsync();
    }

    [RelayCommand]
    private async Task SubmitUploadAsync(CancellationToken ct = default)
    {
        if (_pickedBytes is null || !VerdictClean) return;
        if (string.IsNullOrWhiteSpace(NewDocTitle)) { _notifications.ShowError("Upload", "Title required"); return; }
        SubmitBusy = true;
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var scanner = scope.ServiceProvider.GetRequiredService<IDocumentScanner>();
            var uploads = scope.ServiceProvider.GetRequiredService<IDocumentUploadService>();
            var steps = new List<ScanStep>();
            await foreach (var s in scanner.ScanStreamAsync(_pickedBytes, UploadFileName, ct)) steps.Add(s);
            var verdict = scanner.Aggregate(steps);
            var result = await uploads.RegisterAsync(_employeeId, NewDocTitle.Trim(), NewDocSensitivity, verdict, ct);
            if (result.Accepted)
            {
                _notifications.ShowSuccess("Upload accepted", $"{NewDocTitle} ({NewDocSensitivity})");
                await LoadAsync(ct);
                CloseUploadPanel();
            }
            else
            {
                _notifications.ShowError("Upload rejected", "Service refused the upload.");
            }
        }
        catch (Exception ex) { _notifications.ShowError("Upload failed", ex.Message); }
        finally { SubmitBusy = false; }
    }

    private async Task PersistBlockedAsync(CancellationToken ct = default)
    {
        if (_pickedBytes is null || VerdictClean) return;
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var scanner = scope.ServiceProvider.GetRequiredService<IDocumentScanner>();
            var uploads = scope.ServiceProvider.GetRequiredService<IDocumentUploadService>();
            var steps = new List<ScanStep>();
            await foreach (var s in scanner.ScanStreamAsync(_pickedBytes, UploadFileName, ct)) steps.Add(s);
            var verdict = scanner.Aggregate(steps);
            await uploads.RegisterAsync(_employeeId, Path.GetFileNameWithoutExtension(UploadFileName), NewDocSensitivity, verdict, ct);
            _notifications.ShowWarning("Security team notified", $"{UploadFileName} · {verdict.Level}");
        }
        catch (Exception ex) { _notifications.ShowError("Notify failed", ex.Message); }
    }

    [RelayCommand]
    private void CancelUpload() => CloseUploadPanel();

    [RelayCommand]
    private void Back() => _nav.GoBack();

    private void CloseUploadPanel()
    {
        UploadPanelOpen = false;
        ResetScanState();
        _pickedBytes = null;
        UploadFileName = ""; UploadFileSizeText = ""; NewDocTitle = "";
    }

    private void ResetScanState()
    {
        ScanRows.Clear();
        VerdictVisible = false; VerdictClean = false; VerdictSuspicious = false; VerdictMalicious = false;
        VerdictFindings = "";
        UploadFormVisible = false;
    }

    private static ScanStepRow ToRow(ScanStep s) => s.Status switch
    {
        ScanStepStatus.Clean      => new ScanStepRow(s.Label, s.Detail, IsRunning: false, IsClean: true),
        ScanStepStatus.Suspicious => new ScanStepRow(s.Label, s.Detail, IsRunning: false, IsSuspicious: true),
        ScanStepStatus.Blocked    => new ScanStepRow(s.Label, s.Detail, IsRunning: false, IsBlocked: true),
        ScanStepStatus.Skipped    => new ScanStepRow(s.Label, s.Detail, IsRunning: false, IsSkipped: true),
        _                         => new ScanStepRow(s.Label, s.Detail, IsRunning: true)
    };

    private static string FormatSize(long len) =>
        len < 1024 ? $"{len} B"
      : len < 1024 * 1024 ? $"{len / 1024.0:F1} KB"
      : $"{len / (1024.0 * 1024.0):F2} MB";
}

public sealed record DocumentRow(
    int Id, string Title, ClearanceLevel Sensitivity,
    string OwnerDepartmentName, int OwnerDepartmentId, DateTime CreatedAtUtc);

public sealed record ScanStepRow(
    string Label,
    string? Detail,
    bool IsRunning    = false,
    bool IsClean      = false,
    bool IsSuspicious = false,
    bool IsBlocked    = false,
    bool IsSkipped    = false);
