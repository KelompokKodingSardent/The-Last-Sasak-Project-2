using System;
using System.Collections.Generic;
using System.Text;
using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Player.Health;
using TheLastSasak.Player.Stats;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastSasak.Editor.Integration
{
    /// <summary>
    /// T-120 — Idempotent Player prefab remake pass (§2.4 / §41.2 / Root-vs-Visual law).
    /// Wires remake authorities onto Root, keeps Visual presentation-only, preserves prefab .meta GUIDs.
    /// </summary>
    public static class PlayerPrefabRemakePass
    {
        public const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        public const string PlayerCanonicalPrefabPath = "Assets/_Project/Prefabs/Player/Player_Canonical.prefab";

        const string MenuRemake = "The Last Sasak/Integration/T-120 Player Prefab Remake Pass";
        const string MenuValidate = "The Last Sasak/Integration/T-120 Validate Player Prefabs";

        static readonly string[] RequiredRootAuthorities =
        {
            nameof(CharacterController),
            nameof(PlayerMotor),
            nameof(PlayerFacingController),
            nameof(PlayerInputReader),
            nameof(PlayerInputBuffer),
            nameof(PlayerCombatController),
            nameof(ParryDodgeController),
            nameof(PerfectDodgeValidator),
            nameof(CounterOpportunityController),
            nameof(PlayerHealthComponent),
            nameof(PlayerShieldRuntime),
            nameof(InvulnerabilityHandler),
            nameof(HitboxController),
            nameof(ParryWindow),
            nameof(PlayerAnimationController),
            nameof(EquipmentController),
            nameof(ArtifactController),
            nameof(PlayerStatController),
            nameof(PlayerDeathHandler),
        };

        static readonly Type[] ForbiddenOnVisual =
        {
            typeof(CharacterController),
            typeof(PlayerMotor),
            typeof(NavMeshAgent),
            typeof(Rigidbody),
            typeof(PlayerCombatController),
            typeof(ParryDodgeController),
            typeof(PlayerHealthComponent),
            typeof(PlayerInputReader),
            typeof(PlayerInputBuffer),
            typeof(HitboxController),
            typeof(DamageResolver),
        };

        [MenuItem(MenuRemake)]
        public static void ExecuteRemakePass()
        {
            SasakEditorPaths.EnsureFolder("Assets/_Project/Prefabs/Player");

            var report = new StringBuilder();
            report.AppendLine("[T-120] Player Prefab Remake Pass");

            int changed = 0;
            changed += RemakeOne(PlayerPrefabPath, report) ? 1 : 0;
            changed += RemakeOne(PlayerCanonicalPrefabPath, report) ? 1 : 0;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            report.AppendLine(changed > 0
                ? $"Done. Updated {changed} prefab(s). Prefab .meta GUIDs preserved."
                : "Done. Prefabs already satisfied remake wiring (idempotent no-op).");
            Debug.Log(report.ToString());
        }

        [MenuItem(MenuValidate)]
        public static void ValidatePlayerPrefabs()
        {
            var report = new StringBuilder();
            report.AppendLine("[T-120] Player Prefab Validation");
            bool ok = true;
            ok &= ValidateOne(PlayerPrefabPath, report);
            ok &= ValidateOne(PlayerCanonicalPrefabPath, report);
            if (ok)
                Debug.Log(report + "PASS — Root/Visual + remake authorities OK.");
            else
                Debug.LogError(report + "FAIL — see issues above. Re-run Remake Pass.");
        }

        static bool RemakeOne(string prefabPath, StringBuilder report)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (asset == null)
            {
                report.AppendLine($"  MISSING prefab: {prefabPath}");
                return false;
            }

            GameObject rootGo = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                bool dirty = ApplyRemake(rootGo, report, prefabPath);
                if (dirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(rootGo, prefabPath);
                    report.AppendLine($"  SAVED {prefabPath}");
                }
                else
                {
                    report.AppendLine($"  OK (no changes) {prefabPath}");
                }

                return dirty;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rootGo);
            }
        }

        static bool ApplyRemake(GameObject root, StringBuilder report, string prefabPath)
        {
            bool dirty = false;
            var notes = new List<string>();

            root.tag = "Player";
            int playerLayer = GameplayLayers.Player;
            if (playerLayer >= 0 && root.layer != playerLayer)
            {
                root.layer = playerLayer;
                dirty = true;
                notes.Add("set Player layer");
            }

            Transform visual = EnsureVisualChild(root, ref dirty, notes);
            EnsureRootSocket(root, "CameraTarget", new Vector3(0f, 1.4f, 0f), ref dirty, notes);
            EnsureRootSocket(root, "WeaponSocket", new Vector3(0.35f, 1.0f, 0.25f), ref dirty, notes);
            Transform attackPoint = EnsureAttackPointOnRoot(root, visual, ref dirty, notes);

            dirty |= MoveVisualOnlyChildrenUnderVisual(root, visual, notes);
            dirty |= StripPresentationComponentsFromRoot(root, visual, notes);
            dirty |= StripGameplayFromVisual(visual, notes);
            dirty |= EnsureCharacterController(root, notes);
            dirty |= EnsureRemakeComponents(root, notes);
            dirty |= WireSerializedRefs(root, visual, attackPoint, notes);
            dirty |= ApplyGreenPlaceholderMaterials(visual, notes);
            dirty |= DisableParallelMovementAuthority(root, notes);

            foreach (string n in notes)
                report.AppendLine($"    [{System.IO.Path.GetFileNameWithoutExtension(prefabPath)}] {n}");

            return dirty;
        }

        static Transform EnsureVisualChild(GameObject root, ref bool dirty, List<string> notes)
        {
            Transform visual = root.transform.Find("Visual");
            if (visual != null)
                return visual;

            var go = new GameObject("Visual");
            visual = go.transform;
            visual.SetParent(root.transform, false);
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.one;
            dirty = true;
            notes.Add("created Visual child");
            return visual;
        }

        static void EnsureRootSocket(
            GameObject root,
            string name,
            Vector3 localPos,
            ref bool dirty,
            List<string> notes)
        {
            Transform existing = root.transform.Find(name);
            if (existing != null)
            {
                if (existing.parent != root.transform)
                {
                    existing.SetParent(root.transform, true);
                    dirty = true;
                    notes.Add($"moved {name} to Root");
                }

                return;
            }

            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = localPos;
            dirty = true;
            notes.Add($"created Root/{name}");
        }

        static Transform EnsureAttackPointOnRoot(
            GameObject root,
            Transform visual,
            ref bool dirty,
            List<string> notes)
        {
            Transform attack = FindDeepChild(root.transform, "AttackPoint");
            if (attack == null)
            {
                var go = new GameObject("AttackPoint");
                attack = go.transform;
                attack.SetParent(root.transform, false);
                attack.localPosition = new Vector3(0f, 1f, 1f);
                dirty = true;
                notes.Add("created Root/AttackPoint");
                return attack;
            }

            if (attack.parent != root.transform)
            {
                // Prefer world-preserving move out of Visual.
                Vector3 world = attack.position;
                Quaternion rot = attack.rotation;
                attack.SetParent(root.transform, true);
                attack.position = world;
                attack.rotation = rot;
                dirty = true;
                notes.Add("moved AttackPoint from Visual → Root");
            }

            return attack;
        }

        static bool MoveVisualOnlyChildrenUnderVisual(GameObject root, Transform visual, List<string> notes)
        {
            bool dirty = false;
            string[] keepOnRoot =
            {
                "Visual", "CameraTarget", "AttackPoint", "WeaponSocket", "Hitbox", "Hurtbox"
            };

            var toMove = new List<Transform>();
            for (int i = 0; i < root.transform.childCount; i++)
            {
                Transform child = root.transform.GetChild(i);
                if (child == visual)
                    continue;

                bool keep = false;
                for (int k = 0; k < keepOnRoot.Length; k++)
                {
                    if (string.Equals(child.name, keepOnRoot[k], StringComparison.OrdinalIgnoreCase) ||
                        child.name.IndexOf("Socket", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        keep = true;
                        break;
                    }
                }

                if (keep)
                    continue;

                bool namedVisual =
                    string.Equals(child.name, "unitychan", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(child.name, "Mesh", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(child.name, "Model", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(child.name, "Body", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(child.name, "Placeholder", StringComparison.OrdinalIgnoreCase);

                bool hasPresentation =
                    child.GetComponentInChildren<Renderer>(true) != null ||
                    child.GetComponentInChildren<Animator>(true) != null ||
                    child.GetComponentInChildren<TrailRenderer>(true) != null ||
                    child.GetComponentInChildren<ParticleSystem>(true) != null;

                bool hasGameplayAuthority =
                    child.GetComponent<PlayerMotor>() != null ||
                    child.GetComponent<CharacterController>() != null ||
                    child.GetComponent<NavMeshAgent>() != null;

                if ((namedVisual || hasPresentation) && !hasGameplayAuthority)
                    toMove.Add(child);
            }

            foreach (Transform t in toMove)
            {
                t.SetParent(visual, true);
                dirty = true;
                notes.Add($"moved '{t.name}' under Visual");
            }

            return dirty;
        }

        static bool StripPresentationComponentsFromRoot(GameObject root, Transform visual, List<string> notes)
        {
            bool dirty = false;

            // Animator belongs under Visual (or as child of Visual hierarchy).
            var rootAnimator = root.GetComponent<Animator>();
            if (rootAnimator != null)
            {
                // Prefer relocating by ensuring Visual has an Animator; destroy Root's if Visual already has one.
                Animator visualAnimator = visual.GetComponentInChildren<Animator>(true);
                if (visualAnimator != null && visualAnimator != rootAnimator)
                {
                    UnityEngine.Object.DestroyImmediate(rootAnimator);
                    dirty = true;
                    notes.Add("removed Animator from Root (Visual already owns one)");
                }
                else
                {
                    // Move component by recreating on Visual — Animator cannot MoveComponent easily; parent a host.
                    var host = new GameObject("AnimatorHost");
                    host.transform.SetParent(visual, false);
                    // Copy controller refs
                    var moved = host.AddComponent<Animator>();
                    moved.runtimeAnimatorController = rootAnimator.runtimeAnimatorController;
                    moved.avatar = rootAnimator.avatar;
                    moved.applyRootMotion = false;
                    moved.cullingMode = rootAnimator.cullingMode;
                    moved.updateMode = rootAnimator.updateMode;
                    UnityEngine.Object.DestroyImmediate(rootAnimator);
                    dirty = true;
                    notes.Add("relocated Root Animator → Visual/AnimatorHost");
                }
            }

            foreach (var mf in root.GetComponents<MeshFilter>())
            {
                UnityEngine.Object.DestroyImmediate(mf);
                dirty = true;
                notes.Add("removed MeshFilter from Root");
            }

            foreach (var mr in root.GetComponents<MeshRenderer>())
            {
                UnityEngine.Object.DestroyImmediate(mr);
                dirty = true;
                notes.Add("removed MeshRenderer from Root");
            }

            foreach (var smr in root.GetComponents<SkinnedMeshRenderer>())
            {
                UnityEngine.Object.DestroyImmediate(smr);
                dirty = true;
                notes.Add("removed SkinnedMeshRenderer from Root");
            }

            foreach (var trail in root.GetComponents<TrailRenderer>())
            {
                // Move trail under Visual/WeaponTrail
                var trailGo = new GameObject("WeaponTrail");
                trailGo.transform.SetParent(visual, false);
                trailGo.transform.localPosition = new Vector3(0.35f, 1.0f, 0.4f);
                var newTrail = trailGo.AddComponent<TrailRenderer>();
                EditorUtility.CopySerialized(trail, newTrail);
                UnityEngine.Object.DestroyImmediate(trail);
                dirty = true;
                notes.Add("moved TrailRenderer Root → Visual/WeaponTrail");
            }

            foreach (var ps in root.GetComponents<ParticleSystem>())
            {
                UnityEngine.Object.DestroyImmediate(ps);
                dirty = true;
                notes.Add("removed ParticleSystem from Root");
            }

            return dirty;
        }

        static bool StripGameplayFromVisual(Transform visual, List<string> notes)
        {
            bool dirty = false;
            if (visual == null)
                return false;

            foreach (Type t in ForbiddenOnVisual)
            {
                var comps = visual.GetComponentsInChildren(t, true);
                foreach (Component c in comps)
                {
                    if (c == null)
                        continue;
                    // Components on Visual subtree that are gameplay authorities must go.
                    // Exception: none — all listed types are Root-only.
                    notes.Add($"WARN removed forbidden {t.Name} from Visual/{c.gameObject.name}");
                    UnityEngine.Object.DestroyImmediate(c);
                    dirty = true;
                }
            }

            return dirty;
        }

        static bool EnsureCharacterController(GameObject root, List<string> notes)
        {
            bool dirty = false;
            var cc = root.GetComponent<CharacterController>();
            if (cc == null)
            {
                cc = root.AddComponent<CharacterController>();
                notes.Add("added CharacterController");
                dirty = true;
            }

            // Align with remake movement config defaults when unset/odd.
            if (cc.height < 1.5f || cc.height > 2.5f)
            {
                cc.height = 2f;
                dirty = true;
            }

            if (cc.radius < 0.2f || cc.radius > 0.6f)
            {
                cc.radius = 0.35f;
                dirty = true;
            }

            if (Mathf.Abs(cc.center.y - 1f) > 0.01f)
            {
                cc.center = new Vector3(0f, 1f, 0f);
                dirty = true;
            }

            if (dirty && !notes.Exists(n => n.StartsWith("added CharacterController", StringComparison.Ordinal)))
                notes.Add("normalized CharacterController dimensions");

            return dirty;
        }

        static bool EnsureRemakeComponents(GameObject root, List<string> notes)
        {
            bool dirty = false;

            dirty |= EnsureComponent<PlayerMotor>(root, notes);
            dirty |= EnsureComponent<PlayerFacingController>(root, notes);
            dirty |= EnsureComponent<PlayerInputReader>(root, notes);
            dirty |= EnsureComponent<PlayerInputBuffer>(root, notes);
            dirty |= EnsureComponent<PlayerCombatController>(root, notes);
            dirty |= EnsureComponent<ParryDodgeController>(root, notes);
            dirty |= EnsureComponent<PerfectDodgeValidator>(root, notes);
            dirty |= EnsureComponent<CounterOpportunityController>(root, notes);
            dirty |= EnsureComponent<InvulnerabilityHandler>(root, notes);
            dirty |= EnsureComponent<PlayerShieldRuntime>(root, notes);
            dirty |= EnsureComponent<PlayerHealthComponent>(root, notes);
            dirty |= EnsureComponent<HitboxController>(root, notes);
            dirty |= EnsureComponent<ParryWindow>(root, notes);
            dirty |= EnsureComponent<PlayerAnimationController>(root, notes);
            dirty |= EnsureComponent<PlayerDeathHandler>(root, notes);
            dirty |= EnsureComponent<PlayerStatController>(root, notes);
            dirty |= EnsureComponent<EquipmentController>(root, notes);
            dirty |= EnsureComponent<ArtifactController>(root, notes);
            dirty |= EnsureComponent<MeleeSlashVfx>(root, notes);
            dirty |= EnsureComponent<ProceduralWeaponAnimator>(root, notes);

            // Legacy AdapterWrap components — keep if present; add only when needed for GUID-safe callers.
#pragma warning disable CS0618
            dirty |= EnsureComponent<PlayerActionController>(root, notes);
            dirty |= EnsureComponent<AttackController>(root, notes);
            dirty |= EnsureComponent<DodgeController>(root, notes);
            dirty |= EnsureComponent<ParryController>(root, notes);
#pragma warning restore CS0618
            dirty |= EnsureComponent<Health>(root, notes);

            return dirty;
        }

        static bool EnsureComponent<T>(GameObject root, List<string> notes) where T : Component
        {
            if (root.GetComponent<T>() != null)
                return false;
            root.AddComponent<T>();
            notes.Add($"added {typeof(T).Name}");
            return true;
        }

        static bool WireSerializedRefs(
            GameObject root,
            Transform visual,
            Transform attackPoint,
            List<string> notes)
        {
            bool dirty = false;

            var movementConfig = AssetDatabase.LoadAssetAtPath<PlayerMovementConfig>(
                "Assets/_Project/Data/player/Player Movement Config.asset");
            var baseStats = AssetDatabase.LoadAssetAtPath<PlayerBaseStatsSO>(
                "Assets/_Project/Data/player/PlayerBaseStats_Default.asset");
            var keris = AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>(
                "Assets/_Project/Data/Weapons/WPN-001_Keris.asset");
            var fallbackAtk = AssetDatabase.LoadAssetAtPath<AttackDefinitionSO>(
                "Assets/_Project/Data/player/P_1Basic_Attack Definition SO.asset");
            var windPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Combat/SpiritArrow.prefab");
            var gendang = AssetDatabase.LoadAssetAtPath<ArtifactDefinitionSO>(
                "Assets/_Project/Data/Artifacts/Baseline/ART-VS_Gendang_Beleq.asset");
            var perisai = AssetDatabase.LoadAssetAtPath<ArtifactDefinitionSO>(
                "Assets/_Project/Data/Artifacts/Baseline/ART-VS_Perisai_Sasak.asset");
            var greenMat = AssetDatabase.LoadAssetAtPath<Material>(
                $"{SasakEditorPaths.Materials}/M_Green_Player.mat");

            AttackComboSO[] kerisCombos = LoadKerisCombos();

            // PlayerMotor.Config
            var motor = root.GetComponent<PlayerMotor>();
            if (motor != null && movementConfig != null)
                dirty |= SetObjectRef(motor, "Config", movementConfig, notes, "PlayerMotor.Config");

            var facing = root.GetComponent<PlayerFacingController>();
            if (facing != null && movementConfig != null)
                dirty |= SetObjectRef(facing, "Config", movementConfig, notes, "PlayerFacingController.Config");

            // PlayerCombatController
            var combat = root.GetComponent<PlayerCombatController>();
            if (combat != null)
            {
                dirty |= SetObjectRef(combat, "attackPoint", attackPoint, notes, "PlayerCombatController.attackPoint");
                dirty |= SetLayerMask(combat, "targetMask", GameplayLayers.EnemyMask, notes, "PlayerCombatController.targetMask");
                if (fallbackAtk != null)
                    dirty |= SetObjectRef(combat, "fallbackDefinition", fallbackAtk, notes, "PlayerCombatController.fallbackDefinition");
                if (kerisCombos != null && kerisCombos.Length > 0)
                    dirty |= SetObjectArray(combat, "fallbackRemakeCombos", kerisCombos, notes, "PlayerCombatController.fallbackRemakeCombos");
                if (windPrefab != null)
                    dirty |= SetObjectRef(combat, "windProjectilePrefab", windPrefab, notes, "PlayerCombatController.windProjectilePrefab");
            }

#pragma warning disable CS0618
            var attackCtrl = root.GetComponent<AttackController>();
            if (attackCtrl != null)
            {
                dirty |= SetObjectRef(attackCtrl, "AttackPoint", attackPoint, notes, "AttackController.AttackPoint");
                dirty |= SetLayerMask(attackCtrl, "TargetMask", GameplayLayers.EnemyMask, notes, "AttackController.TargetMask");
                if (fallbackAtk != null)
                    dirty |= SetObjectRef(attackCtrl, "Definition", fallbackAtk, notes, "AttackController.Definition");
            }
#pragma warning restore CS0618

            // Health stack
            var healthAuth = root.GetComponent<PlayerHealthComponent>();
            var shield = root.GetComponent<PlayerShieldRuntime>();
            var invuln = root.GetComponent<InvulnerabilityHandler>();
            var legacyHealth = root.GetComponent<Health>();
            if (healthAuth != null)
            {
                if (baseStats != null)
                    dirty |= SetObjectRef(healthAuth, "baseStats", baseStats, notes, "PlayerHealthComponent.baseStats");
                if (invuln != null)
                    dirty |= SetObjectRef(healthAuth, "invulnerability", invuln, notes, "PlayerHealthComponent.invulnerability");
                if (shield != null)
                    dirty |= SetObjectRef(healthAuth, "shieldRuntime", shield, notes, "PlayerHealthComponent.shieldRuntime");
                if (legacyHealth != null)
                    dirty |= SetObjectRef(healthAuth, "legacyHealthAdapter", legacyHealth, notes, "PlayerHealthComponent.legacyHealthAdapter");
            }

            var stats = root.GetComponent<PlayerStatController>();
            if (stats != null && baseStats != null)
                dirty |= SetObjectRef(stats, "baseStatsAsset", baseStats, notes, "PlayerStatController.baseStatsAsset");

            // Equipment / Artifacts
            var equipment = root.GetComponent<EquipmentController>();
            if (equipment != null && keris != null)
                dirty |= SetObjectRef(equipment, "initialWeaponSlot1", keris, notes, "EquipmentController.initialWeaponSlot1");

            var artifacts = root.GetComponent<ArtifactController>();
            if (artifacts != null)
            {
                dirty |= SetInt(artifacts, "maxArtifactSlots", 2, notes, "ArtifactController.maxArtifactSlots");
                dirty |= SetLayerMask(artifacts, "enemyMask", GameplayLayers.EnemyMask, notes, "ArtifactController.enemyMask");
                if (gendang != null || perisai != null)
                {
                    var list = new List<ArtifactDefinitionSO>();
                    if (gendang != null) list.Add(gendang);
                    if (perisai != null) list.Add(perisai);
                    dirty |= SetObjectList(artifacts, "startingArtifacts", list, notes, "ArtifactController.startingArtifacts");
                }
                else
                {
                    notes.Add("WARN missing ART-VS_* — run Data/Generate Vertical Slice Artifacts");
                }
            }

            // Animation → Visual Animator
            var animCtrl = root.GetComponent<PlayerAnimationController>();
            Animator animator = visual != null ? visual.GetComponentInChildren<Animator>(true) : null;
            if (animCtrl != null)
            {
                if (animator != null)
                    dirty |= SetObjectRef(animCtrl, "animator", animator, notes, "PlayerAnimationController.animator");
                if (motor != null)
                    dirty |= SetObjectRef(animCtrl, "motor", motor, notes, "PlayerAnimationController.motor");
                if (facing != null)
                    dirty |= SetObjectRef(animCtrl, "facing", facing, notes, "PlayerAnimationController.facing");
                if (combat != null)
                    dirty |= SetObjectRef(animCtrl, "combat", combat, notes, "PlayerAnimationController.combat");
                if (stats != null)
                    dirty |= SetObjectRef(animCtrl, "stats", stats, notes, "PlayerAnimationController.stats");
            }

            // Procedural weapon visual
            var proc = root.GetComponent<ProceduralWeaponAnimator>();
            if (proc != null && visual != null)
                dirty |= SetObjectRef(proc, "visual", visual, notes, "ProceduralWeaponAnimator.visual");

            // MeleeSlashVfx trail under Visual
            var slash = root.GetComponent<MeleeSlashVfx>();
            if (slash != null && visual != null)
            {
                TrailRenderer trail = visual.GetComponentInChildren<TrailRenderer>(true);
                if (trail == null)
                {
                    var trailGo = visual.Find("WeaponTrail");
                    if (trailGo == null)
                    {
                        var go = new GameObject("WeaponTrail");
                        go.transform.SetParent(visual, false);
                        go.transform.localPosition = new Vector3(0.35f, 1.0f, 0.4f);
                        trail = go.AddComponent<TrailRenderer>();
                        trail.time = MeleeSlashVfx.LightTrailTimeSeconds;
                        trail.widthMultiplier = 0.12f;
                        trail.emitting = false;
                        if (greenMat != null)
                            trail.sharedMaterial = greenMat;
                        dirty = true;
                        notes.Add("created Visual/WeaponTrail TrailRenderer");
                    }
                    else
                    {
                        trail = trailGo.GetComponent<TrailRenderer>();
                    }
                }

                if (trail != null)
                    dirty |= SetObjectRef(slash, "slashTrail", trail, notes, "MeleeSlashVfx.slashTrail");
            }

            // Cross-bind equipment / artifact / loot if fields exist
            var tx = root.GetComponent<EquipmentTransactionHandler>();
            if (tx != null)
            {
                var inv = root.GetComponent<TheLastSasak.Items.Inventory.Inventory>();
                if (inv != null)
                    dirty |= SetObjectRef(tx, "inventory", inv, notes, "EquipmentTransactionHandler.inventory");
                if (equipment != null)
                    dirty |= SetObjectRef(tx, "equipmentController", equipment, notes, "EquipmentTransactionHandler.equipmentController");
                if (artifacts != null)
                    dirty |= SetObjectRef(tx, "artifactController", artifacts, notes, "EquipmentTransactionHandler.artifactController");
            }

            if (keris == null)
                notes.Add("WARN missing WPN-001_Keris — run Data/Generate Vertical Slice Weapons");
            if (kerisCombos == null || kerisCombos.Length == 0)
                notes.Add("WARN missing Keris AttackComboSO chain — run Data/Generate Vertical Slice Weapons");

            return dirty;
        }

        static AttackComboSO[] LoadKerisCombos()
        {
            string[] paths =
            {
                "Assets/_Project/Data/Combat/Combos/ATK-Keris_Light_01.asset",
                "Assets/_Project/Data/Combat/Combos/ATK-Keris_Light_02.asset",
                "Assets/_Project/Data/Combat/Combos/ATK-Keris_Light_03.asset",
                "Assets/_Project/Data/Combat/Combos/ATK-Keris_Light_04.asset",
                "Assets/_Project/Data/Combat/Combos/ATK-Keris_Heavy_Finisher.asset",
            };

            var list = new List<AttackComboSO>(5);
            for (int i = 0; i < paths.Length; i++)
            {
                var so = AssetDatabase.LoadAssetAtPath<AttackComboSO>(paths[i]);
                if (so != null)
                    list.Add(so);
            }

            if (list.Count > 0)
                return list.ToArray();

            // Fallback: discover any Keris combo assets under Combos folder.
            string[] guids = AssetDatabase.FindAssets("t:AttackComboSO Keris", new[] { SasakEditorPaths.CombatCombos });
            foreach (string guid in guids)
            {
                var so = AssetDatabase.LoadAssetAtPath<AttackComboSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (so != null)
                    list.Add(so);
            }

            return list.Count > 0 ? list.ToArray() : Array.Empty<AttackComboSO>();
        }

        static bool ApplyGreenPlaceholderMaterials(Transform visual, List<string> notes)
        {
            if (visual == null)
                return false;

            Material green = AssetDatabase.LoadAssetAtPath<Material>(
                $"{SasakEditorPaths.Materials}/M_Green_Player.mat");
            if (green == null)
            {
                notes.Add("WARN missing M_Green_Player.mat");
                return false;
            }

            bool dirty = false;
            var renderers = visual.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                if (r == null)
                    continue;

                // Only retint greybox primitives / explicit placeholders — never overwrite authored character mats.
                string n = r.gameObject.name;
                bool isPlaceholder =
                    n.IndexOf("Placeholder", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Greybox", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.Equals("Capsule", StringComparison.OrdinalIgnoreCase) ||
                    n.Equals("Body", StringComparison.OrdinalIgnoreCase) && r is MeshRenderer;

                if (!isPlaceholder)
                    continue;

                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != green)
                    {
                        mats[i] = green;
                        changed = true;
                    }
                }

                if (changed)
                {
                    r.sharedMaterials = mats;
                    dirty = true;
                    notes.Add($"applied M_Green_Player → {r.gameObject.name}");
                }
            }

            return dirty;
        }

        static bool DisableParallelMovementAuthority(GameObject root, List<string> notes)
        {
#pragma warning disable CS0618
            var movement = root.GetComponent<PlayerMovement>();
#pragma warning restore CS0618
            if (movement == null)
                return false;

            if (movement.enabled)
            {
                movement.enabled = false;
                notes.Add("disabled obsolete PlayerMovement (PlayerMotor is sole Move authority)");
                return true;
            }

            return false;
        }

        static bool ValidateOne(string prefabPath, StringBuilder report)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                report.AppendLine($"-- {prefabPath}");
                bool ok = true;
                Transform visual = root.transform.Find("Visual");
                if (visual == null)
                {
                    report.AppendLine("  ERROR: missing Visual child");
                    ok = false;
                }

                if (root.GetComponent<CharacterController>() == null)
                {
                    report.AppendLine("  ERROR: missing CharacterController on Root");
                    ok = false;
                }

                if (root.GetComponent<PlayerMotor>() == null)
                {
                    report.AppendLine("  ERROR: missing PlayerMotor on Root");
                    ok = false;
                }

                if (root.GetComponent<PlayerCombatController>() == null)
                {
                    report.AppendLine("  ERROR: missing PlayerCombatController on Root");
                    ok = false;
                }

                if (root.GetComponent<ParryDodgeController>() == null)
                {
                    report.AppendLine("  ERROR: missing ParryDodgeController on Root");
                    ok = false;
                }

                if (root.GetComponent<PlayerHealthComponent>() == null)
                {
                    report.AppendLine("  ERROR: missing PlayerHealthComponent on Root");
                    ok = false;
                }

                if (visual != null)
                {
                    foreach (Type t in ForbiddenOnVisual)
                    {
                        var found = visual.GetComponentsInChildren(t, true);
                        if (found != null && found.Length > 0)
                        {
                            report.AppendLine($"  ERROR: {t.Name} found under Visual ({found[0].gameObject.name})");
                            ok = false;
                        }
                    }

                    if (visual.GetComponentInChildren<Renderer>(true) == null &&
                        visual.GetComponentInChildren<Animator>(true) == null)
                    {
                        report.AppendLine("  WARN: Visual has no Renderer/Animator (placeholder may be empty)");
                    }
                }

                Transform attack = root.transform.Find("AttackPoint");
                if (attack == null)
                {
                    report.AppendLine("  ERROR: AttackPoint missing on Root");
                    ok = false;
                }
                else if (attack.parent != root.transform)
                {
                    report.AppendLine("  ERROR: AttackPoint not direct child of Root");
                    ok = false;
                }

                foreach (string name in RequiredRootAuthorities)
                {
                    // Soft check via type name presence among components.
                    bool present = false;
                    foreach (var c in root.GetComponents<Component>())
                    {
                        if (c != null && c.GetType().Name == name)
                        {
                            present = true;
                            break;
                        }
                    }

                    if (!present)
                    {
                        report.AppendLine($"  ERROR: missing Root component {name}");
                        ok = false;
                    }
                }

                if (ok)
                    report.AppendLine("  PASS");
                return ok;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static Transform FindDeepChild(Transform parent, string name)
        {
            if (parent == null)
                return null;
            if (parent.name == name)
                return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindDeepChild(parent.GetChild(i), name);
                if (found != null)
                    return found;
            }

            return null;
        }

        static bool SetObjectRef(UnityEngine.Object target, string property, UnityEngine.Object value, List<string> notes, string label)
        {
            if (target == null || value == null)
                return false;
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
                return false;
            if (prop.objectReferenceValue == value)
                return false;
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            notes.Add($"wired {label}");
            return true;
        }

        static bool SetObjectArray(UnityEngine.Object target, string property, UnityEngine.Object[] values, List<string> notes, string label)
        {
            if (target == null || values == null)
                return false;
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null || !prop.isArray)
                return false;

            bool same = prop.arraySize == values.Length;
            if (same)
            {
                for (int i = 0; i < values.Length; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue != values[i])
                    {
                        same = false;
                        break;
                    }
                }
            }

            if (same)
                return false;

            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            notes.Add($"wired {label}[{values.Length}]");
            return true;
        }

        static bool SetObjectList(UnityEngine.Object target, string property, List<ArtifactDefinitionSO> values, List<string> notes, string label)
        {
            if (target == null || values == null)
                return false;
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null || !prop.isArray)
                return false;

            bool same = prop.arraySize == values.Count;
            if (same)
            {
                for (int i = 0; i < values.Count; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue != values[i])
                    {
                        same = false;
                        break;
                    }
                }
            }

            if (same)
                return false;

            prop.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            notes.Add($"wired {label}[{values.Count}]");
            return true;
        }

        static bool SetLayerMask(UnityEngine.Object target, string property, int mask, List<string> notes, string label)
        {
            if (target == null || mask == 0)
                return false;
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
                return false;
            if (prop.intValue == mask)
                return false;
            prop.intValue = mask;
            so.ApplyModifiedPropertiesWithoutUndo();
            notes.Add($"wired {label}");
            return true;
        }

        static bool SetInt(UnityEngine.Object target, string property, int value, List<string> notes, string label)
        {
            if (target == null)
                return false;
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
                return false;
            if (prop.intValue == value)
                return false;
            prop.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            notes.Add($"wired {label}={value}");
            return true;
        }
    }
}
