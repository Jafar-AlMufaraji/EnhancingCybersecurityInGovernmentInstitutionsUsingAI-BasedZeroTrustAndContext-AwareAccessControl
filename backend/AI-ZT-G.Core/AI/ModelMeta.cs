using System.Text.Json;

namespace AIZTG.Core.AI;

/// <summary>
/// SIMULATED for PoC — production uses MLflow or similar. Sidecar JSON next to model.zip
/// captures AUC + training timestamp + rows used so the UI can display model health.
/// </summary>
public sealed record ModelMeta(double Auc, DateTime TrainedAtUtc, int RowsUsed);

public static class ModelMetaStore
{
    private const string MetaSuffix = ".meta.json";

    private static readonly JsonSerializerOptions WriteOpts = new()
    {
        WriteIndented = true
    };

    public static void Write(string modelPath, ModelMeta meta)
    {
        var json = JsonSerializer.Serialize(meta, WriteOpts);
        File.WriteAllText(modelPath + MetaSuffix, json);
    }

    public static bool TryRead(string modelPath, out ModelMeta? meta)
    {
        var path = modelPath + MetaSuffix;
        if (!File.Exists(path)) { meta = null; return false; }
        try
        {
            meta = JsonSerializer.Deserialize<ModelMeta>(File.ReadAllText(path));
            return meta is not null;
        }
        catch (JsonException)
        {
            // Corrupt sidecar — treat as missing so the UI shows "metadata unavailable" instead of crashing.
            meta = null;
            return false;
        }
    }
}
