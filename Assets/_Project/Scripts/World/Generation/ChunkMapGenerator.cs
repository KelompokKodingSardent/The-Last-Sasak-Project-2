using System;
using System.Collections.Generic;
using TheLastSasak.Core;
using TheLastSasak.Data;
using TheLastSasak.World;
using UnityEngine;

namespace TheLastSasak.World.Generation
{
    /// <summary>
    /// Story-level chunk composition authority (Re-make §23.1–23.5 / §44.4 / T-83).
    /// ReplaceBridge target for room-graph generation — produces a deterministic
    /// 8–10 chunk route with three-zone structure, single-branch fork, and anti-repetition.
    /// Unselected fork branches are recorded but never counted as instantiated chunks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChunkMapGenerator : MonoBehaviour
    {
        public const float DefaultChunkSpacingMeters = 24f;

        [Header("Library (§23.1)")]
        [SerializeField] List<ChunkMetadataSO> chunkLibrary = new List<ChunkMetadataSO>();
        [SerializeField] ChunkMetadataSO bossArenaChunk;
        [SerializeField] ChunkMetadataSO bossApproachChunk;
        [SerializeField] ChunkMetadataSO relicAltarChunk;
        [SerializeField] ChunkMetadataSO recoveryChunk;
        [SerializeField] ChunkMetadataSO eliteChunk;
        [SerializeField] ChunkMetadataSO forkBranchA;
        [SerializeField] ChunkMetadataSO forkBranchB;

        [Header("Layout")]
        [SerializeField] int biomeId = 1;
        [SerializeField] float chunkSpacingMeters = DefaultChunkSpacingMeters;
        [SerializeField] Vector3 routeOrigin = Vector3.zero;
        [SerializeField] Vector3 routeDirection = Vector3.forward;

        [Header("§44.4 Curated Fallback (T-128)")]
        [SerializeField] bool preferProcedural = true;
        [SerializeField] CuratedChunkSequencer curatedSequencer = new CuratedChunkSequencer();
        [SerializeField] List<ChunkMetadataSO> curatedFallbackSequence = new List<ChunkMetadataSO>();
        [SerializeField] int maxProceduralAttempts = 8;

        public IReadOnlyList<ChunkMetadataSO> ChunkLibrary => chunkLibrary;
        public CuratedChunkSequencer CuratedSequencer => curatedSequencer;
        public GeneratedChunkMap LastMap { get; private set; }
        public bool LastUsedCuratedFallback { get; private set; }

        public void SetLibrary(IEnumerable<ChunkMetadataSO> library)
        {
            chunkLibrary = library != null
                ? new List<ChunkMetadataSO>(library)
                : new List<ChunkMetadataSO>();
        }

        public void SetCuratedFallback(IEnumerable<ChunkMetadataSO> sequence)
        {
            curatedFallbackSequence = sequence != null
                ? new List<ChunkMetadataSO>(sequence)
                : new List<ChunkMetadataSO>();
            if (curatedSequencer == null)
                curatedSequencer = new CuratedChunkSequencer();
            curatedSequencer.SetExplicitSequence(curatedFallbackSequence);
        }

        /// <summary>§44.4 — force curated-only route (Production Day 28 fallback).</summary>
        public void SetPreferProcedural(bool value) => preferProcedural = value;

        public void ForceCuratedFallbackOnly(bool enabled)
        {
            preferProcedural = !enabled;
            if (curatedSequencer == null)
                curatedSequencer = new CuratedChunkSequencer();
            curatedSequencer.SetForceCuratedOnly(enabled);
        }

        public bool IsCuratedFallbackReady(out string detail)
        {
            EnsureCuratedSequencerSynced();
            return curatedSequencer.IsReady(chunkLibrary, out detail);
        }

        /// <summary>Applies Level 1 three-zone wiring from <see cref="LevelConfigSO"/> (T-84).</summary>
        public void ApplyFromLevelConfig(LevelConfigSO level)
        {
            if (level == null)
                return;

            biomeId = level.BiomeId;
            SetLibrary(level.ChunkLibrary);
            SetCuratedFallback(level.CuratedFallbackSequence);
            forkBranchA = level.ForkBranchA;
            forkBranchB = level.ForkBranchB;
            relicAltarChunk = level.RelicAltarChunk;
            bossApproachChunk = level.BossApproachChunk;
            bossArenaChunk = level.BossArenaChunk;
            recoveryChunk = level.RecoveryChunk;
            eliteChunk = level.EliteChunk;
            preferProcedural = true;
        }

        /// <summary>Builds a level map from <see cref="RunDirector"/> seeds (or forced seed).</summary>
        public bool TryGenerate(out GeneratedChunkMap map, out string failureReason)
        {
            int runSeed = 1;
            int generatorVersion = CombatTaxonomy.ChunkGeneratorVersion;
            if (RunDirector.Instance != null)
            {
                if (RunDirector.Instance.RunSeed != 0)
                    runSeed = RunDirector.Instance.RunSeed;
                generatorVersion = RunDirector.Instance.GeneratorVersion;
            }

            return TryGenerate(runSeed, generatorVersion, out map, out failureReason);
        }

        public bool TryGenerate(
            int runSeed,
            int generatorVersion,
            out GeneratedChunkMap map,
            out string failureReason)
        {
            map = null;
            failureReason = string.Empty;
            LastUsedCuratedFallback = false;

            if (!HasUsableLibrary(out failureReason))
                return false;

            runSeed = DeterministicRng.SanitizeSeed(runSeed);
            generatorVersion = Mathf.Max(1, generatorVersion);

            EnsureCuratedSequencerSynced();
            bool allowProcedural = preferProcedural && (curatedSequencer == null || !curatedSequencer.ForceCuratedOnly);

            if (allowProcedural)
            {
                int attempts = Mathf.Max(1, maxProceduralAttempts);
                for (int attempt = 0; attempt < attempts; attempt++)
                {
                    int attemptSeed = attempt == 0
                        ? runSeed
                        : SeedHierarchy.HashCombine(runSeed, attempt * 7919);

                    if (TryGenerateProcedural(attemptSeed, generatorVersion, out map, out failureReason))
                    {
                        LastMap = map;
                        return true;
                    }
                }
            }

            if (TryGenerateCuratedFallback(runSeed, generatorVersion, out map, out failureReason))
            {
                LastUsedCuratedFallback = true;
                LastMap = map;
                return true;
            }

            failureReason = string.IsNullOrEmpty(failureReason)
                ? "ChunkMapGenerator failed procedural and curated fallback."
                : failureReason;
            return false;
        }

        bool TryGenerateProcedural(
            int runSeed,
            int generatorVersion,
            out GeneratedChunkMap map,
            out string failureReason)
        {
            map = new GeneratedChunkMap
            {
                RunSeed = runSeed,
                GeneratorVersion = generatorVersion,
                BiomeId = biomeId,
                UsedCuratedFallback = false
            };

            DeterministicRng zoneRng = SeedHierarchy.CreateRng(
                SeedHierarchy.DeriveZoneSeed(SeedHierarchy.DeriveBiomeSeed(runSeed, biomeId), 0));

            int zoneICount = zoneRng.Next(CombatTaxonomy.ZoneIChunkMin, CombatTaxonomy.ZoneIChunkMax + 1);
            int zoneIICount = zoneRng.Next(CombatTaxonomy.ZoneIIChunkMin, CombatTaxonomy.ZoneIIChunkMax + 1);
            // Zone III: 2 regular + Relic + BossApproach + BossArena (Relic/BossApproach may share slots with regulars)
            int zoneIIIRegular = CombatTaxonomy.ZoneIIIRegularChunkCount;

            var selected = new List<ChunkMetadataSO>(12);
            var historyKeys = new List<string>(12);
            var unselectedForks = new List<ChunkMetadataSO>(2);

            if (!AppendZoneChunks(
                    selected,
                    historyKeys,
                    unselectedForks,
                    StoryZone.ZoneI_Arrival,
                    zoneICount,
                    runSeed,
                    requireFork: false,
                    out failureReason))
                return false;

            if (!AppendZoneChunks(
                    selected,
                    historyKeys,
                    unselectedForks,
                    StoryZone.ZoneII_Escalation,
                    zoneIICount,
                    runSeed,
                    requireFork: true,
                    out failureReason))
                return false;

            // Zone III climax: regulars → Relic Altar → Boss Approach → Boss Arena
            if (!AppendZoneChunks(
                    selected,
                    historyKeys,
                    unselectedForks,
                    StoryZone.ZoneIII_Climax,
                    zoneIIIRegular,
                    runSeed,
                    requireFork: false,
                    out failureReason))
                return false;

            if (!TryAppendSpecial(
                    selected,
                    historyKeys,
                    ResolveSpecial(relicAltarChunk, EncounterTag.Recovery, StoryZone.ZoneIII_Climax),
                    StoryZone.ZoneIII_Climax,
                    out failureReason))
                return false;

            if (!TryAppendSpecial(
                    selected,
                    historyKeys,
                    ResolveSpecial(bossApproachChunk, EncounterTag.BossApproach, StoryZone.ZoneIII_Climax),
                    StoryZone.ZoneIII_Climax,
                    out failureReason))
                return false;

            ChunkMetadataSO arena = bossArenaChunk != null
                ? bossArenaChunk
                : FindFirst(c => c != null && c.ChunkCategory == ChunkCategory.BossApproach);
            // Prefer explicit arena; fallback: any BossApproach-tagged library entry as arena stand-in.
            if (arena == null)
                arena = FindFirst(c => c != null && c.EncounterTag == EncounterTag.BossApproach);
            if (arena == null)
            {
                failureReason = "Boss Arena chunk metadata missing from library.";
                return false;
            }

            if (!TryAppendSpecial(selected, historyKeys, arena, StoryZone.ZoneIII_Climax, out failureReason))
                return false;

            if (selected.Count < CombatTaxonomy.StoryLevelChunkInstanceMin
                || selected.Count > CombatTaxonomy.StoryLevelChunkInstanceMax)
            {
                failureReason =
                    $"Instantiated chunk count {selected.Count} outside §23.1 range " +
                    $"{CombatTaxonomy.StoryLevelChunkInstanceMin}-{CombatTaxonomy.StoryLevelChunkInstanceMax}.";
                return false;
            }

            BuildRouteEntries(map, selected, unselectedForks, runSeed);
            AssignWorldTransforms(map);
            failureReason = string.Empty;
            return true;
        }

        bool TryGenerateCuratedFallback(
            int runSeed,
            int generatorVersion,
            out GeneratedChunkMap map,
            out string failureReason)
        {
            map = new GeneratedChunkMap
            {
                RunSeed = runSeed,
                GeneratorVersion = generatorVersion,
                BiomeId = biomeId,
                UsedCuratedFallback = true
            };

            EnsureCuratedSequencerSynced();
            var sequence = new List<ChunkMetadataSO>(CuratedChunkSequencer.TargetMaxChunks);
            if (!curatedSequencer.TryResolveSequence(
                    chunkLibrary,
                    forkBranchA,
                    recoveryChunk,
                    eliteChunk,
                    relicAltarChunk,
                    bossApproachChunk,
                    bossArenaChunk,
                    sequence,
                    out failureReason))
                return false;

            var selected = new List<ChunkMetadataSO>(sequence.Count);
            var historyKeys = new List<string>(sequence.Count);
            for (int i = 0; i < sequence.Count; i++)
            {
                ChunkMetadataSO chunk = sequence[i];
                if (!PassesAntiRepetition(historyKeys, chunk, out failureReason))
                    return false;

                selected.Add(chunk);
                historyKeys.Add(chunk.AntiRepetitionKey);
            }

            if (selected.Count < CombatTaxonomy.StoryLevelChunkInstanceMin)
            {
                failureReason =
                    $"Curated fallback count {selected.Count} below §23.1 minimum " +
                    $"{CombatTaxonomy.StoryLevelChunkInstanceMin}.";
                return false;
            }

            // Clamp to max 10 — unselected forks already excluded from curated lists.
            while (selected.Count > CombatTaxonomy.StoryLevelChunkInstanceMax)
                selected.RemoveAt(selected.Count - 2); // keep boss arena at end when possible

            BuildRouteEntries(map, selected, null, runSeed);
            AssignWorldTransforms(map);
            failureReason = string.Empty;
            return true;
        }

        void EnsureCuratedSequencerSynced()
        {
            if (curatedSequencer == null)
                curatedSequencer = new CuratedChunkSequencer();

            if (curatedFallbackSequence != null && curatedFallbackSequence.Count > 0)
                curatedSequencer.SetExplicitSequence(curatedFallbackSequence);
        }

        bool AppendZoneChunks(
            List<ChunkMetadataSO> selected,
            List<string> historyKeys,
            List<ChunkMetadataSO> unselectedForks,
            StoryZone zone,
            int count,
            int runSeed,
            bool requireFork,
            out string failureReason)
        {
            failureReason = string.Empty;
            bool forkPlaced = false;
            int zoneSeed = SeedHierarchy.DeriveZoneSeed(
                SeedHierarchy.DeriveBiomeSeed(runSeed, biomeId),
                (int)zone);
            DeterministicRng rng = SeedHierarchy.CreateRng(zoneSeed);

            for (int i = 0; i < count; i++)
            {
                bool placeFork = requireFork && !forkPlaced && i == Mathf.Max(0, count / 2);
                ChunkMetadataSO pick;

                if (placeFork)
                {
                    if (!TryPickForkBranch(rng, out pick, out ChunkMetadataSO unselected, out failureReason))
                        return false;

                    if (unselected != null && unselectedForks != null)
                        unselectedForks.Add(unselected);

                    forkPlaced = true;
                }
                else
                {
                    if (!TryPickChunk(rng, zone, selected, historyKeys, preferCombat: zone != StoryZone.ZoneIII_Climax, out pick, out failureReason))
                        return false;
                }

                // Zone II: inject Elite or Recovery pacing once when available.
                if (zone == StoryZone.ZoneII_Escalation && i == 0 && eliteChunk != null && rng.NextDouble() < 0.5)
                    pick = eliteChunk;
                else if (zone == StoryZone.ZoneI_Arrival && i == count - 1 && recoveryChunk != null && rng.NextDouble() < 0.35)
                    pick = recoveryChunk;

                if (!PassesAntiRepetition(historyKeys, pick, out failureReason))
                    return false;
                if (selected.Count > 0 && !selected[selected.Count - 1].IsSocketCompatibleWith(pick)
                    && selected[selected.Count - 1].RequiresCompatibleFloorGeometry)
                {
                    // Soft retry with another candidate once.
                    if (!TryPickChunk(rng, zone, selected, historyKeys, preferCombat: true, out ChunkMetadataSO retry, out _)
                        || !PassesAntiRepetition(historyKeys, retry, out failureReason))
                    {
                        failureReason =
                            $"Socket incompatible between '{selected[selected.Count - 1].ChunkID}' and '{pick.ChunkID}'.";
                        return false;
                    }

                    pick = retry;
                }

                selected.Add(pick);
                historyKeys.Add(pick.AntiRepetitionKey);
            }

            if (requireFork && !forkPlaced)
            {
                failureReason = "Zone II required a Single-Branch Fork but none was placed.";
                return false;
            }

            return true;
        }

        bool TryPickForkBranch(
            DeterministicRng rng,
            out ChunkMetadataSO selected,
            out ChunkMetadataSO unselected,
            out string failureReason)
        {
            selected = null;
            unselected = null;
            failureReason = string.Empty;

            ChunkMetadataSO a = forkBranchA != null ? forkBranchA : FindFirst(c => c != null && c.IsForkBranchNode);
            ChunkMetadataSO b = forkBranchB != null
                ? forkBranchB
                : FindFirst(c => c != null && c.IsForkBranchNode && c != a);

            if (a == null)
            {
                // Synthesize fork from any Zone II combat chunk.
                a = FindFirst(c => c != null && c.AllowsZone(StoryZone.ZoneII_Escalation));
            }

            if (a == null)
            {
                failureReason = "No fork branch chunk available in library.";
                return false;
            }

            if (b == null || b == a)
            {
                selected = a;
                unselected = null;
                return true;
            }

            bool chooseA = rng.NextDouble() < 0.5;
            selected = chooseA ? a : b;
            unselected = chooseA ? b : a;
            return true;
        }

        bool TryPickChunk(
            DeterministicRng rng,
            StoryZone zone,
            List<ChunkMetadataSO> selected,
            List<string> historyKeys,
            bool preferCombat,
            out ChunkMetadataSO pick,
            out string failureReason)
        {
            pick = null;
            failureReason = string.Empty;

            var candidates = new List<ChunkMetadataSO>(chunkLibrary.Count);
            for (int i = 0; i < chunkLibrary.Count; i++)
            {
                ChunkMetadataSO c = chunkLibrary[i];
                if (c == null || !c.AllowsZone(zone))
                    continue;
                if (c.EncounterTag == EncounterTag.BossApproach && zone != StoryZone.ZoneIII_Climax)
                    continue;
                if (!PassesAntiRepetition(historyKeys, c, out _))
                    continue;
                if (selected.Count > 0
                    && selected[selected.Count - 1].RequiresCompatibleFloorGeometry
                    && !selected[selected.Count - 1].IsSocketCompatibleWith(c))
                    continue;

                candidates.Add(c);
            }

            if (candidates.Count == 0)
            {
                // Relax socket filter once.
                for (int i = 0; i < chunkLibrary.Count; i++)
                {
                    ChunkMetadataSO c = chunkLibrary[i];
                    if (c == null || !c.AllowsZone(zone))
                        continue;
                    if (!PassesAntiRepetition(historyKeys, c, out _))
                        continue;
                    candidates.Add(c);
                }
            }

            if (candidates.Count == 0)
            {
                failureReason = $"No valid chunk candidates for {zone}.";
                return false;
            }

            if (preferCombat)
            {
                var combat = new List<ChunkMetadataSO>();
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (CombatTaxonomy.IsCombatEncounter(candidates[i].EncounterTag)
                        || candidates[i].EncounterTag == EncounterTag.Exploration)
                        combat.Add(candidates[i]);
                }

                if (combat.Count > 0)
                    candidates = combat;
            }

            pick = candidates[rng.Next(0, candidates.Count)];
            return true;
        }

        bool TryAppendSpecial(
            List<ChunkMetadataSO> selected,
            List<string> historyKeys,
            ChunkMetadataSO special,
            StoryZone zone,
            out string failureReason)
        {
            failureReason = string.Empty;
            if (special == null)
            {
                failureReason = $"Missing special chunk for {zone}.";
                return false;
            }

            if (!PassesAntiRepetition(historyKeys, special, out failureReason))
            {
                // Allow boss arena / approach to bypass consecutive-repeat if library is tiny.
                if (special.EncounterTag != EncounterTag.BossApproach
                    && special.ChunkCategory != ChunkCategory.BossApproach)
                    return false;
                failureReason = string.Empty;
            }

            selected.Add(special);
            historyKeys.Add(special.AntiRepetitionKey);
            return true;
        }

        static bool PassesAntiRepetition(
            List<string> historyKeys,
            ChunkMetadataSO candidate,
            out string failureReason)
        {
            failureReason = string.Empty;
            if (candidate == null)
            {
                failureReason = "Null chunk candidate.";
                return false;
            }

            if (historyKeys.Count > 0
                && string.Equals(historyKeys[historyKeys.Count - 1], candidate.AntiRepetitionKey, StringComparison.Ordinal))
            {
                failureReason = $"§23.5 consecutive prefab repeat: {candidate.AntiRepetitionKey}";
                return false;
            }

            // Consecutive forks.
            if (historyKeys.Count > 0 && candidate.IsForkBranchNode)
            {
                // Previous fork detection via metadata lookup is approximate; key check below handles curated.
            }

            if (historyKeys.Count >= 3)
            {
                string a = historyKeys[historyKeys.Count - 3];
                string b = historyKeys[historyKeys.Count - 2];
                string c = historyKeys[historyKeys.Count - 1];
                // Proposed triplet ending with (b,c,candidate) repeating (a,b,c) is checked when length allows
                // full previous triplet equality against next — here we reject when appending candidate
                // would recreate the exact trailing three keys as the previous three.
                if (historyKeys.Count >= 5)
                {
                    string p0 = historyKeys[historyKeys.Count - 5];
                    string p1 = historyKeys[historyKeys.Count - 4];
                    string p2 = historyKeys[historyKeys.Count - 3];
                    if (ChunkMetadataSO.ViolatesIdenticalThreeChunkSequence(
                            p0, p1, p2,
                            historyKeys[historyKeys.Count - 2],
                            historyKeys[historyKeys.Count - 1],
                            candidate.AntiRepetitionKey))
                    {
                        failureReason = "§23.5 identical three-chunk sequence repeat.";
                        return false;
                    }
                }

                // Also reject immediate ABA when a==candidate and b is middle — not required by spec.
                _ = a;
                _ = b;
                _ = c;
            }

            return true;
        }

        void BuildRouteEntries(
            GeneratedChunkMap map,
            List<ChunkMetadataSO> selected,
            List<ChunkMetadataSO> unselectedForks,
            int runSeed)
        {
            map.Route.Clear();
            map.UnselectedForkBranches.Clear();

            int zoneI = 0;
            int zoneII = 0;
            int zoneIII = 0;

            for (int i = 0; i < selected.Count; i++)
            {
                ChunkMetadataSO meta = selected[i];
                StoryZone zone = ResolveZoneForIndex(i, selected.Count, meta);
                int zoneLocal;
                switch (zone)
                {
                    case StoryZone.ZoneI_Arrival:
                        zoneLocal = zoneI++;
                        break;
                    case StoryZone.ZoneII_Escalation:
                        zoneLocal = zoneII++;
                        break;
                    default:
                        zoneLocal = zoneIII++;
                        break;
                }

                SeedHierarchy.Snapshot snap = SeedHierarchy.Build(
                    runSeed,
                    biomeId,
                    (int)zone,
                    i,
                    encounterIndex: 0,
                    lootIndex: 0,
                    generatorVersion: map.GeneratorVersion);

                map.Route.Add(new ChunkPlanEntry
                {
                    SequenceIndex = i,
                    ZoneLocalIndex = zoneLocal,
                    Zone = zone,
                    Metadata = meta,
                    ChunkSeed = snap.ChunkSeed,
                    EncounterSeed = snap.EncounterSeed,
                    LootSeed = snap.LootSeed,
                    IsForkBranch = meta != null && meta.IsForkBranchNode,
                    IsSelectedForkBranch = meta != null && meta.IsForkBranchNode,
                    IsBossArena = i == selected.Count - 1
                });
            }

            if (unselectedForks != null)
            {
                for (int i = 0; i < unselectedForks.Count; i++)
                {
                    ChunkMetadataSO other = unselectedForks[i];
                    if (other == null)
                        continue;

                    map.UnselectedForkBranches.Add(new ChunkPlanEntry
                    {
                        SequenceIndex = -1,
                        Zone = StoryZone.ZoneII_Escalation,
                        Metadata = other,
                        IsForkBranch = true,
                        IsSelectedForkBranch = false,
                        ChunkSeed = SeedHierarchy.DeriveChunkSeed(
                            SeedHierarchy.DeriveZoneSeed(
                                SeedHierarchy.DeriveBiomeSeed(runSeed, biomeId),
                                (int)StoryZone.ZoneII_Escalation),
                            1000 + i)
                    });
                }
            }
        }

        void AssignWorldTransforms(GeneratedChunkMap map)
        {
            Vector3 dir = routeDirection.sqrMagnitude > 0.0001f ? routeDirection.normalized : Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            float spacing = Mathf.Max(4f, chunkSpacingMeters);

            for (int i = 0; i < map.Route.Count; i++)
            {
                ChunkPlanEntry entry = map.Route[i];
                entry.WorldPosition = routeOrigin + dir * (spacing * i);
                entry.WorldRotation = rot;
                if (entry.Metadata != null)
                    entry.WorldPosition.y = entry.Metadata.GroundHeight;
            }
        }

        static StoryZone ResolveZoneForIndex(int index, int total, ChunkMetadataSO meta)
        {
            if (meta != null)
            {
                if (meta.AllowsZone(StoryZone.ZoneIII_Climax)
                    && (meta.EncounterTag == EncounterTag.BossApproach
                        || meta.EncounterTag == EncounterTag.Recovery
                        || index >= total - 3))
                    return StoryZone.ZoneIII_Climax;
                if (meta.AllowsZone(StoryZone.ZoneI_Arrival) && index < 3)
                    return StoryZone.ZoneI_Arrival;
                if (meta.AllowsZone(StoryZone.ZoneII_Escalation))
                    return StoryZone.ZoneII_Escalation;
            }

            if (index < 3)
                return StoryZone.ZoneI_Arrival;
            if (index < total - 3)
                return StoryZone.ZoneII_Escalation;
            return StoryZone.ZoneIII_Climax;
        }

        ChunkMetadataSO ResolveSpecial(ChunkMetadataSO preferred, EncounterTag tag, StoryZone zone)
        {
            if (preferred != null)
                return preferred;
            return FindFirst(c => c != null && c.EncounterTag == tag && c.AllowsZone(zone))
                   ?? FindFirst(c => c != null && c.EncounterTag == tag);
        }

        ChunkMetadataSO FindFirst(Predicate<ChunkMetadataSO> predicate)
        {
            if (chunkLibrary == null || predicate == null)
                return null;
            for (int i = 0; i < chunkLibrary.Count; i++)
            {
                if (predicate(chunkLibrary[i]))
                    return chunkLibrary[i];
            }

            return null;
        }

        bool HasUsableLibrary(out string failureReason)
        {
            failureReason = string.Empty;
            if (chunkLibrary == null || chunkLibrary.Count == 0)
            {
                failureReason = "Chunk library is empty. Assign CHK-VS_* ChunkMetadataSO assets.";
                return false;
            }

            int valid = 0;
            for (int i = 0; i < chunkLibrary.Count; i++)
            {
                if (chunkLibrary[i] != null)
                    valid++;
            }

            if (valid == 0)
            {
                failureReason = "Chunk library contains only null entries.";
                return false;
            }

            return true;
        }
    }
}
