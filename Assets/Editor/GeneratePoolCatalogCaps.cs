using TheLastSasak.EditorTools;
using TheLastSasak.Progression;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator aligning PoolCatalogSO retention + documented gameplay hard caps
/// (Re-make §18.2–18.5 / §28.4 / §42.1–42.2 / T-23). MenuItem only.
/// Prefab references left null until T-121; caps/prewarm are complete.
/// </summary>
public static class GeneratePoolCatalogCaps
{
    public const string SystemsDataFolder = SasakEditorPaths.DataRoot + "/Systems";
    public const string CatalogPath = SystemsDataFolder + "/PoolCatalog_VS_Baseline.asset";

    private const string MenuPath = "The Last Sasak/Data/Generate Pool Catalog Caps";

    private const string XpConfigPath =
        SasakEditorPaths.ProgressionConfigs + "/CFG-VS_XpProgression.asset";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(SystemsDataFolder);

        PoolCatalogSO catalog = SasakEditorPaths.LoadOrCreate<PoolCatalogSO>(CatalogPath);
        Undo.RecordObject(catalog, "Apply Remake Pool Catalog Caps");
        catalog.EditorApplyRemakeCaps();
        EditorUtility.SetDirty(catalog);

        // Cross-check XP gem cap against T-22 config when present.
        XpProgressionConfigSO xpCfg = AssetDatabase.LoadAssetAtPath<XpProgressionConfigSO>(XpConfigPath);
        if (xpCfg == null)
        {
            Debug.LogWarning(
                $"[{nameof(GeneratePoolCatalogCaps)}] Optional T-22 XP config missing at {XpConfigPath}. " +
                "Pool XP gem cap set to §28.4 / §42.1 value 150; run Generate Progression Economy Configs to cross-link.");
        }
        else if (xpCfg.XpGemHardCap != catalog.XpGemActiveCap)
        {
            Debug.LogWarning(
                $"[{nameof(GeneratePoolCatalogCaps)}] XP gem hard cap mismatch: " +
                $"XpProgressionConfigSO={xpCfg.XpGemHardCap} vs PoolCatalog={catalog.XpGemActiveCap}. " +
                "Aligning catalog to XP config.");
            // Re-apply with catalog's Editor path already at 150; if XP differs, trust XP SO and upsert.
            catalog.EditorUpsertCategoryEntry(
                PoolCatalogSO.PoolCategory.XpGem,
                PoolCatalogSO.RemakeXpGemPrewarm,
                xpCfg.XpGemHardCap,
                xpCfg.XpGemHardCap,
                xpCfg.XpGemHardCap);
            EditorUtility.SetDirty(catalog);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[{nameof(GeneratePoolCatalogCaps)}] Catalog at {CatalogPath}. " +
            $"EnemyCap={catalog.EnemyActiveCap} (prewarm={catalog.SumPrewarmForCategory(PoolCatalogSO.PoolCategory.Enemy)}) " +
            $"Projectiles={catalog.ProjectileTotalActiveCap} " +
            $"(enemy={catalog.EnemyProjectileActiveCap}/prewarm={catalog.SumPrewarmForCategory(PoolCatalogSO.PoolCategory.EnemyProjectile)}, " +
            $"player={catalog.PlayerProjectileActiveCap}/prewarm={catalog.SumPrewarmForCategory(PoolCatalogSO.PoolCategory.PlayerProjectile)}) " +
            $"XpGems={catalog.XpGemActiveCap} (prewarm={catalog.SumPrewarmForCategory(PoolCatalogSO.PoolCategory.XpGem)}) " +
            $"Hazards={catalog.EnvironmentalHazardActiveCap}. " +
            $"PoolManagerIsNotSpawnAuthority={catalog.PoolManagerIsNotSpawnAuthority} Entries={catalog.Entries.Count}.");
    }
}
