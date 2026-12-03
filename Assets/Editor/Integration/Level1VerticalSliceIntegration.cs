using System.Collections.Generic;
using System.Text;
using TheLastSasak.Combat;
using TheLastSasak.Core;
using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.Enemy;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Presentation;
using TheLastSasak.Progression;
using TheLastSasak.Systems.Progression;
using TheLastSasak.UI.Draft;
using TheLastSasak.World;
using TheLastSasak.World.Budgets;
using TheLastSasak.World.Events;
using TheLastSasak.World.Generation;
using TheLastSasak.World.Interactables;
using TheLastSasak.World.Spawning;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastSasak.Editor.Integration
{
    /// <summary>
    /// T-123 — Level 1 Vertical Slice + Hub scene integration (P1 / §44.2 / §23.2 / §40.1).
    /// Creates Hub + Level1_VerticalSlice scenes, special interactable prefabs, wires progression managers.
    /// Idempotent; preserves scene/prefab .meta GUIDs when assets already exist.
    /// </summary>
    public static class Level1VerticalSliceIntegration
    {
        public const string HubScenePath = "Assets/_Project/Scenes/Hub.unity";
        public const string Level1ScenePath = "Assets/_Project/Scenes/Level1_VerticalSlice.unity";
        public const string LevelConfigPath = "Assets/_Project/Data/Levels/LVL-01_Hutan_Kesultanan.asset";

        public const string VendorPrefabPath = "Assets/_Project/Prefabs/Interactables/Vendor.prefab";
        public const string RelicAltarPrefabPath = "Assets/_Project/Prefabs/Interactables/RelicAltar.prefab";
        public const string EvolutionAltarPrefabPath = "Assets/_Project/Prefabs/Interactables/EvolutionAltar.prefab";

        const string MenuIntegrate = "The Last Sasak/Integration/T-123 Level1 Vertical Slice Integration";
        const string MenuValidate = "The Last Sasak/Integration/T-123 Validate Level1 Vertical Slice";

        [MenuItem(MenuIntegrate)]
        public static void Execute()
        {
            // Automation-safe: never block on a modal save prompt (T-120..T-128 pipeline).
            EditorSceneManager.SaveOpenScenes();

            string previous = SceneManager.GetActiveScene().path;
            var report = new StringBuilder();
            report.AppendLine("[T-123] Level 1 Vertical Slice / Hub Integration");

            SasakEditorPaths.EnsureFolder("Assets/_Project/Scenes");
            SasakEditorPaths.EnsureFolder("Assets/_Project/Prefabs/Interactables");
            SasakFolderMaterialSetup.Execute();

            BuildSpecialInteractablePrefabs(report);
            EnsureScene(HubScenePath, BuildHubScene, report);
            EnsureScene(Level1ScenePath, BuildLevel1Scene, report);
            WireMainMenuSceneRefs(report);
            EnsureBuildSettings(report);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(previous))
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

            Debug.Log(report.ToString());
        }

        [MenuItem(MenuValidate)]
        public static void Validate()
        {
            var report = new StringBuilder();
            report.AppendLine("[T-123] Validation");
            bool ok = true;

            ok &= AssetExists(HubScenePath, report);
            ok &= AssetExists(Level1ScenePath, report);
            ok &= AssetExists(VendorPrefabPath, report);
            ok &= AssetExists(RelicAltarPrefabPath, report);
            ok &= AssetExists(EvolutionAltarPrefabPath, report);
            ok &= AssetExists(EnemyLootPrefabRemakePass.GreedBellPath, report);
            ok &= AssetExists(LevelConfigPath, report);

            // Build settings
            bool hubInBuild = false;
            bool levelInBuild = false;
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path == HubScenePath && s.enabled) hubInBuild = true;
                if (s.path == Level1ScenePath && s.enabled) levelInBuild = true;
            }

            if (!hubInBuild)
            {
                report.AppendLine("  ERROR Hub not in EditorBuildSettings");
                ok = false;
            }

            if (!levelInBuild)
            {
                report.AppendLine("  ERROR Level1_VerticalSlice not in EditorBuildSettings");
                ok = false;
            }

            // Spot-check Level1 managers
            string previous = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(Level1ScenePath, OpenSceneMode.Single);
            ok &= Object.FindFirstObjectByType<ChunkMapGenerator>() != null || Warn(report, "ChunkMapGenerator missing");
            ok &= Object.FindFirstObjectByType<BuildDraftManager>() != null || Warn(report, "BuildDraftManager missing");
            ok &= Object.FindFirstObjectByType<WeaponEvolutionResolver>() != null || Warn(report, "WeaponEvolutionResolver missing");
            ok &= Object.FindFirstObjectByType<LootEconomyManager>() != null || Warn(report, "LootEconomyManager missing");
            ok &= Object.FindFirstObjectByType<GreedBellController>() != null || Warn(report, "GreedBellController missing");
            ok &= Object.FindFirstObjectByType<VendorController>() != null || Warn(report, "VendorController missing");
            ok &= Object.FindFirstObjectByType<RelicAltarController>() != null || Warn(report, "RelicAltarController missing");
            ok &= Object.FindFirstObjectByType<EvolutionAltarController>() != null || Warn(report, "EvolutionAltarController missing");
            EditorSceneManager.CloseScene(scene, true);

            if (!string.IsNullOrEmpty(previous) && previous != Level1ScenePath)
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

            if (ok)
                Debug.Log(report + "PASS");
            else
                Debug.LogError(report + "FAIL — re-run T-123 Integration");
        }

        static bool Warn(StringBuilder report, string msg)
        {
            report.AppendLine("  ERROR " + msg);
            return false;
        }

        static bool AssetExists(string path, StringBuilder report)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
                return true;
            report.AppendLine("  ERROR missing " + path);
            return false;
        }

        static void EnsureScene(string path, System.Action<StringBuilder> builder, StringBuilder report)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                builder(report);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                report.AppendLine($"  updated existing scene {path}");
            }
            else
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                builder(report);
                EditorSceneManager.SaveScene(scene, path);
                report.AppendLine($"  created scene {path}");
            }
        }

        static void BuildHubScene(StringBuilder report)
        {
            EnsureLighting();
            Material grey = LoadMat("M_Grey_Structure");
            Material green = LoadMat("M_Green_Player");
            Material blue = LoadMat("M_Blue_Interactable");

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "HubFloor";
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.transform.localScale = new Vector3(24f, 0.5f, 24f);
            if (grey != null) floor.GetComponent<Renderer>().sharedMaterial = grey;

            Transform managers = EnsureRoot("--- MANAGERS ---");
            EnsureManager<GameStateController>(managers, "GameStateController");
            EnsureManager<RunDirector>(managers, "RunDirector");
            EnsureManager<TimeScaleCoordinator>(managers, "TimeScaleCoordinator");
            EnsureManager<CurrencyWallet>(managers, "CurrencyWallet");
            EnsureManager<LootEconomyManager>(managers, "LootEconomyManager");

            WireGameStateScenes(Object.FindFirstObjectByType<GameStateController>(), report);

            // Hub player spawn marker (green)
            var spawn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spawn.name = "PlayerSpawn";
            spawn.transform.position = new Vector3(0f, 0.5f, 0f);
            spawn.transform.localScale = new Vector3(1f, 0.5f, 1f);
            Object.DestroyImmediate(spawn.GetComponent<Collider>());
            if (green != null) spawn.GetComponent<Renderer>().sharedMaterial = green;

            // Run start portal
            var portalGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            portalGo.name = "StartRunPortal";
            portalGo.transform.position = new Vector3(0f, 1f, 8f);
            portalGo.transform.localScale = new Vector3(2f, 2f, 0.4f);
            if (blue != null) portalGo.GetComponent<Renderer>().sharedMaterial = blue;
            var portal = portalGo.AddComponent<ZoneTransitionPortal>();
            var pso = new SerializedObject(portal);
            // Best-effort: set common string fields if present
            SerializedProperty target = pso.FindProperty("targetSceneName")
                                       ?? pso.FindProperty("TargetSceneName")
                                       ?? pso.FindProperty("runSceneName");
            if (target != null && target.propertyType == SerializedPropertyType.String)
            {
                target.stringValue = "Level1_VerticalSlice";
                pso.ApplyModifiedPropertiesWithoutUndo();
            }

            EnsureEventSystem();
            EnsureBasicCanvas("HubCanvas");
            report.AppendLine("  Hub scene managers + spawn + StartRunPortal");
        }

        static void BuildLevel1Scene(StringBuilder report)
        {
            EnsureLighting();
            Material grey = LoadMat("M_Grey_Structure");
            Material red = LoadMat("M_Red_Hazard");

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "RouteGround";
            floor.transform.position = new Vector3(0f, -0.2f, 40f);
            floor.transform.localScale = new Vector3(28f, 0.4f, 120f);
            if (grey != null) floor.GetComponent<Renderer>().sharedMaterial = grey;
            GameplayLayers.TrySet(floor, GameplayLayers.Environment);

            Transform managers = EnsureRoot("--- MANAGERS ---");
            Transform entities = EnsureRoot("--- ENTITIES ---");
            Transform lighting = EnsureRoot("--- LIGHTING & CAMERA ---");
            Transform specials = EnsureRoot("--- SPECIALS ---");

            // Core + P0 stack
            EnsureManager<GameStateController>(managers, "GameStateController");
            EnsureManager<RunDirector>(managers, "RunDirector");
            EnsureManager<TimeScaleCoordinator>(managers, "TimeScaleCoordinator");
            EnsureManager<HitstopScheduler>(managers, "HitstopScheduler");
            var combat = EnsureManager<CombatSystem>(managers, "CombatSystem");
            if (combat.GetComponent<DamageResolver>() == null)
                combat.AddComponent<DamageResolver>();
            EnsureManager<PoolManager>(managers, "PoolManager");
            EnsureManager<EnemySpawnBudget>(managers, "EnemySpawnBudget");
            EnsureManager<ProjectileSpawnBudget>(managers, "ProjectileSpawnBudget");
            EnsureManager<LootSpawnBudget>(managers, "LootSpawnBudget");
            EnsureManager<AttackTokenDirector>(managers, "AttackTokenDirector");
            EnsureManager<EncounterDirector>(managers, "EncounterDirector");
            EnsureManager<WaveDirector>(managers, "WaveDirector");
            EnsureManager<CinematicActionController>(managers, "CinematicActionController");
            EnsureManager<ExperienceSystem>(managers, "ExperienceSystem");
            EnsureManager<CurrencyWallet>(managers, "CurrencyWallet");

            // P1 progression
            EnsureManager<BuildDraftManager>(managers, "BuildDraftManager");
            EnsureManager<WeaponEvolutionResolver>(managers, "WeaponEvolutionResolver");
            EnsureManager<LootEconomyManager>(managers, "LootEconomyManager");
            EnsureManager<AnomalyTickScheduler>(managers, "AnomalyTickScheduler");
            EnsureManager<DisorderResolver>(managers, "DisorderResolver");

            // Chunk pipeline
            var mapGo = EnsureManager<ChunkMapGenerator>(managers, "ChunkMapGenerator");
            EnsureManager<ChunkStreamingController>(managers, "ChunkStreamingController");
            WireChunkMapFromLevelConfig(mapGo.GetComponent<ChunkMapGenerator>(), report);
            WireProgressionManagers(report);
            WireGameStateScenes(Object.FindFirstObjectByType<GameStateController>(), report);

            // Player (scene-owned)
            EnsurePlayer(entities, report);

            // Camera
            EnsureCamera(lighting, report);

            // Specials: Vendor (ZII), Relic (ZII/III), Evolution (ZIII), Greed Bell (ZII)
            PlaceSpecial(specials, VendorPrefabPath, "Vendor", new Vector3(-6f, 0f, 28f), report);
            PlaceSpecial(specials, RelicAltarPrefabPath, "RelicAltar", new Vector3(6f, 0f, 55f), report);
            PlaceSpecial(specials, EvolutionAltarPrefabPath, "EvolutionAltar", new Vector3(0f, 0f, 78f), report);
            PlaceSpecial(specials, EnemyLootPrefabRemakePass.GreedBellPath, "GreedBell", new Vector3(0f, 0f, 32f), report);

            // Zone portals
            PlaceZonePortal(specials, "Portal_ZoneI_to_II", new Vector3(0f, 1f, 18f), report);
            PlaceZonePortal(specials, "Portal_ZoneII_to_III", new Vector3(0f, 1f, 48f), report);
            PlaceZonePortal(specials, "Portal_BossApproach", new Vector3(0f, 1f, 88f), report);

            // Boss marker (red)
            var bossMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bossMarker.name = "BossArenaMarker";
            bossMarker.transform.SetParent(specials, false);
            bossMarker.transform.position = new Vector3(0f, 0.05f, 100f);
            bossMarker.transform.localScale = new Vector3(14f, 0.05f, 14f);
            Object.DestroyImmediate(bossMarker.GetComponent<Collider>());
            if (red != null) bossMarker.GetComponent<Renderer>().sharedMaterial = red;

            EnsureEventSystem();
            EnsureBasicCanvas("HUD");
            var hudGo = GameObject.Find("HUD");
            if (hudGo != null && hudGo.GetComponent<HUDController>() == null)
                hudGo.AddComponent<HUDController>();
            if (hudGo != null && hudGo.GetComponentInChildren<LevelUpDraftUI>(true) == null)
            {
                var draftPanel = new GameObject("LevelUpDraftUI", typeof(RectTransform));
                draftPanel.transform.SetParent(hudGo.transform, false);
                draftPanel.AddComponent<LevelUpDraftUI>();
            }

            report.AppendLine("  Level1_VerticalSlice managers + specials + portals wired");
        }

        static void BuildSpecialInteractablePrefabs(StringBuilder report)
        {
            Material blue = LoadMat("M_Blue_Interactable");
            BuildInteractablePrefab(VendorPrefabPath, "Vendor", typeof(VendorController), blue, report);
            BuildInteractablePrefab(RelicAltarPrefabPath, "RelicAltar", typeof(RelicAltarController), blue, report);
            BuildInteractablePrefab(EvolutionAltarPrefabPath, "EvolutionAltar", typeof(EvolutionAltarController), blue, report);

            // Wire catalog refs on prefabs
            WireVendorPrefab(report);
            WireAltarPrefab(RelicAltarPrefabPath, EvolutionAltarSite.RelicAltarZoneII, report);
            WireAltarPrefab(EvolutionAltarPrefabPath, EvolutionAltarSite.RelicForgeZoneIII, report);
        }

        static void BuildInteractablePrefab(
            string path,
            string name,
            System.Type componentType,
            Material mat,
            StringBuilder report)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                // Upgrade existing
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool dirty = false;
                    if (root.GetComponent(componentType) == null)
                    {
                        root.AddComponent(componentType);
                        dirty = true;
                    }

                    if (root.transform.Find("Visual") == null)
                    {
                        CreateInteractableVisual(root.transform, mat);
                        dirty = true;
                    }

                    if (root.GetComponent<Collider>() == null)
                    {
                        var col = root.AddComponent<BoxCollider>();
                        col.isTrigger = true;
                        col.size = new Vector3(1.6f, 1.6f, 1.6f);
                        col.center = new Vector3(0f, 0.8f, 0f);
                        dirty = true;
                    }

                    if (dirty)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        report.AppendLine($"  upgraded {path}");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }

                return;
            }

            var go = new GameObject(name);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.6f, 1.6f, 1.6f);
            box.center = new Vector3(0f, 0.8f, 0f);
            go.AddComponent(componentType);
            CreateInteractableVisual(go.transform, mat);
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            report.AppendLine($"  built {path}");
        }

        static void CreateInteractableVisual(Transform root, Material mat)
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(visual.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            body.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
            if (mat != null)
                body.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static void WireVendorPrefab(StringBuilder report)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(VendorPrefabPath);
            try
            {
                var vendor = root.GetComponent<VendorController>();
                if (vendor == null) return;
                var so = new SerializedObject(vendor);
                var economy = AssetDatabase.LoadAssetAtPath<DinarEconomyConfigSO>(
                    SasakEditorPaths.ProgressionConfigs + "/CFG-VS_DinarEconomy.asset");
                SetRef(so, "economyConfig", economy);
                // Prefer first stamp asset if present
                string[] stampGuids = AssetDatabase.FindAssets("t:StampDefinitionSO", new[] { SasakEditorPaths.ProgressionStamps });
                if (stampGuids.Length > 0)
                {
                    var stamp = AssetDatabase.LoadAssetAtPath<StampDefinitionSO>(
                        AssetDatabase.GUIDToAssetPath(stampGuids[0]));
                    SetRef(so, "stampForSale", stamp);
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, VendorPrefabPath);
                report.AppendLine("  wired Vendor economy/stamp");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void WireAltarPrefab(string path, EvolutionAltarSite site, StringBuilder report)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Component altar = (Component)root.GetComponent<RelicAltarController>()
                                  ?? root.GetComponent<EvolutionAltarController>();
                if (altar == null) return;
                var so = new SerializedObject(altar);
                SerializedProperty siteProp = so.FindProperty("altarSite");
                if (siteProp != null)
                    siteProp.enumValueIndex = (int)site;

                // Evolution catalog
                string[] evoGuids = AssetDatabase.FindAssets("t:WeaponEvolutionDefinitionSO", new[] { SasakEditorPaths.ProgressionEvolutions });
                if (evoGuids.Length > 0)
                {
                    SerializedProperty catalog = so.FindProperty("evolutionCatalog");
                    if (catalog != null && catalog.isArray)
                    {
                        catalog.arraySize = evoGuids.Length;
                        for (int i = 0; i < evoGuids.Length; i++)
                        {
                            catalog.GetArrayElementAtIndex(i).objectReferenceValue =
                                AssetDatabase.LoadAssetAtPath<WeaponEvolutionDefinitionSO>(
                                    AssetDatabase.GUIDToAssetPath(evoGuids[i]));
                        }
                    }
                }

                // Jampi catalog (relic)
                SerializedProperty jampi = so.FindProperty("jampiCatalog");
                if (jampi != null && jampi.isArray)
                {
                    string[] jampiGuids = AssetDatabase.FindAssets("t:JampiDefinitionSO", new[] { SasakEditorPaths.ProgressionJampi });
                    jampi.arraySize = jampiGuids.Length;
                    for (int i = 0; i < jampiGuids.Length; i++)
                    {
                        jampi.GetArrayElementAtIndex(i).objectReferenceValue =
                            AssetDatabase.LoadAssetAtPath<JampiDefinitionSO>(
                                AssetDatabase.GUIDToAssetPath(jampiGuids[i]));
                    }
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                report.AppendLine($"  wired altar catalogs @ {path} site={site}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void WireChunkMapFromLevelConfig(ChunkMapGenerator map, StringBuilder report)
        {
            if (map == null) return;
            LevelConfigSO config = AssetDatabase.LoadAssetAtPath<LevelConfigSO>(LevelConfigPath);
            if (config == null)
            {
                report.AppendLine("  WARN missing LVL-01 — run Data/Generate Level 01 Three-Zone Config");
                return;
            }

            config.ApplyToChunkMapGenerator(map);
            map.ApplyFromLevelConfig(config);
            EditorUtility.SetDirty(map);
            report.AppendLine("  LevelConfig → ChunkMapGenerator applied");
        }

        static void WireProgressionManagers(StringBuilder report)
        {
            var draft = Object.FindFirstObjectByType<BuildDraftManager>();
            if (draft != null)
            {
                var so = new SerializedObject(draft);
                SetRef(so, "draftConfig",
                    AssetDatabase.LoadAssetAtPath<LevelUpDraftConfigSO>(
                        SasakEditorPaths.ProgressionConfigs + "/CFG-VS_LevelUpDraft.asset"));
                SetRef(so, "primaryWeapon",
                    AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>(
                        "Assets/_Project/Data/Weapons/WPN-001_Keris.asset"));
                FillObjectArray(so, "jampiCatalog",
                    AssetDatabase.FindAssets("t:JampiDefinitionSO", new[] { SasakEditorPaths.ProgressionJampi }),
                    p => AssetDatabase.LoadAssetAtPath<JampiDefinitionSO>(p));
                FillObjectArray(so, "weaponCatalog",
                    AssetDatabase.FindAssets("t:WeaponDefinitionSO", new[] { SasakEditorPaths.Weapons }),
                    p => AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>(p));
                so.ApplyModifiedPropertiesWithoutUndo();
                report.AppendLine("  wired BuildDraftManager catalogs");
            }

            var evo = Object.FindFirstObjectByType<WeaponEvolutionResolver>();
            if (evo != null)
            {
                var so = new SerializedObject(evo);
                FillObjectArray(so, "evolutionCatalog",
                    AssetDatabase.FindAssets("t:WeaponEvolutionDefinitionSO", new[] { SasakEditorPaths.ProgressionEvolutions }),
                    p => AssetDatabase.LoadAssetAtPath<WeaponEvolutionDefinitionSO>(p));
                // Common alternate field names
                FillObjectArray(so, "catalog",
                    AssetDatabase.FindAssets("t:WeaponEvolutionDefinitionSO", new[] { SasakEditorPaths.ProgressionEvolutions }),
                    p => AssetDatabase.LoadAssetAtPath<WeaponEvolutionDefinitionSO>(p));
                so.ApplyModifiedPropertiesWithoutUndo();
                report.AppendLine("  wired WeaponEvolutionResolver");
            }

            var xp = Object.FindFirstObjectByType<ExperienceSystem>();
            if (xp != null)
            {
                var so = new SerializedObject(xp);
                SetRef(so, "progressionConfig",
                    AssetDatabase.LoadAssetAtPath<XpProgressionConfigSO>(
                        SasakEditorPaths.ProgressionConfigs + "/CFG-VS_XpProgression.asset"));
                SetRef(so, "xpGemPrefab",
                    AssetDatabase.LoadAssetAtPath<GameObject>(EnemyLootPrefabRemakePass.XpGemPath));
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var wallet = Object.FindFirstObjectByType<CurrencyWallet>();
            if (wallet != null)
            {
                var so = new SerializedObject(wallet);
                SetRef(so, "economyConfig",
                    AssetDatabase.LoadAssetAtPath<DinarEconomyConfigSO>(
                        SasakEditorPaths.ProgressionConfigs + "/CFG-VS_DinarEconomy.asset"));
                SetRef(so, "dinarDefinition",
                    AssetDatabase.LoadAssetAtPath<CurrencyDefinitionSO>(
                        "Assets/_Project/Data/Economy/CUR-001_SoulsCoin.asset"));
                SetRef(so, "currencyDefinition",
                    AssetDatabase.LoadAssetAtPath<CurrencyDefinitionSO>(
                        "Assets/_Project/Data/Economy/CUR-001_SoulsCoin.asset"));
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var greed = Object.FindFirstObjectByType<GreedBellController>();
            if (greed != null)
            {
                var so = new SerializedObject(greed);
                SetRef(so, "config",
                    AssetDatabase.LoadAssetAtPath<GreedBellConfigSO>(
                        SasakEditorPaths.ProgressionConfigs + "/CFG-VS_GreedBell.asset"));
                SetRef(so, "waveDirector", Object.FindFirstObjectByType<WaveDirector>());
                SetRef(so, "encounterDirector", Object.FindFirstObjectByType<EncounterDirector>());
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void WireGameStateScenes(GameStateController gsc, StringBuilder report)
        {
            if (gsc == null) return;
            var so = new SerializedObject(gsc);
            SerializedProperty main = so.FindProperty("MainMenuScene");
            SerializedProperty hub = so.FindProperty("HubScene");
            SerializedProperty combat = so.FindProperty("CombatScene");
            SerializedProperty forest = so.FindProperty("ForestRunScene");
            if (main != null) main.stringValue = "MainMenu";
            if (hub != null) hub.stringValue = "Hub";
            if (combat != null) combat.stringValue = "EndlessArena";
            if (forest != null) forest.stringValue = "Level1_VerticalSlice";
            so.ApplyModifiedPropertiesWithoutUndo();
            report.AppendLine("  GameStateController scenes → MainMenu / Hub / EndlessArena / Level1_VerticalSlice");
        }

        static void WireMainMenuSceneRefs(StringBuilder report)
        {
            const string mainMenu = "Assets/_Project/Scenes/MainMenu.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(mainMenu) == null)
            {
                report.AppendLine("  WARN MainMenu.unity missing");
                return;
            }

            var scene = EditorSceneManager.OpenScene(mainMenu, OpenSceneMode.Single);
            var gsc = Object.FindFirstObjectByType<GameStateController>();
            if (gsc == null)
            {
                var managers = EnsureRoot("--- MANAGERS ---");
                EnsureManager<GameStateController>(managers, "GameStateController");
                EnsureManager<RunDirector>(managers, "RunDirector");
                gsc = Object.FindFirstObjectByType<GameStateController>();
            }

            WireGameStateScenes(gsc, report);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine("  MainMenu GameStateController scene names updated");
        }

        static void EnsureBuildSettings(StringBuilder report)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            EnsureBuildEntry(list, "Assets/_Project/Scenes/MainMenu.unity");
            EnsureBuildEntry(list, HubScenePath);
            EnsureBuildEntry(list, "Assets/_Project/Scenes/EndlessArena.unity");
            EnsureBuildEntry(list, Level1ScenePath);
            EditorBuildSettings.scenes = list.ToArray();
            report.AppendLine("  EditorBuildSettings includes MainMenu, Hub, EndlessArena, Level1_VerticalSlice");
        }

        static void EnsureBuildEntry(List<EditorBuildSettingsScene> list, string path)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].path == path)
                {
                    var s = list[i];
                    s.enabled = true;
                    list[i] = s;
                    return;
                }
            }

            // GUID may be empty until asset exists — Unity resolves on refresh
            list.Add(new EditorBuildSettingsScene(path, true));
        }

        static void EnsurePlayer(Transform entities, StringBuilder report)
        {
            if (Object.FindFirstObjectByType<PlayerMotor>() != null)
            {
                report.AppendLine("  kept existing Player");
                return;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                PlayerPrefabRemakePass.PlayerCanonicalPrefabPath)
                ?? AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabRemakePass.PlayerPrefabPath);
            if (prefab == null)
            {
                report.AppendLine("  WARN Player prefab missing — run T-120");
                return;
            }

            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            player.name = "Player";
            player.transform.SetParent(entities, true);
            player.transform.position = new Vector3(0f, 0.1f, 0f);
            player.tag = "Player";
            report.AppendLine("  placed Player in Level1 scene");
        }

        static void EnsureCamera(Transform lighting, StringBuilder report)
        {
            Camera main = Camera.main;
            if (main == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                go.transform.SetParent(lighting, false);
                main = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }

            if (main.GetComponent<SimpleIsometricCameraFollow>() == null)
                main.gameObject.AddComponent<SimpleIsometricCameraFollow>();
            if (main.GetComponent<AspectRatioGuard>() == null)
                main.gameObject.AddComponent<AspectRatioGuard>();
            report.AppendLine("  camera baseline OK");
        }

        static void PlaceSpecial(Transform parent, string prefabPath, string name, Vector3 pos, StringBuilder report)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            // Destroy broken placeholders anywhere under the specials root (Find is direct-child only).
            Transform[] children = parent.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                Transform t = children[i];
                if (t == null || t == parent || t.name != name)
                    continue;

                bool linked = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) != null;
                bool hasBehaviour = t.GetComponent<MonoBehaviour>() != null;
                if (linked && hasBehaviour)
                    return; // already a valid prefab instance

                Object.DestroyImmediate(t.gameObject);
                report.AppendLine($"  removed broken placeholder {name}");
                break;
            }

            GameObject instance;
            if (prefab != null)
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.name = name;
            }
            else
            {
                instance = new GameObject(name);
                report.AppendLine($"  WARN prefab missing for {name}: {prefabPath}");
            }

            instance.transform.SetParent(parent, false);
            instance.transform.position = pos;
            report.AppendLine($"  placed {name} @ {pos}");
        }

        static void PlaceZonePortal(Transform parent, string name, Vector3 pos, StringBuilder report)
        {
            if (parent.Find(name) != null)
                return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(2.5f, 2f, 0.5f);
            Material blue = LoadMat("M_Blue_Interactable");
            if (blue != null) go.GetComponent<Renderer>().sharedMaterial = blue;
            go.AddComponent<ZoneTransitionPortal>();
            report.AppendLine($"  placed {name}");
        }

        static void EnsureLighting()
        {
            if (Object.FindFirstObjectByType<Light>() != null)
                return;
            var sun = new GameObject("Directional Light");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        }

        static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null)
                return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            var inputSysType = System.Type.GetType(
                "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSysType != null)
                es.AddComponent(inputSysType);
            else
                es.AddComponent<StandaloneInputModule>();
        }

        static GameObject EnsureBasicCanvas(string name)
        {
            GameObject existing = GameObject.Find(name);
            if (existing != null)
                return existing;

            var canvasGo = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            return canvasGo;
        }

        static Transform EnsureRoot(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null)
                go = new GameObject(name);
            return go.transform;
        }

        static GameObject EnsureManager<T>(Transform parent, string name) where T : Component
        {
            T existing = Object.FindFirstObjectByType<T>();
            if (existing != null)
                return existing.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<T>();
            return go;
        }

        static Material LoadMat(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{SasakEditorPaths.Materials}/{name}.mat");

        static void SetRef(SerializedObject so, string property, Object value)
        {
            if (value == null) return;
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null) return;
            prop.objectReferenceValue = value;
        }

        static void FillObjectArray(
            SerializedObject so,
            string property,
            string[] guids,
            System.Func<string, Object> loader)
        {
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null || !prop.isArray || guids == null || guids.Length == 0)
                return;
            prop.arraySize = guids.Length;
            for (int i = 0; i < guids.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = loader(AssetDatabase.GUIDToAssetPath(guids[i]));
        }
    }
}
