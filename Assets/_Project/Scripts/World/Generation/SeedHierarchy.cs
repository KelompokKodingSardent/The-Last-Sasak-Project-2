using System;
using TheLastSasak.Data;

namespace TheLastSasak.World.Generation
{
    /// <summary>
    /// Hierarchical sub-seed authority (Re-make §22.1–22.2 / §45.8 / T-82).
    /// <c>RunSeed → BiomeSeed → ZoneSeed → ChunkSeed → EncounterSeed / LootSeed</c>
    /// Encounter and Loot are sibling channels from ChunkSeed (distinct domain salts) so loot
    /// changes cannot alter chunk composition streams.
    /// </summary>
    public static class SeedHierarchy
    {
        public const string HashAlgorithmId = "Mix32-Murmurish";
        public const int HashAlgorithmVersion = 1;

        /// <summary>Domain salt for encounter channel (must never equal loot domain).</summary>
        public const int EncounterDomainSalt = unchecked((int)0xE11C011Eu);

        /// <summary>Domain salt for loot channel (sibling of encounter; isolated stream).</summary>
        public const int LootDomainSalt = unchecked((int)0x70070000);

        public readonly struct Snapshot
        {
            public readonly int RunSeed;
            public readonly int BiomeId;
            public readonly int BiomeSeed;
            public readonly int ZoneIndex;
            public readonly int ZoneSeed;
            public readonly int ChunkIndex;
            public readonly int ChunkSeed;
            public readonly int EncounterIndex;
            public readonly int EncounterSeed;
            public readonly int LootIndex;
            public readonly int LootSeed;
            public readonly int GeneratorVersion;

            public Snapshot(
                int runSeed,
                int biomeId,
                int biomeSeed,
                int zoneIndex,
                int zoneSeed,
                int chunkIndex,
                int chunkSeed,
                int encounterIndex,
                int encounterSeed,
                int lootIndex,
                int lootSeed,
                int generatorVersion)
            {
                RunSeed = runSeed;
                BiomeId = biomeId;
                BiomeSeed = biomeSeed;
                ZoneIndex = zoneIndex;
                ZoneSeed = zoneSeed;
                ChunkIndex = chunkIndex;
                ChunkSeed = chunkSeed;
                EncounterIndex = encounterIndex;
                EncounterSeed = encounterSeed;
                LootIndex = lootIndex;
                LootSeed = lootSeed;
                GeneratorVersion = generatorVersion;
            }
        }

        /// <summary>
        /// Integer mix independent of runtime GetHashCode (§22.2).
        /// Encoding: two 32-bit ints, ordered (a then b). Output: positive int in [1, int.MaxValue].
        /// </summary>
        public static int HashCombine(int a, int b)
        {
            unchecked
            {
                uint x = (uint)a;
                x ^= (uint)b + 0x9E3779B9u + (x << 6) + (x >> 2);
                x ^= x >> 16;
                x *= 0x7FEB352Du;
                x ^= x >> 15;
                x *= 0x846CA68Bu;
                x ^= x >> 16;
                int result = (int)(x & 0x7FFFFFFF);
                return result == 0 ? 1 : result;
            }
        }

        /// <summary>Hashes an ordered integer sequence into one seed (stable encoding).</summary>
        public static int HashOrdered(params int[] values)
        {
            if (values == null || values.Length == 0)
                return 1;

            int acc = DeterministicRng.SanitizeSeed(values[0]);
            for (int i = 1; i < values.Length; i++)
                acc = HashCombine(acc, values[i]);
            return acc;
        }

        /// <summary>§22.1 <c>BiomeSeed = Hash(RunSeed, BiomeID)</c>.</summary>
        public static int DeriveBiomeSeed(int runSeed, int biomeId) =>
            HashCombine(DeterministicRng.SanitizeSeed(runSeed), biomeId);

        /// <summary>§22.1 <c>ZoneSeed = Hash(BiomeSeed, ZoneIndex)</c>.</summary>
        public static int DeriveZoneSeed(int biomeSeed, int zoneIndex) =>
            HashCombine(DeterministicRng.SanitizeSeed(biomeSeed), zoneIndex);

        /// <summary>§22.1 <c>ChunkSeed = Hash(ZoneSeed, ChunkIndex)</c>.</summary>
        public static int DeriveChunkSeed(int zoneSeed, int chunkIndex) =>
            HashCombine(DeterministicRng.SanitizeSeed(zoneSeed), chunkIndex);

        /// <summary>
        /// §22.1 <c>EncounterSeed = Hash(ChunkSeed, EncounterIndex)</c> with encounter-domain encoding
        /// so index 0 does not alias the loot channel.
        /// </summary>
        public static int DeriveEncounterSeed(int chunkSeed, int encounterIndex) =>
            HashCombine(
                DeterministicRng.SanitizeSeed(chunkSeed),
                HashCombine(EncounterDomainSalt, encounterIndex));

        /// <summary>
        /// §22.1 <c>LootSeed = Hash(ChunkSeed, LootIndex)</c> with loot-domain encoding.
        /// Sibling of encounter — loot stream changes never alter chunk/encounter seeds.
        /// </summary>
        public static int DeriveLootSeed(int chunkSeed, int lootIndex) =>
            HashCombine(
                DeterministicRng.SanitizeSeed(chunkSeed),
                HashCombine(LootDomainSalt, lootIndex));

        public static Snapshot Build(
            int runSeed,
            int biomeId,
            int zoneIndex,
            int chunkIndex,
            int encounterIndex = 0,
            int lootIndex = 0,
            int generatorVersion = -1)
        {
            int version = generatorVersion > 0 ? generatorVersion : CombatTaxonomy.ChunkGeneratorVersion;
            int biomeSeed = DeriveBiomeSeed(runSeed, biomeId);
            int zoneSeed = DeriveZoneSeed(biomeSeed, zoneIndex);
            int chunkSeed = DeriveChunkSeed(zoneSeed, chunkIndex);
            int encounterSeed = DeriveEncounterSeed(chunkSeed, encounterIndex);
            int lootSeed = DeriveLootSeed(chunkSeed, lootIndex);

            return new Snapshot(
                DeterministicRng.SanitizeSeed(runSeed),
                biomeId,
                biomeSeed,
                zoneIndex,
                zoneSeed,
                chunkIndex,
                chunkSeed,
                encounterIndex,
                encounterSeed,
                lootIndex,
                lootSeed,
                version);
        }

        public static DeterministicRng CreateRng(int seed) => new DeterministicRng(seed);

        public static DeterministicRng CreateChunkRng(int runSeed, int biomeId, int zoneIndex, int chunkIndex) =>
            new DeterministicRng(Build(runSeed, biomeId, zoneIndex, chunkIndex).ChunkSeed);

        public static DeterministicRng CreateEncounterRng(int chunkSeed, int encounterIndex) =>
            new DeterministicRng(DeriveEncounterSeed(chunkSeed, encounterIndex));

        public static DeterministicRng CreateLootRng(int chunkSeed, int lootIndex) =>
            new DeterministicRng(DeriveLootSeed(chunkSeed, lootIndex));

        /// <summary>
        /// §45.8 reproducibility check: identical hierarchy inputs → identical sub-seeds.
        /// Loot index changes must not alter chunk / encounter seeds.
        /// </summary>
        public static bool VerifyReproducibility(out string report)
        {
            const int runSeed = 42;
            const int biomeId = 1;
            const int zoneIndex = 0;
            const int chunkIndex = 3;

            Snapshot a = Build(runSeed, biomeId, zoneIndex, chunkIndex, encounterIndex: 0, lootIndex: 0);
            Snapshot b = Build(runSeed, biomeId, zoneIndex, chunkIndex, encounterIndex: 0, lootIndex: 0);
            Snapshot lootChanged = Build(runSeed, biomeId, zoneIndex, chunkIndex, encounterIndex: 0, lootIndex: 99);
            Snapshot encounterChanged = Build(runSeed, biomeId, zoneIndex, chunkIndex, encounterIndex: 2, lootIndex: 0);

            bool same = a.BiomeSeed == b.BiomeSeed
                        && a.ZoneSeed == b.ZoneSeed
                        && a.ChunkSeed == b.ChunkSeed
                        && a.EncounterSeed == b.EncounterSeed
                        && a.LootSeed == b.LootSeed;

            bool lootIsolated = lootChanged.ChunkSeed == a.ChunkSeed
                                && lootChanged.EncounterSeed == a.EncounterSeed
                                && lootChanged.LootSeed != a.LootSeed;

            bool encounterIsolated = encounterChanged.ChunkSeed == a.ChunkSeed
                                     && encounterChanged.LootSeed == a.LootSeed
                                     && encounterChanged.EncounterSeed != a.EncounterSeed;

            DeterministicRng rngA = CreateRng(a.ChunkSeed);
            DeterministicRng rngB = CreateRng(b.ChunkSeed);
            bool rngMatch = true;
            for (int i = 0; i < 32; i++)
            {
                if (rngA.Next() != rngB.Next())
                {
                    rngMatch = false;
                    break;
                }
            }

            bool pass = same && lootIsolated && encounterIsolated && rngMatch;
            report =
                $"SeedHierarchy §45.8 {(pass ? "PASS" : "FAIL")} | " +
                $"algo={HashAlgorithmId}v{HashAlgorithmVersion} rng={DeterministicRng.AlgorithmId}v{DeterministicRng.AlgorithmVersion} | " +
                $"same={same} lootIsolated={lootIsolated} encounterIsolated={encounterIsolated} rngMatch={rngMatch} | " +
                $"chunk={a.ChunkSeed} encounter={a.EncounterSeed} loot={a.LootSeed}";
            return pass;
        }
    }
}
