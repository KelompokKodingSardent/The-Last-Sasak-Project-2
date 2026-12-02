using System;
using TheLastSasak.Core;
using TheLastSasak.World.Generation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

/// <summary>
/// World generation facade (T-83 ReplaceBridge).
/// Prefers <see cref="ChunkMapGenerator"/> + <see cref="ChunkStreamingController"/> when wired;
/// falls back to legacy room-graph pipeline so existing scenes keep compiling.
/// </summary>
public class WorldGenerationCoordinator : MonoBehaviour
{
    [Header("Configuration")]
    public MapGenerationConfigSO Config;

    [Header("Chunk Pipeline (T-83)")]
    [SerializeField] bool preferChunkPipeline = true;
    [SerializeField] ChunkMapGenerator chunkMapGenerator;
    [SerializeField] ChunkStreamingController chunkStreamingController;

    [Header("Scene References")]
    [Tooltip("Parent container tempat seluruh prefab ruangan akan di-instantiate.")]
    public Transform MapContainer;
    public RuntimeNavMeshBuilder NavMeshBuilder;
    public RoomEncounterController EncounterController;
    [Tooltip("Opsional: Jika diisi, Player akan dipindahkan ke titik StartRoom setelah NavMesh siap.")]
    public Transform PlayerTransform;

    [Header("Execution Settings")]
    public bool GenerateOnStart = true;
    [Range(1, 15)] public int MaxPipelineRetries = 6;
    public bool VerboseLogging = true;

    [Header("Runtime Debug Info (Read Only)")]
    [SerializeField] private int lastUsedSeed;
    [SerializeField] private int lastGeneratedRoomCount;
    [SerializeField] private bool lastGenerationSucceeded;
    [FormerlySerializedAs("lastUsedRoomGraph")]
    [SerializeField] private bool lastUsedChunkPipeline;

    public int LastUsedSeed => lastUsedSeed;
    public int LastGeneratedRoomCount => lastGeneratedRoomCount;
    public bool LastGenerationSucceeded => lastGenerationSucceeded;
    public bool LastUsedChunkPipeline => lastUsedChunkPipeline;
    public GeneratedMapData CurrentMap { get; private set; }
    public GeneratedChunkMap CurrentChunkMap { get; private set; }
    public event Action<GeneratedMapData> OnWorldGenerated;
    public event Action<GeneratedChunkMap> OnChunkWorldGenerated;

    private readonly RoomGraphGenerator graphGenerator = new RoomGraphGenerator();
    private readonly RoomPlacementSolver placementSolver = new RoomPlacementSolver();
    private readonly RoomPrefabAssembler prefabAssembler = new RoomPrefabAssembler();
    private readonly MapValidator mapValidator = new MapValidator();

    private void Start()
    {
        if (GenerateOnStart)
            GenerateWorld();
    }

    [ContextMenu("Generate World Now")]
    public bool GenerateWorld()
    {
        ResolveChunkWiring();

        if (preferChunkPipeline && chunkMapGenerator != null)
            return GenerateChunkWorld();

        if (Config == null)
        {
            Debug.LogError("[WorldGenerationCoordinator] MapGenerationConfigSO belum di-assign.", this);
            return false;
        }

        int baseSeed;
        if (RunDirector.Instance != null && RunDirector.Instance.RunSeed != 0)
        {
            SeedHierarchy.Snapshot snap = RunDirector.Instance.BuildSeedSnapshot(
                biomeId: RunMapGenerator.DefaultBiomeId,
                zoneIndex: 0,
                chunkIndex: 0);
            baseSeed = snap.ChunkSeed;
        }
        else
        {
            baseSeed = Config.ResolveSeed();
        }

        return GenerateWorld(baseSeed);
    }

    /// <summary>§23 chunk pipeline generation + stream.</summary>
    public bool GenerateChunkWorld()
    {
        ResolveChunkWiring();
        if (chunkMapGenerator == null)
        {
            Debug.LogError("[WorldGenerationCoordinator] ChunkMapGenerator missing.", this);
            lastGenerationSucceeded = false;
            return false;
        }

        ClearWorld();

        if (!chunkMapGenerator.TryGenerate(out GeneratedChunkMap map, out string reason))
        {
            Debug.LogError($"[WorldGenerationCoordinator] Chunk generation failed: {reason}", this);
            lastGenerationSucceeded = false;
            return false;
        }

        MapValidationReport report = mapValidator.ValidateChunkMap(map, NavMeshBuilder);
        if (!report.IsValid)
        {
            Debug.LogError($"[WorldGenerationCoordinator] Chunk validation failed: {report.BuildSummary()}", this);
            lastGenerationSucceeded = false;
            return false;
        }

        CurrentChunkMap = map;
        lastUsedSeed = map.RunSeed;
        lastGeneratedRoomCount = map.InstantiatedChunkCount;
        lastGenerationSucceeded = true;
        lastUsedChunkPipeline = true;

        if (chunkStreamingController != null)
        {
            if (PlayerTransform != null)
                chunkStreamingController.SetPlayer(PlayerTransform);
            chunkStreamingController.ApplyMap(map);
        }

        if (VerboseLogging)
        {
            Debug.Log(
                $"<color=#4CAF50>[ChunkGen SUCCESS]</color> Seed={map.RunSeed} | Chunks={map.InstantiatedChunkCount} | " +
                $"Fallback={map.UsedCuratedFallback} | UnselectedForks={map.UnselectedForkBranches.Count}");
        }

        OnChunkWorldGenerated?.Invoke(map);
        return true;
    }

    public bool GenerateWorld(int baseSeed)
    {
        lastUsedChunkPipeline = false;

        if (Config == null || Config.RoomCatalog == null)
        {
            Debug.LogError("[WorldGenerationCoordinator] Config atau RoomCatalog belum lengkap.", this);
            return false;
        }

        EnsureMapContainer();

        if (!Config.RoomCatalog.ValidateAll(out var catalogErrors))
        {
            Debug.LogError($"[WorldGenerationCoordinator] RoomCatalog '{Config.RoomCatalog.name}' gagal validasi:\n• {string.Join("\n• ", catalogErrors)}", this);
            lastGenerationSucceeded = false;
            return false;
        }

        int retries = Mathf.Max(1, MaxPipelineRetries);

        for (int attempt = 0; attempt < retries; attempt++)
        {
            int attemptSeed = attempt == 0 ? baseSeed : unchecked(baseSeed + (attempt * 7919));
            ClearWorld();

            if (!graphGenerator.TryGenerate(Config, attemptSeed, out RoomGraph graph, out string graphReason))
            {
                if (VerboseLogging)
                    Debug.LogWarning($"[WorldGen] Attempt {attempt + 1}/{retries} (Seed {attemptSeed}) gagal di GraphGenerator: {graphReason}");
                continue;
            }

            if (!placementSolver.TrySolve(graph, Config, attemptSeed, out RoomPlacementSolution solution, out string solveReason))
            {
                if (VerboseLogging)
                    Debug.LogWarning($"[WorldGen] Attempt {attempt + 1}/{retries} (Seed {attemptSeed}) gagal di PlacementSolver: {solveReason}");
                continue;
            }

            if (!prefabAssembler.TryAssemble(graph, solution, Config, attemptSeed, attempt, MapContainer, out GeneratedMapData assembledMap, out string assembleReason))
            {
                if (VerboseLogging)
                    Debug.LogWarning($"[WorldGen] Attempt {attempt + 1}/{retries} (Seed {attemptSeed}) gagal di PrefabAssembler: {assembleReason}");
                continue;
            }

            MapValidationReport validationReport = mapValidator.ValidateAndBake(assembledMap, NavMeshBuilder);
            if (!validationReport.IsValid)
            {
                if (VerboseLogging)
                    Debug.LogWarning($"[WorldGen] Attempt {attempt + 1}/{retries} (Seed {attemptSeed}) gagal validasi:\n{validationReport.BuildSummary()}");

                RoomPrefabAssembler.DestroyAssembledRooms(assembledMap);
                if (NavMeshBuilder != null)
                    NavMeshBuilder.ClearNavMesh();
                continue;
            }

            CurrentMap = assembledMap;
            lastUsedSeed = attemptSeed;
            lastGeneratedRoomCount = assembledMap.RoomList.Count;
            lastGenerationSucceeded = true;

            if (EncounterController != null)
                EncounterController.SetSeed(attemptSeed);

            PositionPlayerAtStart(assembledMap);

            if (VerboseLogging)
            {
                Debug.Log($"<color=#4CAF50>[WorldGen SUCCESS]</color> Seed={attemptSeed} | Rooms={assembledMap.RoomList.Count} | Edges={graph.Edges.Count} | Attempt={attempt + 1}");
            }

            OnWorldGenerated?.Invoke(CurrentMap);
            return true;
        }

        lastGenerationSucceeded = false;
        Debug.LogError($"[WorldGenerationCoordinator] Gagal membangkitkan dunia setelah {retries} percobaan (BaseSeed={baseSeed}).", this);
        return false;
    }

    [ContextMenu("Clear World")]
    public void ClearWorld()
    {
        if (EncounterController != null)
            EncounterController.ClearTracking();

        if (chunkStreamingController != null)
            chunkStreamingController.UnloadAll();

        CurrentChunkMap = null;

        if (CurrentMap != null)
        {
            RoomPrefabAssembler.DestroyAssembledRooms(CurrentMap);
            CurrentMap = null;
        }

        if (MapContainer != null)
        {
            for (int i = MapContainer.childCount - 1; i >= 0; i--)
            {
                GameObject child = MapContainer.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
        }

        if (NavMeshBuilder != null)
            NavMeshBuilder.ClearNavMesh();
    }

    void ResolveChunkWiring()
    {
        if (chunkMapGenerator == null)
            chunkMapGenerator = GetComponent<ChunkMapGenerator>()
                                ?? FindFirstObjectByType<ChunkMapGenerator>();
        if (chunkStreamingController == null)
            chunkStreamingController = GetComponent<ChunkStreamingController>()
                                       ?? FindFirstObjectByType<ChunkStreamingController>();
        if (NavMeshBuilder == null)
            NavMeshBuilder = FindFirstObjectByType<RuntimeNavMeshBuilder>();
    }

    private void EnsureMapContainer()
    {
        if (MapContainer != null)
            return;

        GameObject containerObj = new GameObject("GeneratedWorld_Container");
        containerObj.transform.SetParent(transform, false);
        MapContainer = containerObj.transform;
    }

    private void PositionPlayerAtStart(GeneratedMapData mapData)
    {
        if (PlayerTransform == null || mapData == null)
            return;

        Vector3 targetPos = mapData.PlayerSpawnPosition;
        Quaternion targetRot = mapData.PlayerSpawnRotation;

        CharacterController charController = PlayerTransform.GetComponent<CharacterController>();
        if (charController != null)
            charController.enabled = false;

        PlayerTransform.SetPositionAndRotation(targetPos, targetRot);

        if (charController != null)
            charController.enabled = true;

        NavMeshAgent agent = PlayerTransform.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled)
        {
            agent.Warp(targetPos);
            if (agent.isOnNavMesh)
                agent.ResetPath();
        }
    }
}
