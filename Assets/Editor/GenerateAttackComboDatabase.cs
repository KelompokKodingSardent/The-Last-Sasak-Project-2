using System.IO;
using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for vertical-slice AttackComboSO assets (Re-make §6.1–6.4 / T-10).
/// MenuItem only — do not hand-create SO databases via MCP.
/// </summary>
public static class GenerateAttackComboDatabase
{
    public const string CombosFolder = SasakEditorPaths.DataRoot + "/Combat/Combos";
    private const string MenuPath = "The Last Sasak/Data/Generate Attack Combo Database";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(CombosFolder);

        // Keris Light ×4 — absolute seed timings → normalized ranges + §6.3 Light cancel windows.
        WriteLight(
            "ATK-Keris_Light_01",
            "keris_light_01",
            startup: 0.08f, active: 0.12f, recovery: 0.18f,
            comboStartNormalized: 0.45f,
            lunge: 0.16f, hitstop: 0.03f, trauma: 0.45f);

        WriteLight(
            "ATK-Keris_Light_02",
            "keris_light_02",
            startup: 0.07f, active: 0.11f, recovery: 0.17f,
            comboStartNormalized: 0.42f,
            lunge: 0.18f, hitstop: 0.03f, trauma: 0.50f);

        WriteLight(
            "ATK-Keris_Light_03",
            "keris_light_03",
            startup: 0.07f, active: 0.12f, recovery: 0.16f,
            comboStartNormalized: 0.40f,
            lunge: 0.20f, hitstop: 0.035f, trauma: 0.55f);

        WriteLight(
            "ATK-Keris_Light_04",
            "keris_light_04",
            startup: 0.06f, active: 0.13f, recovery: 0.16f,
            comboStartNormalized: 0.38f,
            lunge: 0.22f, hitstop: 0.04f, trauma: 0.60f);

        // Heavy Finisher — committed; Dash after active; Parry locked (§6.3).
        WriteHeavy(
            "ATK-Keris_Heavy_Finisher",
            "keris_heavy_finisher",
            startup: 0.14f, active: 0.16f, recovery: 0.28f,
            comboStartNormalized: 0.70f,
            lunge: 0.35f, hitstop: 0.05f, trauma: 0.90f);

        // Counters — Light-style recovery cancels; §6.4 multipliers.
        WriteCounter(
            "ATK-Keris_Dodge_Counter",
            "keris_dodge_counter",
            AttackCategory.DodgeCounter,
            startup: 0.05f, active: 0.14f, recovery: 0.20f,
            comboStartNormalized: 0.55f,
            lunge: 0.28f, hitstop: 0.045f, trauma: 0.75f);

        WriteCounter(
            "ATK-Keris_Parry_Counter",
            "keris_parry_counter",
            AttackCategory.ParryCounter,
            startup: 0.04f, active: 0.14f, recovery: 0.18f,
            comboStartNormalized: 0.50f,
            lunge: 0.30f, hitstop: 0.05f, trauma: 0.85f);

        WriteCounter(
            "ATK-Keris_Cinematic_Boss_Parry",
            "keris_cinematic_boss_parry",
            AttackCategory.CinematicCounter,
            startup: 0.06f, active: 0.18f, recovery: 0.22f,
            comboStartNormalized: 0.60f,
            lunge: 0.40f, hitstop: 0.06f, trauma: 1.20f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[{nameof(GenerateAttackComboDatabase)}] Wrote/updated AttackComboSO set under {CombosFolder}");
    }

    private static void WriteLight(
        string fileName,
        string attackId,
        float startup,
        float active,
        float recovery,
        float comboStartNormalized,
        float lunge,
        float hitstop,
        float trauma)
    {
        AttackComboSO.BuildNormalizedPhases(
            startup, active, recovery,
            out float total, out Vector2 startupRange, out Vector2 activeRange);

        AttackComboSO.ComputeLightCancelWindows(activeRange, out Vector2 dash, out Vector2 parry);

        WriteAsset(
            fileName,
            attackId,
            AttackCategory.Light,
            total,
            startupRange,
            activeRange,
            new Vector2(Mathf.Clamp01(comboStartNormalized), 1f),
            dash,
            parry,
            CombatTaxonomy.LightAttackDamageMultiplier,
            CombatTaxonomy.LightAttackPoiseMultiplier,
            lunge,
            hitstop,
            trauma);
    }

    private static void WriteHeavy(
        string fileName,
        string attackId,
        float startup,
        float active,
        float recovery,
        float comboStartNormalized,
        float lunge,
        float hitstop,
        float trauma)
    {
        AttackComboSO.BuildNormalizedPhases(
            startup, active, recovery,
            out float total, out Vector2 startupRange, out Vector2 activeRange);

        AttackComboSO.ComputeHeavyCancelWindows(activeRange, out Vector2 dash, out Vector2 parry);

        WriteAsset(
            fileName,
            attackId,
            AttackCategory.Heavy,
            total,
            startupRange,
            activeRange,
            new Vector2(Mathf.Clamp01(comboStartNormalized), 1f),
            dash,
            parry,
            CombatTaxonomy.HeavyFinisherDamageMultiplier,
            CombatTaxonomy.HeavyFinisherPoiseMultiplier,
            lunge,
            hitstop,
            trauma);
    }

    private static void WriteCounter(
        string fileName,
        string attackId,
        AttackCategory category,
        float startup,
        float active,
        float recovery,
        float comboStartNormalized,
        float lunge,
        float hitstop,
        float trauma)
    {
        AttackComboSO.BuildNormalizedPhases(
            startup, active, recovery,
            out float total, out Vector2 startupRange, out Vector2 activeRange);

        // Counters inherit Light minimum-recovery cancel (not Heavy commitment).
        AttackComboSO.ComputeLightCancelWindows(activeRange, out Vector2 dash, out Vector2 parry);

        WriteAsset(
            fileName,
            attackId,
            category,
            total,
            startupRange,
            activeRange,
            new Vector2(Mathf.Clamp01(comboStartNormalized), 1f),
            dash,
            parry,
            CombatTaxonomy.GetDefaultDamageMultiplier(category),
            CombatTaxonomy.GetDefaultPoiseMultiplier(category),
            lunge,
            hitstop,
            trauma);
    }

    private static void WriteAsset(
        string fileName,
        string attackId,
        AttackCategory category,
        float totalDuration,
        Vector2 startup,
        Vector2 active,
        Vector2 combo,
        Vector2 dash,
        Vector2 parry,
        float damageMul,
        float poiseMul,
        float lunge,
        float hitstop,
        float trauma)
    {
        string path = Path.Combine(CombosFolder, fileName + ".asset").Replace('\\', '/');
        AttackComboSO asset = SasakEditorPaths.LoadOrCreate<AttackComboSO>(path);
        asset.EditorConfigure(
            attackId,
            category,
            totalDuration,
            startup,
            active,
            combo,
            dash,
            parry,
            damageMul,
            poiseMul,
            lunge,
            hitstop,
            trauma);
        EditorUtility.SetDirty(asset);
    }
}
