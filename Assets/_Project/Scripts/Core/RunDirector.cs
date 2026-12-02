using System;
using TheLastSasak.Data;
using TheLastSasak.World.Generation;
using UnityEngine;

namespace TheLastSasak.Core
{
    /// <summary>
    /// Owns RunSeed, GeneratorVersion, and begin/end run lifecycle (T-32 SplitExtract).
    /// T-82: all hierarchical sub-seeds derive through <see cref="SeedHierarchy"/> + <see cref="DeterministicRng"/>.
    /// Does not own global pause / menu state — that is <see cref="GameStateController"/>.
    /// Persist RunSeed + GeneratorVersion with save metadata (Re-make §22.1–22.2).
    /// </summary>
    public sealed class RunDirector : MonoBehaviour
    {
        public static RunDirector Instance { get; private set; }

        [Header("Seed")]
        [Tooltip("When > 0, forces this RunSeed on the next BeginRun. Cleared after consume unless PersistForcedSeed is set.")]
        [SerializeField] private int forcedRunSeed;
        [SerializeField] private bool persistForcedSeed;
        [SerializeField] private int generatorVersion = CombatTaxonomy.ChunkGeneratorVersion;

        public int RunSeed { get; private set; }
        public int GeneratorVersion => generatorVersion;
        public RunId CurrentRunId { get; private set; }
        public string ActiveRunSceneName { get; private set; }
        public bool IsRunActive => CurrentRunId.IsValid;

        /// <summary>§22.2 diagnostics — hash + RNG algorithm ids for save/debug overlays.</summary>
        public string SeedAlgorithmDiagnostics =>
            $"gen={GeneratorVersion} hash={SeedHierarchy.HashAlgorithmId}v{SeedHierarchy.HashAlgorithmVersion} " +
            $"rng={DeterministicRng.AlgorithmId}v{DeterministicRng.AlgorithmVersion} runSeed={RunSeed}";

        private int _runCounter;
        private bool _startedEventRaised;

        public event Action<RunId, int /*runSeed*/, int /*generatorVersion*/> OnRunLifecycleStarted;
        public event Action<RunId, RunEndReason> OnRunLifecycleEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>
        /// Starts a new run: allocates RunId, resolves RunSeed, resets run-scoped progression (§40.2).
        /// Scene load / GameState transitions remain with GameStateController.
        /// </summary>
        public void BeginRun(string runSceneName, bool raiseStartedImmediately = false)
        {
            if (string.IsNullOrWhiteSpace(runSceneName))
                runSceneName = "EndlessArena";

            EndRun(RunEndReason.Restarted);

            ActiveRunSceneName = runSceneName;
            _runCounter++;
            CurrentRunId = new RunId(_runCounter);
            RunSeed = ResolveRunSeed();
            _startedEventRaised = false;

            if (ExperienceSystem.Instance != null)
                ExperienceSystem.Instance.ResetRun();
            if (CurrencyWallet.Instance != null)
                CurrencyWallet.Instance.ResetRun();

            OnRunLifecycleStarted?.Invoke(CurrentRunId, RunSeed, GeneratorVersion);

            if (raiseStartedImmediately)
                NotifyRunSceneReady(runSceneName);
        }

        /// <summary>Raises <see cref="GameEvents.RaiseRunStarted"/> once the run scene is active.</summary>
        public void NotifyRunSceneReady(string sceneName)
        {
            if (!CurrentRunId.IsValid || _startedEventRaised)
                return;

            if (!string.IsNullOrWhiteSpace(sceneName))
                ActiveRunSceneName = sceneName;

            _startedEventRaised = true;
            GameEvents.RaiseRunStarted(CurrentRunId, ActiveRunSceneName);
        }

        public void EndRun(RunEndReason reason)
        {
            if (!CurrentRunId.IsValid)
                return;

            RunId ended = CurrentRunId;
            CurrentRunId = default;
            _startedEventRaised = false;

            OnRunLifecycleEnded?.Invoke(ended, reason);
            GameEvents.RaiseRunEnded(ended, reason);
        }

        public void SetForcedRunSeed(int seed, bool persist = false)
        {
            forcedRunSeed = seed;
            persistForcedSeed = persist;
        }

        public void SetGeneratorVersion(int version)
        {
            generatorVersion = Mathf.Max(1, version);
        }

        /// <summary>Deterministic child seed: Hash(RunSeed, salt). Stable across sessions.</summary>
        public int DeriveSubSeed(int salt) => SeedHierarchy.HashCombine(RunSeed, salt);

        public int DeriveBiomeSeed(int biomeId) => SeedHierarchy.DeriveBiomeSeed(RunSeed, biomeId);

        public int DeriveZoneSeed(int biomeSeed, int zoneIndex) =>
            SeedHierarchy.DeriveZoneSeed(biomeSeed, zoneIndex);

        public int DeriveZoneSeedFromBiomeId(int biomeId, int zoneIndex) =>
            SeedHierarchy.DeriveZoneSeed(DeriveBiomeSeed(biomeId), zoneIndex);

        public int DeriveChunkSeed(int zoneSeed, int chunkIndex) =>
            SeedHierarchy.DeriveChunkSeed(zoneSeed, chunkIndex);

        public int DeriveEncounterSeed(int chunkSeed, int encounterIndex) =>
            SeedHierarchy.DeriveEncounterSeed(chunkSeed, encounterIndex);

        public int DeriveLootSeed(int chunkSeed, int lootIndex) =>
            SeedHierarchy.DeriveLootSeed(chunkSeed, lootIndex);

        /// <summary>Full hierarchy snapshot for the active run (chunk pipeline / diagnostics).</summary>
        public SeedHierarchy.Snapshot BuildSeedSnapshot(
            int biomeId,
            int zoneIndex,
            int chunkIndex,
            int encounterIndex = 0,
            int lootIndex = 0)
        {
            return SeedHierarchy.Build(
                RunSeed,
                biomeId,
                zoneIndex,
                chunkIndex,
                encounterIndex,
                lootIndex,
                GeneratorVersion);
        }

        public DeterministicRng CreateRunRng() => SeedHierarchy.CreateRng(RunSeed);

        public DeterministicRng CreateChunkRng(int biomeId, int zoneIndex, int chunkIndex) =>
            SeedHierarchy.CreateChunkRng(RunSeed, biomeId, zoneIndex, chunkIndex);

        public DeterministicRng CreateEncounterRng(int chunkSeed, int encounterIndex) =>
            SeedHierarchy.CreateEncounterRng(chunkSeed, encounterIndex);

        public DeterministicRng CreateLootRng(int chunkSeed, int lootIndex) =>
            SeedHierarchy.CreateLootRng(chunkSeed, lootIndex);

        private int ResolveRunSeed()
        {
            if (forcedRunSeed > 0)
            {
                int seed = forcedRunSeed;
                if (!persistForcedSeed)
                    forcedRunSeed = 0;
                return DeterministicRng.SanitizeSeed(seed);
            }

            // Non-zero seed; combine time + run counter for uniqueness when not forced.
            unchecked
            {
                int mixed = Environment.TickCount ^ (_runCounter * 397) ^ Guid.NewGuid().GetHashCode();
                return DeterministicRng.SanitizeSeed(mixed);
            }
        }

        /// <summary>Integer mix independent of runtime GetHashCode instability (§22.2). Delegates to SeedHierarchy.</summary>
        public static int MixSeed(int a, int b) => SeedHierarchy.HashCombine(a, b);
    }
}
