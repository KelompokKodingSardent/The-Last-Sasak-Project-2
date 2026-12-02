using TheLastSasak.EditorTools;
using TheLastSasak.Player.Stats;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent updater for the Vertical Slice player base stats asset
/// (Re-make §11.5 / §14.2 / T-14).
/// MenuItem only — do not hand-edit SO databases via MCP.
/// </summary>
public static class GeneratePlayerBaseStats
{
    public const string PlayerDataFolder = SasakEditorPaths.PlayerData;
    public const string AssetPath = PlayerDataFolder + "/PlayerBaseStats_Default.asset";

    private const string MenuPath = "The Last Sasak/Data/Generate Player Base Stats";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(PlayerDataFolder);

        PlayerBaseStatsSO stats = SasakEditorPaths.LoadOrCreate<PlayerBaseStatsSO>(AssetPath);
        Undo.RecordObject(stats, "Apply Remake Player Base Stats Baseline");
        stats.EditorApplyRemakeBaseline(resetLegacyCombatDefaults: false);
        EditorUtility.SetDirty(stats);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[{nameof(GeneratePlayerBaseStats)}] Applied remake baseline to '{AssetPath}'. " +
            $"BaseMaxHp={stats.BaseMaxHp:F0} Grace={stats.PostHitDirectDamageGrace:F2}s " +
            $"EnvTick={stats.EnvironmentalHazardTickInterval:F2}s " +
            $"StaminaGatesCombat={stats.StaminaGatesCombatActions} " +
            $"(StaminaRegen legacy={stats.StaminaRegen:F1}) " +
            $"ChestHpAffix=+{PlayerBaseStatsSO.RemakeChestMaximumHpAffixBonus:F0} " +
            $"SameCategoryCap=+{PlayerBaseStatsSO.RemakeSameCategoryAffixStackCap * 100f:F0}% " +
            $"WithChestMaxHp={stats.ComputeBaselineMaxHealthWithChestAffix():F0}.");
    }
}
