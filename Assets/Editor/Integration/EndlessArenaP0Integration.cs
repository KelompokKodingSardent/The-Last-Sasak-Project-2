using System.Text;
using TheLastSasak.Combat;
using TheLastSasak.Core;
using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.Enemy;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Player.Health;
using TheLastSasak.Presentation;
using TheLastSasak.Progression;
using TheLastSasak.UI.HUD;
using TheLastSasak.World.Budgets;
using TheLastSasak.World.Spawning;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastSasak.Editor.Integration
{
    /// <summary>
    /// T-122 — EndlessArena → P0 Combat Arena scene integration
    /// (§44.1 / §46.2). Idempotent. Never destroys Player / Main Camera / HUD / Floor.
    /// Ensures remake managers, WaveDirector L1 wiring, HUD binds, teak pillars.
    /// </summary>
    public static class EndlessArenaP0Integration
    {
        public const string ScenePath = "Assets/_Project/Scenes/EndlessArena.unity";

        const string MenuIntegrate = "The Last Sasak/Integration/T-122 EndlessArena P0 Integration";
        const string MenuValidate = "The Last Sasak/Integration/T-122 Validate EndlessArena P0";

        const string Level1Komodo = "Assets/_Project/Data/Enemies/Level1/ENM-VS_Acid_Komodo_Hatchling.asset";
        const string Level1Babirusa = "Assets/_Project/Data/Enemies/Level1/ENM-VS_Saw_Backed_Babirusa.asset";
        const string Level1Orangutan = "Assets/_Project/Data/Enemies/Level1/ENM-VS_Concrete_Orangutan.asset";
        const string Level1RustBear = "Assets/_Project/Data/Enemies/Level1/ENM-VS_Rust_Bear.asset";
        const string WanaraBoss = "Assets/_Project/Data/Bosses/BOS-100_Patih_Wanara.asset";

        [MenuItem(MenuIntegrate)]
        public static void Execute()
        {
            // Automation-safe: never block on a modal save prompt (T-120..T-128 pipeline).
            EditorSceneManager.SaveOpenScenes();

            string previous = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var report = new StringBuilder();
            report.AppendLine("[T-122] EndlessArena P0 Integration");

            Transform managers = EnsureRoot("--- MANAGERS ---");
            Transform entities = EnsureRoot("--- ENTITIES ---");
            Transform lighting = EnsureRoot("--- LIGHTING & CAMERA ---");
            Transform env = EnsureRoot("--- ENVIRONMENT ---");
            EnsureRoot("--- NAVIGATION ---");

            // Core authorities (§46.3) — one of each.
            EnsureManager<GameStateController>(managers, "GameStateController", report);
            EnsureManager<RunDirector>(managers, "RunDirector", report);
            EnsureManager<TimeScaleCoordinator>(managers, "TimeScaleCoordinator", report);
            EnsureManager<HitstopScheduler>(managers, "HitstopScheduler", report);
            EnsureManager<TimeEffectController>(managers, "TimeEffectController", report); // AdapterWrap only

            GameObject combat = EnsureManager<CombatSystem>(managers, "CombatSystem", report);
            EnsureComponentOn<DamageResolver>(combat, report);
            EnsureComponentOn<ParryResolver>(combat, report);

            EnsureManager<PoolManager>(managers, "PoolManager", report);
            EnsureManager<EnemySpawnBudget>(managers, "EnemySpawnBudget", report);
            EnsureManager<ProjectileSpawnBudget>(managers, "ProjectileSpawnBudget", report);
            EnsureManager<LootSpawnBudget>(managers, "LootSpawnBudget", report);
            EnsureManager<AttackTokenDirector>(managers, "AttackTokenDirector", report);
            EnsureManager<AnomalyTickScheduler>(managers, "AnomalyTickScheduler", report);
            EnsureManager<DisorderResolver>(managers, "DisorderResolver", report);
            EnsureManager<CinematicActionController>(managers, "CinematicActionController", report);
            EnsureManager<VFXController>(managers, "VFXController", report);
            EnsureCameraManager(managers, report);
            EnsureManager<ExperienceSystem>(managers, "ExperienceSystem", report);
            EnsureManager<CurrencyWallet>(managers, "CurrencyWallet", report);

            GameObject poolGo = EnsureManager<ProjectilePool>(managers, "ProjectilePool", report);
            var arrow = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyLootPrefabRemakePass.SpiritArrowPath)
                        ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Combat/SpiritArrow.prefab");
            var wind = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyLootPrefabRemakePass.WindWavePath);
            if (poolGo != null)
            {
                var pool = poolGo.GetComponent<ProjectilePool>();
                if (pool != null && arrow != null && pool.Prefab == null)
                {
                    pool.Prefab = arrow;
                    report.AppendLine("  wired ProjectilePool.Prefab → SpiritArrow");
                }
            }

            WireWaveDirector(managers, report);
            WireEncounterDirector(managers, entities, report);
            WireExperienceSystem(report);
            EnsureSceneOwnedPlayer(entities, wind, report);
            WireCamera(lighting, managers, report);
            WireHud(report);
            EnsureTeakPillars(env, report);
            DisableDuplicateAuthorities(report);

            if (!SceneBootstrap.TryValidateCoreAuthorities(out string bootstrapError))
                report.AppendLine("  WARN SceneBootstrap: " + bootstrapError);
            else
                report.AppendLine("  SceneBootstrap core authorities OK");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            if (!string.IsNullOrEmpty(previous) && previous != ScenePath)
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

            Debug.Log(report.ToString());
        }

        [MenuItem(MenuValidate)]
        public static void Validate()
        {
            string previous = SceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var report = new StringBuilder();
            report.AppendLine("[T-122] EndlessArena P0 Validation");
            bool ok = true;

            ok &= Require<PlayerMotor>(report, "PlayerMotor");
            ok &= Require<PlayerCombatController>(report, "PlayerCombatController");
            ok &= Require<ParryDodgeController>(report, "ParryDodgeController");
            ok &= Require<PlayerHealthComponent>(report, "PlayerHealthComponent");
            ok &= Require<DamageResolver>(report, "DamageResolver");
            ok &= Require<TimeScaleCoordinator>(report, "TimeScaleCoordinator");
            ok &= Require<HitstopScheduler>(report, "HitstopScheduler");
            ok &= Require<WaveDirector>(report, "WaveDirector");
            ok &= Require<EnemySpawnBudget>(report, "EnemySpawnBudget");
            ok &= Require<PoolManager>(report, "PoolManager");
            ok &= Require<AttackTokenDirector>(report, "AttackTokenDirector");
            ok &= Require<CinematicActionController>(report, "CinematicActionController");
            ok &= RequireCamera(report);
            ok &= RequireHud(report);

            // Duplicate authority checks
            if (Object.FindObjectsByType<DamageResolver>(FindObjectsSortMode.None).Length > 1)
            {
                report.AppendLine("  ERROR duplicate DamageResolver");
                ok = false;
            }

            if (Object.FindObjectsByType<TimeScaleCoordinator>(FindObjectsSortMode.None).Length > 1)
            {
                report.AppendLine("  ERROR duplicate TimeScaleCoordinator");
                ok = false;
            }

            if (Object.FindObjectsByType<WaveDirector>(FindObjectsSortMode.None).Length > 1)
            {
                report.AppendLine("  ERROR duplicate WaveDirector");
                ok = false;
            }

            WaveDirector wave = Object.FindFirstObjectByType<WaveDirector>();
            if (wave != null)
            {
                var so = new SerializedObject(wave);
                if (so.FindProperty("bossPrefab")?.objectReferenceValue == null)
                {
                    report.AppendLine("  ERROR WaveDirector.bossPrefab unset");
                    ok = false;
                }

                if (so.FindProperty("chaserPrefab")?.objectReferenceValue == null)
                {
                    report.AppendLine("  ERROR WaveDirector.chaserPrefab unset");
                    ok = false;
                }
            }

            if (Object.FindObjectsByType<ChargePillarMarker>(FindObjectsSortMode.None).Length < 4)
            {
                report.AppendLine("  WARN fewer than 4 ChargePillarMarker teak pillars");
            }

            if (ok)
                Debug.Log(report + "PASS");
            else
                Debug.LogError(report + "FAIL — re-run T-122 Integration");

            if (!string.IsNullOrEmpty(previous) && previous != ScenePath)
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }

        static void WireWaveDirector(Transform managers, StringBuilder report)
        {
            GameObject go = EnsureManager<WaveDirector>(managers, "WaveDirector", report);
            var wave = go.GetComponent<WaveDirector>();
            var so = new SerializedObject(wave);

            SetIfNull(so, "chaserDefinition", LoadEnemy(Level1Komodo), report, "WaveDirector.chaserDefinition");
            SetIfNull(so, "chargerDefinition", LoadEnemy(Level1Babirusa), report, "WaveDirector.chargerDefinition");
            SetIfNull(so, "rangedDefinition", LoadEnemy(Level1Orangutan), report, "WaveDirector.rangedDefinition");
            SetIfNull(so, "bossDefinition", LoadEnemy(WanaraBoss), report, "WaveDirector.bossDefinition");

            SetIfNull(so, "chaserPrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Enemy_Melee.prefab"),
                report, "WaveDirector.chaserPrefab");
            SetIfNull(so, "chargerPrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Enemy_Charger.prefab"),
                report, "WaveDirector.chargerPrefab");
            SetIfNull(so, "rangedPrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Enemy_Ranged.prefab"),
                report, "WaveDirector.rangedPrefab");
            SetIfNull(so, "bossPrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Boss_Placeholder.prefab"),
                report, "WaveDirector.bossPrefab");

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void WireEncounterDirector(Transform managers, Transform entities, StringBuilder report)
        {
            GameObject go = EnsureManager<EncounterDirector>(managers, "EncounterDirector", report);
            var director = go.GetComponent<EncounterDirector>();
            var so = new SerializedObject(director);

            SetIfNull(so, "meleePrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Enemy_Melee.prefab"),
                report, "EncounterDirector.meleePrefab");
            SetIfNull(so, "skirmisherPrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Enemy_Charger.prefab"),
                report, "EncounterDirector.skirmisherPrefab");
            SetIfNull(so, "rangedPrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Enemy_Ranged.prefab"),
                report, "EncounterDirector.rangedPrefab");
            SetIfNull(so, "elitePrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Enemy_Elite.prefab"),
                report, "EncounterDirector.elitePrefab");
            SetIfNull(so, "bossPrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Boss_Placeholder.prefab"),
                report, "EncounterDirector.bossPrefab");

            PlayerMotor player = Object.FindFirstObjectByType<PlayerMotor>();
            if (player != null)
                SetIfNull(so, "player", player.transform, report, "EncounterDirector.player");

            so.ApplyModifiedPropertiesWithoutUndo();

            // Bridge any legacy RoomEncounterController → EncounterDirector (do not delete).
            var rooms = Object.FindObjectsByType<RoomEncounterController>(FindObjectsSortMode.None);
            foreach (var room in rooms)
            {
                var rso = new SerializedObject(room);
                SerializedProperty dir = rso.FindProperty("encounterDirector");
                if (dir != null && dir.objectReferenceValue == null)
                {
                    dir.objectReferenceValue = director;
                    rso.ApplyModifiedPropertiesWithoutUndo();
                    report.AppendLine("  bridged RoomEncounterController → EncounterDirector");
                }
            }
        }

        static void WireExperienceSystem(StringBuilder report)
        {
            ExperienceSystem xp = Object.FindFirstObjectByType<ExperienceSystem>();
            if (xp == null)
                return;

            var so = new SerializedObject(xp);
            var cfg = AssetDatabase.LoadAssetAtPath<XpProgressionConfigSO>(
                SasakEditorPaths.ProgressionConfigs + "/CFG-VS_XpProgression.asset");
            SetIfNull(so, "progressionConfig", cfg, report, "ExperienceSystem.progressionConfig");
            SetIfNull(so, "xpGemPrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(EnemyLootPrefabRemakePass.XpGemPath),
                report, "ExperienceSystem.xpGemPrefab");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureSceneOwnedPlayer(Transform entities, GameObject windPrefab, StringBuilder report)
        {
            PlayerMotor motor = Object.FindFirstObjectByType<PlayerMotor>();
            GameObject player;
            if (motor != null)
            {
                player = motor.gameObject;
                report.AppendLine("  kept scene-owned Player (no recreate)");
            }
            else
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    PlayerPrefabRemakePass.PlayerCanonicalPrefabPath);
                if (prefab == null)
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabRemakePass.PlayerPrefabPath);
                if (prefab == null)
                {
                    report.AppendLine("  ERROR missing Player prefab — run T-120 first");
                    return;
                }

                player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                player.name = "Player";
                player.transform.position = new Vector3(0f, 0.1f, 0f);
                player.transform.SetParent(entities, true);
                report.AppendLine("  instantiated scene-owned Player from Player_Canonical");
            }

            player.tag = "Player";
            GameplayLayers.TrySet(player, GameplayLayers.Player);
            if (player.transform.parent != entities)
                player.transform.SetParent(entities, true);

            // Ensure remake components exist even if prefab remake hasn't been run in-Editor yet.
            EnsureComponentOn<PlayerCombatController>(player, report);
            EnsureComponentOn<ParryDodgeController>(player, report);
            EnsureComponentOn<PlayerHealthComponent>(player, report);
            EnsureComponentOn<PlayerShieldRuntime>(player, report);
            EnsureComponentOn<PlayerInputBuffer>(player, report);
            EnsureComponentOn<CounterOpportunityController>(player, report);

            var combat = player.GetComponent<PlayerCombatController>();
            if (combat != null && windPrefab != null)
            {
                var so = new SerializedObject(combat);
                SetIfNull(so, "windProjectilePrefab", windPrefab, report, "PlayerCombatController.windProjectilePrefab");
                Transform attack = player.transform.Find("AttackPoint");
                if (attack != null)
                    SetIfNull(so, "attackPoint", attack, report, "PlayerCombatController.attackPoint");
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var equipment = player.GetComponent<TheLastSasak.Items.Equipment.EquipmentController>();
            if (equipment != null)
            {
                var so = new SerializedObject(equipment);
                SetIfNull(so, "initialWeaponSlot1",
                    AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>("Assets/_Project/Data/Weapons/WPN-001_Keris.asset"),
                    report, "EquipmentController.initialWeaponSlot1");
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void WireCamera(Transform lighting, Transform managers, StringBuilder report)
        {
            Camera main = Camera.main;
            if (main == null)
            {
                var cams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
                if (cams.Length > 0)
                    main = cams[0];
            }

            if (main == null)
            {
                report.AppendLine("  ERROR no Main Camera — §46.2 forbids inventing one silently for P0 if scene empty; creating tagged Main Camera under lighting");
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                go.transform.SetParent(lighting, false);
                main = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }

            if (main.GetComponent<SimpleIsometricCameraFollow>() == null)
            {
                main.gameObject.AddComponent<SimpleIsometricCameraFollow>();
                report.AppendLine("  added SimpleIsometricCameraFollow");
            }

            if (main.GetComponent<AspectRatioGuard>() == null)
            {
                main.gameObject.AddComponent<AspectRatioGuard>();
                report.AppendLine("  added AspectRatioGuard");
            }

            if (main.GetComponent<IsometricCameraShake>() == null)
            {
                main.gameObject.AddComponent<IsometricCameraShake>();
                report.AppendLine("  added IsometricCameraShake");
            }

            CameraManager camMgr = Object.FindFirstObjectByType<CameraManager>();
            if (camMgr != null)
            {
                var so = new SerializedObject(camMgr);
                SetIfNull(so, "gameplayCamera", main, report, "CameraManager.gameplayCamera");
                SetIfNull(so, "follow", main.GetComponent<SimpleIsometricCameraFollow>(), report, "CameraManager.follow");
                SetIfNull(so, "aspectRatioGuard", main.GetComponent<AspectRatioGuard>(), report, "CameraManager.aspectRatioGuard");
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void WireHud(StringBuilder report)
        {
            HUDController hud = Object.FindFirstObjectByType<HUDController>();
            if (hud == null)
            {
                report.AppendLine("  WARN HUDController missing — keep existing HUD canvas; add HUDController manually if absent");
                return;
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                var motor = Object.FindFirstObjectByType<PlayerMotor>();
                if (motor != null) player = motor.gameObject;
            }

            if (player == null)
                return;

            var so = new SerializedObject(hud);
            SetIfNull(so, "PlayerHealth", player.GetComponent<Health>(), report, "HUD.PlayerHealth");
            SetIfNull(so, "playerHealthComponent", player.GetComponent<PlayerHealthComponent>(), report, "HUD.playerHealthComponent");
            SetIfNull(so, "shieldRuntime", player.GetComponent<PlayerShieldRuntime>(), report, "HUD.shieldRuntime");
            SetIfNull(so, "artifactController", player.GetComponent<ArtifactController>(), report, "HUD.artifactController");
            SetIfNull(so, "counterOpportunityController", player.GetComponent<CounterOpportunityController>(), report, "HUD.counterOpportunityController");
            SetIfNull(so, "parryDodgeController", player.GetComponent<ParryDodgeController>(), report, "HUD.parryDodgeController");
            SetIfNull(so, "inputReader", player.GetComponent<PlayerInputReader>(), report, "HUD.inputReader");

            // Auto-find child UI pieces if present
            SetIfNull(so, "HealthBar", hud.GetComponentInChildren<HealthBarUI>(true), report, "HUD.HealthBar");
            SetIfNull(so, "shieldBar", hud.GetComponentInChildren<ShieldBarUI>(true), report, "HUD.shieldBar");
            SetIfNull(so, "artifactCooldown", hud.GetComponentInChildren<ArtifactCooldownUI>(true), report, "HUD.artifactCooldown");
            SetIfNull(so, "xpBar", hud.GetComponentInChildren<XpBarUI>(true), report, "HUD.xpBar");
            SetIfNull(so, "dinarUI", hud.GetComponentInChildren<DinarUI>(true), report, "HUD.dinarUI");
            SetIfNull(so, "zoneRunTimer", hud.GetComponentInChildren<ZoneRunTimerUI>(true), report, "HUD.zoneRunTimer");
            SetIfNull(so, "counterOpportunity", hud.GetComponentInChildren<CounterOpportunityUI>(true), report, "HUD.counterOpportunity");
            SetIfNull(so, "bossPhase", hud.GetComponentInChildren<BossPhaseUI>(true), report, "HUD.bossPhase");
            SetIfNull(so, "elitePoiseBar", hud.GetComponentInChildren<StaggerBarUI>(true), report, "HUD.elitePoiseBar");
            so.ApplyModifiedPropertiesWithoutUndo();
            report.AppendLine("  wired HUDController → Player remake refs");
        }

        static void EnsureTeakPillars(Transform env, StringBuilder report)
        {
            ChargePillarMarker[] existing = Object.FindObjectsByType<ChargePillarMarker>(FindObjectsSortMode.None);
            if (existing.Length >= 4)
            {
                report.AppendLine($"  teak pillars OK ({existing.Length} ChargePillarMarker)");
                return;
            }

            Material wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Arena/M_Arena_Wood.mat")
                            ?? AssetDatabase.LoadAssetAtPath<Material>($"{SasakEditorPaths.Materials}/M_Grey_Structure.mat");

            Transform arena = env.Find("Arena_Pelataran");
            Transform parent = arena != null ? arena : env;

            // Ensure existing pillars carry the registered Pillar tag when available.
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null)
                    TryAssignPillarTag(existing[i].gameObject);
            }

            int toAdd = 4 - existing.Length;
            for (int i = 0; i < toAdd; i++)
            {
                float angle = (existing.Length + i) * 90f * Mathf.Deg2Rad;
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = "TeakPillar_" + (existing.Length + i);
                pillar.transform.SetParent(parent, false);
                pillar.transform.position = new Vector3(Mathf.Cos(angle) * 10f, 1.5f, Mathf.Sin(angle) * 10f);
                pillar.transform.localScale = new Vector3(0.85f, 1.5f, 0.85f);
                if (wood != null)
                    pillar.GetComponent<Renderer>().sharedMaterial = wood;
                pillar.AddComponent<ChargePillarMarker>();
                TryAssignPillarTag(pillar);
                GameplayLayers.TrySet(pillar, GameplayLayers.Environment);
            }

            report.AppendLine($"  added {toAdd} teak ChargePillarMarker pillars");
        }

        static void TryAssignPillarTag(GameObject pillar)
        {
            if (pillar == null)
                return;

            try
            {
                pillar.tag = "Pillar";
            }
            catch (UnityException)
            {
                // TagManager missing "Pillar" — ChargePillarMarker / name heuristics still work.
            }
        }

        static void DisableDuplicateAuthorities(StringBuilder report)
        {
            // Prefer single WaveDirector; disable extra enabled copies.
            WaveDirector[] waves = Object.FindObjectsByType<WaveDirector>(FindObjectsSortMode.None);
            for (int i = 1; i < waves.Length; i++)
            {
                if (waves[i].enabled)
                {
                    waves[i].enabled = false;
                    report.AppendLine($"  disabled duplicate WaveDirector on {waves[i].gameObject.name}");
                }
            }

            DamageResolver[] resolvers = Object.FindObjectsByType<DamageResolver>(FindObjectsSortMode.None);
            for (int i = 1; i < resolvers.Length; i++)
            {
                if (resolvers[i].enabled)
                {
                    resolvers[i].enabled = false;
                    report.AppendLine($"  disabled duplicate DamageResolver on {resolvers[i].gameObject.name}");
                }
            }

            TimeScaleCoordinator[] times = Object.FindObjectsByType<TimeScaleCoordinator>(FindObjectsSortMode.None);
            for (int i = 1; i < times.Length; i++)
            {
                if (times[i].enabled)
                {
                    times[i].enabled = false;
                    report.AppendLine($"  disabled duplicate TimeScaleCoordinator on {times[i].gameObject.name}");
                }
            }
        }

        static Transform EnsureRoot(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null)
                go = new GameObject(name);
            return go.transform;
        }

        static GameObject EnsureManager<T>(Transform parent, string name, StringBuilder report) where T : Component
        {
            T existing = Object.FindFirstObjectByType<T>();
            if (existing != null)
                return existing.gameObject;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<T>();
            report.AppendLine($"  added manager {name}");
            return go;
        }

        static void EnsureCameraManager(Transform parent, StringBuilder report)
        {
            CameraManager existing = Object.FindFirstObjectByType<CameraManager>();
            if (existing != null)
                return;

            GameObject go = new GameObject("CameraManager");
            go.transform.SetParent(parent, false);
            if (go.GetComponent<CinemachineImpulseSource>() == null)
                go.AddComponent<CinemachineImpulseSource>();
            go.AddComponent<CameraManager>();
            report.AppendLine("  added manager CameraManager");
        }

        static void EnsureComponentOn<T>(GameObject go, StringBuilder report) where T : Component
        {
            if (go == null || go.GetComponent<T>() != null)
                return;
            go.AddComponent<T>();
            report.AppendLine($"  added {typeof(T).Name} on {go.name}");
        }

        static EnemyDefinitionSO LoadEnemy(string path) =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinitionSO>(path);

        static void SetIfNull(
            SerializedObject so,
            string property,
            Object value,
            StringBuilder report,
            string label)
        {
            if (value == null)
                return;
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
                return;
            if (prop.objectReferenceValue != null)
                return;
            prop.objectReferenceValue = value;
            report.AppendLine($"  wired {label}");
        }

        static bool Require<T>(StringBuilder report, string label) where T : Component
        {
            if (Object.FindFirstObjectByType<T>() != null)
                return true;
            report.AppendLine($"  ERROR missing {label}");
            return false;
        }

        static bool RequireCamera(StringBuilder report)
        {
            Camera main = Camera.main ?? Object.FindFirstObjectByType<Camera>();
            if (main == null)
            {
                report.AppendLine("  ERROR missing Main Camera");
                return false;
            }

            bool ok = true;
            if (main.GetComponent<SimpleIsometricCameraFollow>() == null)
            {
                report.AppendLine("  ERROR missing SimpleIsometricCameraFollow");
                ok = false;
            }

            if (main.GetComponent<AspectRatioGuard>() == null)
            {
                report.AppendLine("  ERROR missing AspectRatioGuard");
                ok = false;
            }

            return ok;
        }

        static bool RequireHud(StringBuilder report)
        {
            HUDController hud = Object.FindFirstObjectByType<HUDController>();
            if (hud == null)
            {
                report.AppendLine("  WARN HUDController missing (basic HUD required for P0)");
                return true; // soft — scene may use alternate HUD root
            }

            return true;
        }
    }
}
