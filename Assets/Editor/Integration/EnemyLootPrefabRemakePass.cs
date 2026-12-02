using System;
using System.Text;
using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.Enemy.Combat;
using TheLastSasak.Items.Definitions;
using TheLastSasak.World;
using TheLastSasak.World.Events;
using TheLastSasak.World.Loot;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastSasak.Editor.Integration
{
    /// <summary>
    /// T-121 — Enemy / Boss / Projectile / Loot prefab remake pass
    /// (§2.4 / §20–21 / §42 / Root-vs-Visual + color materials).
    /// Idempotent; preserves existing prefab .meta GUIDs when saving to the same paths.
    /// </summary>
    public static class EnemyLootPrefabRemakePass
    {
        public const string GreyboxFolder = SasakEditorPaths.Prefabs;
        public const string CombatFolder = "Assets/_Project/Prefabs/Combat";
        public const string LootFolder = "Assets/_Project/Prefabs/Loot";
        public const string InteractablesFolder = "Assets/_Project/Prefabs/Interactables";

        public const string XpGemPath = LootFolder + "/XpGem.prefab";
        public const string GreedBellPath = InteractablesFolder + "/GreedBell.prefab";
        public const string SpiritArrowPath = CombatFolder + "/SpiritArrow.prefab";
        public const string WindWavePath = CombatFolder + "/WindWave_Projectile.prefab";
        public const string ConcreteProjectilePath = CombatFolder + "/Concrete_Projectile.prefab";

        const string MenuRemake = "The Last Sasak/Integration/T-121 Enemy Loot Prefab Remake Pass";
        const string MenuValidate = "The Last Sasak/Integration/T-121 Validate Enemy Loot Prefabs";

        static readonly string[] EnemyPrefabPaths =
        {
            GreyboxFolder + "/Enemy_Melee.prefab",
            GreyboxFolder + "/Enemy_Swarm.prefab",
            GreyboxFolder + "/Enemy_Charger.prefab",
            GreyboxFolder + "/Enemy_Ranged.prefab",
            GreyboxFolder + "/Enemy_Elite.prefab",
            GreyboxFolder + "/Boss_Placeholder.prefab",
        };

        static readonly Type[] ForbiddenOnVisual =
        {
            typeof(NavMeshAgent),
            typeof(CharacterController),
            typeof(Rigidbody),
            typeof(EnemyBrain),
            typeof(EnemyHealthPoise),
            typeof(EnemyAttackController),
            typeof(HitboxController),
            typeof(DamageResolver),
            typeof(GreedBellController),
            typeof(XpGem),
        };

        [MenuItem(MenuRemake)]
        public static void ExecuteRemakePass()
        {
            SasakFolderMaterialSetup.Execute();
            SasakEditorPaths.EnsureFolder(GreyboxFolder);
            SasakEditorPaths.EnsureFolder(CombatFolder);
            SasakEditorPaths.EnsureFolder(LootFolder);
            SasakEditorPaths.EnsureFolder(InteractablesFolder);
            SasakEditorPaths.EnsureFolder("Assets/_Project/Prefabs/Enemies");
            SasakEditorPaths.EnsureFolder("Assets/_Project/Prefabs/Bosses");

            var report = new StringBuilder();
            report.AppendLine("[T-121] Enemy / Boss / Projectile / Loot Prefab Remake Pass");

            // Rebuild greybox combat cast (same paths → preserve .meta GUIDs).
            // Editor-time EnemyBrain.Bind can NRE; never abort projectile/loot/GreedBell builds.
            try
            {
                SasakPrefabBuilder.Execute();
                report.AppendLine("  rebuilt greybox enemies/boss/chest/item via SasakPrefabBuilder");
            }
            catch (System.Exception ex)
            {
                report.AppendLine("  WARN SasakPrefabBuilder failed (continuing loot/projectile/GreedBell): " + ex.Message);
                Debug.LogWarning("[T-121] SasakPrefabBuilder failed; continuing remaining remake steps.\n" + ex);
            }

            Material red = LoadMat("M_Red_Hazard");
            Material yellow = LoadMat("M_Yellow_Item");
            Material blue = LoadMat("M_Blue_Interactable");

            RemakeSpiritArrow(red, report);
            BuildOrRemakeProjectile(WindWavePath, "WindWave_Projectile", red, yellow, isWindWave: true, report);
            BuildOrRemakeProjectile(ConcreteProjectilePath, "Concrete_Projectile", red, null, isWindWave: false, report);
            BuildOrRemakeXpGem(yellow, report);
            BuildOrRemakeGreedBell(blue, report);
            try
            {
                UpgradeExistingEnemyPrefabs(report);
            }
            catch (System.Exception ex)
            {
                report.AppendLine("  WARN UpgradeExistingEnemyPrefabs: " + ex.Message);
            }
            WirePoolCatalogPrefabRefs(report);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(report.ToString());
        }

        [MenuItem(MenuValidate)]
        public static void Validate()
        {
            var report = new StringBuilder();
            report.AppendLine("[T-121] Validation");
            bool ok = true;

            foreach (string path in EnemyPrefabPaths)
                ok &= ValidateEnemyOrBoss(path, report);

            ok &= ValidateProjectile(SpiritArrowPath, report);
            ok &= ValidateProjectile(WindWavePath, report);
            ok &= ValidateProjectile(ConcreteProjectilePath, report);
            ok &= ValidateXpGem(XpGemPath, report);
            ok &= ValidateGreedBell(GreedBellPath, report);
            ok &= ValidateInteractable(GreyboxFolder + "/InteractableChest.prefab", typeof(InteractableChest), report);
            ok &= ValidateInteractable(GreyboxFolder + "/ItemPickup.prefab", null, report);

            if (ok)
                Debug.Log(report + "PASS");
            else
                Debug.LogError(report + "FAIL — re-run T-121 Remake Pass");
        }

        static void UpgradeExistingEnemyPrefabs(StringBuilder report)
        {
            foreach (string path in EnemyPrefabPaths)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    report.AppendLine($"  MISSING {path}");
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool dirty = false;
                    Transform visual = EnsureVisual(root, ref dirty);

                    if (root.GetComponent<AnomalyMarkController>() == null)
                    {
                        root.AddComponent<AnomalyMarkController>();
                        dirty = true;
                    }

                    if (root.GetComponent<EnemyHealthPoise>() == null)
                    {
                        root.AddComponent<EnemyHealthPoise>();
                        dirty = true;
                    }

                    if (root.GetComponent<HitboxController>() == null)
                    {
                        root.AddComponent<HitboxController>();
                        dirty = true;
                    }

                    bool isBoss = path.IndexOf("Boss", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isBoss)
                    {
                        if (root.GetComponent<BossPhaseController>() == null)
                        {
                            root.AddComponent<BossPhaseController>();
                            dirty = true;
                        }

                        EnsureBossPattern<TheLastSasak.Enemy.Boss.WanaraGroundSlam>(root, ref dirty);
                        EnsureBossPattern<TheLastSasak.Enemy.Boss.WanaraTripleClaw>(root, ref dirty);
                        EnsureBossPattern<TheLastSasak.Enemy.Boss.WanaraPillarSweep>(root, ref dirty);
                    }

                    dirty |= StripForbiddenFromVisual(visual);
                    ApplyMatRecursive(visual, LoadMat("M_Red_Hazard"));

                    // TelegraphVisual must stay presentation-only under Root (not under Visual mesh).
                    Transform telegraph = root.transform.Find("TelegraphVisual");
                    if (telegraph != null && telegraph.parent != root.transform)
                    {
                        telegraph.SetParent(root.transform, true);
                        dirty = true;
                    }

                    if (dirty)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        report.AppendLine($"  upgraded {path}");
                    }
                    else
                    {
                        report.AppendLine($"  OK {path}");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        static void EnsureBossPattern<T>(GameObject root, ref bool dirty) where T : Component
        {
            if (root.GetComponent<T>() != null)
                return;
            root.AddComponent<T>();
            dirty = true;
        }

        static void RemakeSpiritArrow(Material trailMat, StringBuilder report)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(SpiritArrowPath);
            if (existing != null)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(SpiritArrowPath);
                try
                {
                    bool dirty = EnforceProjectileRootVisual(root, trailMat, LoadMat("M_Red_Hazard"));
                    if (root.GetComponent<Projectile>() == null)
                    {
                        root.AddComponent<Projectile>();
                        dirty = true;
                    }

                    if (dirty)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, SpiritArrowPath);
                        report.AppendLine($"  remade {SpiritArrowPath}");
                    }
                    else
                    {
                        report.AppendLine($"  OK {SpiritArrowPath}");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }

                return;
            }

            BuildOrRemakeProjectile(SpiritArrowPath, "SpiritArrow", LoadMat("M_Red_Hazard"), trailMat, isWindWave: false, report);
        }

        static void BuildOrRemakeProjectile(
            string path,
            string name,
            Material bodyMat,
            Material trailMat,
            bool isWindWave,
            StringBuilder report)
        {
            SasakEditorPaths.EnsureFolder(CombatFolder);

            var root = new GameObject(name);
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = isWindWave ? 0.55f : 0.22f;

            var projectile = root.AddComponent<Projectile>();
            projectile.Speed = isWindWave ? 14f : 10f;
            projectile.Damage = isWindWave ? WeaponDefinitionSO.KerisBaseHpDamage : 12f;
            projectile.Life = isWindWave ? 0.45f : 4f;
            projectile.MaxDistinctTargets = isWindWave ? 16 : 1;

            var so = new SerializedObject(projectile);
            SerializedProperty pierce = so.FindProperty("maxDistinctTargets");
            if (pierce != null)
                pierce.intValue = isWindWave ? 16 : 1;
            so.ApplyModifiedPropertiesWithoutUndo();

            var visual = GameObject.CreatePrimitive(isWindWave ? PrimitiveType.Cube : PrimitiveType.Sphere);
            visual.name = "Visual";
            UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = isWindWave
                ? new Vector3(0.15f, 0.6f, 1.4f)
                : Vector3.one * 0.35f;
            ApplyMat(visual, bodyMat);

            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(visual.transform, false);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = isWindWave ? 0.22f : 0.18f;
            trail.widthMultiplier = isWindWave ? 0.35f : 0.08f;
            trail.emitting = true;
            if (trailMat != null)
                trail.sharedMaterial = trailMat;
            else if (bodyMat != null)
                trail.sharedMaterial = bodyMat;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            report.AppendLine($"  built {path}");
        }

        static bool EnforceProjectileRootVisual(GameObject root, Material trailMat, Material bodyMat)
        {
            bool dirty = false;
            Transform visual = root.transform.Find("Visual");
            if (visual == null)
            {
                var visualGo = new GameObject("Visual");
                visual = visualGo.transform;
                visual.SetParent(root.transform, false);
                dirty = true;

                // Move presentation comps off Root into Visual.
                foreach (var mf in root.GetComponents<MeshFilter>())
                {
                    var host = new GameObject("Mesh");
                    host.transform.SetParent(visual, false);
                    var nmf = host.AddComponent<MeshFilter>();
                    nmf.sharedMesh = mf.sharedMesh;
                    var mr = root.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        var nmr = host.AddComponent<MeshRenderer>();
                        nmr.sharedMaterials = mr.sharedMaterials;
                        UnityEngine.Object.DestroyImmediate(mr);
                    }

                    UnityEngine.Object.DestroyImmediate(mf);
                    dirty = true;
                }

                foreach (var trail in root.GetComponents<TrailRenderer>())
                {
                    var trailGo = new GameObject("Trail");
                    trailGo.transform.SetParent(visual, false);
                    var nt = trailGo.AddComponent<TrailRenderer>();
                    EditorUtility.CopySerialized(trail, nt);
                    UnityEngine.Object.DestroyImmediate(trail);
                    dirty = true;
                }
            }

            if (visual.GetComponentInChildren<Renderer>(true) == null)
            {
                var mesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                mesh.name = "Body";
                UnityEngine.Object.DestroyImmediate(mesh.GetComponent<Collider>());
                mesh.transform.SetParent(visual, false);
                mesh.transform.localScale = Vector3.one * 0.35f;
                ApplyMat(mesh, bodyMat);
                dirty = true;
            }

            if (visual.GetComponentInChildren<TrailRenderer>(true) == null)
            {
                var trailGo = new GameObject("Trail");
                trailGo.transform.SetParent(visual, false);
                var trail = trailGo.AddComponent<TrailRenderer>();
                trail.time = 0.18f;
                trail.widthMultiplier = 0.08f;
                if (trailMat != null)
                    trail.sharedMaterial = trailMat;
                dirty = true;
            }

            // Collider + Projectile stay on Root.
            if (root.GetComponent<Collider>() == null)
            {
                var col = root.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = 0.22f;
                dirty = true;
            }

            dirty |= StripForbiddenFromVisual(visual);
            return dirty;
        }

        static void BuildOrRemakeXpGem(Material yellow, StringBuilder report)
        {
            SasakEditorPaths.EnsureFolder(LootFolder);

            var root = new GameObject("XpGem");
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = XpGem.DefaultCollectRadiusMeters * 0.5f;

            var gem = root.AddComponent<XpGem>();

            var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.name = "Visual";
            UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * 0.4f;
            ApplyMat(visual, yellow);

            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(visual.transform, false);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.widthMultiplier = 0.1f;
            trail.emitting = true;
            if (yellow != null)
                trail.sharedMaterial = yellow;

            var so = new SerializedObject(gem);
            SerializedProperty tint = so.FindProperty("tintRenderer");
            if (tint != null)
                tint.objectReferenceValue = visual.GetComponent<Renderer>();
            SerializedProperty trailProp = so.FindProperty("trail");
            if (trailProp != null)
                trailProp.objectReferenceValue = trail;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, XpGemPath);
            UnityEngine.Object.DestroyImmediate(root);
            report.AppendLine($"  built {XpGemPath}");
        }

        static void BuildOrRemakeGreedBell(Material blue, StringBuilder report)
        {
            SasakEditorPaths.EnsureFolder(InteractablesFolder);

            var root = new GameObject("GreedBell");
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.2f;

            var bell = root.AddComponent<GreedBellController>();
            var config = AssetDatabase.LoadAssetAtPath<GreedBellConfigSO>(
                SasakEditorPaths.ProgressionConfigs + "/CFG-VS_GreedBell.asset");
            if (config != null)
            {
                var so = new SerializedObject(bell);
                SerializedProperty cfg = so.FindProperty("config");
                if (cfg != null)
                {
                    cfg.objectReferenceValue = config;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            else
            {
                report.AppendLine("  WARN missing CFG-VS_GreedBell — run Data/Generate Progression Economy Configs");
            }

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "BellBody";
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(visual.transform, false);
            body.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            body.transform.localScale = new Vector3(0.9f, 0.55f, 0.9f);
            ApplyMat(body, blue);

            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "Dome";
            UnityEngine.Object.DestroyImmediate(dome.GetComponent<Collider>());
            dome.transform.SetParent(visual.transform, false);
            dome.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            dome.transform.localScale = new Vector3(1.0f, 0.7f, 1.0f);
            ApplyMat(dome, blue);

            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
            post.transform.SetParent(visual.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            post.transform.localScale = new Vector3(0.2f, 0.8f, 0.2f);
            ApplyMat(post, blue);

            PrefabUtility.SaveAsPrefabAsset(root, GreedBellPath);
            UnityEngine.Object.DestroyImmediate(root);
            report.AppendLine($"  built {GreedBellPath}");
        }

        static void WirePoolCatalogPrefabRefs(StringBuilder report)
        {
            const string catalogPath = SasakEditorPaths.Systems + "/PoolCatalog_VS_Baseline.asset";
            PoolCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PoolCatalogSO>(catalogPath);
            if (catalog == null)
            {
                report.AppendLine("  WARN PoolCatalog_VS_Baseline missing — run Data/Generate Pool Catalog Caps");
                return;
            }

            GameObject melee = AssetDatabase.LoadAssetAtPath<GameObject>(GreyboxFolder + "/Enemy_Melee.prefab");
            GameObject xpGem = AssetDatabase.LoadAssetAtPath<GameObject>(XpGemPath);
            GameObject spirit = AssetDatabase.LoadAssetAtPath<GameObject>(SpiritArrowPath);
            GameObject wind = AssetDatabase.LoadAssetAtPath<GameObject>(WindWavePath);
            GameObject concrete = AssetDatabase.LoadAssetAtPath<GameObject>(ConcreteProjectilePath);

            catalog.EditorUpsertCategoryEntry(
                PoolCatalogSO.PoolCategory.Enemy,
                PoolCatalogSO.GetRemakePrewarmForCategory(PoolCatalogSO.PoolCategory.Enemy),
                catalog.EnemyActiveCap,
                catalog.EnemyActiveCap,
                catalog.EnemyActiveCap,
                melee);
            catalog.EditorUpsertCategoryEntry(
                PoolCatalogSO.PoolCategory.XpGem,
                PoolCatalogSO.GetRemakePrewarmForCategory(PoolCatalogSO.PoolCategory.XpGem),
                catalog.XpGemActiveCap,
                catalog.XpGemActiveCap,
                catalog.XpGemActiveCap,
                xpGem);
            catalog.EditorUpsertCategoryEntry(
                PoolCatalogSO.PoolCategory.PlayerProjectile,
                PoolCatalogSO.GetRemakePrewarmForCategory(PoolCatalogSO.PoolCategory.PlayerProjectile),
                catalog.PlayerProjectileActiveCap,
                catalog.PlayerProjectileActiveCap,
                catalog.PlayerProjectileActiveCap,
                wind != null ? wind : spirit);
            catalog.EditorUpsertCategoryEntry(
                PoolCatalogSO.PoolCategory.EnemyProjectile,
                PoolCatalogSO.GetRemakePrewarmForCategory(PoolCatalogSO.PoolCategory.EnemyProjectile),
                catalog.EnemyProjectileActiveCap,
                catalog.EnemyProjectileActiveCap,
                catalog.EnemyProjectileActiveCap,
                concrete);

            EditorUtility.SetDirty(catalog);
            report.AppendLine("  wired PoolCatalog_VS_Baseline prefab refs (Enemy/XpGem/PlayerProj/EnemyProj)");
        }

        static bool ValidateEnemyOrBoss(string path, StringBuilder report)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                report.AppendLine($"-- {path}");
                bool ok = true;
                if (root.transform.Find("Visual") == null)
                {
                    report.AppendLine("  ERROR missing Visual");
                    ok = false;
                }

                if (root.GetComponent<NavMeshAgent>() == null)
                {
                    report.AppendLine("  ERROR missing NavMeshAgent on Root");
                    ok = false;
                }

                if (root.GetComponent<EnemyBrain>() == null)
                {
                    report.AppendLine("  ERROR missing EnemyBrain");
                    ok = false;
                }

                if (root.GetComponent<EnemyHealthPoise>() == null)
                {
                    report.AppendLine("  ERROR missing EnemyHealthPoise");
                    ok = false;
                }

                if (root.GetComponent<AnomalyMarkController>() == null)
                {
                    report.AppendLine("  ERROR missing AnomalyMarkController");
                    ok = false;
                }

                Transform visual = root.transform.Find("Visual");
                if (visual != null)
                {
                    foreach (Type t in ForbiddenOnVisual)
                    {
                        if (visual.GetComponentInChildren(t, true) != null)
                        {
                            report.AppendLine($"  ERROR {t.Name} under Visual");
                            ok = false;
                        }
                    }
                }

                if (ok) report.AppendLine("  PASS");
                return ok;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool ValidateProjectile(string path, StringBuilder report)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                report.AppendLine($"-- {path}");
                report.AppendLine("  ERROR missing prefab");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                report.AppendLine($"-- {path}");
                bool ok = true;
                if (root.GetComponent<Projectile>() == null)
                {
                    report.AppendLine("  ERROR missing Projectile on Root");
                    ok = false;
                }

                if (root.GetComponent<Collider>() == null)
                {
                    report.AppendLine("  ERROR missing Collider on Root");
                    ok = false;
                }

                if (root.transform.Find("Visual") == null)
                {
                    report.AppendLine("  ERROR missing Visual");
                    ok = false;
                }

                if (ok) report.AppendLine("  PASS");
                return ok;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool ValidateXpGem(string path, StringBuilder report)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            report.AppendLine($"-- {path}");
            if (asset == null)
            {
                report.AppendLine("  ERROR missing prefab");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool ok = root.GetComponent<XpGem>() != null && root.transform.Find("Visual") != null;
                report.AppendLine(ok ? "  PASS" : "  ERROR missing XpGem/Visual");
                return ok;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool ValidateGreedBell(string path, StringBuilder report)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            report.AppendLine($"-- {path}");
            if (asset == null)
            {
                report.AppendLine("  ERROR missing prefab");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool ok = root.GetComponent<GreedBellController>() != null &&
                          root.GetComponent<Collider>() != null &&
                          root.transform.Find("Visual") != null;
                report.AppendLine(ok ? "  PASS" : "  ERROR missing GreedBellController/Collider/Visual");
                return ok;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool ValidateInteractable(string path, Type requiredType, StringBuilder report)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            report.AppendLine($"-- {path}");
            if (asset == null)
            {
                report.AppendLine("  ERROR missing prefab");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool ok = root.transform.Find("Visual") != null && root.GetComponent<Collider>() != null;
                if (requiredType != null && root.GetComponent(requiredType) == null)
                    ok = false;
                report.AppendLine(ok ? "  PASS" : "  ERROR Root/Visual/collider wiring");
                return ok;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static Transform EnsureVisual(GameObject root, ref bool dirty)
        {
            Transform visual = root.transform.Find("Visual");
            if (visual != null)
                return visual;
            var go = new GameObject("Visual");
            visual = go.transform;
            visual.SetParent(root.transform, false);
            dirty = true;
            return visual;
        }

        static bool StripForbiddenFromVisual(Transform visual)
        {
            if (visual == null)
                return false;
            bool dirty = false;
            foreach (Type t in ForbiddenOnVisual)
            {
                foreach (var c in visual.GetComponentsInChildren(t, true))
                {
                    if (c == null) continue;
                    UnityEngine.Object.DestroyImmediate(c);
                    dirty = true;
                }
            }

            return dirty;
        }

        static Material LoadMat(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{SasakEditorPaths.Materials}/{name}.mat");

        static void ApplyMat(GameObject go, Material mat)
        {
            if (go == null || mat == null) return;
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        static void ApplyMatRecursive(Transform root, Material mat)
        {
            if (root == null || mat == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null)
                    r.sharedMaterial = mat;
            }
        }
    }
}
