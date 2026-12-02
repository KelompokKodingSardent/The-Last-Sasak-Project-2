using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.World;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for the eight Vertical Slice ChunkMetadata library stubs
/// (Re-make §23.1–23.6 / §22.1–22.2 / T-21). Encounter tags: Combat / Exploration /
/// Treasure / Hazard / Recovery / Elite / BossApproach. MenuItem only.
/// </summary>
public static class GenerateChunkMetadataLibrary
{
    public const string ChunksFolder = SasakEditorPaths.DataRoot + "/World/Chunks";

    private const string MenuPath = "The Last Sasak/Data/Generate Chunk Metadata Library";

    private static readonly StoryZone[] ZonesI_II =
    {
        StoryZone.ZoneI_Arrival,
        StoryZone.ZoneII_Escalation
    };

    private static readonly StoryZone[] ZonesI_II_III =
    {
        StoryZone.ZoneI_Arrival,
        StoryZone.ZoneII_Escalation,
        StoryZone.ZoneIII_Climax
    };

    private static readonly StoryZone[] ZonesII_III =
    {
        StoryZone.ZoneII_Escalation,
        StoryZone.ZoneIII_Climax
    };

    private static readonly StoryZone[] ZoneIIIOnly =
    {
        StoryZone.ZoneIII_Climax
    };

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(SasakEditorPaths.DataRoot + "/World");
        SasakEditorPaths.EnsureFolder(ChunksFolder);

        ChunkMetadataSO openCourtyard = Write(
            "CHK-VS_Open_Courtyard.asset",
            "chk.vs.open.courtyard",
            "Open Courtyard",
            ChunkCategory.OpenCourtyard,
            EncounterTag.Combat,
            ZonesI_II_III,
            ChunkSocketType.Wide,
            ChunkSocketType.Wide,
            new[] { "socket.standard", "socket.wide" },
            maxPopulation: 10,
            clearance: 10f,
            fork: false);

        ChunkMetadataSO narrowRuins = Write(
            "CHK-VS_Narrow_Ruins.asset",
            "chk.vs.narrow.ruins",
            "Narrow Ruins",
            ChunkCategory.NarrowRuins,
            EncounterTag.Combat,
            ZonesI_II,
            ChunkSocketType.Narrow,
            ChunkSocketType.Narrow,
            new[] { "socket.standard", "socket.narrow" },
            maxPopulation: 6,
            clearance: 7f,
            fork: false);

        ChunkMetadataSO brokenBridge = Write(
            "CHK-VS_Broken_Bridge.asset",
            "chk.vs.broken.bridge",
            "Broken Bridge",
            ChunkCategory.BrokenBridge,
            EncounterTag.Exploration,
            ZonesII_III,
            ChunkSocketType.Bridge,
            ChunkSocketType.Bridge,
            new[] { "socket.bridge" },
            maxPopulation: 4,
            clearance: 9f,
            fork: true);

        ChunkMetadataSO pillarForest = Write(
            "CHK-VS_Pillar_Forest.asset",
            "chk.vs.pillar.forest",
            "Pillar Forest",
            ChunkCategory.PillarForest,
            EncounterTag.Combat,
            ZonesI_II_III,
            ChunkSocketType.Straight,
            ChunkSocketType.Straight,
            new[] { "socket.standard" },
            maxPopulation: 8,
            clearance: 8f,
            fork: false);

        ChunkMetadataSO riverCrossing = Write(
            "CHK-VS_River_Crossing.asset",
            "chk.vs.river.crossing",
            "River Crossing",
            ChunkCategory.RiverCrossing,
            EncounterTag.Exploration,
            ZonesI_II,
            ChunkSocketType.Wide,
            ChunkSocketType.Bridge,
            new[] { "socket.standard", "socket.bridge" },
            maxPopulation: 5,
            clearance: 8f,
            fork: false);

        ChunkMetadataSO treasureClearing = Write(
            "CHK-VS_Treasure_Clearing.asset",
            "chk.vs.treasure.clearing",
            "Treasure Clearing",
            ChunkCategory.TreasureClearing,
            EncounterTag.Treasure,
            ZonesI_II_III,
            ChunkSocketType.Straight,
            ChunkSocketType.Straight,
            new[] { "socket.standard" },
            maxPopulation: 3,
            clearance: 8f,
            fork: false);

        // Recovery is a supported §23.3 tag — seed a Recovery-capable variant via Treasure socket reuse note.
        // Hazard Arena covers Hazard; Elite pressure uses Open Courtyard / Pillar Forest combat population.
        ChunkMetadataSO hazardArena = Write(
            "CHK-VS_Hazard_Arena.asset",
            "chk.vs.hazard.arena",
            "Hazard Arena",
            ChunkCategory.HazardArena,
            EncounterTag.Hazard,
            ZonesII_III,
            ChunkSocketType.Wide,
            ChunkSocketType.Wide,
            new[] { "socket.standard", "socket.wide" },
            maxPopulation: 8,
            clearance: 9f,
            fork: false);

        ChunkMetadataSO bossApproach = Write(
            "CHK-VS_Boss_Approach.asset",
            "chk.vs.boss.approach",
            "Boss Approach",
            ChunkCategory.BossApproach,
            EncounterTag.BossApproach,
            ZoneIIIOnly,
            ChunkSocketType.Wide,
            ChunkSocketType.BossGate,
            new[] { "socket.boss" },
            maxPopulation: 4,
            clearance: 12f,
            fork: false);

        // Optional Recovery stub — supported tag without a dedicated §23.6 category name.
        ChunkMetadataSO recoveryShrine = Write(
            "CHK-VS_Recovery_Shrine.asset",
            "chk.vs.recovery.shrine",
            "Recovery Shrine",
            ChunkCategory.TreasureClearing,
            EncounterTag.Recovery,
            ZonesI_II_III,
            ChunkSocketType.Straight,
            ChunkSocketType.Straight,
            new[] { "socket.standard" },
            maxPopulation: 0,
            clearance: 7f,
            fork: false);

        // Optional Elite pressure stub — uses Open Courtyard spatial language with Elite tag.
        ChunkMetadataSO elitePressure = Write(
            "CHK-VS_Elite_Pressure.asset",
            "chk.vs.elite.pressure",
            "Elite Pressure Courtyard",
            ChunkCategory.OpenCourtyard,
            EncounterTag.Elite,
            ZonesII_III,
            ChunkSocketType.Wide,
            ChunkSocketType.Wide,
            new[] { "socket.standard", "socket.wide" },
            maxPopulation: 6,
            clearance: 10f,
            fork: false);

        LinkLegacyRoomsIfPresent(
            openCourtyard, narrowRuins, brokenBridge, pillarForest,
            riverCrossing, treasureClearing, hazardArena, bossApproach);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[{nameof(GenerateChunkMetadataLibrary)}] Chunk library under {ChunksFolder}. " +
            $"Core8={CombatTaxonomy.InitialChunkPrefabLibraryCount} " +
            $"+ Recovery + Elite stubs. GeneratorVersion={CombatTaxonomy.ChunkGeneratorVersion}. " +
            $"StoryLevel chunks {CombatTaxonomy.StoryLevelChunkInstanceMin}-{CombatTaxonomy.StoryLevelChunkInstanceMax}. " +
            $"OpenCourtyard tag={openCourtyard?.EncounterTag} " +
            $"BossApproach zones={bossApproach?.AllowedZones?.Count} " +
            $"BrokenBridge fork={brokenBridge?.IsForkBranchNode} " +
            $"Hazard pop={hazardArena?.MaxEncounterPopulation} " +
            $"Recovery={recoveryShrine?.EncounterTag} Elite={elitePressure?.EncounterTag}.");
    }

    private static ChunkMetadataSO Write(
        string fileName,
        string id,
        string displayName,
        ChunkCategory category,
        EncounterTag tag,
        StoryZone[] zones,
        ChunkSocketType entry,
        ChunkSocketType exit,
        string[] connectionTags,
        int maxPopulation,
        float clearance,
        bool fork)
    {
        string path = ChunksFolder + "/" + fileName;
        ChunkMetadataSO meta = SasakEditorPaths.LoadOrCreate<ChunkMetadataSO>(path);
        Undo.RecordObject(meta, "Apply Remake Chunk Metadata");
        meta.EditorConfigureLibraryStub(
            id: id,
            name: displayName,
            category: category,
            tag: tag,
            zones: zones,
            entry: entry,
            exit: exit,
            connectionTags: connectionTags,
            maxPopulation: maxPopulation,
            clearance: clearance,
            forkNode: fork,
            biome: "biome.vs.level1");
        EditorUtility.SetDirty(meta);
        return meta;
    }

    /// <summary>
    /// Best-effort link of existing RoomDefinitionSO assets to matching chunk stubs.
    /// Missing rooms log nothing — Room catalog may be empty until T-82.
    /// </summary>
    private static void LinkLegacyRoomsIfPresent(params ChunkMetadataSO[] chunks)
    {
        string[] guids = AssetDatabase.FindAssets("t:RoomDefinitionSO", new[] { SasakEditorPaths.DataRoot });
        if (guids == null || guids.Length == 0)
        {
            Debug.Log(
                $"[{nameof(GenerateChunkMetadataLibrary)}] No RoomDefinitionSO under {SasakEditorPaths.DataRoot} to link yet.");
            return;
        }

        int linked = 0;
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            RoomDefinitionSO room = AssetDatabase.LoadAssetAtPath<RoomDefinitionSO>(path);
            if (room == null)
                continue;

            ChunkMetadataSO match = FindBestChunkForRoom(room, chunks);
            if (match == null)
                continue;

            Undo.RecordObject(room, "Link Remake Chunk Metadata");
            room.EditorLinkRemakeChunkMetadata(match, syncTagFromMetadata: true);
            EditorUtility.SetDirty(room);
            linked++;
        }

        Debug.Log(
            $"[{nameof(GenerateChunkMetadataLibrary)}] Linked {linked}/{guids.Length} RoomDefinitionSO asset(s) to chunk metadata.");
    }

    private static ChunkMetadataSO FindBestChunkForRoom(RoomDefinitionSO room, ChunkMetadataSO[] chunks)
    {
        if (room == null || chunks == null)
            return null;

        EncounterTag desired = room.RemakeChunkMetadata != null
            ? room.RemakeChunkMetadata.EncounterTag
            : RoomDefinitionSO.MapRoleToEncounterTag(room.Role);

        for (int i = 0; i < chunks.Length; i++)
        {
            if (chunks[i] != null && chunks[i].EncounterTag == desired)
                return chunks[i];
        }

        return chunks.Length > 0 ? chunks[0] : null;
    }
}
