using System;
using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.World;
using TheLastSasak.World.Budgets;
using TheLastSasak.World.Spawning;
using UnityEngine;

namespace TheLastSasak.World.Generation
{
    /// <summary>
    /// Instantiates / activates / despawns planned chunks (Re-make §23 / §41.4 / T-83).
    /// Wires combat activation into <see cref="EncounterDirector"/>, hazard cap into
    /// <see cref="EnemySpawnBudget"/>, and despawn cleanup through <see cref="PoolManager"/>.
    /// Never deletes scene-owned Player / Camera / HUD / managers (§2.4 / §46.2).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChunkStreamingController : MonoBehaviour
    {
        public static ChunkStreamingController Instance { get; private set; }

        [Header("Wiring")]
        [SerializeField] Transform chunkContainer;
        [SerializeField] Transform player;
        [SerializeField] ChunkMapGenerator mapGenerator;
        [SerializeField] EncounterDirector encounterDirector;
        [SerializeField] RuntimeNavMeshBuilder navMeshBuilder;
        [SerializeField] bool generateOnStart = true;
        [SerializeField] bool streamAroundPlayer = true;
        [SerializeField] int keepRadiusChunks = 2;
        [SerializeField] float activateEncounterDistance = 14f;

        [Header("Greybox Fallback Prefab")]
        [Tooltip("Used when ChunkMetadataSO.ChunkPrefab is null (Vertical Slice stubs).")]
        [SerializeField] GameObject greyboxChunkPrefab;

        readonly Dictionary<int, StreamedChunkInstance> _loaded = new Dictionary<int, StreamedChunkInstance>(12);
        GeneratedChunkMap _map;
        int _activeSequence = -1;

        public GeneratedChunkMap ActiveMap => _map;
        public int ActiveSequenceIndex => _activeSequence;
        public int LoadedChunkCount => _loaded.Count;
        public event Action<GeneratedChunkMap> OnChunkMapReady;
        public event Action<ChunkPlanEntry, StreamedChunkInstance> OnChunkActivated;
        public event Action<ChunkPlanEntry> OnChunkUnloaded;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            ResolveWiring();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Start()
        {
            if (generateOnStart)
                TryBuildAndStream();
        }

        void Update()
        {
            if (!streamAroundPlayer || _map == null || player == null)
                return;

            UpdateStreaming();
        }

        public void SetPlayer(Transform playerTransform) => player = playerTransform;

        public bool TryBuildAndStream()
        {
            ResolveWiring();
            if (mapGenerator == null)
            {
                Debug.LogError("[ChunkStreamingController] ChunkMapGenerator missing.", this);
                return false;
            }

            UnloadAll();

            if (!mapGenerator.TryGenerate(out GeneratedChunkMap map, out string reason))
            {
                Debug.LogError($"[ChunkStreamingController] Generation failed: {reason}", this);
                return false;
            }

            return ApplyMap(map);
        }

        public bool ApplyMap(GeneratedChunkMap map)
        {
            if (map == null || map.Route == null || map.Route.Count == 0)
                return false;

            _map = map;
            EnsureContainer();

            // Load entire route for Vertical Slice stability (streaming radius still gates encounters).
            for (int i = 0; i < map.Route.Count; i++)
                EnsureLoaded(map.Route[i]);

            if (navMeshBuilder != null)
            {
                navMeshBuilder.ClearNavMesh();
                navMeshBuilder.BakeNavMeshRuntime();
            }

            if (map.TryGetPlayerSpawn(out Vector3 spawnPos, out Quaternion spawnRot))
                PositionPlayer(spawnPos, spawnRot);

            _activeSequence = 0;
            OnChunkMapReady?.Invoke(map);
            UpdateStreaming();
            return true;
        }

        public void UnloadAll()
        {
            encounterDirector?.ClearTracking();

            List<int> keys = new List<int>(_loaded.Keys);
            for (int i = 0; i < keys.Count; i++)
                UnloadSequence(keys[i]);

            _loaded.Clear();
            _map = null;
            _activeSequence = -1;

            if (chunkContainer != null)
            {
                for (int i = chunkContainer.childCount - 1; i >= 0; i--)
                {
                    GameObject child = chunkContainer.GetChild(i).gameObject;
                    if (Application.isPlaying)
                        Destroy(child);
                    else
                        DestroyImmediate(child);
                }
            }

            EnemySpawnBudget.Instance?.ResetAll();
            navMeshBuilder?.ClearNavMesh();
        }

        void UpdateStreaming()
        {
            if (_map == null || player == null)
                return;

            int nearest = FindNearestSequence(player.position);
            _activeSequence = nearest;

            int radius = Mathf.Max(1, keepRadiusChunks);
            for (int i = 0; i < _map.Route.Count; i++)
            {
                ChunkPlanEntry entry = _map.Route[i];
                bool shouldKeep = Mathf.Abs(i - nearest) <= radius;
                if (shouldKeep)
                {
                    StreamedChunkInstance instance = EnsureLoaded(entry);
                    TryActivateEncounter(entry, instance);
                }
                else if (_loaded.ContainsKey(entry.SequenceIndex))
                {
                    UnloadSequence(entry.SequenceIndex);
                }
            }
        }

        StreamedChunkInstance EnsureLoaded(ChunkPlanEntry entry)
        {
            if (entry == null)
                return null;

            if (_loaded.TryGetValue(entry.SequenceIndex, out StreamedChunkInstance existing)
                && existing != null && existing.Root != null)
                return existing;

            EnsureContainer();
            GameObject prefab = entry.Metadata != null ? entry.Metadata.ChunkPrefab : null;
            GameObject root;
            if (prefab != null)
            {
                root = Instantiate(prefab, entry.WorldPosition, entry.WorldRotation, chunkContainer);
            }
            else
            {
                root = CreateGreyboxChunk(entry);
            }

            root.name = $"Chunk_{entry.SequenceIndex:00}_{entry.ChunkId}";
            var streamed = new StreamedChunkInstance
            {
                Plan = entry,
                Root = root
            };

            _loaded[entry.SequenceIndex] = streamed;
            return streamed;
        }

        void TryActivateEncounter(ChunkPlanEntry entry, StreamedChunkInstance instance)
        {
            if (entry == null || instance == null || instance.EncounterActivated || player == null)
                return;

            float dist = Vector3.Distance(player.position, entry.WorldPosition);
            if (dist > activateEncounterDistance)
                return;

            instance.EncounterActivated = true;

            // Hazard cap: at most 1 authorized hazard zone per combat area (§18.5).
            if (entry.Metadata != null
                && entry.Metadata.HazardZones != null
                && entry.Metadata.HazardZones.Count > 0
                && CombatTaxonomy.IsCombatEncounter(entry.EncounterTag))
            {
                TrySpawnHazardForChunk(entry, instance);
            }

            if (encounterDirector != null && CombatTaxonomy.IsCombatEncounter(entry.EncounterTag))
            {
                encounterDirector.SetSeed(entry.EncounterSeed);
                RoomController room = instance.Root != null
                    ? instance.Root.GetComponentInChildren<RoomController>()
                    : null;
                if (room != null)
                    encounterDirector.StartEncounter(room);
            }

            OnChunkActivated?.Invoke(entry, instance);
        }

        void TrySpawnHazardForChunk(ChunkPlanEntry entry, StreamedChunkInstance instance)
        {
            if (instance.HazardsSpawned)
                return;

            instance.HazardsSpawned = true;
            if (!EnemySpawnBudget.TryAuthorizeHazardStatic(out _))
                return;

            ChunkZoneBounds zone = entry.Metadata.HazardZones[0];
            GameObject hazard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hazard.name = $"Hazard_{entry.ChunkId}";
            hazard.transform.SetParent(instance.Root != null ? instance.Root.transform : chunkContainer, false);
            Bounds b = zone.ToBounds();
            hazard.transform.localPosition = b.center + Vector3.up * 0.05f;
            hazard.transform.localScale = new Vector3(Mathf.Max(0.5f, b.size.x), 0.2f, Mathf.Max(0.5f, b.size.z));

            Collider col = hazard.GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;

            Renderer rend = hazard.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = null; // greybox; scene materials assigned in Editor

            if (!EnemySpawnBudget.Instance.TryRegisterHazard(hazard))
            {
                Destroy(hazard);
                return;
            }

            instance.SpawnedHazards.Add(hazard);
        }

        void UnloadSequence(int sequenceIndex)
        {
            if (!_loaded.TryGetValue(sequenceIndex, out StreamedChunkInstance instance) || instance == null)
                return;

            // Despawn combatants through PoolManager when pooled; otherwise destroy.
            for (int i = 0; i < instance.SpawnedEnemies.Count; i++)
            {
                GameObject enemy = instance.SpawnedEnemies[i];
                if (enemy == null)
                    continue;
                if (PoolManager.Instance != null)
                    PoolManager.Instance.Release(enemy);
                else
                    Destroy(enemy);
            }

            instance.SpawnedEnemies.Clear();

            for (int i = 0; i < instance.SpawnedHazards.Count; i++)
            {
                GameObject hazard = instance.SpawnedHazards[i];
                if (hazard == null)
                    continue;
                EnemySpawnBudget.Instance?.ReleaseHazard(hazard);
                Destroy(hazard);
            }

            instance.SpawnedHazards.Clear();

            for (int i = 0; i < instance.SpawnedLoot.Count; i++)
            {
                GameObject loot = instance.SpawnedLoot[i];
                if (loot == null)
                    continue;
                if (PoolManager.Instance != null)
                    PoolManager.Instance.Release(loot);
                else
                    Destroy(loot);
            }

            instance.SpawnedLoot.Clear();

            if (instance.Root != null)
            {
                if (Application.isPlaying)
                    Destroy(instance.Root);
                else
                    DestroyImmediate(instance.Root);
            }

            _loaded.Remove(sequenceIndex);
            OnChunkUnloaded?.Invoke(instance.Plan);
        }

        GameObject CreateGreyboxChunk(ChunkPlanEntry entry)
        {
            if (greyboxChunkPrefab != null)
            {
                return Instantiate(greyboxChunkPrefab, entry.WorldPosition, entry.WorldRotation, chunkContainer);
            }

            GameObject root = new GameObject("GreyboxChunk");
            root.transform.SetParent(chunkContainer, false);
            root.transform.SetPositionAndRotation(entry.WorldPosition, entry.WorldRotation);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Visual_Floor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = Vector3.zero;
            floor.transform.localScale = new Vector3(18f, 0.25f, 18f);

            // Optional RoomController bridge so EncounterDirector can activate.
            RoomController room = root.AddComponent<RoomController>();
            _ = room;

            return root;
        }

        int FindNearestSequence(Vector3 worldPos)
        {
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < _map.Route.Count; i++)
            {
                float d = (worldPos - _map.Route[i].WorldPosition).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }

            return best;
        }

        void PositionPlayer(Vector3 position, Quaternion rotation)
        {
            if (player == null)
                return;

            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null)
                cc.enabled = false;

            player.SetPositionAndRotation(position, rotation);

            if (cc != null)
                cc.enabled = true;
        }

        void EnsureContainer()
        {
            if (chunkContainer != null)
                return;

            GameObject go = new GameObject("ChunkStream_Container");
            go.transform.SetParent(transform, false);
            chunkContainer = go.transform;
        }

        void ResolveWiring()
        {
            if (mapGenerator == null)
                mapGenerator = GetComponent<ChunkMapGenerator>()
                               ?? FindFirstObjectByType<ChunkMapGenerator>();
            if (encounterDirector == null)
                encounterDirector = EncounterDirector.Instance
                                    ?? FindFirstObjectByType<EncounterDirector>();
            if (navMeshBuilder == null)
                navMeshBuilder = FindFirstObjectByType<RuntimeNavMeshBuilder>();
            if (player == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null)
                    player = p.transform;
            }
        }
    }
}
