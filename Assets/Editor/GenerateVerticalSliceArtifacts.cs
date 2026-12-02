using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.Items.Definitions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for Vertical Slice Active Artifacts
/// (Re-make §15.1–15.5 / §11.7 / T-16). Creates:
/// Gendang Beleq (14s CD, 5.5m, 45 dmg, 2.5s stop / 90 elite poise) and
/// Perisai Sasak (18s CD, 35 Shield HP, 4.0s). Marks unrelated ART-001… catalog
/// as deferred beyond Vertical Slice. MenuItem only — do not hand-create via MCP.
/// </summary>
public static class GenerateVerticalSliceArtifacts
{
    public const string ArtifactsFolder = SasakEditorPaths.Artifacts;
    public const string BaselineFolder = ArtifactsFolder + "/Baseline";

    private const string MenuPath = "The Last Sasak/Data/Generate Vertical Slice Artifacts";

    private const string GendangAssetPath = BaselineFolder + "/ART-VS_Gendang_Beleq.asset";
    private const string PerisaiAssetPath = BaselineFolder + "/ART-VS_Perisai_Sasak.asset";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(ArtifactsFolder);
        SasakEditorPaths.EnsureFolder(BaselineFolder);

        ArtifactDefinitionSO gendang = WriteGendangBeleq();
        ArtifactDefinitionSO perisai = WritePerisaiSasak();
        MarkLegacyCatalogDeferredIfNotBaseline();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        float gCd = gendang != null ? gendang.Cooldown : 0f;
        float gRadius = gendang != null ? gendang.AoeRadiusMeters : 0f;
        float gDmg = gendang != null ? gendang.AoeHpDamage : 0f;
        float gStop = gendang != null ? gendang.OrdinaryEnemyStopSeconds : 0f;
        float gPoise = gendang != null ? gendang.EliteBossPoiseDamage : 0f;
        bool gFreeStun = gendang != null && gendang.GrantsFreeBossStun;

        float pCd = perisai != null ? perisai.Cooldown : 0f;
        float pShield = perisai != null ? perisai.ShieldHp : 0f;
        float pDur = perisai != null ? perisai.Duration : 0f;

        ArtifactDefinitionSO.ApplyShieldAbsorption(
            40f, pShield, out float remainShield, out float toHp, out bool fullyAbsorbed);

        Debug.Log(
            $"[{nameof(GenerateVerticalSliceArtifacts)}] VS Active Artifacts under {BaselineFolder}. " +
            $"Gendang Beleq: CD={gCd:F0}s R={gRadius:F1}m Dmg={gDmg:F0} Stop={gStop:F1}s Poise={gPoise:F0} " +
            $"FreeBossStun={gFreeStun}. " +
            $"Perisai Sasak: CD={pCd:F0}s ShieldHP={pShield:F0} Dur={pDur:F1}s " +
            $"(sample absorb 40 vs {pShield:F0} → remain={remainShield:F0} toHp={toHp:F0} full={fullyAbsorbed}). " +
            $"Slots={ArtifactDefinitionSO.RemakeActiveArtifactSlotCount} " +
            $"Keys={ArtifactDefinitionSO.RemakeArtifactSlot1Keyboard}/{ArtifactDefinitionSO.RemakeArtifactSlot2Keyboard} " +
            $"Pad={ArtifactDefinitionSO.RemakeArtifactSlot1GamepadLabel}/{ArtifactDefinitionSO.RemakeArtifactSlot2GamepadLabel}.");
    }

    private static ArtifactDefinitionSO WriteGendangBeleq()
    {
        ArtifactDefinitionSO artifact = SasakEditorPaths.LoadOrCreate<ArtifactDefinitionSO>(GendangAssetPath);
        Undo.RecordObject(artifact, "Apply Remake Gendang Beleq");

        artifact.EditorConfigureRemakeVerticalSliceActive(
            ActiveArtifactKind.GendangBeleq,
            id: "art.vs.gendang.beleq",
            displayName: "Gendang Beleq",
            origin: "Lombok / Vertical Slice",
            itemRarity: ItemRarity.Rare,
            itemSource: "Vertical Slice Active Artifact slot",
            lore: "L-ART-VS-GendangBeleq",
            flavor: "Dentum gendang perang yang menggelombang — menghentikan gerombolan, mengguncang poise elite.",
            visual: "Gendang Beleq sound-wave ring (M_Yellow_Item / combat VFX)");

        EditorUtility.SetDirty(artifact);
        return artifact;
    }

    private static ArtifactDefinitionSO WritePerisaiSasak()
    {
        ArtifactDefinitionSO artifact = SasakEditorPaths.LoadOrCreate<ArtifactDefinitionSO>(PerisaiAssetPath);
        Undo.RecordObject(artifact, "Apply Remake Perisai Sasak");

        artifact.EditorConfigureRemakeVerticalSliceActive(
            ActiveArtifactKind.PerisaiSasak,
            id: "art.vs.perisai.sasak",
            displayName: "Perisai Sasak",
            origin: "Lombok / Vertical Slice",
            itemRarity: ItemRarity.Rare,
            itemSource: "Vertical Slice Active Artifact slot",
            lore: "L-ART-VS-PerisaiSasak",
            flavor: "Perisai anyaman sementara — menyerap pukulan sebelum darah, lalu lenyap bersama waktunya.",
            visual: "Perisai Sasak shield aura (M_Blue_Interactable / combat VFX)");

        EditorUtility.SetDirty(artifact);
        return artifact;
    }

    /// <summary>
    /// Legacy ART-001… catalog entries without remake ActiveArtifactKind stay playable for tooling
    /// but are flagged deferred beyond VS so the two generated pieces remain the §15 authority.
    /// Baseline / already-VS pieces are left untouched.
    /// </summary>
    private static void MarkLegacyCatalogDeferredIfNotBaseline()
    {
        string[] guids = AssetDatabase.FindAssets("t:ArtifactDefinitionSO", new[] { ArtifactsFolder });
        int marked = 0;

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (string.IsNullOrEmpty(path))
                continue;
            if (path.StartsWith(BaselineFolder))
                continue;

            ArtifactDefinitionSO artifact = AssetDatabase.LoadAssetAtPath<ArtifactDefinitionSO>(path);
            if (artifact == null)
                continue;
            if (artifact.IsVerticalSliceBaseline || artifact.IsRemakeActiveArtifact)
                continue;

            Undo.RecordObject(artifact, "Mark Legacy Artifact Deferred Beyond VS");
            artifact.EditorMarkDeferredBeyondVerticalSlice(true);
            EditorUtility.SetDirty(artifact);
            marked++;
        }

        if (marked > 0)
        {
            Debug.Log(
                $"[{nameof(GenerateVerticalSliceArtifacts)}] Marked {marked} legacy artifact asset(s) " +
                "as deferredBeyondVerticalSlice (not remake Active Artifact).");
        }
    }
}
