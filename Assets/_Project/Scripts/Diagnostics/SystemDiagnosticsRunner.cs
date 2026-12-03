using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.Core;
using TheLastSasak.Enemy;
using TheLastSasak.Player.Health;
using TheLastSasak.Player.Stats;
using TheLastSasak.Systems.Save;
using TheLastSasak.World.Budgets;
using TheLastSasak.World.Generation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastSasak.Diagnostics
{
    public class SystemDiagnosticsRunner : MonoBehaviour
    {
        [Header("Auto Run")]
        [SerializeField] private bool runSmokeCheckOnStart = true;
        [SerializeField] private bool runQualityGatesAfterSmoke;

        [Header("Pool Stress Test Settings")]
        [SerializeField] private GameObject stressTestPrefab;
        [SerializeField] private int stressSpawnCount = 100;

        private void Start()
        {
            if (runSmokeCheckOnStart)
            {
                RunFullSmokeCheck();
            }

            if (runQualityGatesAfterSmoke)
            {
                RunQualityGateHarness();
            }
        }

        [ContextMenu("1. Run Full Smoke Check")]
        public void RunFullSmokeCheck()
        {
            List<string> warnings = new List<string>();
            List<string> errors = new List<string>();

            string activeScene = SceneManager.GetActiveScene().name;
            Debug.Log($"[TLS Diagnostics] Memulai Smoke Check pada scene: '{activeScene}'...");

            bool gameplayScene = IsGameplayScene(activeScene);
            if (!gameplayScene)
            {
                Debug.Log(
                    $"[TLS Diagnostics] Scene '{activeScene}' adalah non-gameplay — melewati assert Player/Hitstop/combat.");
            }

            VerifySingletons(warnings, errors);
            VerifyExclusiveAuthorities(warnings, errors);

            if (gameplayScene)
            {
                VerifyPlayerAuthority(warnings, errors);
                VerifyFeedbackControllers(warnings, errors);
            }

            VerifyEconomyAndSave(warnings, errors);
            VerifySeedHierarchy(warnings, errors);

            if (errors.Count == 0 && warnings.Count == 0)
            {
                Debug.Log($"[TLS Diagnostics] PASS — Semua sistem inti pada '{activeScene}' bersih dan tersinkronisasi.");
            }
            else
            {
                for (int i = 0; i < warnings.Count; i++)
                    Debug.LogWarning($"[TLS Diagnostics][WARN] {warnings[i]}");

                for (int i = 0; i < errors.Count; i++)
                    Debug.LogError($"[TLS Diagnostics][ERROR] {errors[i]}");
            }
        }

        static bool IsGameplayScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return false;

            // Menu / bootstrap / hub shells intentionally omit Player + combat presentation.
            if (sceneName.Equals("MainMenu", System.StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("Boot", System.StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("Bootstrap", System.StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("Title", System.StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("Hub", System.StringComparison.OrdinalIgnoreCase) ||
                sceneName.IndexOf("Menu", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            return true;
        }

        [ContextMenu("1b. Run T-125 Quality Gate Harness")]
        public void RunQualityGateHarness()
        {
            QualityGateRunner runner = GetComponent<QualityGateRunner>();
            if (runner == null)
                runner = FindFirstObjectByType<QualityGateRunner>();

            if (runner != null)
            {
                runner.RunAllDeterministicGates();
                return;
            }

            List<QualityGateResult> results = QualityGateRunner.EvaluateAllDeterministic();
            string report = QualityGateRunner.FormatReport(results, includePerformanceScaffold: false);
            bool failed = false;
            for (int i = 0; i < results.Count; i++)
            {
                if (!results[i].Passed)
                {
                    failed = true;
                    break;
                }
            }

            if (failed)
                Debug.LogError(report);
            else
                Debug.Log(report);
        }

        private void VerifySingletons(List<string> warnings, List<string> errors)
        {
            if (GameStateController.Instance == null)
                warnings.Add("GameStateController.Instance tidak ditemukan di scene ini (normal jika scene menu terisolasi).");

            if (PoolManager.Instance == null)
                warnings.Add("PoolManager.Instance tidak ditemukan di scene ini.");

            if (DamageResolver.Instance == null)
                warnings.Add("DamageResolver.Instance tidak ditemukan di scene ini (§46.3 Damage).");

            if (CombatSystem.Instance == null)
                warnings.Add("CombatSystem.Instance (AdapterWrap) tidak ditemukan di scene ini.");
        }

        private void VerifyExclusiveAuthorities(List<string> warnings, List<string> errors)
        {
            if (SystemOwnershipMap.GetExclusiveOwner(ExclusiveAuthorityDuty.Damage) !=
                SystemOwnershipMap.DamageResolver)
                errors.Add("§46.3 Damage exclusive owner is not DamageResolver.");

            if (SystemOwnershipMap.GetExclusiveOwner(ExclusiveAuthorityDuty.GlobalTimeScale) !=
                SystemOwnershipMap.TimeScaleCoordinator)
                errors.Add("§46.3 GlobalTimeScale exclusive owner is not TimeScaleCoordinator.");

            if (SystemOwnershipMap.GetExclusiveOwner(ExclusiveAuthorityDuty.EnemySpawning) !=
                SystemOwnershipMap.EnemySpawnBudget)
                errors.Add("§46.3 EnemySpawning exclusive owner is not EnemySpawnBudget.");

            if (FindObjectsByType<TimeScaleCoordinator>(FindObjectsSortMode.None).Length > 1)
                errors.Add("Duplicate TimeScaleCoordinator in scene (§46.3).");
            if (FindObjectsByType<DamageResolver>(FindObjectsSortMode.None).Length > 1)
                errors.Add("Duplicate DamageResolver in scene (§46.3).");
            if (FindObjectsByType<EnemySpawnBudget>(FindObjectsSortMode.None).Length > 1)
                errors.Add("Duplicate EnemySpawnBudget in scene (§46.3).");
            if (FindObjectsByType<AttackTokenDirector>(FindObjectsSortMode.None).Length > 1)
                errors.Add("Duplicate AttackTokenDirector in scene.");
        }

        private void VerifyPlayerAuthority(List<string> warnings, List<string> errors)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                warnings.Add("Objek dengan tag 'Player' tidak ditemukan di scene aktif.");
                return;
            }

            PlayerHealthComponent remakeHealth = player.GetComponent<PlayerHealthComponent>();
            Health health = player.GetComponent<Health>();
            PlayerStatController stats = player.GetComponent<PlayerStatController>();
            PlayerCombatController combat = player.GetComponent<PlayerCombatController>();
            PlayerInputBuffer inputBuffer = player.GetComponent<PlayerInputBuffer>();
            ParryDodgeController parryDodge = player.GetComponent<ParryDodgeController>();

            if (remakeHealth == null && health == null)
                errors.Add("Player missing PlayerHealthComponent/Health.");

            if (stats == null)
                errors.Add("Player tidak memiliki komponen PlayerStatController.");

            if (combat == null)
                warnings.Add("Player missing PlayerCombatController (remake action authority).");
            if (inputBuffer == null)
                warnings.Add("Player missing PlayerInputBuffer (§45.1).");
            if (parryDodge == null)
                warnings.Add("Player missing ParryDodgeController (§45.2).");

            if (health != null && stats != null)
            {
                if (!Mathf.Approximately(health.MaxHealth, stats.FinalMaxHealth))
                {
                    errors.Add($"Desync MaxHealth terdeteksi! Health.MaxHealth={health.MaxHealth} vs PlayerStatController.FinalMaxHealth={stats.FinalMaxHealth}.");
                }
            }
        }

        private void VerifyEconomyAndSave(List<string> warnings, List<string> errors)
        {
            if (SaveService.Instance == null)
            {
                warnings.Add("SaveService.Instance tidak ditemukan di scene ini.");
            }

            if (CurrencyWallet.Instance == null)
            {
                warnings.Add("CurrencyWallet.Instance tidak ditemukan di scene ini.");
            }
            else if (CurrencyWallet.Instance.Dinar < 0)
            {
                errors.Add($"CurrencyWallet.Dinar bernilai negatif: {CurrencyWallet.Instance.Dinar}.");
            }
        }

        private void VerifyFeedbackControllers(List<string> warnings, List<string> errors)
        {
            if (TimeScaleCoordinator.Instance == null && TimeEffectController.Instance == null)
            {
                warnings.Add("TimeScaleCoordinator / TimeEffectController tidak ditemukan.");
            }
            else if (GameStateController.Instance != null &&
                     GameStateController.Instance.CurrentState == GameState.InRun &&
                     Time.timeScale <= 0.01f)
            {
                errors.Add($"GameState sedang InRun tetapi Time.timeScale={Time.timeScale} (terjebak slow-mo/pause).");
            }

            if (HitstopScheduler.Instance == null)
                warnings.Add("HitstopScheduler.Instance tidak ditemukan (presentation hitstop).");
        }

        private void VerifySeedHierarchy(List<string> warnings, List<string> errors)
        {
            if (!SeedHierarchy.VerifyReproducibility(out string report))
                errors.Add($"SeedHierarchy §45.8 reproducibility failed: {report}");
        }

        [ContextMenu("2. Run Pool Stress Test (Get & Release)")]
        public void RunPoolStressTest()
        {
            if (PoolManager.Instance == null)
            {
                Debug.LogError("[TLS Diagnostics] Gagal menjalankan Pool Stress Test: PoolManager.Instance null.");
                return;
            }

            if (stressTestPrefab == null)
            {
                Debug.LogWarning("[TLS Diagnostics] Isi field 'stressTestPrefab' terlebih dahulu di Inspector untuk menjalankan Pool Stress Test.");
                return;
            }

            int count = Mathf.Clamp(stressSpawnCount, 1, 500);
            List<GameObject> rented = new List<GameObject>(count);

            float startTime = Time.realtimeSinceStartup;

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = new Vector3((i % 10) * 1.5f, 0f, (i / 10) * 1.5f);
                GameObject obj = PoolManager.Instance.Get(stressTestPrefab, pos, Quaternion.identity);
                if (obj != null)
                {
                    rented.Add(obj);
                }
            }

            for (int i = 0; i < rented.Count; i++)
            {
                PoolManager.Instance.Release(rented[i]);
            }

            float elapsedMs = (Time.realtimeSinceStartup - startTime) * 1000f;
            Debug.Log($"[TLS Diagnostics] Pool Stress Test selesai: {rented.Count}/{count} objek di-rent & di-release dalam {elapsedMs:F2} ms.");
        }
    }
}