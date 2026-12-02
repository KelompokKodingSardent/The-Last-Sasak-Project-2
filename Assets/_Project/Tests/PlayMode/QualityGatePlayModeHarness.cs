using System.Collections;
using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.Diagnostics;
using TheLastSasak.Enemy;
using UnityEngine;

namespace TheLastSasak.Tests.PlayMode
{
    /// <summary>
    /// T-125 PlayMode stress / pool recycle harness (§45.7 / §45.11 / §43.2).
    /// Attach in EndlessArena or invoke via ContextMenu during Play Mode.
    /// </summary>
    public sealed class QualityGatePlayModeHarness : MonoBehaviour
    {
        [SerializeField] GameObject enemyPrefab;
        [SerializeField] GameObject projectilePrefab;
        [SerializeField] GameObject xpGemPrefab;
        [SerializeField] int enemyRecycleCount = QualityGateRunner.PoolRecycleEnemyTarget;
        [SerializeField] bool runOnStart;

        void Start()
        {
            if (runOnStart)
                StartCoroutine(RunFullPlayModeSuite());
        }

        [ContextMenu("T-125 Run PlayMode Suite")]
        public void RunFromContextMenu()
        {
            StartCoroutine(RunFullPlayModeSuite());
        }

        public IEnumerator RunFullPlayModeSuite()
        {
            List<QualityGateResult> deterministic = QualityGateRunner.EvaluateAllDeterministic();
            string report = QualityGateRunner.FormatReport(deterministic, includePerformanceScaffold: true);
            Debug.Log(report);

            yield return RunPoolRecycleStress();
            yield return RunStressPopulationProbe();
        }

        IEnumerator RunPoolRecycleStress()
        {
            if (enemyPrefab == null || PoolManager.Instance == null)
            {
                Debug.LogWarning("[T-125 PlayMode] Pool recycle skipped — assign enemyPrefab and ensure PoolManager.");
                yield break;
            }

            int count = Mathf.Clamp(enemyRecycleCount, 1, 500);
            var rented = new List<GameObject>(count);
            for (int i = 0; i < count; i++)
            {
                GameObject go = PoolManager.Instance.Get(enemyPrefab, new Vector3(i % 10, 0f, i / 10), Quaternion.identity);
                if (go != null)
                    rented.Add(go);
            }

            yield return null;

            for (int i = 0; i < rented.Count; i++)
            {
                AnomalyMarkController.ClearOnPooledActor(rented[i]);
                HitstopScheduler.Instance?.NotifyReturnedToPool(rented[i]);
                AttackTokenDirector.Instance?.ReleaseToken(rented[i].transform);
                AttackHitRegistry.Shared.ClearHitsForActor(
                    AttackHitRegistry.ResolveTargetToken(rented[i]).ActorId);
                PoolManager.Instance.Release(rented[i]);
            }

            AttackHitRegistry.Shared.ClearAll();
            bool pass = rented.Count >= Mathf.Min(count, QualityGateRunner.PoolRecycleEnemyTarget);
            if (pass)
            {
                Debug.Log(
                    $"[T-125 PlayMode][PASS] §45.7 recycled {rented.Count}/{count} enemies with mark/hitstop/token/hit-registry resets.");
            }
            else
            {
                Debug.LogError(
                    $"[T-125 PlayMode][FAIL] §45.7 recycled only {rented.Count}/{count} enemies.");
            }
        }

        IEnumerator RunStressPopulationProbe()
        {
            Debug.Log(
                $"[T-125 PlayMode] §43.2 / §45.11 stress probe scaffold: " +
                $"{QualityGateRunner.StressEnemyCount} enemies / " +
                $"{QualityGateRunner.StressProjectileCount} projectiles / " +
                $"{QualityGateRunner.StressXpGemCount} XP gems for " +
                $"{QualityGateRunner.StressDurationSeconds}s @ 1920×1080. " +
                $"Targets avg {QualityGateRunner.TargetAverageFps} FPS, 1% low ≥{QualityGateRunner.TargetOnePercentLowFps}. " +
                "Record Development vs Release builds separately — Editor profiling is not final evidence.");

            if (enemyPrefab != null && PoolManager.Instance != null)
            {
                int spawn = Mathf.Min(10, QualityGateRunner.StressEnemyCount);
                var batch = new List<GameObject>(spawn);
                for (int i = 0; i < spawn; i++)
                {
                    GameObject go = PoolManager.Instance.Get(enemyPrefab, Vector3.right * i, Quaternion.identity);
                    if (go != null)
                        batch.Add(go);
                }

                yield return new WaitForSecondsRealtime(0.25f);

                for (int i = 0; i < batch.Count; i++)
                    PoolManager.Instance.Release(batch[i]);
            }

            if (projectilePrefab != null && PoolManager.Instance != null)
            {
                GameObject proj = PoolManager.Instance.Get(projectilePrefab, Vector3.up, Quaternion.identity);
                yield return null;
                if (proj != null)
                    PoolManager.Instance.Release(proj);
            }

            if (xpGemPrefab != null && PoolManager.Instance != null)
            {
                GameObject gem = PoolManager.Instance.Get(xpGemPrefab, Vector3.forward, Quaternion.identity);
                yield return null;
                if (gem != null)
                    PoolManager.Instance.Release(gem);
            }

            QualityGateResult scaffold = QualityGateRunner.EvaluatePerformanceScaffold();
            if (scaffold.Passed)
                Debug.Log("[T-125 PlayMode] " + scaffold);
            else
                Debug.LogError("[T-125 PlayMode] " + scaffold);
        }
    }
}
