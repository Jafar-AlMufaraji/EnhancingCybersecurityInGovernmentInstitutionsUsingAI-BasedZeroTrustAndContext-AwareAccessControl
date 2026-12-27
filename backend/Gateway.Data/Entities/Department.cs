namespace AIZTG.Data.Entities;

public sealed class Department
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Code { get; set; }

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
