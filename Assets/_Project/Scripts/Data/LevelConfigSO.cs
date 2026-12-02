using System;
using System.Collections.Generic;
using TheLastSasak.Player.Stats;
using TheLastSasak.Progression;
using TheLastSasak.World;
using TheLastSasak.World.Generation;
using UnityEngine;
using UnityEngine.Serialization;

namespace TheLastSasak.Data
{
    /// <summary>Per-zone content bindings for Level 1 three-zone structure (T-84 / §23.2).</summary>
    [Serializable]
    public class LevelZoneContent
    {
        public StoryZone zone = StoryZone.ZoneI_Arrival;
        [Min(1)] public int minChunks = 2;
        [Min(1)] public int maxChunks = 3;
        public int targetXp;
        public Vector2Int dinarBudgetRange;
        public List<ChunkMetadataSO> preferredChunks = new List<ChunkMetadataSO>();
        public List<EncounterCompositionSO> encounterPool = new List<EncounterCompositionSO>();
        public bool includesGreedBell;
        public bool includesVendor;
        public bool includesSingleBranchFork;
        public bool includesRelicAltar;
        public bool includesBossApproach;
        public bool includesBossArena;
    }

    /// <summary>
    /// Story Level config (T-84). Wires Zone I–III chunk/encounter/XP/Dinar targets
    /// and special nodes (Fork, Vendor, Greed Bell, Relic, Boss).
    /// </summary>
    [CreateAssetMenu(fileName = "LVL-", menuName = "The Last Sasak/Data/Level Config")]
    public class LevelConfigSO : ScriptableObject
    {
        public const int RemakeLevel1Number = 1;
        public const string RemakeLevel1Id = "LVL-01";
        public const string RemakeLevel1Name = "Hutan Kesultanan";
        public const string RemakeLevel1Biome = "Forest";

        [Header("Identity")]
        public int levelNumber = 1;
        public string id;
        public string levelName;
        public string biomeName;
        [TextArea(2, 3)] public string coreLesson;
        [SerializeField] int biomeId = 1;

        [Header("Legacy Combat Baselines")]
        public float baseEnemyHP = 50f;
        public float baseEnemyDamage = 8f;
        public float recommendedPlayerHP = 100f;
        public float recommendedPlayerDEF = 5f;
        public float recommendedPlayerDPS = 15f;
        public float targetNormalTTK = 3.3f;

        [Header("§28.2 Zone XP Targets")]
        [SerializeField] int zoneITargetXp = XpProgressionConfigSO.RemakeZoneITargetXp;
        [SerializeField] int zoneIICumulativeXp = XpProgressionConfigSO.RemakeZoneIICumulativeXp;
        [SerializeField] int zoneIIIBossEntryXp = XpProgressionConfigSO.RemakeBossEntryCumulativeXp;
        [SerializeField] bool bossXpOnlyAfterDefeat = true;

        [Header("§29.1 Zone Dinar Budgets")]
        [SerializeField] Vector2Int zoneIDinar = new Vector2Int(
            DinarEconomyConfigSO.RemakeZoneIDinarMin,
            DinarEconomyConfigSO.RemakeZoneIDinarMax);
        [SerializeField] Vector2Int zoneIIDinar = new Vector2Int(
            DinarEconomyConfigSO.RemakeZoneIIDinarMin,
            DinarEconomyConfigSO.RemakeZoneIIDinarMax);
        [SerializeField] Vector2Int zoneIIIDinar = new Vector2Int(
            DinarEconomyConfigSO.RemakeZoneIIIDinarMin,
            DinarEconomyConfigSO.RemakeZoneIIIDinarMax);

        [Header("§23.2 Three-Zone Content")]
        [SerializeField] List<LevelZoneContent> zones = new List<LevelZoneContent>();

        [Header("Special Nodes")]
        [SerializeField] ChunkMetadataSO forkBranchA;
        [SerializeField] ChunkMetadataSO forkBranchB;
        [SerializeField] ChunkMetadataSO vendorChunk;
        [SerializeField] ChunkMetadataSO greedBellChunk;
        [SerializeField] ChunkMetadataSO relicAltarChunk;
        [SerializeField] ChunkMetadataSO bossApproachChunk;
        [SerializeField] ChunkMetadataSO bossArenaChunk;
        [SerializeField] ChunkMetadataSO recoveryChunk;
        [SerializeField] ChunkMetadataSO eliteChunk;

        [Header("Chunk Library + Fallback")]
        [SerializeField] List<ChunkMetadataSO> chunkLibrary = new List<ChunkMetadataSO>();
        [SerializeField] List<ChunkMetadataSO> curatedFallbackSequence = new List<ChunkMetadataSO>();
        [SerializeField] bool onlyInstantiateSelectedForkBranch = true;

        [Header("Scene / Portal")]
        [FormerlySerializedAs("nextScene")]
        [SerializeField] string hubSceneName = "Hub";
        [SerializeField] string bossArenaSceneOverride = string.Empty;

        [SerializeField] bool isVerticalSliceBaseline = true;

        public int BiomeId => biomeId;
        public int ZoneITargetXp => zoneITargetXp;
        public int ZoneIICumulativeXp => zoneIICumulativeXp;
        public int ZoneIIIBossEntryXp => zoneIIIBossEntryXp;
        public bool BossXpOnlyAfterDefeat => bossXpOnlyAfterDefeat;
        public Vector2Int ZoneIDinar => zoneIDinar;
        public Vector2Int ZoneIIDinar => zoneIIDinar;
        public Vector2Int ZoneIIIDinar => zoneIIIDinar;
        public IReadOnlyList<LevelZoneContent> Zones => zones;
        public ChunkMetadataSO ForkBranchA => forkBranchA;
        public ChunkMetadataSO ForkBranchB => forkBranchB;
        public ChunkMetadataSO VendorChunk => vendorChunk;
        public ChunkMetadataSO GreedBellChunk => greedBellChunk;
        public ChunkMetadataSO RelicAltarChunk => relicAltarChunk;
        public ChunkMetadataSO BossApproachChunk => bossApproachChunk;
        public ChunkMetadataSO BossArenaChunk => bossArenaChunk;
        public ChunkMetadataSO RecoveryChunk => recoveryChunk;
        public ChunkMetadataSO EliteChunk => eliteChunk;
        public IReadOnlyList<ChunkMetadataSO> ChunkLibrary => chunkLibrary;
        public IReadOnlyList<ChunkMetadataSO> CuratedFallbackSequence => curatedFallbackSequence;
        public bool OnlyInstantiateSelectedForkBranch => onlyInstantiateSelectedForkBranch;
        public string HubSceneName => hubSceneName;
        public string BossArenaSceneOverride => bossArenaSceneOverride;
        public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;

        public float RecommendedDamageReduction =>
            Combat.CombatCalculator.GetDamageReduction(recommendedPlayerDEF);

        public LevelZoneContent GetZoneContent(StoryZone zone)
        {
            if (zones == null)
                return null;
            for (int i = 0; i < zones.Count; i++)
            {
                if (zones[i] != null && zones[i].zone == zone)
                    return zones[i];
            }

            return null;
        }

        public Vector2Int GetDinarBudget(StoryZone zone)
        {
            switch (zone)
            {
                case StoryZone.ZoneI_Arrival: return zoneIDinar;
                case StoryZone.ZoneII_Escalation: return zoneIIDinar;
                case StoryZone.ZoneIII_Climax: return zoneIIIDinar;
                default: return Vector2Int.zero;
            }
        }

        public int GetXpTargetCumulative(StoryZone zone)
        {
            switch (zone)
            {
                case StoryZone.ZoneI_Arrival: return zoneITargetXp;
                case StoryZone.ZoneII_Escalation: return zoneIICumulativeXp;
                case StoryZone.ZoneIII_Climax: return zoneIIIBossEntryXp;
                default: return 0;
            }
        }

        public EncounterCompositionSO PickEncounterForChunk(
            ChunkMetadataSO chunk,
            int runDepth,
            DeterministicRng rng)
        {
            if (chunk == null || zones == null)
                return null;

            LevelZoneContent zoneContent = null;
            for (int z = 0; z < zones.Count; z++)
            {
                LevelZoneContent c = zones[z];
                if (c == null || c.preferredChunks == null)
                    continue;
                if (c.preferredChunks.Contains(chunk))
                {
                    zoneContent = c;
                    break;
                }
            }

            if (zoneContent == null)
                zoneContent = GetZoneContent(GuessZone(chunk));

            if (zoneContent == null || zoneContent.encounterPool == null || zoneContent.encounterPool.Count == 0)
                return null;

            var valid = new List<EncounterCompositionSO>();
            for (int i = 0; i < zoneContent.encounterPool.Count; i++)
            {
                EncounterCompositionSO enc = zoneContent.encounterPool[i];
                if (enc != null && enc.IsCompatibleWithChunk(chunk, runDepth))
                    valid.Add(enc);
            }

            if (valid.Count == 0)
                return null;

            if (rng == null)
                return valid[0];
            return valid[rng.Next(0, valid.Count)];
        }

        static StoryZone GuessZone(ChunkMetadataSO chunk)
        {
            if (chunk == null)
                return StoryZone.None;
            if (chunk.AllowsZone(StoryZone.ZoneIII_Climax)
                && (chunk.EncounterTag == EncounterTag.BossApproach || chunk.EncounterTag == EncounterTag.Recovery))
                return StoryZone.ZoneIII_Climax;
            if (chunk.AllowsZone(StoryZone.ZoneII_Escalation))
                return StoryZone.ZoneII_Escalation;
            if (chunk.AllowsZone(StoryZone.ZoneI_Arrival))
                return StoryZone.ZoneI_Arrival;
            return StoryZone.ZoneI_Arrival;
        }

        /// <summary>Applies LevelConfig bindings onto a live <see cref="ChunkMapGenerator"/>.</summary>
        public void ApplyToChunkMapGenerator(ChunkMapGenerator generator)
        {
            if (generator == null)
                return;

            generator.SetLibrary(chunkLibrary);
            generator.SetCuratedFallback(curatedFallbackSequence);
        }

        public void EditorApplyRemakeLevel1Baseline()
        {
            levelNumber = RemakeLevel1Number;
            id = RemakeLevel1Id;
            levelName = RemakeLevel1Name;
            biomeName = RemakeLevel1Biome;
            biomeId = 1;
            coreLesson = "Basic Combat, Parry, Zone progression, Fork, Vendor, Relic, Boss.";
            baseEnemyHP = 50f;
            baseEnemyDamage = 8f;
            recommendedPlayerHP = PlayerBaseStatsSO.RemakeBaseMaxHp;
            recommendedPlayerDEF = 5f;
            recommendedPlayerDPS = 15f;
            targetNormalTTK = 3.3f;

            zoneITargetXp = XpProgressionConfigSO.RemakeZoneITargetXp;
            zoneIICumulativeXp = XpProgressionConfigSO.RemakeZoneIICumulativeXp;
            zoneIIIBossEntryXp = XpProgressionConfigSO.RemakeBossEntryCumulativeXp;
            bossXpOnlyAfterDefeat = true;

            zoneIDinar = new Vector2Int(
                DinarEconomyConfigSO.RemakeZoneIDinarMin,
                DinarEconomyConfigSO.RemakeZoneIDinarMax);
            zoneIIDinar = new Vector2Int(
                DinarEconomyConfigSO.RemakeZoneIIDinarMin,
                DinarEconomyConfigSO.RemakeZoneIIDinarMax);
            zoneIIIDinar = new Vector2Int(
                DinarEconomyConfigSO.RemakeZoneIIIDinarMin,
                DinarEconomyConfigSO.RemakeZoneIIIDinarMax);

            onlyInstantiateSelectedForkBranch = true;
            hubSceneName = "Hub";
            isVerticalSliceBaseline = true;

            EnsureDefaultZones();
        }

        public void EnsureDefaultZones()
        {
            if (zones == null)
                zones = new List<LevelZoneContent>();

            UpsertZone(StoryZone.ZoneI_Arrival, CombatTaxonomy.ZoneIChunkMin, CombatTaxonomy.ZoneIChunkMax,
                zoneITargetXp, zoneIDinar, greed: false, vendor: false, fork: false, relic: false, approach: false, arena: false);
            UpsertZone(StoryZone.ZoneII_Escalation, CombatTaxonomy.ZoneIIChunkMin, CombatTaxonomy.ZoneIIChunkMax,
                zoneIICumulativeXp, zoneIIDinar, greed: true, vendor: true, fork: true, relic: false, approach: false, arena: false);
            UpsertZone(StoryZone.ZoneIII_Climax, CombatTaxonomy.ZoneIIIRegularChunkCount, CombatTaxonomy.ZoneIIIRegularChunkCount + 3,
                zoneIIIBossEntryXp, zoneIIIDinar, greed: false, vendor: false, fork: false, relic: true, approach: true, arena: true);
        }

        void UpsertZone(
            StoryZone zone,
            int min,
            int max,
            int xp,
            Vector2Int dinar,
            bool greed,
            bool vendor,
            bool fork,
            bool relic,
            bool approach,
            bool arena)
        {
            LevelZoneContent content = GetZoneContent(zone);
            if (content == null)
            {
                content = new LevelZoneContent { zone = zone };
                zones.Add(content);
            }

            content.minChunks = min;
            content.maxChunks = max;
            content.targetXp = xp;
            content.dinarBudgetRange = dinar;
            content.includesGreedBell = greed;
            content.includesVendor = vendor;
            content.includesSingleBranchFork = fork;
            content.includesRelicAltar = relic;
            content.includesBossApproach = approach;
            content.includesBossArena = arena;
            if (content.preferredChunks == null)
                content.preferredChunks = new List<ChunkMetadataSO>();
            if (content.encounterPool == null)
                content.encounterPool = new List<EncounterCompositionSO>();
        }

        public void EditorSetSpecialChunks(
            ChunkMetadataSO forkA,
            ChunkMetadataSO forkB,
            ChunkMetadataSO vendor,
            ChunkMetadataSO greed,
            ChunkMetadataSO relic,
            ChunkMetadataSO approach,
            ChunkMetadataSO arena,
            ChunkMetadataSO recovery,
            ChunkMetadataSO elite)
        {
            forkBranchA = forkA;
            forkBranchB = forkB;
            vendorChunk = vendor;
            greedBellChunk = greed;
            relicAltarChunk = relic;
            bossApproachChunk = approach;
            bossArenaChunk = arena;
            recoveryChunk = recovery;
            eliteChunk = elite;
        }

        public void EditorSetLibrary(List<ChunkMetadataSO> library, List<ChunkMetadataSO> curated)
        {
            chunkLibrary = library != null ? new List<ChunkMetadataSO>(library) : new List<ChunkMetadataSO>();
            curatedFallbackSequence = curated != null
                ? new List<ChunkMetadataSO>(curated)
                : new List<ChunkMetadataSO>();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            levelNumber = Mathf.Max(1, levelNumber);
            zoneITargetXp = Mathf.Max(0, zoneITargetXp);
            zoneIICumulativeXp = Mathf.Max(zoneITargetXp, zoneIICumulativeXp);
            zoneIIIBossEntryXp = Mathf.Max(zoneIICumulativeXp, zoneIIIBossEntryXp);
            EnsureDefaultZones();
        }
#endif
    }
}
