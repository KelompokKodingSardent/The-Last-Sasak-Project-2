using TheLastSasak.Core;
using TheLastSasak.World.Generation;
using UnityEngine;
using Unity.AI.Navigation;

/// <summary>
/// Room-graph map bridge (ReplaceBridge → chunk pipeline at T-83).
/// T-82: all procedural draws derive from <see cref="RunDirector"/> / <see cref="SeedHierarchy"/>.
/// Does not create geometry — places/wires scene-owned <see cref="RoomController"/> instances.
/// </summary>
public class RunMapGenerator : MonoBehaviour
{
    public const int DefaultBiomeId = 1;

    public MapGenerationConfigSO Config;
    public RoomGraph Graph { get; private set; }

    [Header("Seed Hierarchy (T-82)")]
    [SerializeField] int biomeId = DefaultBiomeId;
    [SerializeField] int zoneIndex;
    [SerializeField] int chunkIndex;
    [SerializeField] bool preferRunDirectorSeed = true;
    [SerializeField] int editorFallbackSeed = 1;

    public int BiomeId => biomeId;
    public int ZoneIndex => zoneIndex;
    public int ChunkIndex => chunkIndex;
    public int LastResolvedChunkSeed { get; private set; }
    public int LastResolvedRunSeed { get; private set; }
    public int LastGeneratorVersion { get; private set; }
    public SeedHierarchy.Snapshot LastSnapshot { get; private set; }

    /// <summary>
    /// Builds a linear room graph from scene-owned RoomControllers (sandbox / arena path).
    /// Seed metadata is still resolved for diagnostics and downstream encounter/loot forks.
    /// </summary>
    public RoomGraph Generate(Transform parent)
    {
        ResolveSeedSnapshot();
        Graph = new RoomGraph { Seed = LastResolvedChunkSeed };
        RoomController[] rooms = parent != null
            ? parent.GetComponentsInChildren<RoomController>(true)
            : GetComponentsInChildren<RoomController>(true);

        for (int i = 0; i < rooms.Length; i++)
        {
            RoomController room = rooms[i];
            if (room == null)
                continue;

            RoomType type = i == 0 ? RoomType.Start : (i == rooms.Length - 1 ? RoomType.Boss : RoomType.Combat);
            RoomPlacement placement = Graph.Add(Vector2Int.up * i, type);
            placement.WorldPosition = room.transform.position;
            placement.Controller = room;
        }

        return Graph;
    }

    /// <summary>
    /// Procedural room-graph generation via <see cref="RoomGraphGenerator"/> using chunk-scoped
    /// <see cref="DeterministicRng"/>. Encounter/loot callers must fork sibling seeds — not this stream.
    /// </summary>
    public bool TryGenerateProceduralGraph(out RoomGraph graph, out string failureReason)
    {
        SeedHierarchy.Snapshot snapshot = ResolveSeedSnapshot();
        var generator = new RoomGraphGenerator();
        DeterministicRng rng = SeedHierarchy.CreateRng(snapshot.ChunkSeed);
        bool ok = generator.TryGenerate(Config, rng, out graph, out failureReason);
        if (ok)
            Graph = graph;
        return ok;
    }

    public SeedHierarchy.Snapshot ResolveSeedSnapshot()
    {
        RunDirector director = RunDirector.Instance;
        int runSeed;
        int generatorVersion;

        if (preferRunDirectorSeed && director != null && director.RunSeed != 0)
        {
            runSeed = director.RunSeed;
            generatorVersion = director.GeneratorVersion;
        }
        else if (preferRunDirectorSeed && director != null && director.IsRunActive)
        {
            runSeed = director.RunSeed != 0 ? director.RunSeed : DeterministicRng.SanitizeSeed(editorFallbackSeed);
            generatorVersion = director.GeneratorVersion;
        }
        else
        {
            runSeed = DeterministicRng.SanitizeSeed(editorFallbackSeed);
            generatorVersion = director != null
                ? director.GeneratorVersion
                : TheLastSasak.Data.CombatTaxonomy.ChunkGeneratorVersion;
        }

        LastSnapshot = SeedHierarchy.Build(
            runSeed,
            biomeId,
            zoneIndex,
            chunkIndex,
            encounterIndex: 0,
            lootIndex: 0,
            generatorVersion: generatorVersion);

        LastResolvedRunSeed = LastSnapshot.RunSeed;
        LastResolvedChunkSeed = LastSnapshot.ChunkSeed;
        LastGeneratorVersion = LastSnapshot.GeneratorVersion;
        return LastSnapshot;
    }

    public DeterministicRng CreateEncounterRng(int encounterIndex) =>
        SeedHierarchy.CreateEncounterRng(LastResolvedChunkSeed != 0 ? LastResolvedChunkSeed : ResolveSeedSnapshot().ChunkSeed, encounterIndex);

    public DeterministicRng CreateLootRng(int lootIndex) =>
        SeedHierarchy.CreateLootRng(LastResolvedChunkSeed != 0 ? LastResolvedChunkSeed : ResolveSeedSnapshot().ChunkSeed, lootIndex);

    public bool AllReachable()
    {
        return Graph != null && Graph.Rooms.Count > 0;
    }

    public void BakeNavMesh()
    {
        NavMeshSurface surface = GetComponent<NavMeshSurface>();
        if (surface != null)
            surface.BuildNavMesh();
    }
}
