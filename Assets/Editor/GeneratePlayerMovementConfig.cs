using TheLastSasak.EditorTools;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent updater for the Vertical Slice player movement config asset
/// (Re-make §4.2–4.4 / §5.1 / T-13).
/// MenuItem only — do not hand-edit SO databases via MCP.
/// </summary>
public static class GeneratePlayerMovementConfig
{
    public const string PlayerDataFolder = SasakEditorPaths.PlayerData;
    public const string AssetPath = PlayerDataFolder + "/Player Movement Config.asset";

    private const string MenuPath = "The Last Sasak/Data/Generate Player Movement Config";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(PlayerDataFolder);

        PlayerMovementConfig config = SasakEditorPaths.LoadOrCreate<PlayerMovementConfig>(AssetPath);
        Undo.RecordObject(config, "Apply Remake Player Movement Baseline");
        config.EditorApplyRemakeBaseline();
        EditorUtility.SetDirty(config);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[{nameof(GeneratePlayerMovementConfig)}] Applied remake baseline to '{AssetPath}'. " +
            $"TopSpeed={config.MoveSpeed:F2} Accel={config.AccelerationTime:F2}s Decel={config.DecelerationTime:F2}s " +
            $"Gravity={config.Gravity:F2} Slope={config.SlopeLimit:F0}° Jump={config.JumpEnabled} " +
            $"Dash Dist={config.DodgeDistance:F2} Dur={config.DodgeDuration:F2}s IFrames={config.DodgeIFrame:F2}s " +
            $"Lockout={config.DodgeCooldown:F2}s Buffer={config.DashInputBuffer:F2}s " +
            $"DashSpeed={config.ComputeDashSpeed():F2} m/s AccelRate={config.ComputeAccelerationRate():F1} " +
            $"DecelRate={config.ComputeDecelerationRate():F1}.");
    }
}
