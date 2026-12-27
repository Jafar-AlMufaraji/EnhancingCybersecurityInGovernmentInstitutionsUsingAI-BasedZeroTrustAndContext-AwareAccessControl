using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Core.Security;

public sealed class DocumentUploadService : IDocumentUploadService
{
    private readonly AppDbContext _db;

    public DocumentUploadService(AppDbContext db) => _db = db;

    public async Task<UploadResult> RegisterAsync(
        int employeeId, string fileName, ClearanceLevel sensitivity,
        ScanVerdict verdict, CancellationToken ct = default)
    {
        if (verdict.Level == ScanLevel.Clean)
            return await AcceptAsync(employeeId, fileName, sensitivity, ct);

        return await RejectAsync(employeeId, fileName, verdict, ct);
    }

    private async Task<UploadResult> AcceptAsync(
        int employeeId, string fileName, ClearanceLevel sensitivity, CancellationToken ct)
    {
        var deptId = await _db.Employees.AsNoTracking()
            .Where(e => e.Id == employeeId).Select(e => e.DepartmentId).FirstAsync(ct);

        var doc = new Document
        {
            Title             = fileName,
            Sensitivity       = sensitivity,
            OwnerDepartmentId = deptId,
            CreatedAtUtc      = DateTime.UtcNow
        };
        _db.Documents.Add(doc);
        await _db.SaveChangesAsync(ct);
        return new UploadResult(Accepted: true, DocumentId: doc.Id, EventId: null);
    }

    private async Task<UploadResult> RejectAsync(
        int employeeId, string fileName, ScanVerdict verdict, CancellationToken ct)
    {
        var severity = verdict.Level == ScanLevel.Malicious ? Severity.High : Severity.Medium;
        var evidence = $"Blocked upload '{fileName}' ({verdict.Level}): {string.Join(", ", verdict.Findings)}";
        if (evidence.Length > 1000) evidence = evidence[..1000];

        var ev = new AnomalyEvent
        {
            EmployeeId    = employeeId,
            Kind          = AnomalyKind.UnusualTraffic,
            Severity      = severity,
            SourceIp      = null,
            Evidence      = evidence,
            DetectedAtUtc = DateTime.UtcNow
        };
        _db.AnomalyEvents.Add(ev);
        await _db.SaveChangesAsync(ct);
        return new UploadResult(Accepted: false, DocumentId: null, EventId: ev.Id);
    }
}
