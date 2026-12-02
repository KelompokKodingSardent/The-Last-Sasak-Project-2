using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Progression;
using TheLastSasak.World;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for XP / Dinar / Level-Up Draft / Greed Bell configs
/// and Dinar currency rename (Re-make §27–§30 / T-22). MenuItem only.
/// Safely looks up T-18 progression assets; warns if missing.
/// </summary>
public static class GenerateProgressionEconomyConfigs
{
    public const string ProgressionConfigsFolder = SasakEditorPaths.Progression + "/Configs";
    public const string EconomyFolder = SasakEditorPaths.Economy;

    private const string MenuPath = "The Last Sasak/Data/Generate Progression Economy Configs";

    private const string XpConfigPath = ProgressionConfigsFolder + "/CFG-VS_XpProgression.asset";
    private const string DinarConfigPath = ProgressionConfigsFolder + "/CFG-VS_DinarEconomy.asset";
    private const string DraftConfigPath = ProgressionConfigsFolder + "/CFG-VS_LevelUpDraft.asset";
    private const string GreedBellPath = ProgressionConfigsFolder + "/CFG-VS_GreedBell.asset";
    private const string CurrencyPath = EconomyFolder + "/CUR-001_SoulsCoin.asset";

    // T-18 optional references (safe load).
    private const string AnginRinjaniPath = SasakEditorPaths.ProgressionJampi + "/JMP-VS_Angin_Rinjani.asset";
    private const string BaraTamboraPath = SasakEditorPaths.ProgressionJampi + "/JMP-VS_Bara_Tambora.asset";
    private const string StampPembelahPath = SasakEditorPaths.ProgressionStamps + "/STP-VS_Pembelah.asset";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(SasakEditorPaths.Progression);
        SasakEditorPaths.EnsureFolder(ProgressionConfigsFolder);
        SasakEditorPaths.EnsureFolder(EconomyFolder);

        XpProgressionConfigSO xp = WriteXp();
        DinarEconomyConfigSO dinar = WriteDinar();
        LevelUpDraftConfigSO draft = WriteDraft();
        GreedBellConfigSO greed = WriteGreedBell();
        CurrencyDefinitionSO currency = WriteCurrency();

        WarnIfMissingT18ProgressionAssets();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        int xpL2 = xp != null ? xp.GetXpToNextLevel(1) : 0;
        int cumL4 = xp != null ? xp.GetCumulativeXpForLevel(4) : 0;
        int lvlAt280 = 0, into280 = 0, need280 = 0;
        if (xp != null)
            xp.ResolveLevelFromCumulativeXp(280, out lvlAt280, out into280, out need280);

        Debug.Log(
            $"[{nameof(GenerateProgressionEconomyConfigs)}] Configs under {ProgressionConfigsFolder}. " +
            $"XP_next(Lv1)={xpL2} (expect 75); Cum@Lv4={cumL4} (expect 300); " +
            $"@280XP → Lv{lvlAt280} {into280}/{need280}. " +
            $"GemCap={xp?.XpGemHardCap} Merge@{xp?.XpGemMergeThreshold}. " +
            $"Vendor Stamp={dinar?.VendorStampCost} Heal={dinar?.VendorHealCost} " +
            $"ZII choice={dinar?.ZoneIIGuaranteedBudgetForcesVendorChoice()}. " +
            $"Draft offers={draft?.OfferCount} pauseTSC={draft?.PausesGameplayViaTimeScaleCoordinator}. " +
            $"GreedBell {greed?.DurationSeconds:F0}s ×{greed?.SpawnPressureMultiplier:F0} " +
            $"XP={greed?.XpReward} Dinar={greed?.DinarReward} Cap={greed?.ActiveEnemyCap}. " +
            $"Currency={currency?.RemakeDisplayName} ({currency?.RemakeCurrencyCode}).");
    }

    private static XpProgressionConfigSO WriteXp()
    {
        XpProgressionConfigSO cfg = SasakEditorPaths.LoadOrCreate<XpProgressionConfigSO>(XpConfigPath);
        Undo.RecordObject(cfg, "Apply Remake XP Progression Config");
        cfg.EditorApplyRemakeBaseline();
        EditorUtility.SetDirty(cfg);
        return cfg;
    }

    private static DinarEconomyConfigSO WriteDinar()
    {
        DinarEconomyConfigSO cfg = SasakEditorPaths.LoadOrCreate<DinarEconomyConfigSO>(DinarConfigPath);
        Undo.RecordObject(cfg, "Apply Remake Dinar Economy Config");
        cfg.EditorApplyRemakeBaseline();
        EditorUtility.SetDirty(cfg);
        return cfg;
    }

    private static LevelUpDraftConfigSO WriteDraft()
    {
        LevelUpDraftConfigSO cfg = SasakEditorPaths.LoadOrCreate<LevelUpDraftConfigSO>(DraftConfigPath);
        Undo.RecordObject(cfg, "Apply Remake Level-Up Draft Config");
        cfg.EditorApplyRemakeBaseline();
        EditorUtility.SetDirty(cfg);
        return cfg;
    }

    private static GreedBellConfigSO WriteGreedBell()
    {
        GreedBellConfigSO cfg = SasakEditorPaths.LoadOrCreate<GreedBellConfigSO>(GreedBellPath);
        Undo.RecordObject(cfg, "Apply Remake Greed Bell Config");
        cfg.EditorApplyRemakeBaseline();
        EditorUtility.SetDirty(cfg);
        return cfg;
    }

    private static CurrencyDefinitionSO WriteCurrency()
    {
        CurrencyDefinitionSO currency = AssetDatabase.LoadAssetAtPath<CurrencyDefinitionSO>(CurrencyPath);
        if (currency == null)
        {
            Debug.LogWarning(
                $"[{nameof(GenerateProgressionEconomyConfigs)}] Missing {CurrencyPath}. Creating Dinar currency asset.");
            currency = SasakEditorPaths.LoadOrCreate<CurrencyDefinitionSO>(CurrencyPath);
        }

        Undo.RecordObject(currency, "Rename Souls Coin → Dinar");
        currency.EditorApplyRemakeDinarNaming();
        EditorUtility.SetDirty(currency);
        return currency;
    }

    private static void WarnIfMissingT18ProgressionAssets()
    {
        WarnMissing<JampiDefinitionSO>(AnginRinjaniPath, "T-18 Angin Rinjani Jampi");
        WarnMissing<JampiDefinitionSO>(BaraTamboraPath, "T-18 Bara Tambora Jampi");
        WarnMissing<StampDefinitionSO>(StampPembelahPath, "T-18 Stamp Pembelah");
    }

    private static void WarnMissing<T>(string path, string label) where T : Object
    {
        if (AssetDatabase.LoadAssetAtPath<T>(path) == null)
        {
            Debug.LogWarning(
                $"[{nameof(GenerateProgressionEconomyConfigs)}] Optional {label} missing at {path}. " +
                "Run 'Generate Jampi Stamp Evolution Database' (T-18) before draft/evolution wiring.");
        }
    }
}

