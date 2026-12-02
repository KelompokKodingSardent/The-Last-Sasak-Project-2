using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Enemy.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastSasak.EditorTools
{
    public static class SasakPrefabBuilder
    {
        const string Level1Komodo = "Assets/_Project/Data/Enemies/Level1/ENM-VS_Acid_Komodo_Hatchling.asset";
        const string Level1Babirusa = "Assets/_Project/Data/Enemies/Level1/ENM-VS_Saw_Backed_Babirusa.asset";
        const string Level1Orangutan = "Assets/_Project/Data/Enemies/Level1/ENM-VS_Concrete_Orangutan.asset";
        const string Level1RustBear = "Assets/_Project/Data/Enemies/Level1/ENM-VS_Rust_Bear.asset";

        [MenuItem("Tools/The Last Sasak/3. Build Placeholder Prefabs")]
        public static void Execute()
        {
            SasakFolderMaterialSetup.Execute();
            SasakEditorPaths.EnsureFolder(SasakEditorPaths.Prefabs);
            SasakEditorPaths.EnsureFolder("Assets/_Project/Prefabs/Enemies");
            SasakEditorPaths.EnsureFolder("Assets/_Project/Prefabs/Bosses");
            SasakEditorPaths.EnsureFolder("Assets/_Project/Prefabs/Interactables");
            SasakEditorPaths.EnsureFolder("Assets/_Project/Prefabs/Weapons");
            SasakEditorPaths.EnsureFolder("Assets/_Project/Prefabs/VFX");

            Material green = LoadMat("M_Green_Player");
            Material red = LoadMat("M_Red_Hazard");
            Material yellow = LoadMat("M_Yellow_Item");
            Material blue = LoadMat("M_Blue_Interactable");

            // Canonical Player.prefab is created by Tools/The Last Sasak/Extract Canonical Player Prefab.
            // Do not rebuild the obsolete Player_Isometric capsule.

            BuildWeapon(green, yellow);
            BuildEnemy("Enemy_Melee", red, 1.8f, 1.0f, Level1Komodo);
            BuildEnemy("Enemy_Swarm", red, 1.1f, 0.7f, Level1Komodo);
            BuildEnemy("Enemy_Charger", red, 1.6f, 1.1f, Level1Babirusa);
            BuildEnemy("Enemy_Ranged", red, 1.5f, 0.9f, Level1Orangutan);
            BuildEnemy("Enemy_Elite", red, 2.2f, 1.35f, Level1RustBear, eliteTank: true);
            BuildBoss(red);
            BuildItemPickup(yellow);
            BuildChest(blue);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TLS] Placeholder prefabs built under Assets/_Project/Prefabs/Greybox/");
        }

        static Material LoadMat(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{SasakEditorPaths.Materials}/{name}.mat");
        }

        static void BuildWeapon(Material bladeMat, Material trailMat)
        {
            string path = SasakEditorPaths.Prefabs + "/Weapon_Placeholder.prefab";
            var root = new GameObject("Weapon_Placeholder");
            var hitbox = root.AddComponent<BoxCollider>();
            hitbox.isTrigger = true;
            hitbox.size = new Vector3(0.25f, 0.15f, 1.2f);
            hitbox.center = new Vector3(0f, 0f, 0.6f);
            root.AddComponent<ProceduralWeaponAnimator>();

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Handle";
            Object.DestroyImmediate(handle.GetComponent<Collider>());
            handle.transform.SetParent(visual.transform, false);
            handle.transform.localScale = new Vector3(0.08f, 0.18f, 0.08f);
            handle.transform.localPosition = Vector3.zero;

            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Blade";
            Object.DestroyImmediate(blade.GetComponent<Collider>());
            blade.transform.SetParent(visual.transform, false);
            blade.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            blade.transform.localScale = new Vector3(0.08f, 1.0f, 0.02f);
            ApplyMat(blade, bladeMat);

            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(visual.transform, false);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.18f;
            trail.widthMultiplier = 0.08f;
            trail.emitting = true;
            if (trailMat != null)
                trail.material = trailMat;

            var hitFx = new GameObject("HitParticles");
            hitFx.transform.SetParent(visual.transform, false);
            var ps = hitFx.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(1f, 0.85f, 0.3f, 1f);
            main.startSize = 0.12f;
            main.startLifetime = 0.25f;
            main.playOnAwake = false;

            SavePrefab(root, path);
        }

        static void BuildEnemy(
            string prefabName,
            Material mat,
            float height,
            float scale,
            string definitionPath = null,
            bool eliteTank = false)
        {
            string path = $"{SasakEditorPaths.Prefabs}/{prefabName}.prefab";
            var root = new GameObject(prefabName);

            // Root = gameplay authority (§2.1)
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f * scale;
            agent.height = height;
            agent.speed = 3.5f;

            root.AddComponent<EnemyMovement>();
            if (!eliteTank)
                root.AddComponent<TheLastSasak.Enemy.AI.CrowdSeparationSteering>();
            root.AddComponent<EnemyAttackController>();
            var health = root.AddComponent<Health>();
            var poise = root.AddComponent<EnemyHealthPoise>();
            var stagger = root.AddComponent<StaggerComponent>();
            root.AddComponent<HitboxController>();
            root.AddComponent<GroundTelegraphView>();
            root.AddComponent<AnomalyMarkController>();
            var brain = root.AddComponent<EnemyBrain>();
            root.AddComponent<EnemyArchetypeBehaviour>();
            root.AddComponent<EnemyBodyContactGuard>();

            var capsuleCol = root.AddComponent<CapsuleCollider>();
            capsuleCol.height = height;
            capsuleCol.radius = 0.4f * scale;
            capsuleCol.center = new Vector3(0f, height * 0.5f, 0f);

            var telegraphRoot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            telegraphRoot.name = "TelegraphVisual";
            Object.DestroyImmediate(telegraphRoot.GetComponent<Collider>());
            telegraphRoot.transform.SetParent(root.transform, false);
            telegraphRoot.transform.localScale = new Vector3(2f, 0.02f, 2f);
            telegraphRoot.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            ApplyMat(telegraphRoot, mat);
            telegraphRoot.SetActive(false);

            var indicator = root.AddComponent<TelegraphIndicator>();
            var so = new SerializedObject(indicator);
            so.FindProperty("visualRoot").objectReferenceValue = telegraphRoot.transform;
            so.FindProperty("fillRenderer").objectReferenceValue = telegraphRoot.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();

            // Visual = mesh / presentation only
            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            visual.transform.localScale = Vector3.one * scale;
            ApplyMat(visual, mat);

            if (!string.IsNullOrEmpty(definitionPath))
            {
                EnemyDefinitionSO definition = AssetDatabase.LoadAssetAtPath<EnemyDefinitionSO>(definitionPath);
                if (definition != null)
                {
                    brain.Definition = definition;
                    health.Configure(Mathf.Max(1f, definition.MaxHealth));
                    poise.ConfigureFromDefinition(definition);
                    agent.speed = definition.MoveSpeed;
                    if (eliteTank || definition.RemakeRosterArchetype == EnemyRosterArchetype.EliteTank)
                    {
                        stagger.MaxStagger = Mathf.Max(CombatTaxonomy.RustBearPoise, definition.MaxPoise);
                        var presenter = root.AddComponent<ElitePoiseBarPresenter>();
                        presenter.ConfigureForRoster(EnemyRosterArchetype.EliteTank);
                        presenter.EnsurePresentation();
                    }
                }
            }
            else if (eliteTank)
            {
                poise.ConfigurePoise(
                    EnemyPoisePresentation.EliteBossPoise,
                    CombatTaxonomy.RustBearPoise,
                    visibleBar: true,
                    resistHitstunWhilePoiseUp: true);
                stagger.MaxStagger = CombatTaxonomy.RustBearPoise;
                var presenter = root.AddComponent<ElitePoiseBarPresenter>();
                presenter.ConfigureForRoster(EnemyRosterArchetype.EliteTank);
                presenter.EnsurePresentation();
            }

            SavePrefab(root, path);
        }

        static void BuildBoss(Material mat)
        {
            const string wanaraDefPath = "Assets/_Project/Data/Bosses/BOS-100_Patih_Wanara.asset";
            string path = SasakEditorPaths.Prefabs + "/Boss_Placeholder.prefab";
            var root = new GameObject("Boss_Placeholder");
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.9f;
            agent.height = 3f;
            agent.speed = 3.2f;

            root.AddComponent<EnemyMovement>();
            root.AddComponent<EnemyAttackController>();
            var health = root.AddComponent<Health>();
            var poise = root.AddComponent<EnemyHealthPoise>();
            root.AddComponent<StaggerComponent>();
            root.AddComponent<HitboxController>();
            root.AddComponent<GroundTelegraphView>();
            root.AddComponent<AnomalyMarkController>();
            var brain = root.AddComponent<EnemyBrain>();
            root.AddComponent<BossPhaseController>();
            root.AddComponent<TheLastSasak.Enemy.Boss.WanaraGroundSlam>();
            root.AddComponent<TheLastSasak.Enemy.Boss.WanaraTripleClaw>();
            root.AddComponent<TheLastSasak.Enemy.Boss.WanaraPillarSweep>();
            root.AddComponent<EnemyArchetypeBehaviour>();
            root.AddComponent<EnemyBodyContactGuard>();

            var col = root.AddComponent<CapsuleCollider>();
            col.height = 3f;
            col.radius = 0.9f;
            col.center = new Vector3(0f, 1.5f, 0f);

            var telegraphRoot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            telegraphRoot.name = "TelegraphVisual";
            Object.DestroyImmediate(telegraphRoot.GetComponent<Collider>());
            telegraphRoot.transform.SetParent(root.transform, false);
            telegraphRoot.transform.localScale = new Vector3(4f, 0.03f, 4f);
            telegraphRoot.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            ApplyMat(telegraphRoot, mat);
            telegraphRoot.SetActive(false);

            var indicator = root.AddComponent<TelegraphIndicator>();
            var so = new SerializedObject(indicator);
            so.FindProperty("visualRoot").objectReferenceValue = telegraphRoot.transform;
            so.FindProperty("fillRenderer").objectReferenceValue = telegraphRoot.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();

            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            visual.transform.localScale = new Vector3(2.2f, 1.6f, 2.2f);
            ApplyMat(visual, mat);

            var crown = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crown.name = "Crown";
            Object.DestroyImmediate(crown.GetComponent<Collider>());
            crown.transform.SetParent(visual.transform, false);
            crown.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            crown.transform.localScale = new Vector3(0.6f, 0.25f, 0.6f);
            ApplyMat(crown, mat);

            EnemyDefinitionSO wanara = AssetDatabase.LoadAssetAtPath<EnemyDefinitionSO>(wanaraDefPath);
            if (wanara != null)
            {
                brain.Definition = wanara;
                health.Configure(Mathf.Max(1f, wanara.MaxHealth));
                poise.ConfigureFromDefinition(wanara);
                agent.speed = wanara.MoveSpeed > 0.1f ? wanara.MoveSpeed : 3.2f;
            }
            else
            {
                poise.Configure(CombatTaxonomy.PatihWanaraHp);
            }

            SavePrefab(root, path);
        }

        static void BuildItemPickup(Material mat)
        {
            string path = SasakEditorPaths.Prefabs + "/ItemPickup.prefab";
            var root = new GameObject("ItemPickup");
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.6f;

            var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * 0.45f;
            ApplyMat(visual, mat);
            visual.AddComponent<TheLastSasak.Combat.ItemPickupSpinner>();

            var aura = new GameObject("Aura");
            aura.transform.SetParent(visual.transform, false);
            var ps = aura.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(1f, 0.85f, 0.2f, 0.8f);
            main.startSize = 0.2f;
            main.startLifetime = 1.2f;
            main.loop = true;

            SavePrefab(root, path);
        }

        static void BuildChest(Material mat)
        {
            string path = SasakEditorPaths.Prefabs + "/InteractableChest.prefab";
            var root = new GameObject("InteractableChest");
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.4f, 1.2f, 1.4f);
            col.center = new Vector3(0f, 0.6f, 0f);
            var chest = root.AddComponent<InteractableChest>();

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Base";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(visual.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            body.transform.localScale = new Vector3(1.1f, 0.7f, 0.8f);
            ApplyMat(body, mat);

            var lid = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lid.name = "Lid";
            Object.DestroyImmediate(lid.GetComponent<Collider>());
            lid.transform.SetParent(visual.transform, false);
            lid.transform.localPosition = new Vector3(0f, 0.75f, -0.2f);
            lid.transform.localScale = new Vector3(1.12f, 0.15f, 0.85f);
            ApplyMat(lid, mat);

            var so = new SerializedObject(chest);
            so.FindProperty("lidVisual").objectReferenceValue = lid.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, path);
        }

        static void ApplyMat(GameObject go, Material mat)
        {
            if (mat == null)
                return;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = mat;
        }

        static void SavePrefab(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
