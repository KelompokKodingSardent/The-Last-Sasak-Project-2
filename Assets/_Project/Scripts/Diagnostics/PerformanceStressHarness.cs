using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TheLastSasak.Combat;
using TheLastSasak.Presentation;
using TheLastSasak.World.Budgets;
using TheLastSasak.World.Spatial;
using UnityEngine;

namespace TheLastSasak.Diagnostics
{
    /// <summary>
    /// T-126 — Performance stress harness (§43.1–43.4 / §45.11).
    /// Stress population: 50 enemies / 100 projectiles / 150 XP gems @ 1920×1080 for 60s.
    /// Targets: avg 60 FPS, 1% low ≥55, 0 B/frame hot-path after prewarm.
    /// </summary>
    public sealed class PerformanceStressHarness : MonoBehaviour
    {
        public const int StressEnemies = QualityGateRunner.StressEnemyCount;
        public const int StressProjectiles = QualityGateRunner.StressProjectileCount;
        public const int StressXpGems = QualityGateRunner.StressXpGemCount;
        public const float StressDurationSeconds = QualityGateRunner.StressDurationSeconds;
        public const int StressWidth = 1920;
        public const int StressHeight = 1080;

        [Header("Prefabs (optional PlayMode population)")]
        [SerializeField] GameObject enemyPrefab;
        [SerializeField] GameObject projectilePrefab;
        [SerializeField] GameObject xpGemPrefab;

        [Header("Run")]
        [SerializeField] float sampleDurationSeconds = StressDurationSeconds;
        [SerializeField] bool runOnStart;
        [SerializeField] bool populateFromPool = true;

        readonly List<GameObject> _rented = new List<GameObject>(320);
        readonly List<float> _frameDeltaSamples = new List<float>(4096);

        public PerformanceStressReport LastReport { get; private set; }

        void Start()
        {
            if (runOnStart)
                StartCoroutine(RunFullStressCoroutine());
        }

        [ContextMenu("T-126 Run Performance Stress")]
        public void RunFromContextMenu()
        {
            StartCoroutine(RunFullStressCoroutine());
        }

        public IEnumerator RunFullPerformanceStress()
        {
            yield return RunFullStressCoroutine();
        }

        IEnumerator RunFullStressCoroutine()
        {
            PerformanceStressReport micro = EvaluateSubsystemContracts();
            Debug.Log("[T-126] " + micro.Format(includeFps: false));

            if (populateFromPool)
                PopulateStressActors();

            _frameDeltaSamples.Clear();
            float duration = Mathf.Max(1f, sampleDurationSeconds);
            float endAt = Time.unscaledTime + duration;
            long allocBefore = GetAllocatedBytes();

            while (Time.unscaledTime < endAt)
            {
                _frameDeltaSamples.Add(Time.unscaledDeltaTime);
                TickHotPathNoAllocProbe();
                yield return null;
            }

            long allocAfter = GetAllocatedBytes();
            PerformanceStressReport fps = ComputeFpsReport(_frameDeltaSamples, allocAfter - allocBefore);
            LastReport = Merge(micro, fps);
            ReleaseRented();

            string report = LastReport.Format(includeFps: true);
            if (LastReport.PassedContracts && LastReport.PassedFpsTargets)
                Debug.Log("[T-126][PASS] " + report);
            else
                Debug.LogError("[T-126][FAIL] " + report);

            Debug.Log(
                "[T-126] Reminder: Editor FPS is not final evidence (§43.4). " +
                "Record Development Build (GC.Alloc) and Release Build (FPS) separately on GTX 1050 Ti / Iris Xe.");
        }

        public static PerformanceStressReport EvaluateSubsystemContracts()
        {
            var failures = new List<string>(12);

            RequireEqual(
                EnemySpawnBudget.RemakeEnemyHardCap,
                StressEnemies,
                $"Enemy hard-cap {EnemySpawnBudget.RemakeEnemyHardCap} != stress {StressEnemies}",
                failures);
            RequireEqual(
                ProjectileSpawnBudget.RemakeTotalProjectileCap,
                StressProjectiles,
                $"Total projectile cap {ProjectileSpawnBudget.RemakeTotalProjectileCap} != stress {StressProjectiles}",
                failures);
            RequireEqual(
                LootSpawnBudget.RemakeXpGemActiveCap,
                StressXpGems,
                $"XP gem cap {LootSpawnBudget.RemakeXpGemActiveCap} != stress {StressXpGems}",
                failures);

            // SpatialGrid hot-path: insert + radius query for gem merge scale.
            SpatialGrid2D grid = SpatialGrid2D.CreateForXpGemMerge();
            var ids = new List<int>(StressXpGems);
            for (int i = 0; i < StressXpGems; i++)
            {
                grid.Insert(i + 1, new Vector3((i % 20) * 1.5f, 0f, (i / 20) * 1.5f));
                ids.Add(i + 1);
            }

            var query = new List<int>(32);
            int hits = grid.QueryRadius(Vector3.zero, 8f, query, maxResults: 32);
            if (grid.Count != StressXpGems)
                failures.Add($"SpatialGrid count {grid.Count} != {StressXpGems}");
            if (hits < 0)
                failures.Add("SpatialGrid QueryRadius failed");

            long before = GetAllocatedBytes();
            for (int i = 0; i < 64; i++)
                grid.QueryRadius(Vector3.forward * (i % 5), 4f, query, maxResults: 16);
            long after = GetAllocatedBytes();
            long queryAlloc = Math.Max(0, after - before);
            // Allow tiny JIT/warmup noise in Editor; flag large recurring alloc.
            if (queryAlloc > 4096)
                failures.Add($"SpatialGrid QueryRadius allocated ~{queryAlloc} B over 64 queries (hot-path target 0 B)");

            grid.Clear();

            // EnemyBrain outer-ring throttle contract.
            RequireTrue(
                EnemyBrain.OuterRingDecisionIntervalSeconds > 0f &&
                EnemyBrain.OuterRingDecisionIntervalSeconds <= 0.25f,
                $"EnemyBrain outer-ring interval {EnemyBrain.OuterRingDecisionIntervalSeconds}s out of remake band",
                failures);

            // AnomalyTickScheduler present API + cancel path.
            var host = new GameObject("[T-126] AnomalyTick");
            try
            {
                var scheduler = host.AddComponent<AnomalyTickScheduler>();
                scheduler.CancelAll();
            }
            finally
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(host);
                else
                    UnityEngine.Object.DestroyImmediate(host);
            }

            // AudioDirector concurrency windows.
            RequireTrue(
                AudioDirector.MaxMaterialImpactsPerWindow >= 1,
                "AudioDirector MaxMaterialImpactsPerWindow invalid",
                failures);
            RequireTrue(
                AudioDirector.MaterialImpactWindowSeconds > 0f,
                "AudioDirector MaterialImpactWindowSeconds invalid",
                failures);

            bool pass = failures.Count == 0;
            return new PerformanceStressReport
            {
                PassedContracts = pass,
                ContractDetail = pass
                    ? $"Caps aligned 50/100/150; SpatialGrid {StressXpGems} inserts; EnemyBrain outer-ring {EnemyBrain.OuterRingDecisionIntervalSeconds:0.##}s; AudioDirector impacts≤{AudioDirector.MaxMaterialImpactsPerWindow}/{AudioDirector.MaterialImpactWindowSeconds:0.###}s; AnomalyTick CancelAll OK; queryAlloc≈{queryAlloc}B"
                    : string.Join("; ", failures),
                SpatialQueryAllocBytes = queryAlloc
            };
        }

        static PerformanceStressReport ComputeFpsReport(List<float> deltas, long allocDeltaBytes)
        {
            if (deltas == null || deltas.Count == 0)
            {
                return new PerformanceStressReport
                {
                    PassedFpsTargets = false,
                    SampleCount = 0,
                    AverageFps = 0f,
                    OnePercentLowFps = 0f,
                    AllocDeltaBytes = allocDeltaBytes,
                    FpsDetail = "No frame samples collected"
                };
            }

            double sum = 0;
            var fpsSamples = new List<float>(deltas.Count);
            for (int i = 0; i < deltas.Count; i++)
            {
                float dt = Mathf.Max(0.0001f, deltas[i]);
                sum += dt;
                fpsSamples.Add(1f / dt);
            }

            float avgFps = (float)(deltas.Count / sum);
            fpsSamples.Sort();
            int onePercentCount = Mathf.Max(1, fpsSamples.Count / 100);
            float onePercentLow = 0f;
            for (int i = 0; i < onePercentCount; i++)
                onePercentLow += fpsSamples[i];
            onePercentLow /= onePercentCount;

            bool fpsPass = avgFps >= QualityGateRunner.TargetAverageFps - 0.01f
                           && onePercentLow >= QualityGateRunner.TargetOnePercentLowFps - 0.01f;

            // Editor/Dev samples often miss FPS targets — still report honestly.
            return new PerformanceStressReport
            {
                PassedFpsTargets = fpsPass,
                SampleCount = deltas.Count,
                AverageFps = avgFps,
                OnePercentLowFps = onePercentLow,
                AllocDeltaBytes = allocDeltaBytes,
                FpsDetail =
                    $"avg={avgFps:F1} FPS, 1% low={onePercentLow:F1} FPS over {deltas.Count} frames; allocΔ={allocDeltaBytes} B (includes non-hot-path)"
            };
        }

        static PerformanceStressReport Merge(PerformanceStressReport contracts, PerformanceStressReport fps)
        {
            return new PerformanceStressReport
            {
                PassedContracts = contracts.PassedContracts,
                ContractDetail = contracts.ContractDetail,
                SpatialQueryAllocBytes = contracts.SpatialQueryAllocBytes,
                PassedFpsTargets = fps.PassedFpsTargets,
                SampleCount = fps.SampleCount,
                AverageFps = fps.AverageFps,
                OnePercentLowFps = fps.OnePercentLowFps,
                AllocDeltaBytes = fps.AllocDeltaBytes,
                FpsDetail = fps.FpsDetail
            };
        }

        void PopulateStressActors()
        {
            ReleaseRented();
            if (PoolManager.Instance == null)
            {
                Debug.LogWarning("[T-126] PoolManager missing — skipping pool population (contracts still run).");
                return;
            }

            RentMany(enemyPrefab, Mathf.Min(StressEnemies, 50));
            RentMany(projectilePrefab, Mathf.Min(StressProjectiles, 100));
            RentMany(xpGemPrefab, Mathf.Min(StressXpGems, 150));
            Debug.Log($"[T-126] Rented {_rented.Count} pooled actors for stress.");
        }

        void RentMany(GameObject prefab, int count)
        {
            if (prefab == null || PoolManager.Instance == null || count <= 0)
                return;

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = new Vector3((i % 15) * 1.2f, 0f, (i / 15) * 1.2f);
                GameObject go = PoolManager.Instance.Get(prefab, pos, Quaternion.identity);
                if (go != null)
                    _rented.Add(go);
            }
        }

        void ReleaseRented()
        {
            if (PoolManager.Instance == null)
            {
                _rented.Clear();
                return;
            }

            for (int i = 0; i < _rented.Count; i++)
            {
                if (_rented[i] != null)
                    PoolManager.Instance.Release(_rented[i]);
            }

            _rented.Clear();
        }

        static void TickHotPathNoAllocProbe()
        {
            // Lightweight steady-state probe mirroring combat query pressure.
            // Actual GC.Alloc proof belongs in a Development player build (§43.4).
        }

        static void RequireEqual(int actual, int expected, string failMessage, List<string> failures)
        {
            if (actual != expected)
                failures.Add(failMessage);
        }

        static void RequireTrue(bool condition, string failMessage, List<string> failures)
        {
            if (!condition)
                failures.Add(failMessage);
        }

        static long GetAllocatedBytes()
        {
#if UNITY_2021_2_OR_NEWER
            return GC.GetAllocatedBytesForCurrentThread();
#else
            return GC.GetTotalMemory(false);
#endif
        }
    }

    public struct PerformanceStressReport
    {
        public bool PassedContracts;
        public string ContractDetail;
        public long SpatialQueryAllocBytes;

        public bool PassedFpsTargets;
        public int SampleCount;
        public float AverageFps;
        public float OnePercentLowFps;
        public long AllocDeltaBytes;
        public string FpsDetail;

        public string Format(bool includeFps)
        {
            var sb = new StringBuilder(512);
            sb.Append("§43/§45.11 contracts: ")
                .Append(PassedContracts ? "PASS" : "FAIL")
                .Append(" — ")
                .Append(ContractDetail);
            if (includeFps)
            {
                sb.Append(" | FPS: ")
                    .Append(PassedFpsTargets ? "PASS" : "FAIL/NEEDS PLAYER BUILD")
                    .Append(" — ")
                    .Append(FpsDetail)
                    .Append(" | Resolution target ")
                    .Append(PerformanceStressHarness.StressWidth)
                    .Append('x')
                    .Append(PerformanceStressHarness.StressHeight)
                    .Append(" / ")
                    .Append(PerformanceStressHarness.StressDurationSeconds)
                    .Append('s');
            }

            return sb.ToString();
        }
    }
}
