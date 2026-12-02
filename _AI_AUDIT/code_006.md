# code — Part 6


## `Assets/_Project/ScriptableObjects/Enemy/EnemyAttackPatternSO.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

public enum TelegraphShape
{
    Cone,
    Circle,
    Line,
    TargetedZone
}

public enum AttackDeliveryType
{
    Melee,
    Projectile,
    TargetedZone,
    SupportEmpower
}

[Serializable]
public class AttackSwingStep
{
    [Header("Tipe Eksekusi (Phase 3)")]
    public AttackDeliveryType deliveryType = AttackDeliveryType.Melee;

    [Header("Timing (Detik)")]
    [Tooltip("Durasi peringatan visual di lantai sebelum serangan dimulai")]
    public float telegraphDuration = 0.45f;
    [Tooltip("Durasi ancang-ancang animasi setelah telegraph selesai")]
    public float startupDuration = 0.12f;
    [Tooltip("Durasi hitbox aktif / pelepasan serangan")]
    public float executionDuration = 0.10f;
    [Tooltip("Jeda setelah tahap ini selesai")]
    public float recoveryDuration = 0.35f;

    [Header("Area & Telegraph")]
    public TelegraphShape telegraphShape = TelegraphShape.Cone;
    public float range = 2.2f;
    [Range(15f, 360f)]
    public float angle = 95f;
    public float width = 1.2f;

    [Header("Combat & Movement")]
    public float damageMultiplier = 1.0f;
    public float staggerDamage = 15f;
    [Tooltip("Dorongan maju (+) atau mundur/retreat (-) saat startup")]
    public float lungeDistance = 0.6f;
    public float lungeDuration = 0.12f;
    public bool lockRotationOnStartup = true;

    [Header("Phase 3 — Projectile Settings (Ranger)")]
    [Min(1)] public int projectileCount = 1;
    [Range(0f, 120f)] public float projectileSpreadAngle = 18f;

    [Header("Phase 3 — Targeted Zone / Hazard (Ranger & Controller)")]
    public float zoneRadius = 2.0f;
    [Tooltip("0 = ledakan instan saat execution (Ground Mark), >0 = hazard bertahan di arena")]
    public float zonePersistDuration = 0f;
    public float zoneTickInterval = 0.65f;
    public bool trackPlayerDuringTelegraph = true;
    [Tooltip("Opsional: prefab VFX hazard. Jika kosong, memakai visual ground zone otomatis")]
    public GameObject customHazardPrefab;

    [Header("Phase 3 — Support Empower (Controller)")]
    public float empowerRadius = 7.5f;
    public float empowerDuration = 5.0f;
    public float empowerSpeedMultiplier = 1.25f;
    public float empowerDamageMultiplier = 1.20f;
}

[CreateAssetMenu(fileName = "NewAttackPattern", menuName = "TheLastSasak/Combat/Enemy Attack Pattern")]
public class EnemyAttackPatternSO : ScriptableObject
{
    [Header("Identitas Pattern")]
    public string patternName = "Quick Slash";
    [Range(1, 100)]
    public int selectionWeight = 50;
    public float cooldown = 1.5f;

    [Header("Syarat Jarak (Approach)")]
    public float minTriggerRange = 0.5f;
    public float maxTriggerRange = 2.4f;

    [Header("Aturan Interaksi Player")]
    public bool canBeParried = true;
    public float parryStaggerBonus = 35f;
    public float baseDamage = 12f;

    [Header("Rangkaian Tahap Serangan (1 = Single, 2+ = Combo/Burst)")]
    public List<AttackSwingStep> swings = new List<AttackSwingStep>();

    [Header("Post-Attack Reposition")]
    public bool repositionAfterAttack = false;
    public float repositionDistance = 1.8f;

    [Header("Phase 4 — Multi-Stage Gate & Attack Chain")]
    [Min(1)] public int minBossPhase = 1;
    [Min(1)] public int maxBossPhase = 99;
    [Tooltip("Opsional: pattern lanjutan yang langsung dieksekusi setelah recovery tanpa kembali ke Approach")]
    public EnemyAttackPatternSO chainFollowUpPattern;
    [Range(0f, 1f)] public float chainFollowUpChance = 0f;
    [Min(1)] public int chainRequiredPhase = 1;
}
```

## `Assets/_Project/ScriptableObjects/Enemy/EnemyDefinitionSO.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyArchetype
{
    // Legacy archetypes (dipakai EnemySpawnPoint & RoomEncounterController)
    Melee,
    Ranged,
    Elite,

    // Phase 1-4 archetypes
    Vanguard,
    Skirmisher,
    Ranger,
    Bulwark,
    Controller,
    Boss
}

public enum PreferredCombatZone
{
    Front,
    Flank,
    Rear,
    Ranged
}

[Serializable]
public class BossStageConfig
{
    public string stageName = "Stage 2 — Enraged";
    [Tooltip("Masuk ke stage ini jika rasio HP <= nilai ini (0.6 = 60% HP)")]
    [Range(0.05f, 0.95f)] public float hpThresholdNormalized = 0.6f;
    [Tooltip("Atau masuk ke stage ini setelah terkena Stagger Break sebanyak N kali (0 = abaikan)")]
    public int staggerBreaksRequired = 0;

    [Header("Perubahan Tempo Stage")]
    [Min(0.6f)] public float moveSpeedMultiplier = 1.2f;
    [Min(0.4f)] public float cooldownMultiplier = 0.75f;
    [Min(0.4f)] public float decisionDelayMultiplier = 0.7f;
    [Min(0.8f)] public float damageMultiplier = 1.15f;

    [Header("Pola Serangan Baru di Stage Ini")]
    public EnemyAttackPatternSO stageTransitionPattern;
    public List<EnemyAttackPatternSO> unlockedPatterns = new List<EnemyAttackPatternSO>();
}

[CreateAssetMenu(fileName = "NewEnemyDefinition", menuName = "TLS/Enemy/Enemy Definition")]
public class EnemyDefinitionSO : ScriptableObject
{
    [Header("Identitas & Statistik Dasar (Legacy + Core)")]
    public string DisplayName = "Enemy";
    public EnemyArchetype Archetype = EnemyArchetype.Vanguard;
    public float MaxHealth = 40f;
    public float MoveSpeed = 3.5f;
    public float DetectRange = 12f;
    public float AttackRange = 1.8f;
    public float AttackDamage = 12f;
    public float AttackCooldown = 1.2f;
    public int ExpReward = 10;
    public int SoulsReward = 2;
    public AttackDefinitionSO Attack;

    [Header("Phase 1 — Positioning & Movement")]
    public float IdealCombatDistance = 2.0f;
    public float SpacingTolerance = 0.45f;
    public float StrafeSpeed = 2.2f;
    public float RepositionSpeed = 3.6f;
    public float RotationSpeed = 12f;

    [Header("Phase 1 — Stagger & Decision Rhythm")]
    public float StaggerPunishDuration = 2.0f;
    public Vector2 AttackDecisionDelay = new Vector2(0.25f, 0.55f);

    [Header("Phase 2 — Tactical Flanking & Spacing")]
    public PreferredCombatZone PreferredZone = PreferredCombatZone.Front;
    [Range(30f, 160f)] public float FlankAngle = 95f;
    public bool AllowRearFlank = false;
    [Range(15f, 90f)] public float PlayerFacingAvoidAngle = 45f;
    [Range(0f, 1f)] public float FlankRepositionChance = 0.65f;

    [Header("Phase 2 — Skirmisher Side Dash & Separation")]
    public bool CanSideDash = false;
    public float SideDashDistance = 2.2f;
    public float SideDashDuration = 0.18f;
    public float SideDashCooldown = 2.6f;
    public float SeparationRadius = 1.35f;
    public float SeparationStrength = 2.4f;

    [Header("Phase 3 — Ranger Spacing & Line of Sight")]
    [Tooltip("Jika player mendekat lebih dari jarak ini, Ranger akan mundur / Retreat Shot")]
    public float MinSafeDistance = 0f;
    public bool RequireLineOfSight = false;
    public LayerMask ObstacleLayerMask;

    [Header("Phase 3 — Bulwark Heavy Defense")]
    [Range(0f, 0.85f)] public float BaseStaggerResistance = 0f;
    public bool HasFrontalGuard = false;
    [Range(45f, 160f)] public float FrontalGuardAngle = 110f;

    [Header("Phase 4 — Elite & Boss Multi-Stage")]
    public bool IsEliteOrBoss = false;
    [Tooltip("Setiap kali pulih dari Staggered, MaxStagger bertambah sebesar persentase ini agar boss tidak mudah di-stunlock terus-menerus")]
    [Range(0f, 0.5f)] public float StaggerGrowthPerBreak = 0.20f;
    public List<BossStageConfig> BossStages = new List<BossStageConfig>();

    [Header("Phase 1-4 — Attack Patterns")]
    public List<EnemyAttackPatternSO> AttackPatterns = new List<EnemyAttackPatternSO>();

    public static EnemyDefinitionSO CreateRuntime(string name, EnemyArchetype type)
    {
        EnemyDefinitionSO so = CreateInstance<EnemyDefinitionSO>();
        so.name = name;
        so.DisplayName = name;
        so.Archetype = type;

        if (type == EnemyArchetype.Skirmisher)
        {
            so.MaxHealth = 32f;
            so.MoveSpeed = 4.3f;
            so.StrafeSpeed = 3.1f;
            so.RepositionSpeed = 4.6f;
            so.AttackRange = 1.7f;
            so.IdealCombatDistance = 2.1f;
            so.AttackDamage = 10f;
            so.PreferredZone = PreferredCombatZone.Flank;
            so.FlankAngle = 100f;
            so.AllowRearFlank = true;
            so.CanSideDash = true;
            so.AttackDecisionDelay = new Vector2(0.20f, 0.42f);
        }
        else if (type == EnemyArchetype.Ranged || type == EnemyArchetype.Ranger)
        {
            so.AttackRange = 8.5f;
            so.IdealCombatDistance = 7.5f;
            so.MinSafeDistance = 3.8f;
            so.RequireLineOfSight = true;
            so.DetectRange = 14f;
            so.AttackDamage = 9f;
            so.MaxHealth = 30f;
            so.MoveSpeed = 3.4f;
            so.StrafeSpeed = 2.8f;
            so.RepositionSpeed = 4.0f;
            so.PreferredZone = PreferredCombatZone.Ranged;
        }
        else if (type == EnemyArchetype.Bulwark)
        {
            so.MaxHealth = 140f;
            so.AttackDamage = 20f;
            so.MoveSpeed = 2.4f;
            so.StrafeSpeed = 1.1f;
            so.RepositionSpeed = 2.2f;
            so.RotationSpeed = 6.5f;
            so.AttackRange = 2.4f;
            so.IdealCombatDistance = 2.2f;
            so.BaseStaggerResistance = 0.35f;
            so.HasFrontalGuard = true;
            so.PreferredZone = PreferredCombatZone.Front;
        }
        else if (type == EnemyArchetype.Elite || type == EnemyArchetype.Boss)
        {
            bool isBoss = type == EnemyArchetype.Boss;
            so.IsEliteOrBoss = true;
            so.MaxHealth = isBoss ? 320f : 180f;
            so.AttackDamage = isBoss ? 22f : 18f;
            so.MoveSpeed = 3.4f;
            so.StrafeSpeed = 2.4f;
            so.RepositionSpeed = 3.8f;
            so.AttackRange = 2.5f;
            so.IdealCombatDistance = 2.3f;
            so.BaseStaggerResistance = 0.25f;
            so.StaggerPunishDuration = isBoss ? 2.4f : 2.1f;
            so.StaggerGrowthPerBreak = 0.20f;
            so.PreferredZone = PreferredCombatZone.Front;
        }
        else if (type == EnemyArchetype.Controller)
        {
            so.MaxHealth = 36f;
            so.AttackDamage = 10f;
            so.MoveSpeed = 3.1f;
            so.AttackRange = 9.5f;
            so.IdealCombatDistance = 8.5f;
            so.MinSafeDistance = 4.2f;
            so.DetectRange = 15f;
            so.PreferredZone = PreferredCombatZone.Ranged;
        }

        return so;
    }
}
```

## `Assets/_Project/ScriptableObjects/Enemy/EnemyModifierSO.cs`

```csharp
using UnityEngine;

public enum EnemyModifierType
{
    Swift,
    Armored,
    Aggressive,
    Empowered,
    Tactical,
    Custom
}

[CreateAssetMenu(fileName = "NewEnemyModifier", menuName = "TLS/Enemy/Enemy Modifier")]
public class EnemyModifierSO : ScriptableObject
{
    [Header("Identitas Modifier")]
    public string ModifierName = "Swift";
    public EnemyModifierType ModifierType = EnemyModifierType.Swift;

    [Header("Multiplier Ritme & Statistik")]
    [Min(0.5f)] public float MoveSpeedMultiplier = 1.0f;
    [Min(0.5f)] public float RepositionSpeedMultiplier = 1.0f;
    [Min(0.3f)] public float AttackCooldownMultiplier = 1.0f;
    [Min(0.3f)] public float DecisionDelayMultiplier = 1.0f;
    [Min(0.5f)] public float DamageMultiplier = 1.0f;

    [Header("Perubahan Perilaku Taktis")]
    [Range(0f, 0.6f)] public float BonusStaggerResistance = 0f;
    public bool GrantFrontalGuard = false;
    public bool GrantSideDash = false;
    [Range(0f, 1f)] public float BonusFlankRepositionChance = 0f;
    public bool ForceRepositionAfterAttack = false;
    [Range(0f, 0.5f)] public float BonusChainChance = 0f;

    [Header("Bonus Attack Pattern (Opsional)")]
    public EnemyAttackPatternSO ExtraAttackPattern;

    public static EnemyModifierSO CreateRuntime(EnemyModifierType type)
    {
        EnemyModifierSO mod = CreateInstance<EnemyModifierSO>();
        mod.ModifierType = type;
        mod.ModifierName = type.ToString();

        switch (type)
        {
            case EnemyModifierType.Swift:
                mod.MoveSpeedMultiplier = 1.30f;
                mod.RepositionSpeedMultiplier = 1.40f;
                mod.DecisionDelayMultiplier = 0.75f;
                mod.GrantSideDash = true;
                break;

            case EnemyModifierType.Armored:
                mod.MoveSpeedMultiplier = 0.90f;
                mod.BonusStaggerResistance = 0.30f;
                mod.GrantFrontalGuard = true;
                break;

            case EnemyModifierType.Aggressive:
                mod.MoveSpeedMultiplier = 1.15f;
                mod.AttackCooldownMultiplier = 0.65f;
                mod.DecisionDelayMultiplier = 0.55f;
                mod.DamageMultiplier = 1.15f;
                mod.BonusChainChance = 0.30f;
                break;

            case EnemyModifierType.Empowered:
                mod.MoveSpeedMultiplier = 1.15f;
                mod.DamageMultiplier = 1.25f;
                mod.AttackCooldownMultiplier = 0.85f;
                break;

            case EnemyModifierType.Tactical:
                mod.RepositionSpeedMultiplier = 1.25f;
                mod.GrantSideDash = true;
                mod.BonusFlankRepositionChance = 0.35f;
                mod.ForceRepositionAfterAttack = true;
                break;
        }

        return mod;
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Artifact/ArtifactController.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Items.Modifiers;

namespace TheLastSasak.Items.Artifact
{
    public class ArtifactController : MonoBehaviour
    {
        [Header("Slot Configuration")]
        [Range(1, 4)]
        [SerializeField] private int maxArtifactSlots = 2;

        [Header("Initial Loadout (Optional / Testing)")]
        [SerializeField] private List<ArtifactDefinitionSO> startingArtifacts = new List<ArtifactDefinitionSO>();

        [Header("Validation Options")]
        [SerializeField] private bool allowEquipWithoutInventoryInEditor = true;

        [Header("Runtime State (Read Only)")]
        [SerializeField] private ArtifactDefinitionSO[] equippedArtifacts;

        private IWeaponSwitchGate _actionGate;
        private IItemOwnershipQuery _ownershipQuery;

        public event Action<int, ArtifactDefinitionSO> OnArtifactEquipped;
        public event Action<int, ArtifactDefinitionSO> OnArtifactUnequipped;
        public event Action OnArtifactsChanged;

        public int SlotCount => maxArtifactSlots;
        public IReadOnlyList<ArtifactDefinitionSO> EquippedArtifacts => equippedArtifacts;

        private void Awake()
        {
            EnsureArrayInitialized();
            _actionGate = GetComponent<IWeaponSwitchGate>();
            _ownershipQuery = GetComponent<IItemOwnershipQuery>();
        }

        private void Start()
        {
            ApplyInitialArtifacts();
        }

        private void EnsureArrayInitialized()
        {
            if (equippedArtifacts == null || equippedArtifacts.Length != maxArtifactSlots)
            {
                equippedArtifacts = new ArtifactDefinitionSO[maxArtifactSlots];
            }
        }

        public void SetActionGate(IWeaponSwitchGate actionGate)
        {
            _actionGate = actionGate;
        }

        public void SetOwnershipQuery(IItemOwnershipQuery ownershipQuery)
        {
            _ownershipQuery = ownershipQuery;
        }

        public void ApplyInitialArtifacts()
        {
            EnsureArrayInitialized();
            Array.Clear(equippedArtifacts, 0, equippedArtifacts.Length);

            if (startingArtifacts != null)
            {
                int count = Mathf.Min(startingArtifacts.Count, maxArtifactSlots);
                for (int i = 0; i < count; i++)
                {
                    ArtifactDefinitionSO artifact = startingArtifacts[i];
                    if (artifact != null && !IsArtifactEquipped(artifact))
                    {
                        equippedArtifacts[i] = artifact;
                        OnArtifactEquipped?.Invoke(i, artifact);
                    }
                }
            }

            OnArtifactsChanged?.Invoke();
        }

        public bool TryEquipArtifact(int slotIndex, ArtifactDefinitionSO artifact)
        {
            EnsureArrayInitialized();

            if (!IsValidSlotIndex(slotIndex))
            {
                Debug.LogWarning($"[ArtifactController] Index slot artefak tidak valid: {slotIndex}.", this);
                return false;
            }

            if (artifact == null)
            {
                Debug.LogWarning("[ArtifactController] Gagal equip: ArtifactDefinitionSO null.", this);
                return false;
            }

            if (!CanModifyArtifacts())
            {
                return false;
            }

            if (!VerifyOwnership(artifact))
            {
                Debug.LogWarning($"[ArtifactController] Artefak '{artifact.ItemId}' tidak dimiliki di Inventory.", this);
                return false;
            }

            // S08: Cegah artefak yang sama dipasang di dua slot berbeda
            int existingSlot = FindSlotOfArtifact(artifact);
            if (existingSlot != -1 && existingSlot != slotIndex)
            {
                Debug.LogWarning($"[ArtifactController] Artefak '{artifact.ItemId}' sudah terpasang di slot {existingSlot}.", this);
                return false;
            }

            if (equippedArtifacts[slotIndex] == artifact)
            {
                return true;
            }

            ArtifactDefinitionSO previous = equippedArtifacts[slotIndex];
            if (previous != null)
            {
                equippedArtifacts[slotIndex] = null;
                OnArtifactUnequipped?.Invoke(slotIndex, previous);
            }

            equippedArtifacts[slotIndex] = artifact;
            OnArtifactEquipped?.Invoke(slotIndex, artifact);
            OnArtifactsChanged?.Invoke();
            return true;
        }

        public bool TryEquipArtifactAuto(ArtifactDefinitionSO artifact)
        {
            if (artifact == null) return false;

            int existingSlot = FindSlotOfArtifact(artifact);
            if (existingSlot != -1)
            {
                return true;
            }

            int emptySlot = FindFirstEmptySlot();
            int targetSlot = emptySlot != -1 ? emptySlot : 0;
            return TryEquipArtifact(targetSlot, artifact);
        }

        public bool TryUnequipArtifact(int slotIndex)
        {
            EnsureArrayInitialized();

            if (!IsValidSlotIndex(slotIndex))
            {
                return false;
            }

            ArtifactDefinitionSO current = equippedArtifacts[slotIndex];
            if (current == null)
            {
                return false;
            }

            if (!CanModifyArtifacts())
            {
                return false;
            }

            equippedArtifacts[slotIndex] = null;
            OnArtifactUnequipped?.Invoke(slotIndex, current);
            OnArtifactsChanged?.Invoke();
            return true;
        }

        public void ForceUnequipArtifact(ArtifactDefinitionSO artifact)
        {
            int slotIndex = FindSlotOfArtifact(artifact);
            if (slotIndex == -1) return;

            ArtifactDefinitionSO previous = equippedArtifacts[slotIndex];
            equippedArtifacts[slotIndex] = null;
            OnArtifactUnequipped?.Invoke(slotIndex, previous);
            OnArtifactsChanged?.Invoke();
        }

        public ArtifactDefinitionSO GetArtifactInSlot(int slotIndex)
        {
            EnsureArrayInitialized();
            return IsValidSlotIndex(slotIndex) ? equippedArtifacts[slotIndex] : null;
        }

        public IReadOnlyList<ArtifactDefinitionSO> GetActiveArtifacts()
        {
            EnsureArrayInitialized();
            List<ArtifactDefinitionSO> active = new List<ArtifactDefinitionSO>(maxArtifactSlots);
            for (int i = 0; i < equippedArtifacts.Length; i++)
            {
                if (equippedArtifacts[i] != null)
                {
                    active.Add(equippedArtifacts[i]);
                }
            }
            return active;
        }

        public IEnumerable<StatModifier> GetArtifactModifiers()
        {
            EnsureArrayInitialized();
            for (int i = 0; i < equippedArtifacts.Length; i++)
            {
                ArtifactDefinitionSO artifact = equippedArtifacts[i];
                if (artifact == null) continue;

                foreach (StatModifier mod in artifact.GetScopedModifiers())
                {
                    yield return mod;
                }
            }
        }

        public bool IsArtifactEquipped(ArtifactDefinitionSO artifact)
        {
            return FindSlotOfArtifact(artifact) != -1;
        }

        public int FindSlotOfArtifact(ArtifactDefinitionSO artifact)
        {
            EnsureArrayInitialized();
            if (artifact == null) return -1;

            for (int i = 0; i < equippedArtifacts.Length; i++)
            {
                if (equippedArtifacts[i] == artifact)
                {
                    return i;
                }
            }
            return -1;
        }

        public int FindFirstEmptySlot()
        {
            EnsureArrayInitialized();
            for (int i = 0; i < equippedArtifacts.Length; i++)
            {
                if (equippedArtifacts[i] == null)
                {
                    return i;
                }
            }
            return -1;
        }

        private bool IsValidSlotIndex(int index)
        {
            return index >= 0 && index < maxArtifactSlots;
        }

        private bool CanModifyArtifacts()
        {
            if (_actionGate == null) return true;
            return _actionGate.CanChangeEquipment() && _actionGate.CanSwitchWeapon();
        }

        private bool VerifyOwnership(ItemDefinitionSO item)
        {
            if (_ownershipQuery != null)
            {
                return _ownershipQuery.HasItem(item);
            }

            return allowEquipWithoutInventoryInEditor;
        }
        // Tambahkan di dalam class ArtifactController:
        public void RestoreArtifactState(IReadOnlyList<ArtifactDefinitionSO> artifacts)
        {
            EnsureArrayInitialized();
            Array.Clear(equippedArtifacts, 0, equippedArtifacts.Length);

            if (artifacts != null)
            {
                int count = Mathf.Min(artifacts.Count, maxArtifactSlots);
                for (int i = 0; i < count; i++)
                {
                    ArtifactDefinitionSO artifact = artifacts[i];
                    if (artifact != null && !IsArtifactEquipped(artifact))
                    {
                        equippedArtifacts[i] = artifact;
                        OnArtifactEquipped?.Invoke(i, artifact);
                    }
                }
            }

            OnArtifactsChanged?.Invoke();
        }

public void NotifyDodgeSuccess()
        {
            // Hook efek pasif artefak saat dodge berhasil
        }

        public void NotifyDodgeSuccess(object context)
        {
            NotifyDodgeSuccess();
        }

        public void NotifyParrySuccess()
        {
            // Hook efek pasif artefak saat parry berhasil
        }

        public void NotifyParrySuccess(object context)
        {
            NotifyParrySuccess();
        }

        public float EvaluateContextualDamage(float baseDamage, GameObject target = null)
        {
            return baseDamage;
        }

    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Catalog/ItemCatalogSO.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Catalog
{
    [CreateAssetMenu(fileName = "ItemCatalog_Main", menuName = "The Last Sasak/Items/Item Catalog")]
    public class ItemCatalogSO : ScriptableObject
    {
        [SerializeField] private List<ItemDefinitionSO> items = new List<ItemDefinitionSO>();

        private Dictionary<string, ItemDefinitionSO> _lookupCache;

        public IReadOnlyList<ItemDefinitionSO> AllItems => items;

        private void OnEnable()
        {
            RebuildCache();
        }

        public void RebuildCache()
        {
            _lookupCache = new Dictionary<string, ItemDefinitionSO>(items.Count);

            for (int i = 0; i < items.Count; i++)
            {
                ItemDefinitionSO item = items[i];
                if (item == null || string.IsNullOrWhiteSpace(item.ItemId))
                {
                    continue;
                }

                if (!_lookupCache.ContainsKey(item.ItemId))
                {
                    _lookupCache.Add(item.ItemId, item);
                }
            }
        }

        public bool TryGetItem(string itemId, out ItemDefinitionSO item)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                item = null;
                return false;
            }

            if (_lookupCache == null)
            {
                RebuildCache();
            }

            return _lookupCache.TryGetValue(itemId.Trim().ToLowerInvariant(), out item);
        }

        public bool TryGetItem<T>(string itemId, out T typedItem) where T : ItemDefinitionSO
        {
            if (TryGetItem(itemId, out ItemDefinitionSO item) && item is T casted)
            {
                typedItem = casted;
                return true;
            }

            typedItem = null;
            return false;
        }

        public bool Contains(string itemId)
        {
            return TryGetItem(itemId, out _);
        }

        [ContextMenu("Validate Catalog")]
        public void ValidateCatalog()
        {
            HashSet<string> seenIds = new HashSet<string>();
            int errorCount = 0;

            for (int i = 0; i < items.Count; i++)
            {
                ItemDefinitionSO item = items[i];
                if (item == null)
                {
                    Debug.LogError($"[ItemCatalogSO] '{name}' memiliki slot null pada index {i}.", this);
                    errorCount++;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(item.ItemId))
                {
                    Debug.LogError($"[ItemCatalogSO] Item '{item.name}' pada index {i} memiliki ItemId kosong.", item);
                    errorCount++;
                    continue;
                }

                if (!seenIds.Add(item.ItemId))
                {
                    Debug.LogError($"[ItemCatalogSO] DUPLIKAT ItemId ditemukan: '{item.ItemId}' pada asset '{item.name}'.", item);
                    errorCount++;
                }
            }

            if (errorCount == 0)
            {
                Debug.Log($"[ItemCatalogSO] Validasi '{name}' sukses: {seenIds.Count} item unik terverifikasi.", this);
            }
        }

        private void OnValidate()
        {
            ValidateCatalog();
            RebuildCache();
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Definitions/ArmorDefinitionSO.cs`

```csharp
using UnityEngine;

namespace TheLastSasak.Items.Definitions
{
    [CreateAssetMenu(fileName = "Armor_", menuName = "The Last Sasak/Items/Armor Definition")]
    public class ArmorDefinitionSO : EquipmentDefinitionSO
    {
        [Header("Armor Visuals")]
        [Tooltip("Material visual yang diterapkan ke Renderer di ArmorSocket.")]
        [SerializeField] private Material armorMaterial;
        [Tooltip("ID child visual di bawah ArmorSocket bila menggunakan pergantian mesh.")]
        [SerializeField] private string armorVisualId;

        [Header("Gameplay Info")]
        [TextArea(2, 4)]
        [SerializeField] private string armorDescription;

        // Alias kompatibilitas
        public string ArmorId => ItemId;
        public Material ArmorMaterial => armorMaterial;
        public string ArmorVisualId => armorVisualId;
        public string ArmorDescription => string.IsNullOrWhiteSpace(armorDescription) ? Description : armorDescription;

        protected override void OnValidate()
        {
            SetCategory(ItemCategory.Armor);
            base.OnValidate();

            if (armorMaterial == null && string.IsNullOrWhiteSpace(armorVisualId))
            {
                Debug.LogWarning($"[ArmorDefinitionSO] '{name}' ({ItemId}) belum memiliki ArmorMaterial maupun ArmorVisualId.", this);
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Definitions/ArtifactDefinitionSO.cs`

```csharp
using UnityEngine;

namespace TheLastSasak.Items.Definitions
{
    [CreateAssetMenu(fileName = "Artifact_", menuName = "The Last Sasak/Items/Artifact Definition")]
    public class ArtifactDefinitionSO : EquipmentDefinitionSO
    {
        [Header("Artifact Passive & Visual")]
        [TextArea(2, 4)]
        [SerializeField] private string passiveDescription;
        [Tooltip("Visual khusus artefak di UI/HUD (jika berbeda dari Icon utama).")]
        [SerializeField] private Sprite artifactVisual;

        // Alias kompatibilitas
        public string ArtifactId => ItemId;
        public string PassiveDescription => string.IsNullOrWhiteSpace(passiveDescription) ? Description : passiveDescription;
        public Sprite ArtifactVisual => artifactVisual != null ? artifactVisual : Icon;

        protected override void OnValidate()
        {
            SetCategory(ItemCategory.Artifact);
            base.OnValidate();

            if (statModifiers == null || statModifiers.Count == 0)
            {
                Debug.LogWarning($"[ArtifactDefinitionSO] '{name}' ({ItemId}) belum memiliki StatModifiers pasif.", this);
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Definitions/ItemCategory.cs`

```csharp
namespace TheLastSasak.Items.Definitions
{
    public enum ItemCategory
    {
        Weapon = 0,
        Armor = 1,
        Artifact = 2,
        Consumable = 3,
        Material = 4
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Definitions/ItemDefinitionSO.cs`

```csharp
using UnityEngine;

namespace TheLastSasak.Items.Definitions
{
    public abstract class ItemDefinitionSO : ScriptableObject
    {
        [Header("Persistent Identity")]
        [Tooltip("ID permanen unik (contoh: weapon.klewang). Jangan bergantung pada nama file.")]
        [SerializeField] private string itemId;

        [Header("Presentation")]
        [SerializeField] private string displayName;
        [TextArea(2, 5)]
        [SerializeField] private string description;
        [SerializeField] private Sprite icon;

        [Header("Classification & Stacking")]
        [SerializeField] private ItemCategory category;
        [Min(1)]
        [SerializeField] private int maxStackSize = 1;

        public string ItemId => itemId;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public ItemCategory Category => category;
        public int MaxStackSize => maxStackSize;

        public bool IsStackable => maxStackSize > 1;

        protected void SetCategory(ItemCategory enforcedCategory)
        {
            category = enforcedCategory;
        }

        protected void SetMaxStackSize(int enforcedStackSize)
        {
            maxStackSize = Mathf.Max(1, enforcedStackSize);
        }

        protected virtual void OnValidate()
        {
            if (!string.IsNullOrEmpty(itemId))
            {
                itemId = itemId.Trim().ToLowerInvariant();
            }

            if (maxStackSize < 1)
            {
                maxStackSize = 1;
            }

            if (string.IsNullOrWhiteSpace(itemId))
            {
                Debug.LogWarning($"[ItemDefinitionSO] '{name}' belum memiliki ItemId.", this);
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                Debug.LogWarning($"[ItemDefinitionSO] '{name}' ({itemId}) belum memiliki DisplayName.", this);
            }

            if (icon == null)
            {
                Debug.LogWarning($"[ItemDefinitionSO] '{name}' ({itemId}) belum memiliki Icon untuk UI.", this);
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Definitions/WeaponDefinitionSO.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Modifiers;
// Sesuaikan namespace AttackDefinitionSO dengan folder Combat proyek Anda
// using TheLastSasak.Combat;

namespace TheLastSasak.Items.Definitions
{
    public enum WeaponType
    {
        Klewang,
        FastSword,
        Spear,
        HeavyBlade
    }

    [CreateAssetMenu(fileName = "Weapon_", menuName = "The Last Sasak/Items/Weapon Definition")]
    public class WeaponDefinitionSO : EquipmentDefinitionSO
    {
        [Header("Weapon Classification")]
        [SerializeField] private WeaponType weaponType = WeaponType.Klewang;

        [Header("Combat & Animation")]
        [Tooltip("Urutan serangan combo. Damage, timing, dan hitbox tetap berada di masing-masing AttackDefinitionSO.")]
        [SerializeField] private AttackDefinitionSO[] comboChain;
        [Tooltip("Opsional. Kosongkan jika menggunakan default Animator player.")]
        [SerializeField] private AnimatorOverrideController animatorOverride;

        [Header("Presentation & Stats")]
        [Tooltip("ID object visual di bawah WeaponSocket (contoh: KlewangVisual).")]
        [SerializeField] private string weaponVisualId;
        [TextArea(2, 4)]
        [SerializeField] private string weaponDescription;
        [SerializeField] private List<StatModifier> baseModifiers = new List<StatModifier>();

        // Alias kompatibilitas dengan rancangan & kode lama
        public string WeaponId => ItemId;
        public WeaponType WeaponType => weaponType;
        public IReadOnlyList<AttackDefinitionSO> ComboChain => comboChain;
        public AnimatorOverrideController AnimatorOverride => animatorOverride;
        public string WeaponVisualId => weaponVisualId;
        public string WeaponDescription => string.IsNullOrWhiteSpace(weaponDescription) ? Description : weaponDescription;
        public IReadOnlyList<StatModifier> BaseModifiers => baseModifiers;

        public IEnumerable<StatModifier> GetScopedModifiers()
        {
            for (int i = 0; i < baseModifiers.Count; i++)
            {
                yield return baseModifiers[i].WithSource(ItemId);
            }
        }

        protected override void OnValidate()
        {
            SetCategory(ItemCategory.Weapon);
            base.OnValidate();

            if (comboChain == null || comboChain.Length == 0)
            {
                Debug.LogWarning($"[WeaponDefinitionSO] '{name}' ({ItemId}) memiliki ComboChain kosong.", this);
            }
            else
            {
                for (int i = 0; i < comboChain.Length; i++)
                {
                    if (comboChain[i] == null)
                    {
                        Debug.LogError($"[WeaponDefinitionSO] '{name}' ({ItemId}) memiliki elemen null pada ComboChain index {i}.", this);
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(weaponVisualId))
            {
                Debug.LogWarning($"[WeaponDefinitionSO] '{name}' ({ItemId}) belum memiliki WeaponVisualId.", this);
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Equipment/EquipmentContracts.cs`

```csharp
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Equipment
{
    public interface IWeaponSwitchGate
    {
        bool CanSwitchWeapon();
        bool CanChangeEquipment();
    }

    public interface IItemOwnershipQuery
    {
        bool HasItem(ItemDefinitionSO item);
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Equipment/EquipmentTransactionHandler.cs`

```csharp
using UnityEngine;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Inventory;

namespace TheLastSasak.Items.Equipment
{
    public class EquipmentTransactionHandler : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private Inventory.Inventory inventory;
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private TheLastSasak.Items.Artifact.ArtifactController artifactController;

        private void Awake()
        {
            if (artifactController == null) artifactController = GetComponent<TheLastSasak.Items.Artifact.ArtifactController>();
            if (artifactController != null && inventory != null) artifactController.SetOwnershipQuery(inventory);
            if (inventory == null)
            {
                inventory = GetComponent<Inventory.Inventory>();
            }

            if (equipmentController == null)
            {
                equipmentController = GetComponent<EquipmentController>();
            }

            if (equipmentController != null && inventory != null)
            {
                equipmentController.SetOwnershipQuery(inventory);
            }

        }

        private void OnEnable()
        {
            if (inventory != null)
            {
                inventory.OnItemRemoved += HandleInventoryItemRemoved;
            }
        }

        private void OnDisable()
        {
            if (inventory != null)
            {
                inventory.OnItemRemoved -= HandleInventoryItemRemoved;
            }
        }

        /// <summary>
        /// Titik masuk utama dari UI atau shortcut untuk memasang item dari Inventory.
        /// Jika preferredWeaponSlot adalah None, sistem memilih slot kosong atau slot aktif.
        /// </summary>
        public bool TryEquipFromInventory(ItemDefinitionSO item, WeaponSlotType preferredWeaponSlot = WeaponSlotType.None)
        {
            // 1. Validasi referensi item
            if (item == null || equipmentController == null)
            {
                return false;
            }

            // 2. Check Ownership
            if (inventory != null && !inventory.HasItem(item))
            {
                Debug.LogWarning($"[EquipmentTransaction] Gagal equip: '{item.ItemId}' tidak ada di Inventory.", this);
                return false;
            }

            // 3. Check Item Category & 4. Validate Equipment Slot
            switch (item.Category)
            {
                case ItemCategory.Weapon:
                    if (item is not WeaponDefinitionSO weapon)
                    {
                        return false;
                    }

                    WeaponSlotType targetSlot = ResolveTargetWeaponSlot(weapon, preferredWeaponSlot);
                    return equipmentController.TryEquipWeapon(targetSlot, weapon);

                case ItemCategory.Armor:
                    if (item is not ArmorDefinitionSO armor)
                    {
                        return false;
                    }

                    return equipmentController.TryEquipArmor(armor);

                case ItemCategory.Artifact:
                        if (item is not ArtifactDefinitionSO artifact || artifactController == null)
                        {
                            return false;
                        }
                        return artifactController.TryEquipArtifactAuto(artifact);

                    Debug.Log($"[EquipmentTransaction] '{item.ItemId}' adalah Artifact; gunakan ArtifactController.", this);
                    return false;

                default:
                    Debug.LogWarning($"[EquipmentTransaction] Kategori '{item.Category}' tidak dapat dipasang sebagai equipment.", this);
                    return false;
            }
        }

        public bool TryUnequipWeaponSlot(WeaponSlotType slot)
        {
            if (equipmentController == null) return false;
            return equipmentController.TryUnequipWeapon(slot);
        }

        public bool TryUnequipArmor()
        {
            if (equipmentController == null) return false;
            return equipmentController.TryUnequipArmor();
        }

        public bool IsItemEquipped(ItemDefinitionSO item)
        {
            if (item == null || equipmentController == null) return false;

            if (item is WeaponDefinitionSO weapon)
            {
                return equipmentController.State.IsWeaponEquipped(weapon);
            }

            if (item is ArmorDefinitionSO armor)
            {
                return equipmentController.EquippedArmor == armor;
            }

            return false;
        }

        private WeaponSlotType ResolveTargetWeaponSlot(WeaponDefinitionSO weapon, WeaponSlotType preferredSlot)
        {
            PlayerEquipmentState state = equipmentController.State;

            // Jika sudah terpasang di salah satu slot, pertahankan slot tersebut
            WeaponSlotType existingSlot = state.FindSlotOfWeapon(weapon);
            if (existingSlot != WeaponSlotType.None)
            {
                return existingSlot;
            }

            if (preferredSlot == WeaponSlotType.Slot1 || preferredSlot == WeaponSlotType.Slot2)
            {
                return preferredSlot;
            }

            // Otomatis pilih slot kosong terlebih dahulu
            if (state.WeaponSlot1 == null) return WeaponSlotType.Slot1;
            if (state.WeaponSlot2 == null) return WeaponSlotType.Slot2;

            // Jika kedua slot terisi, timpa slot yang sedang aktif
            return state.ActiveWeaponSlot != WeaponSlotType.None
                ? state.ActiveWeaponSlot
                : WeaponSlotType.Slot1;
        }

        /// <summary>
        /// Menjamin equipment otomatis dilepas apabila item dibuang/hilang dari Inventory.
        /// </summary>
        private void HandleInventoryItemRemoved(ItemDefinitionSO removedItem, int _)
        {
            if (removedItem == null || equipmentController == null || inventory == null)
            {
                return;
            }

            if (inventory.HasItem(removedItem))
            {
                return;
            }

            if (removedItem is WeaponDefinitionSO weapon)
            {
                WeaponSlotType equippedSlot = equipmentController.State.FindSlotOfWeapon(weapon);
                if (equippedSlot != WeaponSlotType.None)
                {
                    equipmentController.ForceUnequipWeapon(equippedSlot);
                }
            }
            else if (removedItem is ArmorDefinitionSO armor && equipmentController.EquippedArmor == armor)
            {
                equipmentController.ForceUnequipArmor();
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Equipment/EquipmentVisualController.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Equipment
{
    public class EquipmentVisualController : MonoBehaviour
    {
        [Serializable]
        public struct VisualEntry
        {
            public string visualId;
            public GameObject visualObject;
        }

        [Header("Dependencies")]
        [SerializeField] private EquipmentController equipmentController;

        [Header("Weapon Sockets (Scene-Authored)")]
        [SerializeField] private GameObject weaponSlot01Root;
        [SerializeField] private GameObject weaponSlot02Root;

        [Tooltip("Daftarkan semua child visual senjata di bawah WeaponSlot_01 beserta WeaponVisualId-nya.")]
        [SerializeField] private List<VisualEntry> slot01Visuals = new List<VisualEntry>();

        [Tooltip("Daftarkan semua child visual senjata di bawah WeaponSlot_02 beserta WeaponVisualId-nya.")]
        [SerializeField] private List<VisualEntry> slot02Visuals = new List<VisualEntry>();

        [Header("Armor Socket (Scene-Authored)")]
        [Tooltip("Renderer tubuh/armor yang material-nya diganti saat armor dipasang.")]
        [SerializeField] private Renderer[] armorRenderers;
        [SerializeField] private Material defaultArmorMaterial;
        [Tooltip("Opsional: Child mesh khusus di dalam ArmorSocket berdasarkan ArmorVisualId.")]
        [SerializeField] private List<VisualEntry> armorVisuals = new List<VisualEntry>();

        private void Awake()
        {
            if (equipmentController == null)
            {
                equipmentController = GetComponent<EquipmentController>();
            }
        }

        private void OnEnable()
        {
            if (equipmentController != null)
            {
                equipmentController.OnWeaponSwitched += HandleWeaponSwitched;
                equipmentController.OnWeaponEquipped += HandleWeaponEquipped;
                equipmentController.OnWeaponUnequipped += HandleWeaponUnequipped;
                equipmentController.OnArmorEquipped += HandleArmorChanged;
                equipmentController.OnArmorUnequipped += HandleArmorChanged;
            }
        }

        private void OnDisable()
        {
            if (equipmentController != null)
            {
                equipmentController.OnWeaponSwitched -= HandleWeaponSwitched;
                equipmentController.OnWeaponEquipped -= HandleWeaponEquipped;
                equipmentController.OnWeaponUnequipped -= HandleWeaponUnequipped;
                equipmentController.OnArmorEquipped -= HandleArmorChanged;
                equipmentController.OnArmorUnequipped -= HandleArmorChanged;
            }
        }

        private void Start()
        {
            RefreshAllVisuals();
        }

        public void RefreshAllVisuals()
        {
            RefreshWeaponVisuals();
            RefreshArmorVisuals();
        }

        private void HandleWeaponEquipped(WeaponSlotType slot, WeaponDefinitionSO weapon)
        {
            RefreshWeaponVisuals();
        }

        private void HandleWeaponUnequipped(WeaponSlotType slot, WeaponDefinitionSO previousWeapon)
        {
            RefreshWeaponVisuals();
        }

        private void HandleWeaponSwitched(WeaponSlotType activeSlot, WeaponDefinitionSO activeWeapon)
        {
            RefreshWeaponVisuals();
        }

        private void HandleArmorChanged(ArmorDefinitionSO _)
        {
            RefreshArmorVisuals();
        }

        public void RefreshWeaponVisuals()
        {
            if (equipmentController == null)
            {
                return;
            }

            PlayerEquipmentState state = equipmentController.State;
            WeaponSlotType activeSlot = state.ActiveWeaponSlot;

            bool isSlot1Active = activeSlot == WeaponSlotType.Slot1 && state.WeaponSlot1 != null;
            bool isSlot2Active = activeSlot == WeaponSlotType.Slot2 && state.WeaponSlot2 != null;

            if (weaponSlot01Root != null)
            {
                weaponSlot01Root.SetActive(isSlot1Active);
                if (isSlot1Active)
                {
                    ActivateMatchingVisual(slot01Visuals, state.WeaponSlot1.WeaponVisualId);
                }
            }

            if (weaponSlot02Root != null)
            {
                weaponSlot02Root.SetActive(isSlot2Active);
                if (isSlot2Active)
                {
                    ActivateMatchingVisual(slot02Visuals, state.WeaponSlot2.WeaponVisualId);
                }
            }
        }

        public void RefreshArmorVisuals()
        {
            if (equipmentController == null)
            {
                return;
            }

            ArmorDefinitionSO armor = equipmentController.EquippedArmor;
            Material targetMaterial = (armor != null && armor.ArmorMaterial != null)
                ? armor.ArmorMaterial
                : defaultArmorMaterial;

            if (armorRenderers != null && targetMaterial != null)
            {
                for (int i = 0; i < armorRenderers.Length; i++)
                {
                    if (armorRenderers[i] != null)
                    {
                        armorRenderers[i].sharedMaterial = targetMaterial;
                    }
                }
            }

            string targetVisualId = armor != null ? armor.ArmorVisualId : string.Empty;
            ActivateMatchingVisual(armorVisuals, targetVisualId);
        }

        private static void ActivateMatchingVisual(List<VisualEntry> entries, string targetVisualId)
        {
            if (entries == null || entries.Count == 0)
            {
                return;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                GameObject obj = entries[i].visualObject;
                if (obj == null)
                {
                    continue;
                }

                bool shouldBeActive = !string.IsNullOrWhiteSpace(targetVisualId) &&
                                      string.Equals(entries[i].visualId, targetVisualId, StringComparison.OrdinalIgnoreCase);

                if (obj.activeSelf != shouldBeActive)
                {
                    obj.SetActive(shouldBeActive);
                }
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Equipment/ItemSwitching.cs`

```csharp
using UnityEngine;
using UnityEngine.InputSystem;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Equipment
{
    public class ItemSwitching : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private EquipmentController equipmentController;

        [Header("Quick Debug Keyboard Input (Optional)")]
        [SerializeField] private bool enableLegacyKeyFallback = false;

        public WeaponSlotType CurrentSlot => equipmentController != null
            ? equipmentController.ActiveWeaponSlot
            : WeaponSlotType.None;

        public WeaponDefinitionSO CurrentWeapon => equipmentController != null
            ? equipmentController.ActiveWeapon
            : null;

        private void Awake()
        {
            if (equipmentController == null)
            {
                equipmentController = GetComponent<EquipmentController>();
            }
        }

        private void Update()
        {
            if (!enableLegacyKeyFallback || equipmentController == null)
            {
                return;
            }

            if (Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.digit1Key.wasPressedThisFrame)
            {
                SwitchToSlot1();
            }
            else if (Keyboard.current.digit2Key.wasPressedThisFrame)
            {
                SwitchToSlot2();
            }
            else if (Keyboard.current.qKey.wasPressedThisFrame)
            {
                ToggleWeaponSlot();
            }
        }

        // Hook untuk Unity Input System (PlayerInput -> Unity Events) atau PlayerInputReader
        public void OnSwitchSlot1Input(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                SwitchToSlot1();
            }
        }

        public void OnSwitchSlot2Input(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                SwitchToSlot2();
            }
        }

        public void OnToggleWeaponInput(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                ToggleWeaponSlot();
            }
        }

        public void SwitchToSlot1()
        {
            if (equipmentController != null)
            {
                equipmentController.TrySwitchWeaponSlot(WeaponSlotType.Slot1);
            }
        }

        public void SwitchToSlot2()
        {
            if (equipmentController != null)
            {
                equipmentController.TrySwitchWeaponSlot(WeaponSlotType.Slot2);
            }
        }

        public void ToggleWeaponSlot()
        {
            if (equipmentController != null)
            {
                equipmentController.TryToggleWeaponSlot();
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Equipment/IWeaponCombatReceiver.cs`

```csharp
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Equipment
{
    /// <summary>
    /// Implementasikan interface ini pada AttackController milik proyek Anda.
    /// </summary>
    public interface IWeaponCombatReceiver
    {
        void SetWeaponLoadout(WeaponDefinitionSO weapon);
        void ClearWeaponLoadout();
    }
}


// Contoh integrasi di dalam AttackController.cs proyek Anda:
// public class AttackController : MonoBehaviour, IWeaponCombatReceiver
// {
//     private WeaponDefinitionSO _currentWeapon;
//     private IReadOnlyList<AttackDefinitionSO> _activeComboChain;
//     private int _comboIndex;
//
//     public void SetWeaponLoadout(WeaponDefinitionSO weapon)
//     {
//         _currentWeapon = weapon;
//         _activeComboChain = weapon.ComboChain;
//         _comboIndex = 0;
//     }
//
//     public void ClearWeaponLoadout()
//     {
//         _currentWeapon = null;
//         _activeComboChain = null;
//         _comboIndex = 0;
//     }
// }
```

## `Assets/_Project/ScriptableObjects/Items/Equipment/PlayerActionGateAdapter.cs`

```csharp
using UnityEngine;

namespace TheLastSasak.Items.Equipment
{
    public class PlayerActionGateAdapter : MonoBehaviour, IWeaponSwitchGate
    {
        // Hubungkan ke PlayerActionController Anda:
        // [SerializeField] private PlayerActionController actionController;

        [Header("Debug Override (Testing)")]
        [SerializeField] private bool lockEquipmentActionsInEditor = false;

        public bool CanSwitchWeapon()
        {
            if (lockEquipmentActionsInEditor)
            {
                return false;
            }

            // Ganti dengan pemeriksaan state PlayerActionController Anda, misalnya:
            // return actionController == null || actionController.CanSwitchWeapon();
            return true;
        }

        public bool CanChangeEquipment()
        {
            if (lockEquipmentActionsInEditor)
            {
                return false;
            }

            // Misalnya: hanya izinkan equip/unequip saat pemain tidak dalam state combat terkunci
            // return actionController == null || (!actionController.IsAttacking && !actionController.IsStaggered && !actionController.IsDead);
            return CanSwitchWeapon();
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Equipment/PlayerEquipmentState.cs`

```csharp
using System;
using UnityEngine;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Equipment
{
    public enum WeaponSlotType
    {
        None = 0,
        Slot1 = 1,
        Slot2 = 2
    }

    [Serializable]
    public class PlayerEquipmentState
    {
        [SerializeField] private WeaponDefinitionSO weaponSlot1;
        [SerializeField] private WeaponDefinitionSO weaponSlot2;
        [SerializeField] private WeaponSlotType activeWeaponSlot = WeaponSlotType.None;
        [SerializeField] private ArmorDefinitionSO equippedArmor;

        public WeaponDefinitionSO WeaponSlot1 => weaponSlot1;
        public WeaponDefinitionSO WeaponSlot2 => weaponSlot2;
        public WeaponSlotType ActiveWeaponSlot => activeWeaponSlot;
        public ArmorDefinitionSO EquippedArmor => equippedArmor;

        public WeaponDefinitionSO GetWeapon(WeaponSlotType slot)
        {
            return slot switch
            {
                WeaponSlotType.Slot1 => weaponSlot1,
                WeaponSlotType.Slot2 => weaponSlot2,
                _ => null
            };
        }

        public WeaponDefinitionSO GetActiveWeapon()
        {
            return GetWeapon(activeWeaponSlot);
        }

        public void SetWeapon(WeaponSlotType slot, WeaponDefinitionSO weapon)
        {
            switch (slot)
            {
                case WeaponSlotType.Slot1:
                    weaponSlot1 = weapon;
                    break;
                case WeaponSlotType.Slot2:
                    weaponSlot2 = weapon;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(slot), slot, "Slot senjata tidak valid.");
            }
        }

        public void SetActiveWeaponSlot(WeaponSlotType slot)
        {
            activeWeaponSlot = slot;
        }

        public void SetArmor(ArmorDefinitionSO armor)
        {
            equippedArmor = armor;
        }

        public bool IsWeaponEquipped(WeaponDefinitionSO weapon)
        {
            if (weapon == null) return false;
            return weaponSlot1 == weapon || weaponSlot2 == weapon;
        }

        public WeaponSlotType FindSlotOfWeapon(WeaponDefinitionSO weapon)
        {
            if (weapon == null) return WeaponSlotType.None;
            if (weaponSlot1 == weapon) return WeaponSlotType.Slot1;
            if (weaponSlot2 == weapon) return WeaponSlotType.Slot2;
            return WeaponSlotType.None;
        }

        public void Clear()
        {
            weaponSlot1 = null;
            weaponSlot2 = null;
            activeWeaponSlot = WeaponSlotType.None;
            equippedArmor = null;
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Equipment/WeaponCombatAdapter.cs`

```csharp
using UnityEngine;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Equipment
{
    public class WeaponCombatAdapter : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private Animator playerAnimator;
        [Tooltip("Opsional: Komponen AttackController yang mengimplementasikan IWeaponCombatReceiver.")]
        [SerializeField] private MonoBehaviour combatReceiverComponent;

        private RuntimeAnimatorController _baseAnimatorController;
        private IWeaponCombatReceiver _combatReceiver;

        private void Awake()
        {
            if (equipmentController == null)
            {
                equipmentController = GetComponent<EquipmentController>();
            }

            if (playerAnimator != null)
            {
                _baseAnimatorController = playerAnimator.runtimeAnimatorController;
            }

            _combatReceiver = combatReceiverComponent != null
                ? combatReceiverComponent as IWeaponCombatReceiver
                : GetComponent<IWeaponCombatReceiver>();
        }

        private void OnEnable()
        {
            if (equipmentController != null)
            {
                equipmentController.OnWeaponSwitched += HandleWeaponSwitched;
            }
        }

        private void OnDisable()
        {
            if (equipmentController != null)
            {
                equipmentController.OnWeaponSwitched -= HandleWeaponSwitched;
            }
        }

        private void Start()
        {
            // Jaminan sinkronisasi awal terlepas dari urutan Start() antar komponen
            if (equipmentController != null)
            {
                SyncCombatWithWeapon(equipmentController.ActiveWeapon);
            }
        }

        private void HandleWeaponSwitched(WeaponSlotType activeSlot, WeaponDefinitionSO activeWeapon)
        {
            SyncCombatWithWeapon(activeWeapon);
        }

        public void SyncCombatWithWeapon(WeaponDefinitionSO weapon)
        {
            ApplyAnimatorOverride(weapon);
            ApplyCombatLoadout(weapon);
        }

        private void ApplyAnimatorOverride(WeaponDefinitionSO weapon)
        {
            if (playerAnimator == null)
            {
                return;
            }

            if (weapon != null && weapon.AnimatorOverride != null)
            {
                playerAnimator.runtimeAnimatorController = weapon.AnimatorOverride;
            }
            else if (_baseAnimatorController != null)
            {
                playerAnimator.runtimeAnimatorController = _baseAnimatorController;
            }
        }

        private void ApplyCombatLoadout(WeaponDefinitionSO weapon)
        {
            if (_combatReceiver == null)
            {
                return;
            }

            if (weapon != null)
            {
                if (weapon.ComboChain == null || weapon.ComboChain.Count == 0)
                {
                    Debug.LogError($"[WeaponCombatAdapter] Senjata '{weapon.ItemId}' tidak memiliki ComboChain yang valid!", weapon);
                    _combatReceiver.ClearWeaponLoadout();
                    return;
                }

                _combatReceiver.SetWeaponLoadout(weapon);
            }
            else
            {
                _combatReceiver.ClearWeaponLoadout();
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/EquipmentDefinitionSO.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Modifiers;

namespace TheLastSasak.Items.Definitions
{
    public abstract class EquipmentDefinitionSO : ItemDefinitionSO
    {
        [Header("Stat Modifiers")]
        [SerializeField] protected List<StatModifier> statModifiers = new List<StatModifier>();

        public virtual IReadOnlyList<StatModifier> StatModifiers => statModifiers;

        public IEnumerable<StatModifier> GetScopedModifiers()
        {
            if (statModifiers == null) yield break;

            for (int i = 0; i < statModifiers.Count; i++)
            {
                yield return statModifiers[i].WithSource(ItemId);
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/GameplayArtifactSO.cs`

```csharp
using UnityEngine;

public enum ArtifactPlaystyleType
{
    AggressiveCombo,    // Kombo beruntun meningkatkan damage secara progresif
    ParryCounter,       // Parry menghasilkan bonus stagger besar + buff serangan balik
    DodgeMobility,      // Dodge memberikan burst damage counter sementara
    StaggerBreaker,     // Damage ekstra besar ke musuh yang sedang Staggered
    CriticalExecution,  // Bonus critical saat menyerang dari belakang / saat musuh recovery
    SoulRecovery        // Memulihkan HP saat membunuh musuh atau menyelesaikan ruangan
}

[CreateAssetMenu(fileName = "NewGameplayArtifact", menuName = "TLS/Roguelike/Gameplay Artifact")]
public class GameplayArtifactSO : ScriptableObject
{
    [Header("Identitas Artefak")]
    public string ArtifactName = "Sangkep Counter Crest";
    [TextArea(2, 3)] public string Description = "Sukses Parry memicu ledakan stagger dan memperkuat serangan berikutnya.";
    public ArtifactPlaystyleType Playstyle = ArtifactPlaystyleType.ParryCounter;

    [Header("Bonus Dasar (Opsional)")]
    [Min(0.5f)] public float BaseDamageMultiplier = 1.0f;
    public float MaxHealthBonus = 0f;

    [Header("Parry & Dodge Counter")]
    public float ParryBonusStagger = 0f;
    [Min(1f)] public float CounterDamageMultiplier = 1.0f;
    public float CounterWindowDuration = 2.5f;

    [Header("Aggressive Combo")]
    [Range(0f, 0.5f)] public float ComboDamagePerStack = 0f;
    [Min(1)] public int MaxComboStacks = 5;
    public float ComboResetTime = 3.0f;

    [Header("Stagger & Critical Execution")]
    [Min(1f)] public float StaggeredTargetDamageMultiplier = 1.0f;
    [Min(1f)] public float BackstabOrRecoveryCritMultiplier = 1.0f;

    [Header("Recovery")]
    public float HealOnKill = 0f;
    public float HealOnRoomClear = 0f;

    public static GameplayArtifactSO CreateRuntime(ArtifactPlaystyleType style)
    {
        GameplayArtifactSO art = CreateInstance<GameplayArtifactSO>();
        art.Playstyle = style;

        switch (style)
        {
            case ArtifactPlaystyleType.AggressiveCombo:
                art.ArtifactName = "Keris Ritme Beruntun";
                art.Description = "Setiap serangan beruntun menambah +12% damage hingga 5 tumpukan.";
                art.ComboDamagePerStack = 0.12f;
                art.MaxComboStacks = 5;
                art.ComboResetTime = 3.2f;
                break;

            case ArtifactPlaystyleType.ParryCounter:
                art.ArtifactName = "Perisai Pantul Sasak";
                art.Description = "Parry menambah +40 Stagger dan +50% damage selama 2.5 detik.";
                art.ParryBonusStagger = 40f;
                art.CounterDamageMultiplier = 1.50f;
                art.CounterWindowDuration = 2.5f;
                break;

            case ArtifactPlaystyleType.DodgeMobility:
                art.ArtifactName = "Gelang Langkah Angin";
                art.Description = "Dodge mengaktifkan serangan balik +40% damage selama 2.2 detik.";
                art.CounterDamageMultiplier = 1.40f;
                art.CounterWindowDuration = 2.2f;
                break;

            case ArtifactPlaystyleType.StaggerBreaker:
                art.ArtifactName = "Gada Pemecah Pertahanan";
                art.Description = "Menghasilkan +45% damage terhadap musuh yang sedang Staggered.";
                art.StaggeredTargetDamageMultiplier = 1.45f;
                break;

            case ArtifactPlaystyleType.CriticalExecution:
                art.ArtifactName = "Taring Sergap";
                art.Description = "Serangan dari belakang atau saat musuh Recovery menghasilkan 1.75x Critical.";
                art.BackstabOrRecoveryCritMultiplier = 1.75f;
                break;

            case ArtifactPlaystyleType.SoulRecovery:
                art.ArtifactName = "Jimat Hisap Jiwa";
                art.Description = "Memulihkan 6 HP setiap mengalahkan musuh dan 15 HP saat ruangan selesai.";
                art.HealOnKill = 6f;
                art.HealOnRoomClear = 15f;
                break;
        }

        return art;
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Inventory/Inventory.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;

namespace TheLastSasak.Items.Inventory
{
    public class Inventory : MonoBehaviour, IItemOwnershipQuery
    {
        [Header("Configuration")]
        [Min(1)]
        [SerializeField] private int capacity = 20;
        [Tooltip("v1.0 default false: satu kepemilikan per definisi equipment.")]
        [SerializeField] private bool allowDuplicateEquipment = false;

        [Header("Initial Test Items (Optional)")]
        [SerializeField] private List<InventoryItem> startingItems = new List<InventoryItem>();

        private InventoryController _controller;

        public event Action<ItemDefinitionSO, int> OnItemAdded;
        public event Action<ItemDefinitionSO, int> OnItemRemoved;
        public event Action OnInventoryChanged;

        public InventoryController Controller
        {
            get
            {
                EnsureInitialized();
                return _controller;
            }
        }

        public int Capacity => Controller.Capacity;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void Start()
        {
            PopulateStartingItems();
        }

        private void EnsureInitialized()
        {
            if (_controller != null) return;

            _controller = new InventoryController(capacity, allowDuplicateEquipment);
            _controller.OnItemAdded += HandleItemAdded;
            _controller.OnItemRemoved += HandleItemRemoved;
            _controller.OnInventoryChanged += HandleInventoryChanged;
        }

        private void OnDestroy()
        {
            if (_controller != null)
            {
                _controller.OnItemAdded -= HandleItemAdded;
                _controller.OnItemRemoved -= HandleItemRemoved;
                _controller.OnInventoryChanged -= HandleInventoryChanged;
            }
        }

        private void PopulateStartingItems()
        {
            if (startingItems == null || startingItems.Count == 0) return;

            for (int i = 0; i < startingItems.Count; i++)
            {
                InventoryItem entry = startingItems[i];
                if (entry.IsValid)
                {
                    TryAddItem(entry.Definition, entry.Quantity);
                }
            }
        }

        // Implementasi IItemOwnershipQuery untuk EquipmentController (Phase 2)
        public bool HasItem(ItemDefinitionSO item)
        {
            return Controller.HasItem(item, 1);
        }

        public bool HasItem(ItemDefinitionSO item, int minQuantity)
        {
            return Controller.HasItem(item, minQuantity);
        }

        public bool HasItem(string itemId, int minQuantity = 1)
        {
            return Controller.HasItem(itemId, minQuantity);
        }

        public bool CanAddItem(ItemDefinitionSO item, int amount = 1)
        {
            return Controller.CanAddItem(item, amount);
        }

        public bool TryAddItem(ItemDefinitionSO item, int amount = 1)
        {
            return Controller.TryAddItem(item, amount);
        }

        public bool TryAddItem(ItemDefinitionSO item, int amount, out int amountAdded)
        {
            return Controller.TryAddItem(item, amount, out amountAdded);
        }

        public bool TryRemoveItem(ItemDefinitionSO item, int amount = 1)
        {
            return Controller.TryRemoveItem(item, amount);
        }

        public bool TryRemoveItemById(string itemId, int amount = 1)
        {
            return Controller.TryRemoveItemById(itemId, amount);
        }

        public InventorySlot FindItem(string itemId)
        {
            return Controller.FindItem(itemId);
        }

        public int GetItemCount(ItemDefinitionSO item)
        {
            return Controller.GetItemCount(item);
        }

        public int GetItemCount(string itemId)
        {
            return Controller.GetItemCount(itemId);
        }

        public IReadOnlyList<InventorySlot> GetSlots()
        {
            return Controller.GetSlots();
        }

        private void HandleItemAdded(ItemDefinitionSO item, int amount)
        {
            OnItemAdded?.Invoke(item, amount);
        }

        private void HandleItemRemoved(ItemDefinitionSO item, int amount)
        {
            OnItemRemoved?.Invoke(item, amount);
        }

        private void HandleInventoryChanged()
        {
            OnInventoryChanged?.Invoke();
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Inventory/InventoryController.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Inventory
{
    public class InventoryController
    {
        private readonly InventoryModel _model;

        // Events (Point 3.4)
        public event Action<ItemDefinitionSO, int> OnItemAdded;
        public event Action<ItemDefinitionSO, int> OnItemRemoved;
        public event Action OnInventoryChanged;

        public InventoryModel Model => _model;
        public int Capacity => _model.Capacity;

        public InventoryController(int capacity = 20, bool allowDuplicateEquipment = false)
        {
            _model = new InventoryModel(capacity, allowDuplicateEquipment);
        }

        public InventoryController(InventoryModel existingModel)
        {
            _model = existingModel ?? new InventoryModel(20, false);
        }

        public bool CanAddItem(ItemDefinitionSO item, int amount = 1)
        {
            if (item == null || amount <= 0)
            {
                return false;
            }

            return _model.GetMaxAddableAmount(item) >= amount;
        }

        /// <summary>
        /// Menambahkan item ke inventory. Mengembalikan true jika minimal 1 item berhasil masuk.
        /// Gunakan parameter out amountAdded untuk mengetahui sisa yang tidak muat (partial add).
        /// </summary>
        public bool TryAddItem(ItemDefinitionSO item, int amount, out int amountAdded)
        {
            amountAdded = 0;

            if (item == null || string.IsNullOrWhiteSpace(item.ItemId) || amount <= 0)
            {
                return false;
            }

            int maxAddable = _model.GetMaxAddableAmount(item);
            if (maxAddable <= 0)
            {
                return false;
            }

            int remainingToAdd = Mathf.Min(amount, maxAddable);
            IReadOnlyList<InventorySlot> slots = _model.Slots;

            // Langkah 1: Isi slot yang sudah memiliki item sejenis dan belum penuh
            if (item.IsStackable)
            {
                for (int i = 0; i < slots.Count && remainingToAdd > 0; i++)
                {
                    InventorySlot slot = slots[i];
                    if (!slot.IsEmpty && slot.ItemDefinition == item && !slot.IsFull)
                    {
                        int added = slot.AddQuantity(remainingToAdd);
                        amountAdded += added;
                        remainingToAdd -= added;
                    }
                }
            }

            // Langkah 2: Alokasikan sisa jumlah ke slot kosong
            for (int i = 0; i < slots.Count && remainingToAdd > 0; i++)
            {
                InventorySlot slot = slots[i];
                if (slot.IsEmpty)
                {
                    int stackAmount = Mathf.Min(remainingToAdd, item.MaxStackSize);
                    slot.Set(item, stackAmount);
                    amountAdded += stackAmount;
                    remainingToAdd -= stackAmount;
                }
            }

            if (amountAdded > 0)
            {
                OnItemAdded?.Invoke(item, amountAdded);
                OnInventoryChanged?.Invoke();
                return true;
            }

            return false;
        }

        public bool TryAddItem(ItemDefinitionSO item, int amount = 1)
        {
            return TryAddItem(item, amount, out _);
        }

        public bool TryRemoveItem(ItemDefinitionSO item, int amount = 1)
        {
            if (item == null || amount <= 0)
            {
                return false;
            }

            // Transaksi atomik: tolak jika stok tidak mencukupi jumlah yang diminta
            if (_model.GetItemCount(item) < amount)
            {
                return false;
            }

            int remainingToRemove = amount;
            IReadOnlyList<InventorySlot> slots = _model.Slots;

            // Kurangi dari slot paling akhir agar tumpukan parsial habis lebih dulu
            for (int i = slots.Count - 1; i >= 0 && remainingToRemove > 0; i--)
            {
                InventorySlot slot = slots[i];
                if (!slot.IsEmpty && slot.ItemDefinition == item)
                {
                    int removed = slot.RemoveQuantity(remainingToRemove);
                    remainingToRemove -= removed;
                }
            }

            OnItemRemoved?.Invoke(item, amount);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool TryRemoveItemById(string itemId, int amount = 1)
        {
            InventorySlot slot = _model.FindSlot(itemId);
            if (slot == null || slot.IsEmpty)
            {
                return false;
            }

            return TryRemoveItem(slot.ItemDefinition, amount);
        }

        public InventorySlot FindItem(string itemId)
        {
            return _model.FindSlot(itemId);
        }

        public InventorySlot FindItem(ItemDefinitionSO item)
        {
            return _model.FindSlot(item);
        }

        public bool HasItem(ItemDefinitionSO item, int minQuantity = 1)
        {
            return _model.HasItem(item, minQuantity);
        }

        public bool HasItem(string itemId, int minQuantity = 1)
        {
            return _model.HasItem(itemId, minQuantity);
        }

        public int GetItemCount(ItemDefinitionSO item)
        {
            return _model.GetItemCount(item);
        }

        public int GetItemCount(string itemId)
        {
            return _model.GetItemCount(itemId);
        }

        public IReadOnlyList<InventorySlot> GetSlots()
        {
            return _model.Slots;
        }

        public void ClearInventory()
        {
            _model.ClearAll();
            OnInventoryChanged?.Invoke();
        }
                // Tambahkan di dalam class InventoryController:
        public void RestoreFromSaveEntries(
            IReadOnlyList<(int slotIndex, ItemDefinitionSO item, int quantity)> entries,
            bool allowDuplicateEquipmentOverride)
        {
            _model.ClearAll();

            if (entries != null)
            {
                IReadOnlyList<InventorySlot> slots = _model.Slots;
                for (int i = 0; i < entries.Count; i++)
                {
                    var (slotIndex, item, quantity) = entries[i];
                    if (item == null || quantity <= 0) continue;

                    if (!allowDuplicateEquipmentOverride && item is EquipmentDefinitionSO && _model.HasItem(item))
                    {
                        continue;
                    }

                    if (slotIndex >= 0 && slotIndex < slots.Count && slots[slotIndex].IsEmpty)
                    {
                        slots[slotIndex].Set(item, quantity);
                    }
                    else
                    {
                        TryAddItem(item, quantity);
                    }
                }
            }

            OnInventoryChanged?.Invoke();
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Inventory/InventoryItem.cs`

```csharp
using System;
using UnityEngine;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Inventory
{
    [Serializable]
    public struct InventoryItem
    {
        [SerializeField] private ItemDefinitionSO definition;
        [Min(1)]
        [SerializeField] private int quantity;

        public ItemDefinitionSO Definition => definition;
        public int Quantity => quantity;
        public string ItemId => definition != null ? definition.ItemId : string.Empty;
        public bool IsValid => definition != null && quantity > 0;

        public InventoryItem(ItemDefinitionSO definition, int quantity)
        {
            this.definition = definition;
            this.quantity = Mathf.Max(0, quantity);
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Inventory/InventoryModel.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Inventory
{
    [Serializable]
    public class InventoryModel
    {
        [SerializeField] private InventorySlot[] slots;
        [SerializeField] private bool allowDuplicateEquipment;

        public int Capacity => slots != null ? slots.Length : 0;
        public bool AllowDuplicateEquipment => allowDuplicateEquipment;
        public IReadOnlyList<InventorySlot> Slots => slots;

        public InventoryModel(int capacity = 20, bool allowDuplicateEquipment = false)
        {
            int validCapacity = Mathf.Max(1, capacity);
            this.allowDuplicateEquipment = allowDuplicateEquipment;
            slots = new InventorySlot[validCapacity];

            for (int i = 0; i < validCapacity; i++)
            {
                slots[i] = new InventorySlot(i);
            }
        }

        public int GetUsedSlotCount()
        {
            int used = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty)
                {
                    used++;
                }
            }
            return used;
        }

        public int GetEmptySlotCount()
        {
            return Capacity - GetUsedSlotCount();
        }

        public int GetItemCount(ItemDefinitionSO item)
        {
            if (item == null) return 0;

            int total = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && slots[i].ItemDefinition == item)
                {
                    total += slots[i].Quantity;
                }
            }
            return total;
        }

        public int GetItemCount(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return 0;

            string normalizedId = itemId.Trim().ToLowerInvariant();
            int total = 0;

            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && slots[i].ItemDefinition.ItemId == normalizedId)
                {
                    total += slots[i].Quantity;
                }
            }
            return total;
        }

        public bool HasItem(ItemDefinitionSO item, int minQuantity = 1)
        {
            if (item == null || minQuantity <= 0) return false;
            return GetItemCount(item) >= minQuantity;
        }

        public bool HasItem(string itemId, int minQuantity = 1)
        {
            if (string.IsNullOrWhiteSpace(itemId) || minQuantity <= 0) return false;
            return GetItemCount(itemId) >= minQuantity;
        }

        public InventorySlot FindSlot(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return null;

            string normalizedId = itemId.Trim().ToLowerInvariant();
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && slots[i].ItemDefinition.ItemId == normalizedId)
                {
                    return slots[i];
                }
            }
            return null;
        }

        public InventorySlot FindSlot(ItemDefinitionSO item)
        {
            if (item == null) return null;

            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && slots[i].ItemDefinition == item)
                {
                    return slots[i];
                }
            }
            return null;
        }

        public int GetMaxAddableAmount(ItemDefinitionSO item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.ItemId))
            {
                return 0;
            }

            // Aturan v1.0 (Bagian III Point 6.1): Satu kepemilikan per definisi equipment
            if (!allowDuplicateEquipment && item is EquipmentDefinitionSO)
            {
                return HasItem(item) ? 0 : 1;
            }

            int maxStack = Mathf.Max(1, item.MaxStackSize);
            int addable = 0;

            for (int i = 0; i < slots.Length; i++)
            {
                InventorySlot slot = slots[i];
                if (slot.IsEmpty)
                {
                    addable += maxStack;
                }
                else if (slot.ItemDefinition == item && !slot.IsFull)
                {
                    addable += slot.RemainingCapacity;
                }
            }

            return addable;
        }

        public void ClearAll()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].Clear();
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Inventory/InventorySlot.cs`

```csharp
using System;
using UnityEngine;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Inventory
{
    [Serializable]
    public class InventorySlot
    {
        [SerializeField] private int slotIndex;
        [SerializeField] private ItemDefinitionSO itemDefinition;
        [SerializeField] private int quantity;

        public int SlotIndex => slotIndex;
        public ItemDefinitionSO ItemDefinition => itemDefinition;
        public int Quantity => quantity;

        public bool IsEmpty => itemDefinition == null || quantity <= 0;
        public bool IsFull => !IsEmpty && quantity >= itemDefinition.MaxStackSize;
        public int RemainingCapacity => IsEmpty ? 0 : Mathf.Max(0, itemDefinition.MaxStackSize - quantity);

        public InventorySlot(int slotIndex)
        {
            this.slotIndex = slotIndex;
            this.itemDefinition = null;
            this.quantity = 0;
        }

        public void Set(ItemDefinitionSO definition, int newQuantity)
        {
            if (definition == null || newQuantity <= 0)
            {
                Clear();
                return;
            }

            itemDefinition = definition;
            quantity = Mathf.Clamp(newQuantity, 1, definition.MaxStackSize);
        }

        public int AddQuantity(int amount)
        {
            if (IsEmpty || amount <= 0)
            {
                return 0;
            }

            int spaceLeft = RemainingCapacity;
            int added = Mathf.Min(amount, spaceLeft);
            quantity += added;
            return added;
        }

        public int RemoveQuantity(int amount)
        {
            if (IsEmpty || amount <= 0)
            {
                return 0;
            }

            int removed = Mathf.Min(amount, quantity);
            quantity -= removed;

            if (quantity <= 0)
            {
                Clear();
            }

            return removed;
        }

        public void Clear()
        {
            itemDefinition = null;
            quantity = 0;
        }

        public InventoryItem ToItemSnapshot()
        {
            return IsEmpty ? default : new InventoryItem(itemDefinition, quantity);
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Loot/LootCollector.cs`

```csharp
using System;
using UnityEngine;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Inventory;

namespace TheLastSasak.Items.Loot
{
    public class LootCollector : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private Inventory.Inventory inventory;
        [Tooltip("Komponen CurrencyWallet yang mengimplementasikan ICurrencyReceiver.")]
        [SerializeField] private MonoBehaviour currencyWalletComponent;
        [Tooltip("Komponen ExperienceSystem yang mengimplementasikan IExperienceReceiver.")]
        [SerializeField] private MonoBehaviour experienceSystemComponent;

        private ICurrencyReceiver _currencyReceiver;
        private IExperienceReceiver _experienceReceiver;

        public event Action<LootDefinitionSO, int> OnLootCollected;
        public event Action<LootDefinitionSO> OnLootCollectionFailed;

        private void Awake()
        {
            if (inventory == null)
            {
                inventory = GetComponent<Inventory.Inventory>();
            }

            _currencyReceiver = currencyWalletComponent != null
                ? currencyWalletComponent as ICurrencyReceiver
                : GetComponent<ICurrencyReceiver>();

            _experienceReceiver = experienceSystemComponent != null
                ? experienceSystemComponent as IExperienceReceiver
                : GetComponent<IExperienceReceiver>();
        }

        public void SetCurrencyReceiver(ICurrencyReceiver receiver)
        {
            _currencyReceiver = receiver;
        }

        public void SetExperienceReceiver(IExperienceReceiver receiver)
        {
            _experienceReceiver = receiver;
        }

        public bool TryCollectLoot(LootDefinitionSO definition, int requestedAmount, out int consumedAmount)
        {
            consumedAmount = 0;

            if (definition == null || requestedAmount <= 0)
            {
                return false;
            }

            switch (definition.RewardType)
            {
                case LootRewardType.Item:
                    return CollectItemReward(definition, requestedAmount, out consumedAmount);

                case LootRewardType.Currency:
                    return CollectCurrencyReward(definition, requestedAmount, out consumedAmount);

                case LootRewardType.Experience:
                    return CollectExperienceReward(definition, requestedAmount, out consumedAmount);

                default:
                    return false;
            }
        }

        private bool CollectItemReward(LootDefinitionSO definition, int requestedAmount, out int consumedAmount)
        {
            consumedAmount = 0;
            ItemDefinitionSO itemDef = definition.ItemDefinition;

            if (inventory == null || itemDef == null)
            {
                OnLootCollectionFailed?.Invoke(definition);
                return false;
            }

            bool addedAny = inventory.TryAddItem(itemDef, requestedAmount, out consumedAmount);
            if (!addedAny || consumedAmount <= 0)
            {
                OnLootCollectionFailed?.Invoke(definition);
                return false;
            }

            OnLootCollected?.Invoke(definition, consumedAmount);
            return true;
        }

        private bool CollectCurrencyReward(LootDefinitionSO definition, int requestedAmount, out int consumedAmount)
        {
            consumedAmount = 0;

            if (_currencyReceiver == null)
            {
                Debug.LogWarning("[LootCollector] ICurrencyReceiver (CurrencyWallet) belum terhubung.", this);
                OnLootCollectionFailed?.Invoke(definition);
                return false;
            }

            _currencyReceiver.AddCurrency(requestedAmount);
            consumedAmount = requestedAmount;
            OnLootCollected?.Invoke(definition, consumedAmount);
            return true;
        }

        private bool CollectExperienceReward(LootDefinitionSO definition, int requestedAmount, out int consumedAmount)
        {
            consumedAmount = 0;

            if (_experienceReceiver == null)
            {
                Debug.LogWarning("[LootCollector] IExperienceReceiver (ExperienceSystem) belum terhubung.", this);
                OnLootCollectionFailed?.Invoke(definition);
                return false;
            }

            _experienceReceiver.AddExperience(requestedAmount);
            consumedAmount = requestedAmount;
            OnLootCollected?.Invoke(definition, consumedAmount);
            return true;
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Loot/LootDefinitionSO.cs`

```csharp
using UnityEngine;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Loot
{
    [CreateAssetMenu(fileName = "Loot_", menuName = "The Last Sasak/Loot/Loot Definition")]
    public class LootDefinitionSO : ScriptableObject
    {
        [Header("Persistent Identity")]
        [Tooltip("ID unik loot (contoh: loot.klewang, loot.souls_small).")]
        [SerializeField] private string lootId;

        [Header("Reward Configuration")]
        [SerializeField] private LootRewardType rewardType = LootRewardType.Item;
        [Tooltip("Wajib diisi jika RewardType bernilai Item.")]
        [SerializeField] private ItemDefinitionSO itemDefinition;
        [Min(1)]
        [SerializeField] private int amount = 1;

        [Header("World Presentation & Pickup Rule")]
        [SerializeField] private LootPickup pickupPrefab;
        [SerializeField] private LootPickupCondition pickupCondition = LootPickupCondition.AutoOnTrigger;

        public string LootId => lootId;
        public LootRewardType RewardType => rewardType;
        public ItemDefinitionSO ItemDefinition => itemDefinition;
        public int Amount => amount;
        public LootPickup PickupPrefab => pickupPrefab;
        public LootPickupCondition PickupCondition => pickupCondition;

        public string GetDisplayLabel()
        {
            return rewardType switch
            {
                LootRewardType.Item => itemDefinition != null ? itemDefinition.DisplayName : "Unknown Item",
                LootRewardType.Currency => $"{amount} Souls",
                LootRewardType.Experience => $"{amount} EXP",
                _ => name
            };
        }

        private void OnValidate()
        {
            if (!string.IsNullOrEmpty(lootId))
            {
                lootId = lootId.Trim().ToLowerInvariant();
            }

            if (amount < 1)
            {
                amount = 1;
            }

            if (string.IsNullOrWhiteSpace(lootId))
            {
                Debug.LogWarning($"[LootDefinitionSO] '{name}' belum memiliki LootId.", this);
            }

            if (rewardType == LootRewardType.Item && itemDefinition == null)
            {
                Debug.LogError($"[LootDefinitionSO] '{name}' bertipe Item tetapi ItemDefinition masih kosong.", this);
            }
            else if (rewardType != LootRewardType.Item && itemDefinition != null)
            {
                Debug.LogWarning($"[LootDefinitionSO] '{name}' bertipe {rewardType}; ItemDefinition tidak akan digunakan.", this);
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Loot/LootDropController.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastSasak.Items.Loot
{
    [Serializable]
    public struct LootDropEntry
    {
        public LootDefinitionSO lootDefinition;
        [Range(0f, 1f)]
        public float dropChance;
        [Min(1)]
        public int minAmount;
        [Min(1)]
        public int maxAmount;
    }

    public class LootDropController : MonoBehaviour
    {
        [Header("Drop Spawn Settings")]
        [SerializeField] private float horizontalScatterRadius = 0.75f;
        [SerializeField] private float verticalSpawnOffset = 0.25f;
        [SerializeField] private Transform pooledContainer;

        private readonly Dictionary<LootPickup, Queue<LootPickup>> _pools = new Dictionary<LootPickup, Queue<LootPickup>>();

        public event Action<LootPickup> OnLootSpawned;

        private void Awake()
        {
            if (pooledContainer == null)
            {
                GameObject containerObj = new GameObject("PooledLootPickups");
                containerObj.transform.SetParent(transform);
                pooledContainer = containerObj.transform;
            }
        }

        public void RollAndSpawnDrops(IReadOnlyList<LootDropEntry> dropTable, Vector3 originPosition)
        {
            if (dropTable == null || dropTable.Count == 0)
            {
                return;
            }

            for (int i = 0; i < dropTable.Count; i++)
            {
                LootDropEntry entry = dropTable[i];
                if (entry.lootDefinition == null || entry.dropChance <= 0f)
                {
                    continue;
                }

                if (UnityEngine.Random.value <= entry.dropChance)
                {
                    int min = Mathf.Max(1, entry.minAmount);
                    int max = Mathf.Max(min, entry.maxAmount);
                    int rolledAmount = UnityEngine.Random.Range(min, max + 1);

                    Vector3 spawnPos = ComputeScatteredPosition(originPosition);
                    SpawnLoot(entry.lootDefinition, spawnPos, rolledAmount);
                }
            }
        }

        public LootPickup SpawnLoot(LootDefinitionSO definition, Vector3 worldPosition, int overrideAmount = -1)
        {
            if (definition == null)
            {
                return null;
            }

            if (definition.PickupPrefab == null)
            {
                Debug.LogError($"[LootDropController] '{definition.LootId}' tidak memiliki PickupPrefab.", definition);
                return null;
            }

            LootPickup instance = GetOrCreateFromPool(definition.PickupPrefab);
            instance.transform.SetPositionAndRotation(worldPosition, Quaternion.identity);

            int finalAmount = overrideAmount > 0 ? overrideAmount : definition.Amount;
            instance.Initialize(definition, finalAmount, this, definition.PickupPrefab);
            instance.gameObject.SetActive(true);

            OnLootSpawned?.Invoke(instance);
            return instance;
        }

        public void ReturnPickupToPool(LootPickup pickup)
        {
            if (pickup == null)
            {
                return;
            }

            LootPickup prefabKey = pickup.SourcePrefab;
            pickup.ResetPickupState();
            pickup.gameObject.SetActive(false);

            if (pooledContainer != null)
            {
                pickup.transform.SetParent(pooledContainer);
            }

            if (prefabKey == null)
            {
                return;
            }

            if (!_pools.TryGetValue(prefabKey, out Queue<LootPickup> queue))
            {
                queue = new Queue<LootPickup>();
                _pools[prefabKey] = queue;
            }

            queue.Enqueue(pickup);
        }

        private LootPickup GetOrCreateFromPool(LootPickup prefab)
        {
            if (_pools.TryGetValue(prefab, out Queue<LootPickup> queue))
            {
                while (queue.Count > 0)
                {
                    LootPickup pooled = queue.Dequeue();
                    if (pooled != null)
                    {
                        return pooled;
                    }
                }
            }

            LootPickup created = Instantiate(prefab, pooledContainer);
            return created;
        }

        private Vector3 ComputeScatteredPosition(Vector3 origin)
        {
            Vector2 circle = UnityEngine.Random.insideUnitCircle * horizontalScatterRadius;
            return origin + new Vector3(circle.x, verticalSpawnOffset, circle.y);
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Loot/LootPickup.cs`

```csharp
using System;
using UnityEngine;

namespace TheLastSasak.Items.Loot
{
    public class LootPickup : MonoBehaviour, ILootInteractable
    {
        [Header("Default Scene Configuration (untuk pickup yang ditaruh manual di Scene)")]
        [SerializeField] private LootDefinitionSO defaultLootDefinition;
        [Min(0)]
        [SerializeField] private int overrideAmount = 0;

        [Header("Trigger Settings")]
        [SerializeField] private string playerTag = "Player";

        private LootDefinitionSO _activeDefinition;
        private int _remainingAmount;
        private bool _isCollected;
        private LootDropController _poolOwner;
        private LootPickup _sourcePrefab;

        public event Action<LootPickup> OnCollected;
        public event Action<LootPickup, int, int> OnPartiallyCollected;
        public event Action<LootPickup> OnCollectionRejected;

        public LootDefinitionSO Definition => _activeDefinition;
        public int RemainingAmount => _remainingAmount;
        public bool IsCollected => _isCollected;
        internal LootPickup SourcePrefab => _sourcePrefab;

        private void Awake()
        {
            // Inisialisasi otomatis untuk pickup yang dipasang langsung di scene (seperti CombatTest)
            if (_activeDefinition == null && defaultLootDefinition != null)
            {
                int initialAmount = overrideAmount > 0 ? overrideAmount : defaultLootDefinition.Amount;
                Initialize(defaultLootDefinition, initialAmount, null, null);
            }
        }

        public void Initialize(
            LootDefinitionSO definition,
            int amount,
            LootDropController poolOwner,
            LootPickup sourcePrefab)
        {
            ResetPickupState();

            _activeDefinition = definition;
            _remainingAmount = definition != null
                ? Mathf.Max(1, amount > 0 ? amount : definition.Amount)
                : 0;
            _poolOwner = poolOwner;
            _sourcePrefab = sourcePrefab;
        }

        /// <summary>
        /// Membersihkan seluruh state internal sebelum dipakai ulang oleh Object Pool (L06).
        /// </summary>
        public void ResetPickupState()
        {
            _activeDefinition = null;
            _remainingAmount = 0;
            _isCollected = false;
            _poolOwner = null;
            _sourcePrefab = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isCollected || _activeDefinition == null)
            {
                return;
            }

            if (_activeDefinition.PickupCondition != LootPickupCondition.AutoOnTrigger)
            {
                return;
            }

            if (!string.IsNullOrEmpty(playerTag) && !other.CompareTag(playerTag))
            {
                return;
            }

            LootCollector collector = other.GetComponentInParent<LootCollector>();
            if (collector != null)
            {
                TryCollectBy(collector);
            }
        }

        // Implementasi ILootInteractable untuk PlayerInteract
        public string GetInteractPrompt()
        {
            return _activeDefinition != null
                ? $"Ambil {_activeDefinition.GetDisplayLabel()}"
                : "Ambil Item";
        }

        public bool CanInteract(GameObject interactor)
        {
            if (_isCollected || _activeDefinition == null || _remainingAmount <= 0 || interactor == null)
            {
                return false;
            }

            return interactor.GetComponentInParent<LootCollector>() != null;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
            {
                return;
            }

            LootCollector collector = interactor.GetComponentInParent<LootCollector>();
            if (collector != null)
            {
                TryCollectBy(collector);
            }
        }

        public bool TryCollectBy(LootCollector collector)
        {
            if (_isCollected || _activeDefinition == null || _remainingAmount <= 0 || collector == null)
            {
                return false;
            }

            bool anyConsumed = collector.TryCollectLoot(_activeDefinition, _remainingAmount, out int consumedAmount);

            if (!anyConsumed || consumedAmount <= 0)
            {
                // Inventory penuh atau transaksi ditolak: item tetap di dunia agar tidak hilang (L02)
                OnCollectionRejected?.Invoke(this);
                return false;
            }

            _remainingAmount = Mathf.Max(0, _remainingAmount - consumedAmount);

            if (_remainingAmount == 0)
            {
                _isCollected = true;
                OnCollected?.Invoke(this);
                DespawnOrReturnToPool();
            }
            else
            {
                // Sebagian stack berhasil masuk, sisanya tetap tinggal di pickup ini
                OnPartiallyCollected?.Invoke(this, consumedAmount, _remainingAmount);
            }

            return true;
        }

        private void DespawnOrReturnToPool()
        {
            if (_poolOwner != null)
            {
                _poolOwner.ReturnPickupToPool(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Loot/LootRewardContracts.cs`

```csharp
using UnityEngine;

namespace TheLastSasak.Items.Loot
{
    public enum LootRewardType
    {
        Item = 0,
        Currency = 1,
        Experience = 2
    }

    public enum LootPickupCondition
    {
        AutoOnTrigger = 0,
        ManualInteract = 1
    }

    /// <summary>
    /// Implementasikan pada CurrencyWallet milik proyek.
    /// </summary>
    public interface ICurrencyReceiver
    {
        void AddCurrency(int amount);
    }

    /// <summary>
    /// Implementasikan pada ExperienceSystem milik proyek.
    /// </summary>
    public interface IExperienceReceiver
    {
        void AddExperience(int amount);
    }

    /// <summary>
    /// Implementasikan pada komponen interaksi dunia agar PlayerInteract dapat memanggilnya.
    /// </summary>
    public interface ILootInteractable
    {
        string GetInteractPrompt();
        bool CanInteract(GameObject interactor);
        void Interact(GameObject interactor);
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Loot/RewardCollector.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

namespace TheLastSasak.Items.Loot
{
    public class RewardCollector : MonoBehaviour
    {
        [Header("Direct Kill Rewards (Non-Inventory)")]
        [Min(0)]
        [SerializeField] private int directSoulsReward = 25;
        [Min(0)]
        [SerializeField] private int directExperienceReward = 50;

        [Header("World Loot Drops")]
        [SerializeField] private List<LootDropEntry> lootDrops = new List<LootDropEntry>();
        [SerializeField] private LootDropController lootDropController;

        private bool _rewardsDistributed;

        private void Awake()
        {
            if (lootDropController == null)
            {
                lootDropController = FindFirstObjectByType<LootDropController>();
            }
        }

        /// <summary>
        /// Panggil saat musuh kembali di-spawn dari Enemy Pool agar reward siap dipakai lagi.
        /// </summary>
        public void ResetRewardState()
        {
            _rewardsDistributed = false;
        }

        /// <summary>
        /// Hubungkan ke event OnDeath milik EnemyHealth / EnemyController.
        /// </summary>
        public void DistributeRewards(GameObject killerObject)
        {
            // Jaminan anti double-reward apabila OnDeath terpicu lebih dari sekali
            if (_rewardsDistributed)
            {
                return;
            }

            _rewardsDistributed = true;

            if (killerObject != null)
            {
                if (directSoulsReward > 0)
                {
                    ICurrencyReceiver currencyReceiver = killerObject.GetComponentInParent<ICurrencyReceiver>();
                    currencyReceiver?.AddCurrency(directSoulsReward);
                }

                if (directExperienceReward > 0)
                {
                    IExperienceReceiver expReceiver = killerObject.GetComponentInParent<IExperienceReceiver>();
                    expReceiver?.AddExperience(directExperienceReward);
                }
            }

            if (lootDropController != null && lootDrops != null && lootDrops.Count > 0)
            {
                lootDropController.RollAndSpawnDrops(lootDrops, transform.position);
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Modifiers/IStatModifier.cs`

```csharp
namespace TheLastSasak.Items.Modifiers
{
    public interface IStatModifier
    {
        StatType StatType { get; }
        ModifierOperation Operation { get; }
        float Value { get; }
        string SourceId { get; }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Modifiers/ModifierCalculator.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

namespace TheLastSasak.Items.Modifiers
{
    public readonly struct StatBounds
    {
        public readonly float Min;
        public readonly float Max;

        public StatBounds(float min, float max)
        {
            Min = min;
            Max = max;
        }

        public float Clamp(float value)
        {
            return Mathf.Clamp(value, Min, Max);
        }
    }

    public static class ModifierCalculator
    {
        private static readonly Dictionary<StatType, StatBounds> DefaultBounds = new Dictionary<StatType, StatBounds>
        {
            { StatType.MaxHealth, new StatBounds(1f, 99999f) },
            { StatType.AttackDamage, new StatBounds(0f, 99999f) },
            { StatType.AttackSpeed, new StatBounds(0.1f, 10f) },
            { StatType.DamageReduction, new StatBounds(0f, 0.85f) },
            { StatType.PoiseResistance, new StatBounds(0f, 1000f) },
            { StatType.KnockbackResistance, new StatBounds(0f, 1f) },
            { StatType.MoveSpeed, new StatBounds(0f, 50f) },
            { StatType.StaminaRegen, new StatBounds(0f, 1000f) }
        };

        public static StatBounds GetBounds(StatType statType)
        {
            return DefaultBounds.TryGetValue(statType, out StatBounds bounds)
                ? bounds
                : new StatBounds(float.MinValue, float.MaxValue);
        }

        public static float CalculateStat(float baseValue, StatType targetStat, IEnumerable<IStatModifier> modifiers)
        {
            return CalculateStat(baseValue, targetStat, modifiers, GetBounds(targetStat));
        }

        public static float CalculateStat(
            float baseValue,
            StatType targetStat,
            IEnumerable<IStatModifier> modifiers,
            StatBounds bounds)
        {
            if (modifiers == null)
            {
                return bounds.Clamp(baseValue);
            }

            float additiveSum = 0f;
            float multiplicativeFactor = 1f;
            bool hasOverride = false;
            float overrideValue = 0f;

            foreach (IStatModifier mod in modifiers)
            {
                if (mod == null || mod.StatType != targetStat)
                {
                    continue;
                }

                switch (mod.Operation)
                {
                    case ModifierOperation.Additive:
                        additiveSum += mod.Value;
                        break;

                    case ModifierOperation.Multiplicative:
                        // Konvensi: +0.15f berarti +15% (pengali 1.15f)
                        multiplicativeFactor *= Mathf.Max(0f, 1f + mod.Value);
                        break;

                    case ModifierOperation.Override:
                        hasOverride = true;
                        overrideValue = mod.Value;
                        break;
                }
            }

            float rawResult = hasOverride
                ? overrideValue
                : (baseValue + additiveSum) * multiplicativeFactor;

            return bounds.Clamp(rawResult);
        }

        public static void CalculateAllStats(
            IReadOnlyDictionary<StatType, float> baseStats,
            IReadOnlyList<IStatModifier> modifiers,
            Dictionary<StatType, float> outputResults)
        {
            outputResults.Clear();

            foreach (KeyValuePair<StatType, float> pair in baseStats)
            {
                StatType stat = pair.Key;
                float finalValue = CalculateStat(pair.Value, stat, modifiers);
                outputResults[stat] = finalValue;
            }
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Modifiers/StatModifier.cs`

```csharp
using System;
using UnityEngine;

namespace TheLastSasak.Items.Modifiers
{
    [Serializable]
    public struct StatModifier : IStatModifier
    {
        [SerializeField] private StatType statType;
        [SerializeField] private ModifierOperation operation;
        [SerializeField] private float value;

        [Tooltip("Opsional di Inspector; otomatis diisi ItemId saat runtime jika kosong.")]
        [SerializeField] private string sourceId;

        public StatType StatType => statType;
        public ModifierOperation Operation => operation;
        public float Value => value;
        public string SourceId => sourceId;

        public StatModifier(StatType statType, ModifierOperation operation, float value, string sourceId = "")
        {
            this.statType = statType;
            this.operation = operation;
            this.value = value;
            this.sourceId = sourceId;
        }

        public StatModifier WithSource(string newSourceId)
        {
            return new StatModifier(statType, operation, value, newSourceId);
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/Modifiers/StatType.cs`

```csharp
namespace TheLastSasak.Items.Modifiers
{
    public enum StatType
    {
        MaxHealth,
        AttackDamage,
        AttackSpeed,
        DamageReduction,
        PoiseResistance,
        KnockbackResistance,
        MoveSpeed,
        StaminaRegen
    }

    public enum ModifierOperation
    {
        Additive,       // Base + Value
        Multiplicative, // * (1 + Value) atau faktor pengali sesuai konvensi PlayerStatController
        Override        // Mengganti nilai akhir (gunakan hanya untuk kondisi khusus)
    }
}
```

## `Assets/_Project/ScriptableObjects/Items/RewardDefinitionSO.cs`

```csharp
using UnityEngine;

[CreateAssetMenu(menuName = "TLS/Items/Reward Definition")]
public class RewardDefinitionSO : ScriptableObject
{
    public int Exp;
    public int SoulsCoin;
}

```

## `Assets/_Project/ScriptableObjects/Player/PlayerMovementConfig.cs`

```csharp
using UnityEngine;

[CreateAssetMenu(menuName = "TLS/Player/Movement Config")]
public class PlayerMovementConfig : ScriptableObject
{
    [Header("Base Locomotion")]
    public float MoveSpeed = 8f;
    public float TurnSmoothTime = 0.08f;
    public float Gravity = -20f;
    public float StepOffset = 0.4f;
    public float SlopeLimit = 45f;
    public float AutoJumpHeight = 1.1f;

    [Header("Combat Locomotion")]
    [Range(0f, 1f)] public float AttackMoveSpeedMultiplier = 0.35f;
    [Range(0f, 1f)] public float ParryMoveSpeedMultiplier = 0.2f;
    public float AimSnapTurnTime = 0.03f;

    [Header("Dodge Settings")]
    public float DodgeDistance = 5f;
    public float DodgeDuration = 0.22f;
    public float DodgeIFrame = 0.18f;
    public float DodgeCooldown = 0.45f;

    public static PlayerMovementConfig CreateRuntime()
    {
        return CreateInstance<PlayerMovementConfig>();
    }
}
```

## `Assets/_Project/ScriptableObjects/Player/Stats/MaxHealthPolicy.cs`

```csharp
namespace TheLastSasak.Player.Stats
{
    public enum MaxHealthRecalculationPolicy
    {
        /// <summary>
        /// Default v1.0: Current HP tetap (50/100 menjadi 50/120), hanya di-clamp jika melebihi MaxHealth baru.
        /// </summary>
        KeepCurrentAndClamp = 0,

        /// <summary>
        /// Mempertahankan rasio persentase HP (50/100 menjadi 60/120).
        /// </summary>
        PreservePercentage = 1
    }

    public interface IHealthStatReceiver
    {
        void ApplyMaxHealthChange(float previousMaxHealth, float newMaxHealth, MaxHealthRecalculationPolicy policy);
    }

    public static class HealthPolicyUtility
    {
        public static float ResolveNewCurrentHealth(
            float currentHealth,
            float previousMaxHealth,
            float newMaxHealth,
            MaxHealthRecalculationPolicy policy)
        {
            if (newMaxHealth <= 0f)
            {
                return 0f;
            }

            if (policy == MaxHealthRecalculationPolicy.PreservePercentage && previousMaxHealth > 0f)
            {
                float ratio = currentHealth / previousMaxHealth;
                return UnityEngine.Mathf.Clamp(newMaxHealth * ratio, 0f, newMaxHealth);
            }

            // KeepCurrentAndClamp: tidak pernah auto-heal saat MaxHealth naik
            return UnityEngine.Mathf.Clamp(currentHealth, 0f, newMaxHealth);
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Player/Stats/PlayerBaseStatsSO.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Modifiers;

namespace TheLastSasak.Player.Stats
{
    [CreateAssetMenu(fileName = "PlayerBaseStats_Default", menuName = "The Last Sasak/Stats/Player Base Stats")]
    public class PlayerBaseStatsSO : ScriptableObject
    {
        [Header("Core Combat & Survival Stats")]
        [Min(1f)]
        [SerializeField] private float maxHealth = 100f;
        [Min(0f)]
        [SerializeField] private float attackDamage = 25f;
        [Min(0.1f)]
        [SerializeField] private float attackSpeed = 1.0f;

        [Header("Defense & Poise")]
        [Range(0f, 0.85f)]
        [SerializeField] private float damageReduction = 0f;
        [Min(0f)]
        [SerializeField] private float poiseResistance = 0f;
        [Range(0f, 1f)]
        [SerializeField] private float knockbackResistance = 0f;

        [Header("Mobility & Stamina")]
        [Min(0f)]
        [SerializeField] private float moveSpeed = 5.0f;
        [Min(0f)]
        [SerializeField] private float staminaRegen = 15.0f;

        public float MaxHealth => maxHealth;
        public float AttackDamage => attackDamage;
        public float AttackSpeed => attackSpeed;
        public float DamageReduction => damageReduction;
        public float PoiseResistance => poiseResistance;
        public float KnockbackResistance => knockbackResistance;
        public float MoveSpeed => moveSpeed;
        public float StaminaRegen => staminaRegen;

        public void PopulateDictionary(Dictionary<StatType, float> target)
        {
            target[StatType.MaxHealth] = maxHealth;
            target[StatType.AttackDamage] = attackDamage;
            target[StatType.AttackSpeed] = attackSpeed;
            target[StatType.DamageReduction] = damageReduction;
            target[StatType.PoiseResistance] = poiseResistance;
            target[StatType.KnockbackResistance] = knockbackResistance;
            target[StatType.MoveSpeed] = moveSpeed;
            target[StatType.StaminaRegen] = staminaRegen;
        }
    }
}
```
