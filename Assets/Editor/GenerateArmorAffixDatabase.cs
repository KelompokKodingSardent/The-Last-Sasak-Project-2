using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.Items.Definitions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for Vertical Slice baseline armor Main Affixes
/// (Re-make §14.1–14.3 / T-15). Creates one piece per slot:
/// Head +12% Crit / Chest +25 HP / Thigh −15% Dash Lockout / Legs +12% Move.
/// MenuItem only — do not hand-create SO databases via MCP.
/// </summary>
public static class GenerateArmorAffixDatabase
{
    public const string ArmorsFolder = SasakEditorPaths.Armors;
    public const string BaselineFolder = ArmorsFolder + "/Baseline";

    private const string MenuPath = "The Last Sasak/Data/Generate Armor Affix Database";

    private const string HeadAssetPath = BaselineFolder + "/ARM-VS_Head_CriticalChance.asset";
    private const string ChestAssetPath = BaselineFolder + "/ARM-VS_Chest_MaximumHp.asset";
    private const string ThighAssetPath = BaselineFolder + "/ARM-VS_Thigh_DashLockout.asset";
    private const string LegsAssetPath = BaselineFolder + "/ARM-VS_Legs_MovementSpeed.asset";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(ArmorsFolder);
        SasakEditorPaths.EnsureFolder(BaselineFolder);

        ArmorDefinitionSO head = WriteBaseline(
            HeadAssetPath,
            id: "arm.vs.head.crit",
            displayName: "Mahkota Sasak — Critical Focus",
            english: "Sasak Head — Critical Chance",
            ArmorSlot.Head,
            visualId: "Armor_Head_VS",
            flavor: "Baseline Head Main Affix: Critical Chance +12% (Re-make §14.2). Hub-only equip.");

        ArmorDefinitionSO chest = WriteBaseline(
            ChestAssetPath,
            id: "arm.vs.chest.hp",
            displayName: "Zirah Sasak — Vital Plating",
            english: "Sasak Chest — Maximum HP",
            ArmorSlot.Chest,
            visualId: "Armor_Chest_VS",
            flavor: "Baseline Chest Main Affix: Maximum HP +25 (Re-make §14.2). Hub-only equip.");

        ArmorDefinitionSO thigh = WriteBaseline(
            ThighAssetPath,
            id: "arm.vs.thigh.dash",
            displayName: "Ikat Paha Sasak — Swift Recovery",
            english: "Sasak Thigh — Dash Lockout Reduction",
            ArmorSlot.Thigh,
            visualId: "Armor_Thigh_VS",
            flavor: "Baseline Thigh Main Affix: Dash Lockout −15% (Re-make §14.2). Hub-only equip.");

        ArmorDefinitionSO legs = WriteBaseline(
            LegsAssetPath,
            id: "arm.vs.legs.move",
            displayName: "Jalak Sasak — Path Stride",
            english: "Sasak Legs — Movement Speed",
            ArmorSlot.Legs,
            visualId: "Armor_Legs_VS",
            flavor: "Baseline Legs Main Affix: Movement Speed +12% (Re-make §14.2). Hub-only equip.");

        MarkLegacyCatalogDeferredIfUnslotted();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        float headCrit = head != null ? head.MainAffixValue : 0f;
        float chestHp = chest != null ? chest.MainAffixValue : 0f;
        float thighDash = thigh != null ? thigh.MainAffixValue : 0f;
        float legsMove = legs != null ? legs.MainAffixValue : 0f;
        float dashExample = ArmorDefinitionSO.ApplyDashLockoutReduction(0.25f, thighDash);

        Debug.Log(
            $"[{nameof(GenerateArmorAffixDatabase)}] VS baseline armor under {BaselineFolder}. " +
            $"Head Crit={headCrit:P0} Chest HP=+{chestHp:F0} Thigh Dash={thighDash:P0} " +
            $"(0.25s → {dashExample:F3}s) Legs Move={legsMove:P0}. " +
            $"SameCategoryCap=+{ArmorDefinitionSO.RemakeSameCategoryAffixStackCap * 100f:F0}%. " +
            $"HubOnly={ArmorDefinitionSO.RemakeHubOnlyEquipOwnership}.");
    }

    private static ArmorDefinitionSO WriteBaseline(
        string assetPath,
        string id,
        string displayName,
        string english,
        ArmorSlot slot,
        string visualId,
        string flavor)
    {
        ArmorDefinitionSO armor = SasakEditorPaths.LoadOrCreate<ArmorDefinitionSO>(assetPath);
        Undo.RecordObject(armor, "Apply Remake Baseline Armor Affix");

        armor.EditorConfigureRemakeBaselineSlot(
            id: id,
            displayName: displayName,
            english: english,
            slot: slot,
            origin: "Lombok / Vertical Slice",
            itemRarity: ItemRarity.Rare,
            itemSource: "Hub armor rack (pre-run)",
            lore: $"L-ARM-VS-{slot}",
            flavor: flavor,
            visualId: visualId);

        EditorUtility.SetDirty(armor);
        return armor;
    }

    /// <summary>
    /// Legacy catalog pieces without a remake slot stay playable for tooling but are flagged
    /// deferred beyond VS baseline so the four generated pieces remain the §14.2 authority.
    /// Pieces that already declare a remake slot / VS baseline are left untouched.
    /// </summary>
    private static void MarkLegacyCatalogDeferredIfUnslotted()
    {
        string[] guids = AssetDatabase.FindAssets("t:ArmorDefinitionSO", new[] { ArmorsFolder });
        int marked = 0;

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (string.IsNullOrEmpty(path))
                continue;
            if (path.StartsWith(BaselineFolder))
                continue;

            ArmorDefinitionSO armor = AssetDatabase.LoadAssetAtPath<ArmorDefinitionSO>(path);
            if (armor == null)
                continue;
            if (armor.IsVerticalSliceBaseline || armor.HasRemakeMainAffix)
                continue;

            Undo.RecordObject(armor, "Mark Legacy Armor Deferred Beyond VS");
            armor.EditorMarkDeferredBeyondVerticalSlice(true);
            EditorUtility.SetDirty(armor);
            marked++;
        }

        if (marked > 0)
        {
            Debug.Log(
                $"[{nameof(GenerateArmorAffixDatabase)}] Marked {marked} legacy armor asset(s) " +
                "as deferredBeyondVerticalSlice (no remake Main Affix yet).");
        }
    }
}
