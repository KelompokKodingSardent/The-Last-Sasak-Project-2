using TheLastSasak.Combat;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastSasak.EditorTools
{
    public static class SasakGreyboxLevelBuilder
    {
        static Material _grey, _red, _yellow, _green, _blue;
        static GameObject _playerPrefab, _enemyPrefab, _bossPrefab, _itemPrefab, _chestPrefab;

        [MenuItem("Tools/The Last Sasak/4. Build Greybox Levels (LVL 01-05)")]
        public static void Execute()
        {
            SasakFolderMaterialSetup.Execute();
            SasakPrefabBuilder.Execute();
            CacheAssets();

            string activePath = SceneManager.GetActiveScene().path;
            BuildTestArea();
            BuildLevel01();
            BuildLevel02();
            BuildLevel03();
            BuildLevel04();
            BuildLevel05();

            if (!string.IsNullOrEmpty(activePath) &&
                !activePath.Contains("Greybox_") &&
                System.IO.File.Exists(activePath))
            {
                EditorSceneManager.OpenScene(activePath);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TLS] Greybox scenes built under Assets/_Project/Scenes/Greybox/ (existing MainMenu/CombatTest/ForestRun/Hub untouched).");
        }

        static void CacheAssets()
        {
            _grey = LoadMat("M_Grey_Structure");
            _red = LoadMat("M_Red_Hazard");
            _yellow = LoadMat("M_Yellow_Item");
            _green = LoadMat("M_Green_Player");
            _blue = LoadMat("M_Blue_Interactable");
            _playerPrefab = LoadPrefab("Player_Isometric");
            _enemyPrefab = LoadPrefab("Enemy_Melee");
            _bossPrefab = LoadPrefab("Boss_Placeholder");
            _itemPrefab = LoadPrefab("ItemPickup");
            _chestPrefab = LoadPrefab("InteractableChest");
        }

        static Material LoadMat(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{SasakEditorPaths.Materials}/{name}.mat");

        static GameObject LoadPrefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{SasakEditorPaths.Prefabs}/{name}.prefab");

        static Scene NewGreyboxScene(string fileName)
        {
            SasakEditorPaths.EnsureFolder(SasakEditorPaths.ScenesGreybox);
            string path = $"{SasakEditorPaths.ScenesGreybox}/{fileName}.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Lighting basics
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
            camGo.transform.position = new Vector3(0f, 18f, -18f);
            camGo.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<IsometricCameraShake>();

            EditorSceneManager.SaveScene(scene, path);
            return scene;
        }

        static GameObject Folder(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null)
                go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject Box(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (mat != null)
                go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Cylinder(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (mat != null)
                go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static void Marker(string name, Vector3 pos, Material mat, Transform parent, float size = 0.8f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(size, 0.05f, size);
            if (mat != null)
                go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static void SpawnPrefab(GameObject prefab, string name, Vector3 pos, Transform parent)
        {
            if (prefab == null)
            {
                Marker(name + "_MissingPrefab", pos, _yellow, parent);
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent, true);
            instance.transform.position = pos;
        }

        static void AddNavMeshSurface(GameObject root)
        {
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            try
            {
                surface.BuildNavMesh();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[TLS] NavMesh bake skipped/failed on {root.name}: {ex.Message}");
            }
        }

        static void SaveActive(string fileName)
        {
            string path = $"{SasakEditorPaths.ScenesGreybox}/{fileName}.unity";
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path);
        }

        // ---------------- Test Area ----------------
        static void BuildTestArea()
        {
            NewGreyboxScene("Greybox_TestArea");
            var root = Folder("Greybox_TestArea_Root");
            var geo = Folder("Geometry", root.transform);
            var spawns = Folder("Spawns", root.transform);

            Box("Floor", new Vector3(0, -0.25f, 0), new Vector3(30, 0.5f, 30), _grey, geo.transform);
            // Platforms
            Box("Platform_A", new Vector3(-8, 0.75f, -8), new Vector3(4, 1.5f, 4), _grey, geo.transform);
            Box("Platform_B", new Vector3(8, 1.25f, 6), new Vector3(5, 2.5f, 3), _grey, geo.transform);
            Box("Obstacle_Wall", new Vector3(0, 1f, 4), new Vector3(6, 2f, 0.6f), _grey, geo.transform);
            Box("Cover_A", new Vector3(-4, 0.6f, 2), new Vector3(1.2f, 1.2f, 1.2f), _grey, geo.transform);
            Box("Cover_B", new Vector3(5, 0.6f, -3), new Vector3(1.5f, 1.2f, 1.5f), _grey, geo.transform);

            Marker("PlayerSpawn", new Vector3(0, 0.05f, -10), _green, spawns.transform, 1.2f);
            SpawnPrefab(_playerPrefab, "Player", new Vector3(0, 0.1f, -10), spawns.transform);
            SpawnPrefab(_enemyPrefab, "EnemySpawn_01", new Vector3(-6, 0.1f, 4), spawns.transform);
            SpawnPrefab(_enemyPrefab, "EnemySpawn_02", new Vector3(6, 0.1f, 4), spawns.transform);
            SpawnPrefab(_itemPrefab, "ItemPickup_01", new Vector3(-3, 0.4f, -2), spawns.transform);
            SpawnPrefab(_itemPrefab, "ItemPickup_02", new Vector3(3, 0.4f, -2), spawns.transform);
            SpawnPrefab(_chestPrefab, "InteractableChest", new Vector3(0, 0.1f, 8), spawns.transform);

            AddNavMeshSurface(root);
            SaveActive("Greybox_TestArea");
        }

        // ---------------- Level 01 ----------------
        static void BuildLevel01()
        {
            NewGreyboxScene("Greybox_LVL01_HutanKesultanan");
            var root = Folder("LVL01_Root");
            var z1 = Folder("Zone1_PesisirAbu", root.transform);
            var z2 = Folder("Zone2_DesaFosil", root.transform);
            var z3 = Folder("Zone3_Pelataran99Pilar", root.transform);
            var spawns = Folder("Spawns", root.transform);

            // Zone 1 volcanic beach
            Box("Beach_Floor", new Vector3(0, -0.25f, 0), new Vector3(28, 0.5f, 18), _grey, z1.transform);
            for (int i = 0; i < 6; i++)
                Cylinder($"Mangrove_{i}", new Vector3(-10 + i * 3.5f, 1.2f, 3f + (i % 2) * 2f), new Vector3(0.6f, 1.2f, 0.6f), _grey, z1.transform);

            // Zone 2 stilt houses + bridges
            Box("Elevated_Path", new Vector3(0, 2.5f, 22), new Vector3(8, 0.4f, 16), _grey, z2.transform);
            Box("StiltHouse_A", new Vector3(-6, 3.5f, 18), new Vector3(4, 2.5f, 4), _grey, z2.transform);
            Box("StiltHouse_B", new Vector3(6, 3.5f, 26), new Vector3(4, 2.5f, 4), _grey, z2.transform);
            Box("Bridge_A", new Vector3(-2, 2.7f, 18), new Vector3(4, 0.25f, 1.2f), _grey, z2.transform);
            Box("Bridge_B", new Vector3(2, 2.7f, 26), new Vector3(4, 0.25f, 1.2f), _grey, z2.transform);
            Box("Choke_Posts", new Vector3(0, 3.2f, 22), new Vector3(0.5f, 1.5f, 0.5f), _grey, z2.transform);

            // Zone 3 pillar courtyard + boss
            Box("Courtyard_Floor", new Vector3(0, -0.25f, 48), new Vector3(30, 0.5f, 30), _grey, z3.transform);
            int pillar = 0;
            for (int x = -4; x <= 4; x++)
            for (int z = -4; z <= 4; z++)
            {
                if (x == 0 && z == 0) continue;
                if ((x + z) % 2 != 0) continue;
                Cylinder($"Pillar_{pillar++}", new Vector3(x * 3f, 2f, 48 + z * 3f), new Vector3(0.7f, 2f, 0.7f), _grey, z3.transform);
            }

            Marker("PlayerSpawn", new Vector3(0, 0.05f, -6), _green, spawns.transform, 1.2f);
            SpawnPrefab(_playerPrefab, "Player", new Vector3(0, 0.1f, -6), spawns.transform);
            SpawnPrefab(_enemyPrefab, "Enemy_Z1_A", new Vector3(-4, 0.1f, 2), spawns.transform);
            SpawnPrefab(_enemyPrefab, "Enemy_Z1_B", new Vector3(5, 0.1f, 4), spawns.transform);
            SpawnPrefab(_enemyPrefab, "Enemy_Z2_A", new Vector3(-5, 2.9f, 20), spawns.transform);
            SpawnPrefab(_bossPrefab, "BOS-100_PatihWanara", new Vector3(0, 0.1f, 48), spawns.transform);
            SpawnPrefab(_chestPrefab, "Chest_Courtyard", new Vector3(10, 0.1f, 48), spawns.transform);

            AddNavMeshSurface(root);
            SaveActive("Greybox_LVL01_HutanKesultanan");
        }

        // ---------------- Level 02 ----------------
        static void BuildLevel02()
        {
            NewGreyboxScene("Greybox_LVL02_GoaPelarian");
            var root = Folder("LVL02_Root");
            var z1 = Folder("Zone1_MulutGoaRelief", root.transform);
            var z2 = Folder("Zone2_LorongTambangBeracun", root.transform);
            var z3 = Folder("Zone3_KawahButa", root.transform);
            var spawns = Folder("Spawns", root.transform);

            // Narrow corridors
            Box("Corridor_Floor", new Vector3(0, -0.25f, 8), new Vector3(6, 0.5f, 24), _grey, z1.transform);
            Box("Wall_L", new Vector3(-3.5f, 1.5f, 8), new Vector3(1, 3, 24), _grey, z1.transform);
            Box("Wall_R", new Vector3(3.5f, 1.5f, 8), new Vector3(1, 3, 24), _grey, z1.transform);
            for (int i = 0; i < 5; i++)
                Marker($"BioMarker_{i}", new Vector3((i % 2 == 0 ? -2.2f : 2.2f), 1.2f, i * 4f), _blue, z1.transform, 0.4f);

            // Toxic water corridor
            Box("Mine_Floor", new Vector3(0, -0.35f, 30), new Vector3(10, 0.3f, 16), _grey, z2.transform);
            Box("SlowWater", new Vector3(0, -0.05f, 30), new Vector3(9, 0.2f, 14), _blue, z2.transform);
            Box("ToxicMist_A", new Vector3(-3, 1f, 28), new Vector3(2, 2, 2), _red, z2.transform, false);
            Box("ToxicMist_B", new Vector3(3, 1f, 32), new Vector3(2, 2, 2), _red, z2.transform, false);

            // Circular lake arena
            Cylinder("Lake_ArenaFloor", new Vector3(0, -0.4f, 52), new Vector3(18, 0.3f, 18), _grey, z3.transform);
            Cylinder("KneeDeepWater", new Vector3(0, -0.05f, 52), new Vector3(16, 0.25f, 16), _blue, z3.transform);

            Marker("PlayerSpawn", new Vector3(0, 0.05f, -2), _green, spawns.transform, 1.2f);
            SpawnPrefab(_playerPrefab, "Player", new Vector3(0, 0.1f, -2), spawns.transform);
            SpawnPrefab(_enemyPrefab, "Enemy_SwarmHint", new Vector3(0, 0.1f, 10), spawns.transform);
            SpawnPrefab(_enemyPrefab, "Enemy_Toxic", new Vector3(2, 0.1f, 30), spawns.transform);
            SpawnPrefab(_bossPrefab, "BOS-200_RajaPurbaSumba", new Vector3(0, 0.1f, 52), spawns.transform);

            AddNavMeshSurface(root);
            SaveActive("Greybox_LVL02_GoaPelarian");
        }

        // ---------------- Level 03 ----------------
        static void BuildLevel03()
        {
            NewGreyboxScene("Greybox_LVL03_PuncakAwanTambora");
            var root = Folder("LVL03_Root");
            var z1 = Folder("Zone1_HutanKaca", root.transform);
            var z2 = Folder("Zone2_PunggungNaga", root.transform);
            var z3 = Folder("Zone3_BibirKawahTambora", root.transform);
            var spawns = Folder("Spawns", root.transform);

            Box("SafePath", new Vector3(0, 0f, 8), new Vector3(4, 0.4f, 20), _grey, z1.transform);
            Box("ObsidianHazard_L", new Vector3(-5, -0.1f, 8), new Vector3(6, 0.2f, 20), _red, z1.transform);
            Box("ObsidianHazard_R", new Vector3(5, -0.1f, 8), new Vector3(6, 0.2f, 20), _red, z1.transform);

            Box("CliffBridge", new Vector3(0, 4f, 28), new Vector3(3, 0.35f, 16), _grey, z2.transform);
            Box("DropPit_L", new Vector3(-6, -4f, 28), new Vector3(8, 0.5f, 16), _red, z2.transform);
            Box("DropPit_R", new Vector3(6, -4f, 28), new Vector3(8, 0.5f, 16), _red, z2.transform);
            Box("WindPushZone", new Vector3(0, 4.5f, 28), new Vector3(2.5f, 1f, 4f), _blue, z2.transform, false);

            Cylinder("CraterRim", new Vector3(0, 0f, 52), new Vector3(24, 0.5f, 24), _grey, z3.transform);
            Box("CraterArenaFloor", new Vector3(0, 0.1f, 52), new Vector3(16, 0.3f, 16), _grey, z3.transform);

            Marker("PlayerSpawn", new Vector3(0, 0.25f, 0), _green, spawns.transform, 1.2f);
            SpawnPrefab(_playerPrefab, "Player", new Vector3(0, 0.3f, 0), spawns.transform);
            SpawnPrefab(_enemyPrefab, "Enemy_Bridge", new Vector3(0, 4.3f, 30), spawns.transform);
            SpawnPrefab(_bossPrefab, "BOS-300_MahesaSuraKarat", new Vector3(0, 0.4f, 52), spawns.transform);

            AddNavMeshSurface(root);
            SaveActive("Greybox_LVL03_PuncakAwanTambora");
        }

        // ---------------- Level 04 ----------------
        static void BuildLevel04()
        {
            NewGreyboxScene("Greybox_LVL04_PadangHujanApi");
            var root = Folder("LVL04_Root");
            var z1 = Folder("Zone1_SabanaTerbakar", root.transform);
            var z2 = Folder("Zone2_NgaraiMeteor", root.transform);
            var z3 = Folder("Zone3_TebingUjungDunia", root.transform);
            var spawns = Folder("Spawns", root.transform);

            Box("SavannaFloor", new Vector3(0, -0.25f, 6), new Vector3(28, 0.5f, 18), _grey, z1.transform);
            for (int i = 0; i < 12; i++)
            {
                float x = -10 + (i % 6) * 4f;
                float z = 0 + (i / 6) * 6f;
                Box($"BurnGrass_{i}", new Vector3(x, 0.6f, z), new Vector3(1.5f, 1.2f, 1.5f), (i % 2 == 0) ? _yellow : _red, z1.transform);
            }

            Box("GauntletFloor", new Vector3(0, -0.25f, 28), new Vector3(12, 0.5f, 20), _grey, z2.transform);
            for (int i = 0; i < 4; i++)
            {
                var telegraph = Cylinder($"MeteorTelegraph_{i}", new Vector3(-4 + i * 2.5f, 0.05f, 22 + i * 3f), new Vector3(3, 0.05f, 3), _red, z2.transform);
                Object.DestroyImmediate(telegraph.GetComponent<Collider>());
                var indicator = telegraph.AddComponent<TelegraphIndicator>();
                var so = new SerializedObject(indicator);
                so.FindProperty("visualRoot").objectReferenceValue = telegraph.transform;
                so.FindProperty("fillRenderer").objectReferenceValue = telegraph.GetComponent<Renderer>();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Marker("CameraZoomOutTrigger", new Vector3(0, 0.1f, 28), _blue, z2.transform, 2f);

            Box("CliffArena", new Vector3(0, 0f, 52), new Vector3(20, 0.5f, 14), _grey, z3.transform);
            Box("BoilingSea", new Vector3(0, -3f, 64), new Vector3(40, 0.5f, 12), _red, z3.transform);

            Marker("PlayerSpawn", new Vector3(0, 0.05f, -2), _green, spawns.transform, 1.2f);
            SpawnPrefab(_playerPrefab, "Player", new Vector3(0, 0.1f, -2), spawns.transform);
            SpawnPrefab(_enemyPrefab, "Enemy_AerialHint", new Vector3(4, 0.1f, 8), spawns.transform);
            SpawnPrefab(_bossPrefab, "BOS-400_JatayuKarat", new Vector3(0, 0.1f, 52), spawns.transform);

            AddNavMeshSurface(root);
            SaveActive("Greybox_LVL04_PadangHujanApi");
        }

        // ---------------- Level 05 ----------------
        static void BuildLevel05()
        {
            NewGreyboxScene("Greybox_LVL05_PesisirAbsolut");
            var root = Folder("LVL05_Root");
            var z1 = Folder("Zone1_LautanBangkai", root.transform);
            var z2 = Folder("Zone2_LorongIngatan", root.transform);
            var z3 = Folder("Zone3_JantungGumi", root.transform);
            var spawns = Folder("Spawns", root.transform);

            Box("BlackShore", new Vector3(0, -0.25f, 4), new Vector3(30, 0.5f, 16), _grey, z1.transform);
            Box("BoatHull_A", new Vector3(-8, 0.8f, 2), new Vector3(6, 1.6f, 2), _grey, z1.transform);
            Box("BoatHull_B", new Vector3(7, 0.9f, 6), new Vector3(7, 1.8f, 2.2f), _grey, z1.transform);
            Box("TankerHull", new Vector3(0, 1.2f, 8), new Vector3(10, 2.4f, 3), _grey, z1.transform);

            // Narrative corridor — enemy free
            Box("MemoryCorridor", new Vector3(0, 0f, 24), new Vector3(5, 0.4f, 18), _grey, z2.transform);
            for (int i = 0; i < 6; i++)
                Marker($"PhaseShift_{i}", new Vector3((i % 2 == 0 ? -1.8f : 1.8f), 1f, 18 + i * 2.5f), _blue, z2.transform, 0.5f);

            // Final loom arena
            Cylinder("LoomArena", new Vector3(0, -0.2f, 52), new Vector3(28, 0.4f, 28), _grey, z3.transform);
            Cylinder("Core", new Vector3(0, 1.5f, 52), new Vector3(2.5f, 1.5f, 2.5f), _red, z3.transform);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(ang) * 8f, 2f, 52 + Mathf.Sin(ang) * 8f);
                Cylinder($"TentaclePillar_{i}", p, new Vector3(1.2f, 2f, 1.2f), _red, z3.transform);
            }

            Marker("PlayerSpawn", new Vector3(0, 0.05f, -2), _green, spawns.transform, 1.2f);
            SpawnPrefab(_playerPrefab, "Player", new Vector3(0, 0.1f, -2), spawns.transform);
            SpawnPrefab(_chestPrefab, "ShoreChest", new Vector3(10, 0.1f, 4), spawns.transform);
            SpawnPrefab(_bossPrefab, "BOS-500_SelakGumi", new Vector3(0, 0.1f, 46), spawns.transform);

            AddNavMeshSurface(root);
            SaveActive("Greybox_LVL05_PesisirAbsolut");
        }
    }
}
