using System.IO;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TheLastSasak.EditorTools
{
    public static class EndlessArenaBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/EndlessArena.unity";
        const string ArtFolder = "Assets/_Project/Art/Arena";
        const string ArrowPath = "Assets/_Project/Prefabs/Combat/SpiritArrow.prefab";

        public static void Build()
        {
            Directory.CreateDirectory(ArtFolder);
            Directory.CreateDirectory("Assets/_Project/Prefabs/Combat");

            TuneDefinitions();

            Material earth = GetOrCreateMat(ArtFolder + "/M_Arena_Earth.mat", new Color(0.16f, 0.1f, 0.07f), 0.18f);
            Material wood = GetOrCreateMat(ArtFolder + "/M_Arena_Wood.mat", new Color(0.28f, 0.16f, 0.08f), 0.22f);
            Material stone = GetOrCreateMat(ArtFolder + "/M_Arena_Stone.mat", new Color(0.22f, 0.2f, 0.18f), 0.35f);
            Material iron = GetOrCreateMat(ArtFolder + "/M_Arena_Iron.mat", new Color(0.32f, 0.18f, 0.12f), 0.4f);
            Material souls = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/GreyboxMaterials/M_Yellow_Item.mat");

            GameObject arrow = EnsureArrowPrefab();
            GameObject sparks = FindPrefab("vfx_Sparks_01");
            GameObject shock = FindPrefab("vfx_Shockwave_01");
            GameObject muzzle = FindPrefab("vfx_MuzzleFlash_01");
            GameObject mountains = FindPrefab("Mountains01");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            DeactivateChildren("--- ENVIRONMENT ---");
            DeactivateChildren("--- ENTITIES ---");
            DeactivateChildren("--- INTERACTABLES ---");

            Transform env = FindRoot("--- ENVIRONMENT ---");
            Transform managers = FindRoot("--- MANAGERS ---");
            Transform lighting = FindRoot("--- LIGHTING & CAMERA ---");

            GameObject arena = new GameObject("Arena_Pelataran");
            arena.transform.SetParent(env, false);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "CourtyardGround";
            floor.transform.SetParent(arena.transform, false);
            floor.transform.localScale = new Vector3(42f, 0.4f, 42f);
            floor.transform.position = new Vector3(0f, -0.2f, 0f);
            floor.GetComponent<Renderer>().sharedMaterial = earth;
            GameplayLayers.TrySet(floor, GameplayLayers.Environment);

            BuildWall(arena.transform, "Wall_N", new Vector3(0f, 1.5f, 21f), new Vector3(42f, 3f, 1f), stone);
            BuildWall(arena.transform, "Wall_S", new Vector3(0f, 1.5f, -21f), new Vector3(42f, 3f, 1f), stone);
            BuildWall(arena.transform, "Wall_E", new Vector3(21f, 1.5f, 0f), new Vector3(1f, 3f, 42f), stone);
            BuildWall(arena.transform, "Wall_W", new Vector3(-21f, 1.5f, 0f), new Vector3(1f, 3f, 42f), stone);

            for (int i = 0; i < 10; i++)
            {
                float angle = i * 36f * Mathf.Deg2Rad;
                float radius = i % 2 == 0 ? 8f : 13f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 2f, Mathf.Sin(angle) * radius);
                GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = "PalacePillar_" + i;
                pillar.transform.SetParent(arena.transform, false);
                pillar.transform.position = pos;
                pillar.transform.localScale = new Vector3(0.9f, 2f, 0.9f);
                pillar.GetComponent<Renderer>().sharedMaterial = wood;
                GameplayLayers.TrySet(pillar, GameplayLayers.Environment);
            }

            GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            step.name = "LowStep";
            step.transform.SetParent(arena.transform, false);
            step.transform.position = new Vector3(3.2f, 0.18f, 2.4f);
            step.transform.localScale = new Vector3(2.2f, 0.36f, 1.2f);
            step.GetComponent<Renderer>().sharedMaterial = stone;
            GameplayLayers.TrySet(step, GameplayLayers.Environment);

            if (mountains != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    GameObject peak = (GameObject)PrefabUtility.InstantiatePrefab(mountains);
                    peak.name = "TamboraRidge_" + i;
                    peak.transform.SetParent(arena.transform, false);
                    float a = i * 90f * Mathf.Deg2Rad;
                    peak.transform.position = new Vector3(Mathf.Cos(a) * 34f, -1f, Mathf.Sin(a) * 34f);
                    peak.transform.localScale = Vector3.one * 4f;
                    peak.transform.rotation = Quaternion.Euler(0f, i * 90f, 0f);
                }
            }

            Transform navRoot = FindRoot("--- NAVIGATION ---");
            NavMeshSurface surface = navRoot.GetComponentInChildren<NavMeshSurface>();
            if (surface == null)
            {
                GameObject nav = new GameObject("NavMeshSurface");
                nav.transform.SetParent(navRoot, false);
                surface = nav.AddComponent<NavMeshSurface>();
            }
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            EnsureManager<TimeEffectController>(managers, "TimeEffectController");
            EnsureManager<TheLastSasak.Core.TimeScaleCoordinator>(managers, "TimeScaleCoordinator");
            EnsureManager<TheLastSasak.Combat.HitstopScheduler>(managers, "HitstopScheduler");
            GameObject combat = EnsureManager<CombatSystem>(managers, "CombatSystem");
            if (combat.GetComponent<DamageResolver>() == null)
                combat.AddComponent<DamageResolver>();
            if (combat.GetComponent<ParryResolver>() == null)
                combat.AddComponent<ParryResolver>();

            GameObject impact = EnsureManager<CombatImpactVfx>(managers, "CombatImpactVfx");
            SerializedObject impactSo = new SerializedObject(impact.GetComponent<CombatImpactVfx>());
            impactSo.FindProperty("sparkPrefab").objectReferenceValue = sparks;
            impactSo.FindProperty("shockwavePrefab").objectReferenceValue = shock;
            impactSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject poolGo = EnsureManager<ProjectilePool>(managers, "ProjectilePool");
            poolGo.GetComponent<ProjectilePool>().Prefab = arrow;

            GameObject directorGo = EnsureManager<WaveDirector>(managers, "WaveDirector");
            SerializedObject directorSo = new SerializedObject(directorGo.GetComponent<WaveDirector>());
            directorSo.FindProperty("chaserDefinition").objectReferenceValue =
                LoadEnemy("Assets/_Project/Data/Enemies/Level1/ENM-VS_Acid_Komodo_Hatchling.asset")
                ?? LoadEnemy("Assets/_Project/Data/Enemies/ENM-101_Beruang_Karat.asset");
            directorSo.FindProperty("chargerDefinition").objectReferenceValue =
                LoadEnemy("Assets/_Project/Data/Enemies/Level1/ENM-VS_Saw_Backed_Babirusa.asset")
                ?? LoadEnemy("Assets/_Project/Data/Enemies/ENM-102_Babi_Rusa_Gergaji.asset");
            directorSo.FindProperty("rangedDefinition").objectReferenceValue =
                LoadEnemy("Assets/_Project/Data/Enemies/Level1/ENM-VS_Concrete_Orangutan.asset")
                ?? LoadEnemy("Assets/_Project/Data/Enemies/ENM-103_Orang_Utan_Beton.asset");
            directorSo.FindProperty("bossDefinition").objectReferenceValue =
                LoadEnemy("Assets/_Project/Data/Bosses/BOS-100_Patih_Wanara.asset");
            directorSo.FindProperty("chaserPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Enemy_Melee.prefab");
            directorSo.FindProperty("chargerPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Enemy_Charger.prefab");
            directorSo.FindProperty("rangedPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Enemy_Ranged.prefab");
            directorSo.FindProperty("bossPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(SasakEditorPaths.Prefabs + "/Boss_Placeholder.prefab");
            directorSo.FindProperty("enemyBodyMaterial").objectReferenceValue = iron;
            directorSo.FindProperty("pickupMaterial").objectReferenceValue = souls;
            directorSo.ApplyModifiedPropertiesWithoutUndo();

            PlacePlayer(wood, muzzle);
            PlaceCamera(lighting);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.018f;
            RenderSettings.fogColor = new Color(0.12f, 0.08f, 0.06f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.28f, 0.22f, 0.18f);

            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.type = LightType.Directional;
                sun.color = new Color(1f, 0.82f, 0.62f);
                sun.intensity = 1.15f;
                sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[TLS] EndlessArena built. NavMesh " + (surface.navMeshData != null));
        }

        static void TuneDefinitions()
        {
            Tune("Assets/_Project/Data/Enemies/ENM-101_Beruang_Karat.asset", 6, 3, 2.2f, 1.8f, 0f);
            Tune("Assets/_Project/Data/Enemies/ENM-103_Orang_Utan_Beton.asset", 5, 4, 11f, 8f, 4.5f);
            Tune("Assets/_Project/Data/Bosses/BOS-100_Patih_Wanara.asset", 8, 7, 3.2f, 2.4f, 0f);
        }

        static void Tune(string path, int archetype, int role, float range, float ideal, float minSafe)
        {
            EnemyDefinitionSO def = AssetDatabase.LoadAssetAtPath<EnemyDefinitionSO>(path);
            if (def == null)
                return;

            SerializedObject so = new SerializedObject(def);
            so.FindProperty("Archetype").intValue = archetype;
            so.FindProperty("role").intValue = role;
            so.FindProperty("AttackRange").floatValue = range;
            so.FindProperty("IdealCombatDistance").floatValue = ideal;
            so.FindProperty("MinSafeDistance").floatValue = minSafe;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(def);
        }

        static EnemyDefinitionSO LoadEnemy(string path)
        {
            return AssetDatabase.LoadAssetAtPath<EnemyDefinitionSO>(path);
        }

        static void PlacePlayer(Material wood, GameObject muzzle)
        {
            // §46.2 — never destroy/replace an existing scene-owned Player.
            PlayerMotor existingMotor = Object.FindFirstObjectByType<PlayerMotor>();
            GameObject player;
            if (existingMotor != null)
            {
                player = existingMotor.gameObject;
            }
            else
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player_Canonical.prefab");
                if (prefab == null)
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab");
                player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                player.name = "Player";
                player.transform.position = new Vector3(0f, 0.1f, 0f);
                Transform entities = FindRoot("--- ENTITIES ---");
                player.transform.SetParent(entities, true);
            }

            player.tag = "Player";
            GameplayLayers.TrySet(player, GameplayLayers.Player);

            Transform entitiesRoot = FindRoot("--- ENTITIES ---");
            if (player.transform.parent != entitiesRoot)
                player.transform.SetParent(entitiesRoot, true);

            EquipmentController equipment = player.GetComponent<EquipmentController>();
            SerializedObject eq = new SerializedObject(equipment);
            eq.FindProperty("initialWeaponSlot1").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>("Assets/_Project/Data/Weapons/WPN-001_Keris.asset");
            eq.FindProperty("initialWeaponSlot2").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>("Assets/_Project/Data/Weapons/WPN-014_Busur_Papua.asset");

            Transform visual = player.transform.Find("Visual");
            Transform socket = player.transform.Find("AttackPoint");
            if (socket == null)
                socket = player.transform.Find("WeaponSocket");
            if (socket == null)
                socket = visual != null ? visual : player.transform;

            GameObject keris = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(keris.GetComponent<Collider>());
            keris.name = "KerisVisual";
            keris.transform.SetParent(socket, false);
            keris.transform.localPosition = new Vector3(0.25f, 0.1f, 0.4f);
            keris.transform.localScale = new Vector3(0.06f, 0.06f, 0.7f);
            keris.GetComponent<Renderer>().sharedMaterial = wood;

            GameObject bow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(bow.GetComponent<Collider>());
            bow.name = "BusurVisual";
            bow.transform.SetParent(socket, false);
            bow.transform.localPosition = new Vector3(-0.25f, 0.15f, 0.35f);
            bow.transform.localScale = new Vector3(0.08f, 0.45f, 0.08f);
            bow.GetComponent<Renderer>().sharedMaterial = wood;
            bow.SetActive(false);

            eq.FindProperty("weaponSlot1Visual").objectReferenceValue = keris;
            eq.FindProperty("weaponSlot2Visual").objectReferenceValue = bow;
            eq.ApplyModifiedPropertiesWithoutUndo();

            GameObject trailGo = new GameObject("SlashTrail");
            trailGo.transform.SetParent(socket, false);
            TrailRenderer trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.12f;
            trail.startWidth = 0.28f;
            trail.endWidth = 0.02f;
            trail.emitting = false;
            trail.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            trail.startColor = new Color(1f, 0.86f, 0.45f, 1f);
            trail.endColor = new Color(1f, 0.25f, 0.05f, 0f);

            MeleeSlashVfx vfx = player.GetComponent<MeleeSlashVfx>();
            if (vfx == null)
                vfx = player.AddComponent<MeleeSlashVfx>();
            SerializedObject vfxSo = new SerializedObject(vfx);
            vfxSo.FindProperty("slashTrail").objectReferenceValue = trail;
            vfxSo.FindProperty("muzzlePrefab").objectReferenceValue = muzzle;
            vfxSo.ApplyModifiedPropertiesWithoutUndo();
        }

        static void PlaceCamera(Transform lighting)
        {
            Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            Camera main = null;
            foreach (Camera cam in cameras)
            {
                if (main == null)
                    main = cam;
                else
                    cam.gameObject.SetActive(false);
            }

            if (main == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.transform.SetParent(lighting, false);
                main = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            main.gameObject.SetActive(true);
            main.tag = "MainCamera";
            main.clearFlags = CameraClearFlags.SolidColor;
            main.backgroundColor = new Color(0.08f, 0.06f, 0.05f);

            SimpleIsometricCameraFollow follow = main.GetComponent<SimpleIsometricCameraFollow>();
            if (follow == null)
                follow = main.gameObject.AddComponent<SimpleIsometricCameraFollow>();
            follow.pitch = 50f;
            follow.yaw = 45f;
            follow.distance = 16f;
            follow.smooth = 7f;

            if (main.GetComponent<AspectRatioGuard>() == null)
                main.gameObject.AddComponent<AspectRatioGuard>();

            if (main.GetComponent<TheLastSasak.Combat.IsometricCameraShake>() == null)
                main.gameObject.AddComponent<TheLastSasak.Combat.IsometricCameraShake>();
        }

        static GameObject EnsureArrowPrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ArrowPath);
            if (existing != null)
                return existing;

            GameObject arrow = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            arrow.name = "SpiritArrow";
            arrow.transform.localScale = new Vector3(0.12f, 0.35f, 0.12f);
            CapsuleCollider col = arrow.GetComponent<CapsuleCollider>();
            col.isTrigger = true;
            arrow.AddComponent<Projectile>();
            TrailRenderer trail = arrow.AddComponent<TrailRenderer>();
            trail.time = 0.2f;
            trail.startWidth = 0.08f;
            trail.endWidth = 0f;
            trail.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            trail.startColor = new Color(0.6f, 0.9f, 1f);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(arrow, ArrowPath);
            Object.DestroyImmediate(arrow);
            return prefab;
        }

        static void BuildWall(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent, false);
            wall.transform.position = position;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = material;
            GameplayLayers.TrySet(wall, GameplayLayers.Environment);
        }

        static Material GetOrCreateMat(string path, Color color, float smoothness)
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static GameObject FindPrefab(string name)
        {
            string[] guids = AssetDatabase.FindAssets(name + " t:Prefab");
            if (guids.Length == 0)
                guids = AssetDatabase.FindAssets(name + " t:GameObject");
            if (guids.Length == 0)
                guids = AssetDatabase.FindAssets(name + " t:Model");
            if (guids.Length == 0)
                return null;
            return AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        static Transform FindRoot(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null)
            {
                go = new GameObject(name);
            }
            return go.transform;
        }

        static void DeactivateChildren(string rootName)
        {
            Transform root = FindRoot(rootName);
            for (int i = 0; i < root.childCount; i++)
                root.GetChild(i).gameObject.SetActive(false);
        }

        static GameObject EnsureManager<T>(Transform parent, string name) where T : Component
        {
            T existing = Object.FindFirstObjectByType<T>();
            if (existing != null)
                return existing.gameObject;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<T>();
            return go;
        }
    }
}
