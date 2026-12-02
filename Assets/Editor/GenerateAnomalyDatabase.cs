using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for Vertical Slice Anomaly + Disorder data
/// (Re-make §16.1–16.3 / §11.3 / T-17). Creates Bara / Petir / Belerang / Tirta Suci
/// definitions plus Disorder baseline (radius 3.0m, lockout 3.0s, Mark duration 5.0s).
/// MenuItem only — do not hand-create SO databases via MCP.
/// </summary>
public static class GenerateAnomalyDatabase
{
    public const string CombatDataFolder = SasakEditorPaths.DataRoot + "/Combat";
    public const string AnomaliesFolder = CombatDataFolder + "/Anomalies";
    public const string DisorderFolder = CombatDataFolder + "/Disorder";

    private const string MenuPath = "The Last Sasak/Data/Generate Anomaly Database";

    private const string BaraPath = AnomaliesFolder + "/ANM-VS_Bara.asset";
    private const string PetirPath = AnomaliesFolder + "/ANM-VS_Petir.asset";
    private const string BelerangPath = AnomaliesFolder + "/ANM-VS_Belerang.asset";
    private const string TirtaSuciPath = AnomaliesFolder + "/ANM-VS_Tirta_Suci.asset";
    private const string DisorderPath = DisorderFolder + "/Disorder_VS_Baseline.asset";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(CombatDataFolder);
        SasakEditorPaths.EnsureFolder(AnomaliesFolder);
        SasakEditorPaths.EnsureFolder(DisorderFolder);

        AnomalyDefinitionSO bara = WriteElement(
            BaraPath,
            AnomalyElement.Bara,
            id: "anm.vs.bara",
            displayName: "Bara",
            description: "Damage over Time: 6 HP/s for 4.0s. Does not stack. Tick via AnomalyTickScheduler (§16.2).");

        AnomalyDefinitionSO petir = WriteElement(
            PetirPath,
            AnomalyElement.Petir,
            id: "anm.vs.petir",
            displayName: "Petir",
            description: "Chain lightning: max 4 targets, 4.5m search, 20% damage reduction per bounce. Requires AnomalyTickScheduler (§16.2).");

        AnomalyDefinitionSO belerang = WriteElement(
            BelerangPath,
            AnomalyElement.Belerang,
            id: "anm.vs.belerang",
            displayName: "Belerang",
            description: "+35% Poise Damage vs marked targets. Does not create a separate Armor Break system (§16.2).");

        AnomalyDefinitionSO tirta = WriteElement(
            TirtaSuciPath,
            AnomalyElement.TirtaSuci,
            id: "anm.vs.tirta.suci",
            displayName: "Tirta Suci",
            description: "+15% HP damage vs Wisha Karat while Mark active (R_target 1.15). Disorder heal +3 HP / 2.0s cooldown (§16.2 / §11.3).");

        DisorderDefinitionSO disorder = WriteDisorderBaseline();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        float rTarget = AnomalyDefinitionSO.ResolveTirtaSuciTargetModifierStatic(true, true);
        float sampleDamage = disorder != null
            ? disorder.ResolveAreaDamage(AnomalyElement.Bara, AnomalyElement.Petir)
            : 0f;

        Debug.Log(
            $"[{nameof(GenerateAnomalyDatabase)}] Anomaly DB under {AnomaliesFolder}; Disorder under {DisorderFolder}. " +
            $"Bara DPS={bara?.BaraDamagePerSecond:F0}/{bara?.BaraDurationSeconds:F0}s " +
            $"Petir targets={petir?.PetirMaxTargets} r={petir?.PetirSearchRadiusMeters:F1}m " +
            $"Belerang poise=+{(belerang?.BelerangPoiseDamageBonus ?? 0f) * 100f:F0}% " +
            $"Tirta R_target={rTarget:F2} heal={tirta?.TirtaSuciDisorderHealAmount:F0}. " +
            $"Disorder R={disorder?.ExplosionRadiusMeters:F1}m Lockout={disorder?.LockoutSeconds:F1}s " +
            $"MarkDur={disorder?.MarkDurationSeconds:F1}s SpreadsMarks={disorder?.SpreadsNewMarks} " +
            $"CanonicalOrder={disorder?.HasCanonicalResolutionOrder()} SamplePairDmg={sampleDamage:F0}.");
    }

    private static AnomalyDefinitionSO WriteElement(
        string assetPath,
        AnomalyElement element,
        string id,
        string displayName,
        string description)
    {
        AnomalyDefinitionSO def = SasakEditorPaths.LoadOrCreate<AnomalyDefinitionSO>(assetPath);
        Undo.RecordObject(def, "Apply Remake Anomaly Definition");
        def.EditorConfigureRemakeElement(element, id, displayName, description);
        EditorUtility.SetDirty(def);
        return def;
    }

    private static DisorderDefinitionSO WriteDisorderBaseline()
    {
        DisorderDefinitionSO def = SasakEditorPaths.LoadOrCreate<DisorderDefinitionSO>(DisorderPath);
        Undo.RecordObject(def, "Apply Remake Disorder Baseline");

        def.EditorConfigureRemakeBaseline(
            id: "disorder.vs.baseline",
            name: "Disorder — Vertical Slice Baseline",
            desc:
                "§16.3 locked order: direct HP → inspect Mark → refresh/consume → trigger Disorder → " +
                "area damage → lockout 3.0s → continue independent DoTs. Explosion radius 3.0m. " +
                "Does not auto-spread Marks.",
            pairScalings: DisorderDefinitionSO.CreateDefaultVerticalSlicePairScalings());

        EditorUtility.SetDirty(def);
        return def;
    }
}
