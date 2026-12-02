#if UNITY_EDITOR
using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.Core;
using TheLastSasak.Enemy;
using TheLastSasak.Player.Health;
using TheLastSasak.Player.Stats;
using TheLastSasak.Systems.Save;
using TheLastSasak.World.Budgets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastSasak.EditorTools
{
    /// <summary>
    /// T-124 — Core systems validator: missing scripts, duplicate authorities (§46.3),
    /// remake Player Root stack, pool reset hooks.
    /// </summary>
    public class CoreSystemsValidatorWindow : EditorWindow
    {
        Vector2 _scrollPos;
        readonly List<string> _reportLines = new List<string>();

        [MenuItem("TLS/Diagnostics/Core Systems Validator")]
        [MenuItem("The Last Sasak/Integration/T-124 Core Systems Validator Window")]
        public static void ShowWindow()
        {
            GetWindow<CoreSystemsValidatorWindow>("TLS Core Validator");
        }

        void OnGUI()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("The Last Sasak — Core Systems Audit", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Checks missing scripts, §46.3 duplicate authorities, remake Player Root stack, and PoolManager reset hooks on the active scene.",
                MessageType.Info);

            EditorGUILayout.Space(4);
            if (GUILayout.Button("Audit Active Scene", GUILayout.Height(30)))
                RunSceneAudit();

            EditorGUILayout.Space(8);
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            for (int i = 0; i < _reportLines.Count; i++)
                EditorGUILayout.LabelField(_reportLines[i], EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndScrollView();
        }

        void RunSceneAudit()
        {
            _reportLines.Clear();
            Scene activeScene = EditorSceneManager.GetActiveScene();
            _reportLines.Add($"=== Audit Scene: {activeScene.name} ===");

            int missingScriptCount = 0;
            GameObject[] rootObjects = activeScene.GetRootGameObjects();
            for (int i = 0; i < rootObjects.Length; i++)
            {
                Transform[] allTransforms = rootObjects[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < allTransforms.Length; j++)
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allTransforms[j].gameObject);
                    if (missing > 0)
                    {
                        missingScriptCount += missing;
                        _reportLines.Add($"[ERROR] Missing script ({missing}) on: {GetPath(allTransforms[j])}");
                    }
                }
            }

            if (missingScriptCount == 0)
                _reportLines.Add("[OK] No missing scripts.");

            CheckSingletonCount<GameStateController>("GameStateController");
            CheckSingletonCount<RunDirector>("RunDirector");
            CheckSingletonCount<TimeScaleCoordinator>("TimeScaleCoordinator");
            CheckSingletonCount<HitstopScheduler>("HitstopScheduler");
            CheckSingletonCount<DamageResolver>("DamageResolver");
            CheckSingletonCount<PoolManager>("PoolManager");
            CheckSingletonCount<EnemySpawnBudget>("EnemySpawnBudget");
            CheckSingletonCount<ProjectileSpawnBudget>("ProjectileSpawnBudget");
            CheckSingletonCount<LootSpawnBudget>("LootSpawnBudget");
            CheckSingletonCount<AttackTokenDirector>("AttackTokenDirector");
            CheckSingletonCount<WaveDirector>("WaveDirector");
            CheckSingletonCount<CombatSystem>("CombatSystem");
            CheckSingletonCount<SaveService>("SaveService");
            CheckSingletonCount<CurrencyWallet>("CurrencyWallet");
            CheckSingletonCount<ExperienceSystem>("ExperienceSystem");
            CheckSingletonCount<TimeEffectController>("TimeEffectController (AdapterWrap OK)");

            AuditPlayerRemakeStack();
            AuditPoolResetHooks();

            _reportLines.Add("=== Audit Complete ===");
        }

        void AuditPlayerRemakeStack()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                PlayerMotor motor = Object.FindFirstObjectByType<PlayerMotor>();
                if (motor != null)
                    player = motor.gameObject;
            }

            if (player == null)
            {
                _reportLines.Add("[WARN] No Player in scene.");
                return;
            }

            _reportLines.Add($"[INFO] Player → {GetPath(player.transform)}");

            RequireOn(player, typeof(CharacterController), "CharacterController");
            RequireOn(player, typeof(PlayerMotor), "PlayerMotor");
            RequireOn(player, typeof(PlayerCombatController), "PlayerCombatController");
            RequireOn(player, typeof(ParryDodgeController), "ParryDodgeController");
            RequireOn(player, typeof(PlayerHealthComponent), "PlayerHealthComponent");
            RequireOn(player, typeof(PlayerInputBuffer), "PlayerInputBuffer");
            RequireOn(player, typeof(PlayerStatController), "PlayerStatController");

            Transform visual = player.transform.Find("Visual");
            if (visual == null)
            {
                _reportLines.Add("[ERROR] Player missing Visual child (Root/Visual law).");
            }
            else if (visual.GetComponent<PlayerMotor>() != null || visual.GetComponent<CharacterController>() != null)
            {
                _reportLines.Add("[ERROR] Gameplay motor/controller found under Visual.");
            }
            else
            {
                _reportLines.Add("[OK] Visual has no PlayerMotor/CharacterController.");
            }

#pragma warning disable CS0618
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
#pragma warning restore CS0618
            if (movement != null && movement.enabled)
                _reportLines.Add("[ERROR] Obsolete PlayerMovement enabled — PlayerMotor is sole Move authority.");
        }

        void AuditPoolResetHooks()
        {
            PoolManager pool = Object.FindFirstObjectByType<PoolManager>();
            if (pool == null)
            {
                _reportLines.Add("[WARN] PoolManager missing — pool reset protocol not auditable.");
                return;
            }

            _reportLines.Add("[OK] PoolManager present (ExecuteOnSpawnReset / return reset §42.3).");

            PoolCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PoolCatalogSO>(
                "Assets/_Project/Data/Systems/PoolCatalog_VS_Baseline.asset");
            if (catalog == null)
                _reportLines.Add("[WARN] PoolCatalog_VS_Baseline.asset missing — run Data/Generate Pool Catalog Caps.");
            else
                _reportLines.Add($"[OK] PoolCatalog caps Enemy={catalog.EnemyActiveCap} XpGem={catalog.XpGemActiveCap}.");
        }

        void RequireOn(GameObject go, System.Type type, string label)
        {
            if (go.GetComponent(type) != null)
                _reportLines.Add($"[OK] Player has {label}.");
            else
                _reportLines.Add($"[ERROR] Player missing {label}.");
        }

        void CheckSingletonCount<T>(string label) where T : Component
        {
            T[] found = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (found.Length == 0)
                _reportLines.Add($"[WARN] {label}: 0 instances.");
            else if (found.Length == 1)
                _reportLines.Add($"[OK] {label}: 1 ({found[0].gameObject.name}).");
            else
                _reportLines.Add($"[ERROR] {label}: {found.Length} duplicates — keep one authority.");
        }

        static string GetPath(Transform t)
        {
            if (t == null) return "?";
            string path = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }

            return path;
        }
    }
}
#endif
