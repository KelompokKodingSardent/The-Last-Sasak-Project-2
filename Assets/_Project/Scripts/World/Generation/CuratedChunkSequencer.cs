using System;
using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.World;
using UnityEngine;

namespace TheLastSasak.World.Generation
{
    /// <summary>
    /// §44.4 / T-128 — Curated Level 1 chunk sequence fallback.
    /// Uses the same Chunk Prefab Library as procedural generation so Production Day 28
    /// can ship a playable route without sacrificing the demo to unfinished procgen.
    /// Target length: 8–10 instantiated chunks (§23.1).
    /// </summary>
    [Serializable]
    public sealed class CuratedChunkSequencer
    {
        public const int TargetMinChunks = 8;
        public const int TargetMaxChunks = 10;

        [SerializeField] List<ChunkMetadataSO> explicitSequence = new List<ChunkMetadataSO>();
        [SerializeField] bool forceCuratedOnly;

        public IReadOnlyList<ChunkMetadataSO> ExplicitSequence => explicitSequence;
        public bool ForceCuratedOnly => forceCuratedOnly;

        public void SetForceCuratedOnly(bool value) => forceCuratedOnly = value;

        public void SetExplicitSequence(IEnumerable<ChunkMetadataSO> sequence)
        {
            explicitSequence = sequence != null
                ? new List<ChunkMetadataSO>(sequence)
                : new List<ChunkMetadataSO>();
        }

        public void ClearExplicitSequence()
        {
            explicitSequence = new List<ChunkMetadataSO>();
        }

        /// <summary>
        /// Resolves the curated sequence: explicit authoring first, else default 8–10 order
        /// composed from the shared library + special slots.
        /// </summary>
        public bool TryResolveSequence(
            IReadOnlyList<ChunkMetadataSO> chunkLibrary,
            ChunkMetadataSO forkBranchA,
            ChunkMetadataSO recoveryChunk,
            ChunkMetadataSO eliteChunk,
            ChunkMetadataSO relicAltarChunk,
            ChunkMetadataSO bossApproachChunk,
            ChunkMetadataSO bossArenaChunk,
            List<ChunkMetadataSO> results,
            out string failureReason)
        {
            if (results == null)
            {
                failureReason = "Results list is null.";
                return false;
            }

            results.Clear();

            if (explicitSequence != null && explicitSequence.Count > 0)
            {
                for (int i = 0; i < explicitSequence.Count; i++)
                {
                    ChunkMetadataSO chunk = explicitSequence[i];
                    if (chunk == null)
                    {
                        failureReason = $"Explicit curated entry {i} is null.";
                        return false;
                    }

                    if (!IsFromLibraryOrSpecial(chunk, chunkLibrary,
                            forkBranchA, recoveryChunk, eliteChunk, relicAltarChunk, bossApproachChunk, bossArenaChunk))
                    {
                        failureReason =
                            $"Curated entry '{chunk.ChunkID}' is not in the shared Chunk Prefab Library (§44.4).";
                        return false;
                    }

                    results.Add(chunk);
                }
            }
            else
            {
                BuildDefaultSequence(
                    chunkLibrary,
                    forkBranchA,
                    recoveryChunk,
                    eliteChunk,
                    relicAltarChunk,
                    bossApproachChunk,
                    bossArenaChunk,
                    results);
            }

            if (results.Count == 0)
            {
                failureReason = "Curated fallback sequence empty — assign CHK-VS_* library assets.";
                return false;
            }

            if (!ValidateSequence(results, out failureReason))
                return false;

            failureReason = string.Empty;
            return true;
        }

        public static bool ValidateSequence(IReadOnlyList<ChunkMetadataSO> sequence, out string failureReason)
        {
            failureReason = string.Empty;
            if (sequence == null || sequence.Count == 0)
            {
                failureReason = "Curated sequence is empty.";
                return false;
            }

            int min = Mathf.Min(TargetMinChunks, CombatTaxonomy.StoryLevelChunkInstanceMin);
            int max = Mathf.Max(TargetMaxChunks, CombatTaxonomy.StoryLevelChunkInstanceMax);

            if (sequence.Count < CombatTaxonomy.StoryLevelChunkInstanceMin)
            {
                failureReason =
                    $"Curated count {sequence.Count} below §23.1 minimum {CombatTaxonomy.StoryLevelChunkInstanceMin} (target {min}-{max}).";
                return false;
            }

            for (int i = 0; i < sequence.Count; i++)
            {
                if (sequence[i] == null)
                {
                    failureReason = $"Curated sequence null at index {i}.";
                    return false;
                }

                if (i > 0
                    && string.Equals(
                        sequence[i].AntiRepetitionKey,
                        sequence[i - 1].AntiRepetitionKey,
                        StringComparison.Ordinal))
                {
                    failureReason = $"§23.5 consecutive prefab repeat at curated index {i}: {sequence[i].AntiRepetitionKey}";
                    return false;
                }
            }

            // Soft clamp guidance — callers may trim to max.
            if (sequence.Count > CombatTaxonomy.StoryLevelChunkInstanceMax)
            {
                failureReason =
                    $"Curated count {sequence.Count} above §23.1 maximum {CombatTaxonomy.StoryLevelChunkInstanceMax}; generator will clamp.";
                // Not a hard fail — ChunkMapGenerator clamps.
            }

            failureReason = string.Empty;
            return sequence.Count >= CombatTaxonomy.StoryLevelChunkInstanceMin;
        }

        public static void BuildDefaultSequence(
            IReadOnlyList<ChunkMetadataSO> chunkLibrary,
            ChunkMetadataSO forkBranchA,
            ChunkMetadataSO recoveryChunk,
            ChunkMetadataSO eliteChunk,
            ChunkMetadataSO relicAltarChunk,
            ChunkMetadataSO bossApproachChunk,
            ChunkMetadataSO bossArenaChunk,
            List<ChunkMetadataSO> list)
        {
            if (list == null)
                return;

            list.Clear();

            void AddUnique(ChunkMetadataSO c)
            {
                if (c == null)
                    return;
                if (list.Count > 0
                    && list[list.Count - 1] != null
                    && string.Equals(list[list.Count - 1].AntiRepetitionKey, c.AntiRepetitionKey, StringComparison.Ordinal))
                    return;
                list.Add(c);
            }

            // Opening Zone I combat / exploration from shared library (same prefab pool as procgen).
            if (chunkLibrary != null)
            {
                for (int i = 0; i < chunkLibrary.Count && list.Count < 3; i++)
                {
                    ChunkMetadataSO c = chunkLibrary[i];
                    if (c == null || c.IsForkBranchNode)
                        continue;
                    if (c.EncounterTag == EncounterTag.BossApproach)
                        continue;
                    if (!c.AllowsZone(StoryZone.ZoneI_Arrival) && !c.AllowsZone(StoryZone.ZoneII_Escalation))
                        continue;
                    AddUnique(c);
                }
            }

            AddUnique(FindFirst(chunkLibrary, c => c != null && c.AllowsZone(StoryZone.ZoneII_Escalation) && !c.IsForkBranchNode));
            AddUnique(eliteChunk ?? FindFirst(chunkLibrary, c => c != null && c.EncounterTag == EncounterTag.Elite));
            AddUnique(forkBranchA ?? FindFirst(chunkLibrary, c => c != null && c.IsForkBranchNode));
            AddUnique(FindFirst(chunkLibrary, c =>
                c != null
                && c.AllowsZone(StoryZone.ZoneII_Escalation)
                && !c.IsForkBranchNode
                && (list.Count == 0 || c != list[list.Count - 1])));
            AddUnique(recoveryChunk ?? FindFirst(chunkLibrary, c => c != null && c.EncounterTag == EncounterTag.Recovery));
            AddUnique(relicAltarChunk ?? FindFirst(chunkLibrary, c =>
                c != null && (c.EncounterTag == EncounterTag.Treasure
                              || c.ChunkCategory == ChunkCategory.TreasureClearing)));
            AddUnique(bossApproachChunk ?? FindFirst(chunkLibrary, c => c != null && c.EncounterTag == EncounterTag.BossApproach));
            AddUnique(bossArenaChunk ?? FindFirst(chunkLibrary, c =>
                c != null && (c.ChunkCategory == ChunkCategory.BossApproach || c.EncounterTag == EncounterTag.BossApproach)));

            // Pad to minimum 8 using remaining library entries when possible.
            if (chunkLibrary != null)
            {
                for (int i = 0; i < chunkLibrary.Count && list.Count < TargetMinChunks; i++)
                {
                    ChunkMetadataSO c = chunkLibrary[i];
                    if (c == null || c.EncounterTag == EncounterTag.BossApproach)
                        continue;
                    bool already = false;
                    for (int j = 0; j < list.Count; j++)
                    {
                        if (list[j] == c)
                        {
                            already = true;
                            break;
                        }
                    }

                    if (!already)
                        AddUnique(c);
                }
            }

            // Ensure boss arena is last when present.
            if (bossArenaChunk != null)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (list[i] == bossArenaChunk)
                        list.RemoveAt(i);
                }

                list.Add(bossArenaChunk);
            }

            while (list.Count > TargetMaxChunks && list.Count > 1)
            {
                // Prefer trimming mid-route fillers; keep first and last.
                int removeAt = Mathf.Clamp(list.Count / 2, 1, list.Count - 2);
                list.RemoveAt(removeAt);
            }
        }

        public bool IsReady(IReadOnlyList<ChunkMetadataSO> chunkLibrary, out string detail)
        {
            var scratch = new List<ChunkMetadataSO>(TargetMaxChunks);
            bool ok = TryResolveSequence(
                chunkLibrary,
                null, null, null, null, null, null,
                scratch,
                out string failure);

            if (!ok)
            {
                // Retry with library-only default — specials may be null.
                BuildDefaultSequence(chunkLibrary, null, null, null, null, null, null, scratch);
                ok = ValidateSequence(scratch, out failure);
            }

            detail = ok
                ? $"Curated sequencer ready — {scratch.Count} chunks from shared library (§44.4)."
                : failure;
            return ok;
        }

        static bool IsFromLibraryOrSpecial(
            ChunkMetadataSO chunk,
            IReadOnlyList<ChunkMetadataSO> library,
            params ChunkMetadataSO[] specials)
        {
            if (chunk == null)
                return false;

            if (library != null)
            {
                for (int i = 0; i < library.Count; i++)
                {
                    if (library[i] == chunk)
                        return true;
                }
            }

            if (specials != null)
            {
                for (int i = 0; i < specials.Length; i++)
                {
                    if (specials[i] == chunk)
                        return true;
                }
            }

            return false;
        }

        static ChunkMetadataSO FindFirst(IReadOnlyList<ChunkMetadataSO> library, Predicate<ChunkMetadataSO> predicate)
        {
            if (library == null || predicate == null)
                return null;

            for (int i = 0; i < library.Count; i++)
            {
                if (predicate(library[i]))
                    return library[i];
            }

            return null;
        }
    }
}
