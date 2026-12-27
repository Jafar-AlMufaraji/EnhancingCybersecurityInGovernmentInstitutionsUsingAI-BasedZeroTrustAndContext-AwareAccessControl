namespace AIZTG.Data.Entities;

public sealed class Document
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public ClearanceLevel Sensitivity { get; set; }
    public int OwnerDepartmentId { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public Department OwnerDepartment { get; set; } = null!;
}
