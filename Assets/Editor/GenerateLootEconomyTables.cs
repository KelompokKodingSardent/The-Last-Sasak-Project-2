using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.Progression;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for Vertical Slice elite / chest drop tables (Re-make §25.3 / T-94).
/// MenuItem only — never hand-create SO DBs via MCP.
/// </summary>
public static class GenerateLootEconomyTables
{
    public const string DropTablesFolder = SasakEditorPaths.Economy + "/DropTables";

    private const string MenuPath = "The Last Sasak/Data/Generate Loot Economy Tables";

    private const string EliteLevel1Path = DropTablesFolder + "/DRP-VS_Elite_Level1.asset";
    private const string ChestBaselinePath = DropTablesFolder + "/DRP-VS_Chest_Baseline.asset";

    private const string PembelahPath = SasakEditorPaths.ProgressionStamps + "/STP-VS_Pembelah.asset";
    private const string PenghancurPath = SasakEditorPaths.ProgressionStamps + "/STP-VS_Penghancur.asset";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(SasakEditorPaths.Economy);
        SasakEditorPaths.EnsureFolder(DropTablesFolder);

        StampDefinitionSO pembelah = AssetDatabase.LoadAssetAtPath<StampDefinitionSO>(PembelahPath);
        StampDefinitionSO penghancur = AssetDatabase.LoadAssetAtPath<StampDefinitionSO>(PenghancurPath);

        if (pembelah == null || penghancur == null)
        {
            Debug.LogWarning(
                $"[{nameof(GenerateLootEconomyTables)}] Missing T-18 Stamp assets. " +
                "Run 'Generate Jampi Stamp Evolution Database' first.");
        }

        DropTableSO elite = WriteEliteLevel1(pembelah, penghancur);
        DropTableSO chest = WriteChestBaseline(pembelah);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[{nameof(GenerateLootEconomyTables)}] Drop tables under {DropTablesFolder}. " +
            $"Elite L1 entries={elite?.entries?.Length ?? 0} " +
            $"Chest guaranteed Dinar + optional Stamp weight. " +
            $"Wire elite table onto LootEconomyManager.EliteLevel1DropTable.");
    }

    private static DropTableSO WriteEliteLevel1(StampDefinitionSO pembelah, StampDefinitionSO penghancur)
    {
        DropTableSO table = SasakEditorPaths.LoadOrCreate<DropTableSO>(EliteLevel1Path);
        Undo.RecordObject(table, "Apply Remake Elite Level 1 Drop Table");
        table.EditorConfigureEliteLevel1(
            tableId: "drp.vs.elite.level1",
            name: "Elite Level 1 Stamp Rewards",
            pembelah: pembelah,
            penghancur: penghancur,
            pembelahWeight: 1f,
            penghancurWeight: 1f);
        EditorUtility.SetDirty(table);
        return table;
    }

    private static DropTableSO WriteChestBaseline(StampDefinitionSO optionalStamp)
    {
        DropTableSO table = SasakEditorPaths.LoadOrCreate<DropTableSO>(ChestBaselinePath);
        Undo.RecordObject(table, "Apply Remake Chest Baseline Drop Table");
        table.EditorConfigureChestBaseline(
            tableId: "drp.vs.chest.baseline",
            name: "Chest Baseline (Dinar + Optional Stamp)",
            guaranteedDinar: 10,
            optionalStamp: optionalStamp,
            stampWeight: 0.35f);
        EditorUtility.SetDirty(table);
        return table;
    }
}
