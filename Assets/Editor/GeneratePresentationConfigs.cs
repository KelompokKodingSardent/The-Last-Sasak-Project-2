using TheLastSasak.EditorTools;
using TheLastSasak.Presentation;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for hitstop / camera trauma / telegraph presentation configs
/// (Re-make §31.5 / §32.1 / §33.1–33.2 / §8.4 / T-24). MenuItem only.
/// </summary>
public static class GeneratePresentationConfigs
{
    public const string PresentationFolder = SasakEditorPaths.DataRoot + "/Presentation";
    public const string CombatDataFolder = SasakEditorPaths.DataRoot + "/Combat";

    private const string MenuPath = "The Last Sasak/Data/Generate Presentation Configs";

    private const string HitstopPath = CombatDataFolder + "/CFG-VS_Hitstop.asset";
    private const string TraumaPath = PresentationFolder + "/CFG-VS_CameraTrauma.asset";
    private const string TelegraphPath = PresentationFolder + "/CFG-VS_TelegraphStyle.asset";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(CombatDataFolder);
        SasakEditorPaths.EnsureFolder(PresentationFolder);

        HitstopConfigSO hitstop = WriteHitstop();
        CameraTraumaConfigSO trauma = WriteTrauma();
        TelegraphStyleConfigSO telegraph = WriteTelegraph();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Color parryHex = telegraph != null ? telegraph.ParryableStyle.primaryColor : Color.clear;
        Color cineHex = telegraph != null ? telegraph.CinematicBossStyle.primaryColor : Color.clear;
        Color unpHex = telegraph != null ? telegraph.UnparryableStyle.primaryColor : Color.clear;

        Debug.Log(
            $"[{nameof(GeneratePresentationConfigs)}] Presentation under {PresentationFolder}; Hitstop under {CombatDataFolder}. " +
            $"Hitstop Light={hitstop?.LightHitstopSeconds:F3}s Finisher={hitstop?.FinisherHitstopSeconds:F3}s " +
            $"maxOverlap={hitstop?.KeepMaximumRemainingDurationOnOverlap} noGlobalScale={hitstop?.NeverDrivesGlobalTimeScale}. " +
            $"Trauma decay={trauma?.DecayDurationSeconds:F2}s Light=+{trauma?.LightAttackTrauma:F2} " +
            $"Heavy=+{trauma?.HeavyFinisherTrauma:F2} Parry=+{trauma?.StandardPerfectParryTrauma:F2} " +
            $"Cine=+{trauma?.CinematicBossParryTrauma:F2} GuardBreak=+{trauma?.GuardBreakTrauma:F2} " +
            $"multiCap=+{trauma?.MultiTargetBonusCap:F2} zoom={trauma?.CinematicBossParryZoomInPercent:P0}. " +
            $"Telegraph Parryable=#{ColorUtility.ToHtmlStringRGB(parryHex)} star, " +
            $"Cinematic=#{ColorUtility.ToHtmlStringRGB(cineHex)} ring, " +
            $"Unparryable=#{ColorUtility.ToHtmlStringRGB(unpHex)} geometry, " +
            $"HP flash={telegraph?.HpHitFlashDurationSeconds:F2}s.");
    }

    private static HitstopConfigSO WriteHitstop()
    {
        HitstopConfigSO cfg = SasakEditorPaths.LoadOrCreate<HitstopConfigSO>(HitstopPath);
        Undo.RecordObject(cfg, "Apply Remake Hitstop Config");
        cfg.EditorApplyRemakeBaseline();
        EditorUtility.SetDirty(cfg);
        return cfg;
    }

    private static CameraTraumaConfigSO WriteTrauma()
    {
        CameraTraumaConfigSO cfg = SasakEditorPaths.LoadOrCreate<CameraTraumaConfigSO>(TraumaPath);
        Undo.RecordObject(cfg, "Apply Remake Camera Trauma Config");
        cfg.EditorApplyRemakeBaseline();
        EditorUtility.SetDirty(cfg);
        return cfg;
    }

    private static TelegraphStyleConfigSO WriteTelegraph()
    {
        TelegraphStyleConfigSO cfg = SasakEditorPaths.LoadOrCreate<TelegraphStyleConfigSO>(TelegraphPath);
        Undo.RecordObject(cfg, "Apply Remake Telegraph Style Config");
        cfg.EditorApplyRemakeBaseline();
        EditorUtility.SetDirty(cfg);
        return cfg;
    }
}
