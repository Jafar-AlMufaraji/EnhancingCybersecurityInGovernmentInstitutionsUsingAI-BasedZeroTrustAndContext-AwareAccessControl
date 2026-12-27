using AIZTG.Data.Entities;

namespace AIZTG.Data.Seeders;

internal sealed class DocumentSeeder
{
    private const int PerSensitivity = 50;

    private static readonly ClearanceLevel[] Sensitivities =
    {
        ClearanceLevel.Public,
        ClearanceLevel.Internal,
        ClearanceLevel.Confidential,
        ClearanceLevel.TopSecret
    };

    private readonly SeedRandom _sr;

    public DocumentSeeder(SeedRandom sr) => _sr = sr;

    public List<Document> Build(List<Department> departments)
    {
        var list = new List<Document>();
        var now  = DateTime.UtcNow;
        var rng  = _sr.Rng;

        foreach (var s in Sensitivities)
        {
            for (var i = 0; i < PerSensitivity; i++)
            {
                var dept = departments[rng.Next(departments.Count)];
                list.Add(new Document
                {
                    Title             = $"{s}-Doc-{dept.Code}-{i + 1:D3}",
                    Sensitivity       = s,
                    OwnerDepartmentId = dept.Id,
                    CreatedAtUtc      = now.AddDays(-rng.Next(30, 720))
                });
            }
        }

        return list;
    }
}
