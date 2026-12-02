using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TheLastSasak.Combat;
using TheLastSasak.Items.Definitions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastSasak.EditorTools
{
    /// <summary>
    /// Phases 2-5 unification: database rebuild, player prefab extract, Option B scene migration,
    /// CombatTest missing-script repair, NavMesh bake, and validation.
    /// </summary>
    public static class SasakProjectUnifier
    {
        const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        const string LevelsFolder = "Assets/_Project/Scenes/Levels";
        const string GreyboxFolder = "Assets/_Project/Scenes/Greybox";
        const string CombatTestPath = "Assets/_Project/Scenes/CombatTest.unity";

        static readonly string[] ProtectedScenes =
        {
            "MainMenu", "CombatTest", "ForestRun", "Hub"
        };

        [MenuItem("Tools/The Last Sasak/Audit Project & Clean Unused")]
        public static void AuditAndClean()
        {
            var report = new StringBuilder();
            report.AppendLine("=== TLS Audit & Clean ===");

            MigrateEnemyPrefabsOffEnemyController(report);
            DeleteAssetIfExists("Assets/_Project/Prefabs/Greybox/Player_Isometric.prefab", report);
            DeleteAssetIfExists("Assets/_Project/Scripts/Enemy/EnemyController.cs", report);
            DeleteAssetIfExists("Assets/_Project/Scripts/Combat/HitstopController.cs", report);

            // Remove obsolete greybox LVL scenes if Level_0X already migrated.
            for (int i = 1; i <= 5; i++)
            {
                string levelPath = $"{LevelsFolder}/Level_0{i}.unity";
                string greyPath = $"{GreyboxFolder}/Greybox_LVL0{i}_*.unity";
                // Exact names known from project:
            }

            string[] greyLvl =
            {
                "Greybox_LVL01_HutanKesultanan.unity",
                "Greybox_LVL02_GoaPelarian.unity",
                "Greybox_LVL03_PuncakAwanTambora.unity",
                "Greybox_LVL04_PadangHujanApi.unity",
                "Greybox_LVL05_PesisirAbsolut.unity"
            };

            foreach (string name in greyLvl)
            {
                string levelName = "Level_0" + name.Substring(12, 1);
                string levelPath = $"{LevelsFolder}/{levelName}.unity";
                if (!File.Exists(levelPath.Replace('/', Path.DirectorySeparatorChar)))
                    levelPath = $"Assets/_Project/Scenes/{levelName}.unity";

                if (File.Exists(Path.GetFullPath(levelPath.Replace('/', Path.DirectorySeparatorChar))) ||
                    File.Exists(levelPath))
                {
                    // Deletion of greybox LVL is performed after explicit migration verification.
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(report.ToString());
        }

        [MenuItem("Tools/The Last Sasak/Rebuild & Bake All Scenes")]
        public static void RebuildAndBakeAllScenes()
        {
            ExtractCanonicalPlayerPrefab();
            RepairCombatTestMissingScripts();
            MigrateGreyboxLevelsIntoLevelScenes();
            WireGreyboxTestArea();
            BakePlayableNavMeshes();
            ValidateProject();
        }

        [MenuItem("Tools/The Last Sasak/Extract Canonical Player Prefab")]
        public static void ExtractCanonicalPlayerPrefab()
        {
            SasakEditorPaths.EnsureFolder("Assets/_Project/Prefabs/Player");

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string previous = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(CombatTestPath, OpenSceneMode.Single);
            GameObject player = GameObject.Find("Player");
            if (player == null)
            {
                Debug.LogError("[TLS] CombatTest has no Player root to extract.");
                return;
            }

            // Duplicate so we don't mutate the live CombatTest instance layout beyond Root/Visual.
            GameObject clone = Object.Instantiate(player);
            clone.name = "Player";
            EnforceRootVisualSeparation(clone);

            // Strip mesh renderers from Root (they belong under Visual).
            var rootMf = clone.GetComponent<MeshFilter>();
            var rootMr = clone.GetComponent<MeshRenderer>();
            if (rootMf != null) Object.DestroyImmediate(rootMf);
            if (rootMr != null) Object.DestroyImmediate(rootMr);

            PrefabUtility.SaveAsPrefabAsset(clone, PlayerPrefabPath);
            Object.DestroyImmediate(clone);

            // Do not replace CombatTest's embedded Player — only extract prefab.
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (!string.IsNullOrEmpty(previous) && previous != CombatTestPath)
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            Debug.Log($"[TLS] Canonical Player prefab saved: {PlayerPrefabPath}");
        }

        static void EnforceRootVisualSeparation(GameObject root)
        {
            Transform visual = root.transform.Find("Visual");
            if (visual == null)
            {
                var visualGo = new GameObject("Visual");
                visual = visualGo.transform;
                visual.SetParent(root.transform, false);
            }

            // Move known visual children under Visual.
            string[] visualNames = { "unitychan", "Unitychan", "Mesh", "Model", "Body" };
            var toMove = new List<Transform>();
            for (int i = 0; i < root.transform.childCount; i++)
            {
                Transform child = root.transform.GetChild(i);
                if (child == visual)
                    continue;

                bool isVisual = visualNames.Any(n => string.Equals(child.name, n, System.StringComparison.OrdinalIgnoreCase));
                bool hasRenderer = child.GetComponentInChildren<Renderer>(true) != null &&
                                   child.GetComponent<PlayerMotor>() == null &&
                                   child.GetComponent<CharacterController>() == null;
                if (isVisual || (hasRenderer && child.name != "CameraTarget" && child.name != "AttackPoint" &&
                                 child.name != "WeaponSocket" && !child.name.StartsWith("---")))
                {
                    // Keep CameraTarget / AttackPoint / sockets on Root.
                    if (child.name == "CameraTarget" || child.name == "AttackPoint" || child.name.Contains("Socket"))
                        continue;
                    toMove.Add(child);
                }
            }

            foreach (Transform t in toMove)
                t.SetParent(visual, true);

            // Ensure WeaponSocket exists on Root for equipment adapters.
            if (root.transform.Find("WeaponSocket") == null)
            {
                var socket = new GameObject("WeaponSocket");
                socket.transform.SetParent(root.transform, false);
                socket.transform.localPosition = new Vector3(0.35f, 1.0f, 0.25f);
            }
        }

        [MenuItem("Tools/The Last Sasak/Repair CombatTest Missing Scripts")]
        public static void RepairCombatTestMissingScripts()
        {
            string previous = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(CombatTestPath, OpenSceneMode.Single);

            int repaired = 0;
            repaired += RepairMissingOnNamed("HUD", typeof(HUDController));
            repaired += RepairMissingOnNamed("GameOverUI", typeof(GameOverUI));

            // Rebind HUDController common refs if possible.
            var hud = Object.FindFirstObjectByType<HUDController>();
            if (hud != null)
            {
                if (hud.HealthBar == null)
                    hud.HealthBar = hud.GetComponentInChildren<HealthBarUI>(true);
                if (hud.PlayerHealth == null)
                {
                    var player = GameObject.FindGameObjectWithTag("Player");
                    if (player != null)
                        hud.PlayerHealth = player.GetComponent<Health>();
                }

                EditorUtility.SetDirty(hud);
            }

            var gameOver = Object.FindFirstObjectByType<GameOverUI>();
            if (gameOver != null)
            {
                if (gameOver.Group == null)
                    gameOver.Group = gameOver.GetComponent<CanvasGroup>();
                EditorUtility.SetDirty(gameOver);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (!string.IsNullOrEmpty(previous) && previous != CombatTestPath)
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

            Debug.Log($"[TLS] CombatTest missing-script repair pass complete. Components ensured={repaired}.");
        }

        static int RepairMissingOnNamed(string rootName, System.Type requiredType)
        {
            GameObject go = GameObject.Find(rootName);
            if (go == null)
                return 0;

            // Remove missing scripts on this hierarchy.
            int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            if (go.GetComponent(requiredType) == null)
                go.AddComponent(requiredType);

            // Also clean children.
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);

            return removed + 1;
        }

        [MenuItem("Tools/The Last Sasak/Migrate Greybox Levels Into Level_01-05")]
        public static void MigrateGreyboxLevelsIntoLevelScenes()
        {
            SasakEditorPaths.EnsureFolder(LevelsFolder);

            var map = new (string grey, string level, string display)[]
            {
                ($"{GreyboxFolder}/Greybox_LVL01_HutanKesultanan.unity", $"{LevelsFolder}/Level_01.unity", "Level_01"),
                ($"{GreyboxFolder}/Greybox_LVL02_GoaPelarian.unity", $"{LevelsFolder}/Level_02.unity", "Level_02"),
                ($"{GreyboxFolder}/Greybox_LVL03_PuncakAwanTambora.unity", $"{LevelsFolder}/Level_03.unity", "Level_03"),
                ($"{GreyboxFolder}/Greybox_LVL04_PadangHujanApi.unity", $"{LevelsFolder}/Level_04.unity", "Level_04"),
                ($"{GreyboxFolder}/Greybox_LVL05_PesisirAbsolut.unity", $"{LevelsFolder}/Level_05.unity", "Level_05"),
            };

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                ExtractCanonicalPlayerPrefab();
                playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            }

            string previous = SceneManager.GetActiveScene().path;

            for (int i = 0; i < map.Length; i++)
            {
                var entry = map[i];
                try
                {
                    string greyPath = entry.grey.Replace('\\', '/');
                    string levelPath = entry.level.Replace('\\', '/');
                    string legacyPath = $"Assets/_Project/Scenes/{entry.display}.unity";

                    if (AssetDatabase.LoadAssetAtPath<SceneAsset>(greyPath) == null)
                    {
                        // Already migrated? Open destination and polish only.
                        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(levelPath) != null)
                        {
                            PolishPlayableLevelScene(levelPath, i, playerPrefab);
                            Debug.Log($"[TLS] Polished existing {levelPath}");
                        }
                        else
                        {
                            Debug.LogWarning($"[TLS] Missing greybox source: {greyPath}");
                        }
                        continue;
                    }

                    // Remove destination/legacy stubs so MoveAsset can place greybox content as canonical Level_0X.
                    if (AssetDatabase.LoadAssetAtPath<SceneAsset>(levelPath) != null)
                        AssetDatabase.DeleteAsset(levelPath);
                    if (legacyPath != levelPath && AssetDatabase.LoadAssetAtPath<SceneAsset>(legacyPath) != null)
                        AssetDatabase.DeleteAsset(legacyPath);

                    string moveError = AssetDatabase.MoveAsset(greyPath, levelPath);
                    if (!string.IsNullOrEmpty(moveError))
                    {
                        Debug.LogError($"[TLS] MoveAsset failed {greyPath} -> {levelPath}: {moveError}");
                        continue;
                    }

                    PolishPlayableLevelScene(levelPath, i, playerPrefab);
                    Debug.Log($"[TLS] Migrated {greyPath} -> {levelPath}");
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[TLS] Level migration failed for {entry.display}: {ex}");
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(previous) && AssetDatabase.LoadAssetAtPath<SceneAsset>(previous) != null)
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

            Debug.Log("[TLS] Greybox LVL01-05 migrated into Scenes/Levels/Level_01-05. Greybox LVL scenes removed via MoveAsset.");
        }

        static void PolishPlayableLevelScene(string levelPath, int levelIndex, GameObject playerPrefab)
        {
            var scene = EditorSceneManager.OpenScene(levelPath, OpenSceneMode.Single);

            // If headers already exist, only ensure gameplay wiring.
            Transform managers = GameObject.Find("--- MANAGERS ---")?.transform;
            Transform environment = GameObject.Find("--- ENVIRONMENT ---")?.transform;
            Transform navigation = GameObject.Find("--- NAVIGATION ---")?.transform;
            Transform entities = GameObject.Find("--- ENTITIES ---")?.transform;
            Transform interactables = GameObject.Find("--- INTERACTABLES ---")?.transform;
            Transform lighting = GameObject.Find("--- LIGHTING & CAMERA ---")?.transform;
            Transform ui = GameObject.Find("--- UI ---")?.transform;

            if (managers == null)
            {
                OrganizeEmptyHeaders(out managers, out environment, out navigation, out entities, out interactables, out lighting, out ui);

                foreach (var root in scene.GetRootGameObjects().ToArray())
                {
                    if (root.name.StartsWith("---"))
                        continue;

                    if (root.name == "Main Camera" || root.name == "Directional Light")
                    {
                        root.transform.SetParent(lighting, true);
                        continue;
                    }

                    // Strip leftover cube clutter from old Level_01/02 style scenes.
                    if (root.name.StartsWith("Cube"))
                    {
                        Object.DestroyImmediate(root);
                        continue;
                    }

                    root.transform.SetParent(environment, true);
                }
            }

            EnsureManager(managers, "GameManager", typeof(GameManager));
            EnsureManager(managers, "TimeEffectController", typeof(TimeEffectController));
            EnsureManager(managers, "CombatDirector", typeof(CombatDirector));
            EnsureManager(managers, "CurrencyWallet", typeof(CurrencyWallet));
            EnsureManager(managers, "ExperienceSystem", typeof(ExperienceSystem));

            if (navigation != null && navigation.GetComponentInChildren<NavMeshSurface>(true) == null)
            {
                var navGo = new GameObject("NavMeshSurface");
                navGo.transform.SetParent(navigation, false);
                var surface = navGo.AddComponent<NavMeshSurface>();
                surface.collectObjects = CollectObjects.All;
            }

            if (GameObject.FindGameObjectWithTag("Player") == null && playerPrefab != null && entities != null)
            {
                var spawn = new GameObject("PlayerSpawnPoint");
                spawn.transform.SetParent(entities, false);
                spawn.transform.position = new Vector3(0f, 0.1f, 0f);

                var playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                playerInstance.name = "Player";
                playerInstance.transform.SetParent(entities, false);
                playerInstance.transform.position = spawn.transform.position;
                playerInstance.tag = "Player";
            }

            if (entities != null && entities.Find("Enemy_Melee") == null)
                PlaceGreyboxEnemy(entities, levelIndex);
            if (entities != null && entities.Find("Boss") == null)
                PlaceBoss(entities, levelIndex);
            if (interactables != null && interactables.GetComponentInChildren<InteractableChest>(true) == null)
                PlaceChest(interactables, new Vector3(4f, 0f, 4f));
            if (interactables != null && interactables.GetComponentInChildren<ZoneTransitionPortal>(true) == null)
                PlacePortal(interactables, levelIndex);

            if (ui != null && ui.GetComponentInChildren<HUDController>(true) == null)
                BuildMinimalHud(ui);

            if (lighting != null && lighting.GetComponentInChildren<SimpleIsometricCameraFollow>(true) == null)
            {
                var follow = new GameObject("IsometricFollowRig");
                follow.transform.SetParent(lighting, false);
                follow.AddComponent<SimpleIsometricCameraFollow>();
            }

            if (lighting != null)
            {
                var cam = Camera.main;
                if (cam != null && cam.GetComponent<IsometricCameraShake>() == null)
                    cam.gameObject.AddComponent<IsometricCameraShake>();
            }

            var surfaces = Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var s in surfaces)
                s.BuildNavMesh();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Tools/The Last Sasak/Wire Greybox TestArea")]
        public static void WireGreyboxTestArea()
        {
            string path = $"{GreyboxFolder}/Greybox_TestArea.unity";
            if (!File.Exists(path))
            {
                Debug.LogWarning("[TLS] Greybox_TestArea missing.");
                return;
            }

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                ExtractCanonicalPlayerPrefab();
                playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            }

            string previous = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            // Rebuild hierarchy headers if missing.
            if (GameObject.Find("--- MANAGERS ---") == null)
            {
                // Parent existing roots under ENVIRONMENT except camera/light.
                OrganizeEmptyHeaders(out Transform managers, out Transform environment, out Transform navigation,
                    out Transform entities, out Transform interactables, out Transform lighting, out Transform ui);

                foreach (var root in scene.GetRootGameObjects().ToArray())
                {
                    if (root.name.StartsWith("---"))
                        continue;
                    if (root.name == "Main Camera" || root.name == "Directional Light")
                    {
                        root.transform.SetParent(lighting, true);
                        continue;
                    }

                    root.transform.SetParent(environment, true);
                }

                EnsureManager(managers, "GameManager", typeof(GameManager));
                EnsureManager(managers, "TimeEffectController", typeof(TimeEffectController));
                EnsureManager(managers, "CombatDirector", typeof(CombatDirector));
                EnsureManager(managers, "CurrencyWallet", typeof(CurrencyWallet));
                EnsureManager(managers, "ExperienceSystem", typeof(ExperienceSystem));

                var navGo = new GameObject("NavMeshSurface");
                navGo.transform.SetParent(navigation, false);
                var surface = navGo.AddComponent<NavMeshSurface>();
                surface.collectObjects = CollectObjects.All;

                if (playerPrefab != null && GameObject.FindGameObjectWithTag("Player") == null)
                {
                    var playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                    playerInstance.name = "Player";
                    playerInstance.transform.SetParent(entities, false);
                    playerInstance.transform.position = new Vector3(0f, 0.1f, 0f);
                    playerInstance.tag = "Player";
                }

                PlaceGreyboxEnemy(entities, 0);
                PlaceChest(interactables, new Vector3(5f, 0f, 0f));
                PlaceWeaponRack(interactables, new Vector3(-5f, 0f, 0f));
                BuildMinimalHud(ui);

                var follow = new GameObject("IsometricFollowRig");
                follow.transform.SetParent(lighting, false);
                follow.AddComponent<SimpleIsometricCameraFollow>();

                surface.BuildNavMesh();
            }
            else
            {
                // Ensure player exists.
                if (GameObject.FindGameObjectWithTag("Player") == null && playerPrefab != null)
                {
                    var entities = GameObject.Find("--- ENTITIES ---")?.transform;
                    var playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                    playerInstance.name = "Player";
                    if (entities != null)
                        playerInstance.transform.SetParent(entities, false);
                    playerInstance.transform.position = new Vector3(0f, 0.1f, 0f);
                    playerInstance.tag = "Player";
                }

                var surface = Object.FindFirstObjectByType<NavMeshSurface>();
                surface?.BuildNavMesh();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (!string.IsNullOrEmpty(previous))
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

            Debug.Log("[TLS] Greybox_TestArea wired with Player/HUD/enemies/chest/NavMesh.");
        }

        [MenuItem("Tools/The Last Sasak/Bake Playable NavMeshes")]
        public static void BakePlayableNavMeshes()
        {
            string[] paths =
            {
                $"{GreyboxFolder}/Greybox_TestArea.unity",
                $"{LevelsFolder}/Level_01.unity",
                $"{LevelsFolder}/Level_02.unity",
                $"{LevelsFolder}/Level_03.unity",
                $"{LevelsFolder}/Level_04.unity",
                $"{LevelsFolder}/Level_05.unity",
            };

            string previous = SceneManager.GetActiveScene().path;
            var sb = new StringBuilder();
            sb.AppendLine("=== NavMesh Bake ===");

            foreach (string path in paths)
            {
                if (!File.Exists(path))
                {
                    sb.AppendLine($"MISSING: {path}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var surfaces = Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (surfaces.Length == 0)
                {
                    var nav = GameObject.Find("--- NAVIGATION ---");
                    var go = new GameObject("NavMeshSurface");
                    if (nav != null)
                        go.transform.SetParent(nav.transform, false);
                    var created = go.AddComponent<NavMeshSurface>();
                    created.collectObjects = CollectObjects.All;
                    surfaces = new[] { created };
                }

                foreach (var s in surfaces)
                    s.BuildNavMesh();

                var tri = NavMesh.CalculateTriangulation();
                int verts = tri.vertices != null ? tri.vertices.Length : 0;
                sb.AppendLine($"{path} surfaces={surfaces.Length} verts={verts}");
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            if (!string.IsNullOrEmpty(previous) && File.Exists(previous))
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

            Debug.Log(sb.ToString());
        }

        [MenuItem("Tools/The Last Sasak/Validate Project")]
        [MenuItem("The Last Sasak/Integration/T-124 Validate Project (Unifier)")]
        public static void ValidateProject()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== TLS Validation (T-124) ===");

            int weaponCount = AssetDatabase.FindAssets("t:WeaponDefinitionSO", new[] { "Assets/_Project/Data/Weapons" }).Length;
            int armorCount = AssetDatabase.FindAssets("t:ArmorDefinitionSO", new[] { "Assets/_Project/Data/Armors" }).Length;
            int artifactCount = AssetDatabase.FindAssets("t:ArtifactDefinitionSO", new[] { "Assets/_Project/Data/Artifacts" }).Length;
            int enemyCount = AssetDatabase.FindAssets("t:EnemyDefinitionSO", new[] { "Assets/_Project/Data/Enemies" }).Length;
            int bossCount = AssetDatabase.FindAssets("t:EnemyDefinitionSO", new[] { "Assets/_Project/Data/Bosses" }).Length;
            int comboCount = AssetDatabase.FindAssets("t:AttackComboSO", new[] { "Assets/_Project/Data" }).Length;
            int chunkCount = AssetDatabase.FindAssets("t:ChunkMetadataSO", new[] { "Assets/_Project/Data" }).Length;
            int jampiCount = AssetDatabase.FindAssets("t:JampiDefinitionSO", new[] { "Assets/_Project/Data" }).Length;
            sb.AppendLine($"Weapons={weaponCount} Armors={armorCount} Artifacts={artifactCount} Enemies={enemyCount} Bosses={bossCount}");
            sb.AppendLine($"AttackComboSO={comboCount} ChunkMetadataSO={chunkCount} JampiDefinitionSO={jampiCount}");
            sb.AppendLine($"PlayerPrefabExists={AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) != null}");
            sb.AppendLine($"PlayerCanonicalExists={AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player_Canonical.prefab") != null}");
            sb.AppendLine($"PoolCatalogExists={AssetDatabase.LoadAssetAtPath<PoolCatalogSO>("Assets/_Project/Data/Systems/PoolCatalog_VS_Baseline.asset") != null}");
            sb.AppendLine($"Level01Exists={AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/_Project/Data/Levels/LVL-01_Hutan_Kesultanan.asset") != null}");
            bool hitstopSchedulerExists = System.Type.GetType("TheLastSasak.Combat.HitstopScheduler, Assembly-CSharp") != null;
            bool damageResolverExists = System.Type.GetType("DamageResolver, Assembly-CSharp") != null;
            sb.AppendLine($"HitstopSchedulerTypeExists={hitstopSchedulerExists}");
            sb.AppendLine($"DamageResolverTypeExists={damageResolverExists}");
            if (comboCount == 0 || chunkCount == 0)
                sb.AppendLine("WARN: run The Last Sasak/Integration/T-124 Generate All Remake Databases");

            string[] paths =
            {
                $"{GreyboxFolder}/Greybox_TestArea.unity",
                $"{LevelsFolder}/Level_01.unity",
                $"{LevelsFolder}/Level_02.unity",
                $"{LevelsFolder}/Level_03.unity",
                $"{LevelsFolder}/Level_04.unity",
                $"{LevelsFolder}/Level_05.unity",
                CombatTestPath
            };

            string previous = SceneManager.GetActiveScene().path;
            foreach (string path in paths)
            {
                if (!File.Exists(path))
                {
                    sb.AppendLine($"MISSING SCENE: {path}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int missing = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var c in root.GetComponentsInChildren<Component>(true))
                    {
                        if (c == null)
                            missing++;
                    }
                }

                var tri = NavMesh.CalculateTriangulation();
                int verts = tri.vertices != null ? tri.vertices.Length : 0;
                bool hasPlayer = GameObject.FindGameObjectWithTag("Player") != null || GameObject.Find("Player") != null;
                sb.AppendLine($"{Path.GetFileName(path)} missingScripts={missing} navVerts={verts} hasPlayer={hasPlayer}");
            }

            if (!string.IsNullOrEmpty(previous) && File.Exists(previous))
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

            Debug.Log(sb.ToString());
        }

        // SimpleIsometricCameraFollow lives in runtime Scripts/Camera.

        static void OrganizeEmptyHeaders(
            out Transform managers, out Transform environment, out Transform navigation,
            out Transform entities, out Transform interactables, out Transform lighting, out Transform ui)
        {
            managers = CreateHeader("--- MANAGERS ---");
            environment = CreateHeader("--- ENVIRONMENT ---");
            navigation = CreateHeader("--- NAVIGATION ---");
            entities = CreateHeader("--- ENTITIES ---");
            interactables = CreateHeader("--- INTERACTABLES ---");
            lighting = CreateHeader("--- LIGHTING & CAMERA ---");
            ui = CreateHeader("--- UI ---");
        }

        static Transform CreateHeader(string name)
        {
            var go = new GameObject(name);
            go.transform.position = Vector3.zero;
            return go.transform;
        }

        static void EnsureManager(Transform parent, string name, System.Type type)
        {
            var existing = Object.FindFirstObjectByType(type) as Component;
            if (existing != null)
            {
                if (parent != null)
                    existing.transform.SetParent(parent, true);
                return;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent(type);
        }

        static void PlaceGreyboxEnemy(Transform entities, int levelIndex)
        {
            string prefabPath = "Assets/_Project/Prefabs/Greybox/Enemy_Melee.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
                return;

            var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            enemy.name = "Enemy_Melee";
            enemy.transform.SetParent(entities, false);
            enemy.transform.position = new Vector3(6f, 0f, 6f);

            // Swap EnemyController -> Brain stack if needed.
            ReplaceEnemyController(enemy);

            string[] enemyIds =
            {
                "Assets/_Project/Data/Enemies/ENM-101_Beruang_Karat.asset",
                "Assets/_Project/Data/Enemies/ENM-201_Skeleton_Tambang.asset",
                "Assets/_Project/Data/Enemies/ENM-301_Badak_Cula_Baja.asset",
                "Assets/_Project/Data/Enemies/ENM-401_Kupu-kupu_Bara.asset",
                "Assets/_Project/Data/Enemies/ENM-403_Garuda_Wisha_Kecil.asset"
            };
            int idx = Mathf.Clamp(levelIndex, 0, enemyIds.Length - 1);
            var def = AssetDatabase.LoadAssetAtPath<EnemyDefinitionSO>(enemyIds[idx]);
            AssignEnemyDefinition(enemy, def);
        }

        static void PlaceBoss(Transform entities, int levelIndex)
        {
            string prefabPath = "Assets/_Project/Prefabs/Greybox/Boss_Placeholder.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
                return;

            var boss = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            boss.name = "Boss";
            boss.transform.SetParent(entities, false);
            boss.transform.position = new Vector3(12f, 0f, 12f);
            ReplaceEnemyController(boss);
            if (boss.GetComponent<BossPhaseController>() == null)
                boss.AddComponent<BossPhaseController>();

            string[] bossIds =
            {
                "Assets/_Project/Data/Bosses/BOS-100_Patih_Wanara.asset",
                "Assets/_Project/Data/Bosses/BOS-200_Raja_Purba_Sumba.asset",
                "Assets/_Project/Data/Bosses/BOS-300_Mahesa_Sura_Karat.asset",
                "Assets/_Project/Data/Bosses/BOS-400_Jatayu_Karat.asset",
                "Assets/_Project/Data/Bosses/BOS-500_Selak_Gumi.asset"
            };
            int idx = Mathf.Clamp(levelIndex, 0, bossIds.Length - 1);
            var def = AssetDatabase.LoadAssetAtPath<EnemyDefinitionSO>(bossIds[idx]);
            AssignEnemyDefinition(boss, def);

            var phase = boss.GetComponent<BossPhaseController>();
            if (phase != null && def != null)
            {
                var so = new SerializedObject(phase);
                var prop = so.FindProperty("definitionOverride");
                if (prop != null)
                {
                    prop.objectReferenceValue = def;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        static void AssignEnemyDefinition(GameObject enemy, EnemyDefinitionSO def)
        {
            if (enemy == null || def == null)
                return;

            var brain = enemy.GetComponent<EnemyBrain>();
            if (brain == null)
                return;

            var so = new SerializedObject(brain);
            SerializedProperty prop = so.FindProperty("definition");
            if (prop != null)
            {
                prop.objectReferenceValue = def;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void PlaceChest(Transform parent, Vector3 pos)
        {
            string path = "Assets/_Project/Prefabs/Greybox/InteractableChest.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                return;
            var chest = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            chest.transform.SetParent(parent, false);
            chest.transform.position = pos;
        }

        static void PlaceWeaponRack(Transform parent, Vector3 pos)
        {
            var rack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rack.name = "WeaponArmorRack";
            rack.transform.SetParent(parent, false);
            rack.transform.position = pos + Vector3.up * 0.5f;
            rack.transform.localScale = new Vector3(2f, 1f, 0.4f);
        }

        static void PlacePortal(Transform parent, int levelIndex)
        {
            var portal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            portal.name = "ZoneTransitionPortal";
            Object.DestroyImmediate(portal.GetComponent<Collider>());
            var col = portal.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.2f;
            portal.transform.SetParent(parent, false);
            portal.transform.position = new Vector3(-8f, 0.05f, 0f);
            portal.transform.localScale = new Vector3(2f, 0.05f, 2f);

            var zone = portal.AddComponent<ZoneTransitionPortal>();
            var so = new SerializedObject(zone);
            string next = levelIndex >= 4 ? "Hub" : $"Level_0{levelIndex + 2}";
            // levelIndex 0 -> Level_02, ... 4 -> Hub
            if (levelIndex >= 4)
                next = "Hub";
            else
                next = $"Level_0{levelIndex + 2}";
            so.FindProperty("targetSceneName").stringValue = next;
            so.FindProperty("promptText").stringValue = $"[E] To {next}";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildMinimalHud(Transform uiParent)
        {
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(uiParent, false);
                es.AddComponent<EventSystem>();
                // Prefer Input System UI module when available; fall back to standalone.
                var inputSysType = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (inputSysType != null)
                    es.AddComponent(inputSysType);
                else
                    es.AddComponent<StandaloneInputModule>();
            }

            var hudGo = new GameObject("GameplayHUD");
            hudGo.transform.SetParent(uiParent, false);
            var canvas = hudGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            hudGo.AddComponent<GraphicRaycaster>();
            var hud = hudGo.AddComponent<HUDController>();

            var hpText = CreateUiText(hudGo.transform, "HPLabel", new Vector2(20, -20), "HP");
            var souls = CreateUiText(hudGo.transform, "SoulsLabel", new Vector2(20, -50), "Souls 0");
            var exp = CreateUiText(hudGo.transform, "ExpLabel", new Vector2(20, -80), "Lv 1");
            var prompt = CreateUiText(hudGo.transform, "PromptLabel", new Vector2(20, -110), "");

            var so = new SerializedObject(hud);
            so.FindProperty("SoulsLabel").objectReferenceValue = souls;
            so.FindProperty("ExpLabel").objectReferenceValue = exp;
            so.FindProperty("RoomLabel").objectReferenceValue = prompt;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Text CreateUiText(Transform parent, string name, Vector2 anchoredPos, string value)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = value;
            text.fontSize = 18;
            text.color = Color.white;
            var rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(420f, 28f);
            return text;
        }

        static void ReplaceEnemyController(GameObject enemy)
        {
            var legacy = enemy.GetComponent("EnemyController");
            if (legacy != null)
                Object.DestroyImmediate(legacy);

            if (enemy.GetComponent<EnemyBrain>() == null)
                enemy.AddComponent<EnemyBrain>();
            if (enemy.GetComponent<EnemyArchetypeBehaviour>() == null)
                enemy.AddComponent<EnemyArchetypeBehaviour>();
            if (enemy.GetComponent<Health>() == null)
                enemy.AddComponent<Health>();
            if (enemy.GetComponent<StaggerComponent>() == null)
                enemy.AddComponent<StaggerComponent>();
        }

        static void MigrateEnemyPrefabsOffEnemyController(StringBuilder report)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var legacy = root.GetComponent("EnemyController");
                    if (legacy == null && root.GetComponentInChildren(System.Type.GetType("EnemyController, Assembly-CSharp"), true) == null)
                        continue;

                    ReplaceEnemyController(root);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    report.AppendLine("Updated prefab off EnemyController: " + path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        static void DeleteAssetIfExists(string path, StringBuilder report)
        {
            if (!File.Exists(path) && !AssetDatabase.LoadAssetAtPath<Object>(path))
                return;
            if (AssetDatabase.DeleteAsset(path))
                report.AppendLine("Deleted " + path);
        }
    }
}
