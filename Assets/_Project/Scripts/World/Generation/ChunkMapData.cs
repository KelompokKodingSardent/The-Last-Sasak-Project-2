using System;
using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.World;
using UnityEngine;

namespace TheLastSasak.World.Generation
{
    /// <summary>Runtime plan entry for one instantiated chunk along the level route (T-83).</summary>
    [Serializable]
    public sealed class ChunkPlanEntry
    {
        public int SequenceIndex;
        public int ZoneLocalIndex;
        public StoryZone Zone;
        public ChunkMetadataSO Metadata;
        public int ChunkSeed;
        public int EncounterSeed;
        public int LootSeed;
        public bool IsForkBranch;
        public bool IsSelectedForkBranch;
        public bool IsBossArena;
        public Vector3 WorldPosition;
        public Quaternion WorldRotation = Quaternion.identity;

        public string ChunkId => Metadata != null ? Metadata.ChunkID : string.Empty;
        public string AntiRepetitionKey => Metadata != null ? Metadata.AntiRepetitionKey : string.Empty;
        public EncounterTag EncounterTag => Metadata != null ? Metadata.EncounterTag : EncounterTag.Combat;
    }

    /// <summary>Deterministic generated chunk route for one Story Level (§23.1–23.5).</summary>
    [Serializable]
    public sealed class GeneratedChunkMap
    {
        public int RunSeed;
        public int GeneratorVersion = CombatTaxonomy.ChunkGeneratorVersion;
        public int BiomeId = 1;
        public bool UsedCuratedFallback;
        public readonly List<ChunkPlanEntry> Route = new List<ChunkPlanEntry>(12);

        /// <summary>Unselected fork candidates kept for diagnostics only — never instantiated.</summary>
        public readonly List<ChunkPlanEntry> UnselectedForkBranches = new List<ChunkPlanEntry>(2);

        public int InstantiatedChunkCount => Route.Count;

        public ChunkPlanEntry GetEntry(int sequenceIndex)
        {
            for (int i = 0; i < Route.Count; i++)
            {
                if (Route[i] != null && Route[i].SequenceIndex == sequenceIndex)
                    return Route[i];
            }

            return null;
        }

        public bool TryGetPlayerSpawn(out Vector3 position, out Quaternion rotation)
        {
            if (Route.Count == 0 || Route[0] == null)
            {
                position = Vector3.zero;
                rotation = Quaternion.identity;
                return false;
            }

            ChunkPlanEntry first = Route[0];
            position = first.WorldPosition + Vector3.up * 0.1f;
            rotation = first.WorldRotation;
            return true;
        }
    }

    /// <summary>Live streamed chunk instance bound to a plan entry.</summary>
    public sealed class StreamedChunkInstance
    {
        public ChunkPlanEntry Plan;
        public GameObject Root;
        public bool EncounterActivated;
        public bool HazardsSpawned;
        public readonly List<GameObject> SpawnedEnemies = new List<GameObject>(16);
        public readonly List<GameObject> SpawnedHazards = new List<GameObject>(2);
        public readonly List<GameObject> SpawnedLoot = new List<GameObject>(8);
    }
}
