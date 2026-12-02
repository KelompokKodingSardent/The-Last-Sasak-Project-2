using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.World;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent Level 1 three-zone wiring (T-84 / §23.2 / §28.2 / §29.1).
/// Binds CHK-VS_* library, Fork/Vendor/Greed/Relic/Boss specials, XP/Dinar targets.
/// </summary>
public static class GenerateLevel01Config
{
    public const string LevelsFolder = SasakEditorPaths.DataRoot + "/Levels";
    public const string LevelAssetPath = LevelsFolder + "/LVL-01_Hutan_Kesultanan.asset";
    public const string ChunksFolder = SasakEditorPaths.DataRoot + "/World/Chunks";

    const string MenuPath = "The Last Sasak/Data/Generate Level 01 Three-Zone Config";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(SasakEditorPaths.DataRoot);
        SasakEditorPaths.EnsureFolder(LevelsFolder);

        // Ensure chunk library exists first.
        if (AssetDatabase.LoadAssetAtPath<ChunkMetadataSO>(ChunksFolder + "/CHK-VS_Open_Courtyard.asset") == null)
            GenerateChunkMetadataLibrary.Generate();

        LevelConfigSO level = SasakEditorPaths.LoadOrCreate<LevelConfigSO>(LevelAssetPath);
        level.EditorApplyRemakeLevel1Baseline();

        ChunkMetadataSO Load(string file) =>
            AssetDatabase.LoadAssetAtPath<ChunkMetadataSO>(ChunksFolder + "/" + file);

        ChunkMetadataSO open = Load("CHK-VS_Open_Courtyard.asset");
        ChunkMetadataSO narrow = Load("CHK-VS_Narrow_Ruins.asset");
        ChunkMetadataSO bridge = Load("CHK-VS_Broken_Bridge.asset");
        ChunkMetadataSO pillar = Load("CHK-VS_Pillar_Forest.asset");
        ChunkMetadataSO river = Load("CHK-VS_River_Crossing.asset");
        ChunkMetadataSO treasure = Load("CHK-VS_Treasure_Clearing.asset");
        ChunkMetadataSO hazard = Load("CHK-VS_Hazard_Arena.asset");
        ChunkMetadataSO approach = Load("CHK-VS_Boss_Approach.asset");
        ChunkMetadataSO recovery = Load("CHK-VS_Recovery_Shrine.asset");
        ChunkMetadataSO elite = Load("CHK-VS_Elite_Pressure.asset");

        // Fork A/B: reuse combat + exploration variants as single-branch options.
        ChunkMetadataSO forkA = open;
        ChunkMetadataSO forkB = narrow != null ? narrow : pillar;
        ChunkMetadataSO vendor = treasure; // Vendor sockets into treasure/special encounter chunk
        ChunkMetadataSO greed = hazard;    // Greed Bell opportunity during Zone II pressure
        ChunkMetadataSO relic = recovery != null ? recovery : treasure;
        ChunkMetadataSO arena = approach;

        level.EditorSetSpecialChunks(
            forkA, forkB, vendor, greed, relic, approach, arena, recovery, elite);

        var library = new List<ChunkMetadataSO>();
        void Add(ChunkMetadataSO c)
        {
            if (c != null && !library.Contains(c))
                library.Add(c);
        }

        Add(open);
        Add(narrow);
        Add(bridge);
        Add(pillar);
        Add(river);
        Add(treasure);
        Add(hazard);
        Add(approach);
        Add(recovery);
        Add(elite);

        var curated = new List<ChunkMetadataSO>
        {
            open, narrow, bridge, forkA, treasure, pillar, river, relic, approach, arena
        };
        curated.RemoveAll(c => c == null);

        level.EditorSetLibrary(library, curated);

        // Zone preferred chunks + encounter pools (compositions discovered by tag).
        WireZone(level, StoryZone.ZoneI_Arrival, new[] { open, narrow, bridge }, EncounterTag.Combat);
        WireZone(level, StoryZone.ZoneII_Escalation, new[] { pillar, river, hazard, elite, forkA }, EncounterTag.Combat);
        WireZone(level, StoryZone.ZoneIII_Climax, new[] { relic, approach, arena }, EncounterTag.BossApproach);

        EditorUtility.SetDirty(level);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[GenerateLevel01Config] Wired {LevelAssetPath} | library={library.Count} | " +
            $"curated={curated.Count} | XP I/II/Boss={level.ZoneITargetXp}/{level.ZoneIICumulativeXp}/{level.ZoneIIIBossEntryXp} | " +
            $"Dinar I={level.ZoneIDinar.x}-{level.ZoneIDinar.y} II={level.ZoneIIDinar.x}-{level.ZoneIIDinar.y} III={level.ZoneIIIDinar.x}-{level.ZoneIIIDinar.y}");
    }

    static void WireZone(LevelConfigSO level, StoryZone zone, ChunkMetadataSO[] preferred, EncounterTag fallbackTag)
    {
        LevelZoneContent content = level.GetZoneContent(zone);
        if (content == null)
        {
            level.EnsureDefaultZones();
            content = level.GetZoneContent(zone);
        }

        if (content == null)
            return;

        content.preferredChunks = new List<ChunkMetadataSO>();
        for (int i = 0; i < preferred.Length; i++)
        {
            if (preferred[i] != null)
                content.preferredChunks.Add(preferred[i]);
        }

        content.encounterPool = new List<EncounterCompositionSO>();
        string[] guids = AssetDatabase.FindAssets("t:EncounterCompositionSO", new[] { SasakEditorPaths.DataRoot });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            EncounterCompositionSO enc = AssetDatabase.LoadAssetAtPath<EncounterCompositionSO>(path);
            if (enc == null)
                continue;

            bool match = enc.RemakeEncounterTag == fallbackTag
                         || (fallbackTag == EncounterTag.Combat && CombatTaxonomy.IsCombatEncounter(enc.RemakeEncounterTag));
            if (zone == StoryZone.ZoneI_Arrival)
                match = enc.RemakeEncounterTag == EncounterTag.Combat || enc.PresetType == EncounterPresetType.Basic;
            if (zone == StoryZone.ZoneII_Escalation)
                match = enc.RemakeEncounterTag == EncounterTag.Combat
                        || enc.RemakeEncounterTag == EncounterTag.Elite
                        || enc.RemakeEncounterTag == EncounterTag.Hazard
                        || enc.PresetType == EncounterPresetType.Pressure
                        || enc.PresetType == EncounterPresetType.Elite;
            if (zone == StoryZone.ZoneIII_Climax)
                match = enc.RemakeEncounterTag == EncounterTag.BossApproach
                        || enc.RemakeEncounterTag == EncounterTag.Elite
                        || enc.RemakeEncounterTag == EncounterTag.Combat;

            if (match && !content.encounterPool.Contains(enc))
                content.encounterPool.Add(enc);
        }
    }
}
