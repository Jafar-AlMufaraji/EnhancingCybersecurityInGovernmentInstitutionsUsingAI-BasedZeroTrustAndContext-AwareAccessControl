using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Data;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<AccessRequest> AccessRequests => Set<AccessRequest>();
    public DbSet<TrustScoreRecord> TrustScoreRecords => Set<TrustScoreRecord>();
    public DbSet<AnomalyEvent> AnomalyEvents => Set<AnomalyEvent>();
    public DbSet<PolicyRule> PolicyRules => Set<PolicyRule>();
    public DbSet<LoginLog> LoginLogs => Set<LoginLog>();
    public DbSet<ThreatIp> ThreatIps => Set<ThreatIp>();
    public DbSet<NetworkLog> NetworkLogs => Set<NetworkLog>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Department>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Code).HasMaxLength(5).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
            e.HasIndex(x => x.Code).IsUnique();
        });

        b.Entity<Employee>(e =>
        {
            e.Property(x => x.Username).HasMaxLength(50).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            e.HasIndex(x => x.Username).IsUnique();

            // Restrict: prevent accidental dept deletion while employees still attached.
            e.HasOne(x => x.Department)
             .WithMany(d => d.Employees)
             .HasForeignKey(x => x.DepartmentId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Device>(e =>
        {
            e.Property(x => x.DeviceFingerprint).HasMaxLength(128).IsRequired();
            e.Property(x => x.MacAddress).HasMaxLength(17).IsRequired();
            e.HasIndex(x => x.DeviceFingerprint).IsUnique();

            // SetNull: device can outlive a purged employee.
            e.HasOne(x => x.Employee)
             .WithMany(emp => emp.Devices)
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Document>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();

            e.HasOne(x => x.OwnerDepartment)
             .WithMany()
             .HasForeignKey(x => x.OwnerDepartmentId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AccessRequest>(e =>
        {
            e.Property(x => x.ClientIp).HasMaxLength(45).IsRequired();
            e.Property(x => x.DeviceFingerprint).HasMaxLength(128).IsRequired();
            e.Property(x => x.Reasoning).HasMaxLength(500).IsRequired();
            e.HasIndex(x => x.TimestampUtc);
            e.HasIndex(x => new { x.EmployeeId, x.TimestampUtc });

            // Restrict: audit rows must not vanish with an employee row.
            e.HasOne(x => x.Employee)
             .WithMany(emp => emp.AccessRequests)
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<TrustScoreRecord>(e =>
        {
            // 1:1 with AccessRequest; cascade because a score without a parent request is meaningless.
            e.HasOne(x => x.AccessRequest)
             .WithOne(ar => ar.TrustScoreRecord!)
             .HasForeignKey<TrustScoreRecord>(x => x.AccessRequestId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.AccessRequestId).IsUnique();
        });

        b.Entity<AnomalyEvent>(e =>
        {
            e.Property(x => x.Evidence).HasMaxLength(1000).IsRequired();
            e.Property(x => x.SourceIp).HasMaxLength(45);
            e.HasIndex(x => x.DetectedAtUtc);

            e.HasOne(x => x.Employee)
             .WithMany()
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<PolicyRule>(e =>
        {
            e.Property(x => x.Key).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.Key).IsUnique();
        });

        b.Entity<LoginLog>(e =>
        {
            e.Property(x => x.ClientIp).HasMaxLength(45).IsRequired();
            e.Property(x => x.DeviceFingerprint).HasMaxLength(128).IsRequired();
            e.HasIndex(x => x.TimestampUtc);
            e.HasIndex(x => new { x.EmployeeId, x.TimestampUtc });

            // Cascade: login logs are disposable if employee purged.
            e.HasOne(x => x.Employee)
             .WithMany(emp => emp.LoginLogs)
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ThreatIp>(e =>
        {
            e.Property(x => x.IpAddress).HasMaxLength(45).IsRequired();
            e.Property(x => x.Source).HasMaxLength(50).IsRequired();
            e.HasIndex(x => x.IpAddress).IsUnique();
        });

        b.Entity<NetworkLog>(e =>
        {
            e.Property(x => x.TargetIp).HasMaxLength(45).IsRequired();
            e.Property(x => x.Result).HasMaxLength(500).IsRequired();
            e.HasIndex(x => x.TimestampUtc);

            e.HasOne(x => x.ExecutedByEmployee)
             .WithMany()
             .HasForeignKey(x => x.ExecutedByEmployeeId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Session>(e =>
        {
            e.Property(x => x.ClientIp).HasMaxLength(45).IsRequired();
            e.Property(x => x.DeviceFingerprint).HasMaxLength(128).IsRequired();
            e.HasIndex(x => x.IdleExpiresAtUtc);
            e.HasIndex(x => x.AbsoluteExpiresAtUtc);

            e.HasOne(x => x.Employee)
             .WithMany(emp => emp.Sessions)
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<OtpChallenge>(e =>
        {
            e.Property(x => x.CodeHash).HasMaxLength(64).IsRequired();
            e.Property(x => x.Token).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.Token).IsUnique();
            e.HasIndex(x => new { x.EmployeeId, x.ExpiresAtUtc });

            e.HasOne(x => x.Employee)
             .WithMany()
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
