using System;
using System.Collections.Generic;
using TheLastSasak.Data;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastSasak.World
{
    /// <summary>
    /// Named planar exclusion / hazard / spawn socket stub used by chunk metadata
    /// before authored prefab sockets exist (Re-make §23.3 / T-21).
    /// </summary>
    [Serializable]
    public class ChunkZoneBounds
    {
        public string zoneId = string.Empty;
        public Vector3 center;
        public Vector3 size = Vector3.one;

        public Bounds ToBounds() => new Bounds(center, size);
    }

    /// <summary>
    /// Named spawn point stub (enemy or loot) for chunk metadata (§23.3).
    /// </summary>
    [Serializable]
    public class ChunkSpawnPointRef
    {
        public string pointId = string.Empty;
        public Vector3 localPosition;
        public string spawnTag = string.Empty;
    }

    /// <summary>
    /// Chunk Prefab metadata contract (Re-make §23.1–23.6 / §22.1–22.2 / T-21).
    /// Room → Chunk migration bridge: legacy <c>RoomDefinitionSO</c> may reference this asset.
    /// Runtime mutable state must not be stored on this shared asset (§46.4).
    /// </summary>
    [CreateAssetMenu(fileName = "CHK-", menuName = "The Last Sasak/World/Chunk Metadata")]
    public class ChunkMetadataSO : ScriptableObject
    {
        public const int RemakeGeneratorVersion = CombatTaxonomy.ChunkGeneratorVersion;
        public const int RemakeLibraryCount = CombatTaxonomy.InitialChunkPrefabLibraryCount;

        // -------------------------------------------------------------------------
        // Identity (§23.3)
        // -------------------------------------------------------------------------

        [Header("Identity (§23.3)")]
        [SerializeField] private string chunkID = string.Empty;
        [SerializeField] private string displayName = string.Empty;
        [SerializeField] private string biomeID = "biome.vs.level1";
        [SerializeField] private ChunkCategory chunkCategory = ChunkCategory.None;
        [SerializeField] private EncounterTag encounterTag = EncounterTag.Combat;

        [Tooltip("Valid Story Zone assignments for this prefab (§23.2).")]
        [SerializeField] private List<StoryZone> allowedZones = new List<StoryZone>();

        [Tooltip("True for the eight Vertical Slice library stubs (T-21).")]
        [SerializeField] private bool isVerticalSliceLibraryStub = true;

        // -------------------------------------------------------------------------
        // Sockets / connections (§23.3 / §23.4)
        // -------------------------------------------------------------------------

        [Header("Sockets (§23.3 / §23.4)")]
        [SerializeField] private ChunkSocketType entrySocketType = ChunkSocketType.Straight;
        [SerializeField] private ChunkSocketType exitSocketType = ChunkSocketType.Straight;
        [SerializeField] private List<string> compatibleConnectionTags = new List<string>();

        [Tooltip("§23.4 Chunk connections must maintain geometrically compatible floor surfaces.")]
        [SerializeField] private bool requiresCompatibleFloorGeometry = true;

        [Tooltip("§23.4 NavMeshLink must not substitute for incompatible floor geometry.")]
        [SerializeField] private bool disallowArbitraryNavMeshLinkSubstitute = true;

        // -------------------------------------------------------------------------
        // Spatial / camera / obstacles (§23.3)
        // -------------------------------------------------------------------------

        [Header("Spatial (§23.3)")]
        [SerializeField] private float groundHeight;
        [SerializeField] private float cameraClearance = 8f;
        [SerializeField] private List<ChunkZoneBounds> obstacleBounds = new List<ChunkZoneBounds>();
        [SerializeField] private List<ChunkZoneBounds> spawnExclusionZones = new List<ChunkZoneBounds>();
        [SerializeField] private List<ChunkZoneBounds> hazardZones = new List<ChunkZoneBounds>();

        [Header("Population / Spawns (§23.3)")]
        [Min(0)]
        [SerializeField] private int maxEncounterPopulation = 8;
        [SerializeField] private List<ChunkSpawnPointRef> enemySpawnPoints = new List<ChunkSpawnPointRef>();
        [SerializeField] private List<ChunkSpawnPointRef> lootSpawnPoints = new List<ChunkSpawnPointRef>();

        [Header("Navigation (§23.3 / §23.4)")]
        [SerializeField] private NavMeshData navMeshData;

        [Header("Anti-Repetition Keys (§23.5)")]
        [Tooltip("Stable prefab key used by consecutive / three-chunk sequence anti-repetition.")]
        [SerializeField] private string antiRepetitionKey = string.Empty;

        [Tooltip("True when this chunk is a Fork branch node (cannot place two Forks consecutively).")]
        [SerializeField] private bool isForkBranchNode;

        [Header("Prefab (optional until T-82)")]
        [SerializeField] private GameObject chunkPrefab;

        // -------------------------------------------------------------------------
        // Accessors
        // -------------------------------------------------------------------------

        public string ChunkID => chunkID;
        public string DisplayName => displayName;
        public string BiomeID => biomeID;
        public ChunkCategory ChunkCategory => chunkCategory;
        public EncounterTag EncounterTag => encounterTag;
        public IReadOnlyList<StoryZone> AllowedZones => allowedZones;
        public bool IsVerticalSliceLibraryStub => isVerticalSliceLibraryStub;

        public ChunkSocketType EntrySocketType => entrySocketType;
        public ChunkSocketType ExitSocketType => exitSocketType;
        public IReadOnlyList<string> CompatibleConnectionTags => compatibleConnectionTags;
        public bool RequiresCompatibleFloorGeometry => requiresCompatibleFloorGeometry;
        public bool DisallowArbitraryNavMeshLinkSubstitute => disallowArbitraryNavMeshLinkSubstitute;

        public float GroundHeight => groundHeight;
        public float CameraClearance => cameraClearance;
        public IReadOnlyList<ChunkZoneBounds> ObstacleBounds => obstacleBounds;
        public IReadOnlyList<ChunkZoneBounds> SpawnExclusionZones => spawnExclusionZones;
        public IReadOnlyList<ChunkZoneBounds> HazardZones => hazardZones;

        public int MaxEncounterPopulation => maxEncounterPopulation;
        public IReadOnlyList<ChunkSpawnPointRef> EnemySpawnPoints => enemySpawnPoints;
        public IReadOnlyList<ChunkSpawnPointRef> LootSpawnPoints => lootSpawnPoints;
        public NavMeshData NavMeshData => navMeshData;

        public string AntiRepetitionKey =>
            string.IsNullOrEmpty(antiRepetitionKey) ? chunkID : antiRepetitionKey;
        public bool IsForkBranchNode => isForkBranchNode;
        public GameObject ChunkPrefab => chunkPrefab;

        public bool AllowsZone(StoryZone zone)
        {
            if (zone == StoryZone.None || allowedZones == null || allowedZones.Count == 0)
                return false;
            return allowedZones.Contains(zone);
        }

        public bool HasCompatibleConnectionTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag) || compatibleConnectionTags == null)
                return false;
            for (int i = 0; i < compatibleConnectionTags.Count; i++)
            {
                if (string.Equals(compatibleConnectionTags[i], tag, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// §23.4 Socket compatibility: matching socket types OR shared connection tag.
        /// Floor geometry compatibility remains a generation-time validation duty.
        /// </summary>
        public bool IsSocketCompatibleWith(ChunkMetadataSO next)
        {
            if (next == null)
                return false;
            if (exitSocketType != ChunkSocketType.None && exitSocketType == next.entrySocketType)
                return true;

            if (compatibleConnectionTags == null || next.compatibleConnectionTags == null)
                return false;

            for (int i = 0; i < compatibleConnectionTags.Count; i++)
            {
                if (next.HasCompatibleConnectionTag(compatibleConnectionTags[i]))
                    return true;
            }
            return false;
        }

        /// <summary>§23.5 Do not repeat the same prefab consecutively.</summary>
        public static bool ViolatesConsecutiveRepeat(ChunkMetadataSO previous, ChunkMetadataSO candidate)
        {
            if (previous == null || candidate == null)
                return false;
            return string.Equals(
                previous.AntiRepetitionKey,
                candidate.AntiRepetitionKey,
                StringComparison.Ordinal);
        }

        /// <summary>§23.5 Do not place two Forks consecutively.</summary>
        public static bool ViolatesConsecutiveFork(ChunkMetadataSO previous, ChunkMetadataSO candidate)
        {
            return previous != null && candidate != null
                   && previous.isForkBranchNode && candidate.isForkBranchNode;
        }

        /// <summary>
        /// §23.5 Do not repeat an identical three-chunk sequence (A,B,C) → (A,B,C).
        /// Compares anti-repetition keys of the trailing triplet vs the proposed next triplet.
        /// </summary>
        public static bool ViolatesIdenticalThreeChunkSequence(
            string prevPrevKey,
            string prevKey,
            string currentKey,
            string nextPrevPrevKey,
            string nextPrevKey,
            string nextCurrentKey)
        {
            if (string.IsNullOrEmpty(prevPrevKey) || string.IsNullOrEmpty(prevKey) || string.IsNullOrEmpty(currentKey))
                return false;
            return string.Equals(prevPrevKey, nextPrevPrevKey, StringComparison.Ordinal)
                   && string.Equals(prevKey, nextPrevKey, StringComparison.Ordinal)
                   && string.Equals(currentKey, nextCurrentKey, StringComparison.Ordinal);
        }

        // -------------------------------------------------------------------------
        // Editor configure
        // -------------------------------------------------------------------------

        public void EditorConfigureLibraryStub(
            string id,
            string name,
            ChunkCategory category,
            EncounterTag tag,
            StoryZone[] zones,
            ChunkSocketType entry,
            ChunkSocketType exit,
            string[] connectionTags,
            int maxPopulation,
            float clearance,
            bool forkNode,
            string biome)
        {
            chunkID = id;
            displayName = name;
            chunkCategory = category;
            encounterTag = tag;
            biomeID = string.IsNullOrWhiteSpace(biome) ? "biome.vs.level1" : biome;
            isVerticalSliceLibraryStub = true;
            antiRepetitionKey = id;
            isForkBranchNode = forkNode;

            allowedZones = zones != null
                ? new List<StoryZone>(zones)
                : new List<StoryZone>();

            entrySocketType = entry;
            exitSocketType = exit;
            compatibleConnectionTags = connectionTags != null
                ? new List<string>(connectionTags)
                : new List<string> { "socket.standard" };

            requiresCompatibleFloorGeometry = true;
            disallowArbitraryNavMeshLinkSubstitute = true;
            groundHeight = 0f;
            cameraClearance = clearance;
            maxEncounterPopulation = Mathf.Max(0, maxPopulation);

            if (obstacleBounds == null) obstacleBounds = new List<ChunkZoneBounds>();
            if (spawnExclusionZones == null) spawnExclusionZones = new List<ChunkZoneBounds>();
            if (hazardZones == null) hazardZones = new List<ChunkZoneBounds>();
            if (enemySpawnPoints == null) enemySpawnPoints = new List<ChunkSpawnPointRef>();
            if (lootSpawnPoints == null) lootSpawnPoints = new List<ChunkSpawnPointRef>();

            // Seed minimal spawn stubs so generators / directors have non-empty references.
            if (enemySpawnPoints.Count == 0 && CombatTaxonomy.IsCombatEncounter(tag))
            {
                enemySpawnPoints.Add(new ChunkSpawnPointRef
                {
                    pointId = id + ".enemy.0",
                    localPosition = new Vector3(0f, 0f, 4f),
                    spawnTag = "Default"
                });
                enemySpawnPoints.Add(new ChunkSpawnPointRef
                {
                    pointId = id + ".enemy.1",
                    localPosition = new Vector3(3f, 0f, 2f),
                    spawnTag = "Flank"
                });
            }

            if (lootSpawnPoints.Count == 0 &&
                (tag == EncounterTag.Treasure || tag == EncounterTag.Recovery || tag == EncounterTag.Exploration))
            {
                lootSpawnPoints.Add(new ChunkSpawnPointRef
                {
                    pointId = id + ".loot.0",
                    localPosition = new Vector3(0f, 0.25f, 0f),
                    spawnTag = "Loot"
                });
            }

            if (hazardZones.Count == 0 && tag == EncounterTag.Hazard)
            {
                hazardZones.Add(new ChunkZoneBounds
                {
                    zoneId = id + ".hazard.0",
                    center = new Vector3(0f, 0f, 0f),
                    size = new Vector3(4f, 1f, 4f)
                });
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            maxEncounterPopulation = Mathf.Max(0, maxEncounterPopulation);
            cameraClearance = Mathf.Max(0f, cameraClearance);
            if (string.IsNullOrWhiteSpace(antiRepetitionKey))
                antiRepetitionKey = chunkID;
            if (encounterTag == EncounterTag.BossApproach)
                chunkCategory = ChunkCategory.BossApproach;
        }
#endif
    }
}
