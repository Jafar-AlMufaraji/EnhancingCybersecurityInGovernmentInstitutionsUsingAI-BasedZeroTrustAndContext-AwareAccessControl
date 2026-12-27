namespace AIZTG.Core.Security;

public sealed record UploadResult(bool Accepted, int? DocumentId, int? EventId);
