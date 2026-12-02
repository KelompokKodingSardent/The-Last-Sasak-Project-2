# code — Part 7


## `Assets/_Project/ScriptableObjects/Player/Stats/PlayerStatController.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Items.Modifiers;

namespace TheLastSasak.Player.Stats
{
    public class PlayerStatController : MonoBehaviour
    {
        [Header("Base Configuration")]
        [SerializeField] private PlayerBaseStatsSO baseStatsAsset;

        [Header("Fallback Base Values (jika BaseStatsSO kosong)")]
        [SerializeField] private float fallbackMaxHealth = 100f;
        [SerializeField] private float fallbackAttackDamage = 25f;
        [SerializeField] private float fallbackAttackSpeed = 1.0f;
        [SerializeField] private float fallbackMoveSpeed = 5.0f;
        [SerializeField] private float fallbackStaminaRegen = 15.0f;

        [Header("Dependencies")]
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private ArtifactController artifactController;

        [Header("Health Policy (Point 5.5)")]
        [SerializeField] private MaxHealthRecalculationPolicy maxHealthPolicy = MaxHealthRecalculationPolicy.KeepCurrentAndClamp;

        private readonly Dictionary<StatType, float> _baseStats = new Dictionary<StatType, float>();
        private readonly Dictionary<StatType, float> _finalStats = new Dictionary<StatType, float>();

        // Jalur modifier non-equipment
        private readonly List<IStatModifier> _permanentUpgrades = new List<IStatModifier>();
        private readonly List<IStatModifier> _inRunProgression = new List<IStatModifier>();
        private readonly List<IStatModifier> _temporaryEffects = new List<IStatModifier>();
        private readonly List<IStatModifier> _combinedBuffer = new List<IStatModifier>(32);

        private IHealthStatReceiver _healthReceiver;
        private float _lastKnownMaxHealth;

        public event Action OnStatsRecalculated;
        public event Action<float, float, MaxHealthRecalculationPolicy> OnMaxHealthChanged;

        // Shortcut properti statistik akhir
        public float FinalMaxHealth => GetStat(StatType.MaxHealth);
        public float FinalAttackDamage => GetStat(StatType.AttackDamage);
        public float FinalAttackSpeed => GetStat(StatType.AttackSpeed);
        public float FinalDamageReduction => GetStat(StatType.DamageReduction);
        public float FinalPoiseResistance => GetStat(StatType.PoiseResistance);
        public float FinalKnockbackResistance => GetStat(StatType.KnockbackResistance);
        public float FinalMoveSpeed => GetStat(StatType.MoveSpeed);
        public float FinalStaminaRegen => GetStat(StatType.StaminaRegen);

        // Properti kompatibilitas untuk sistem Combat & Movement lama
        public float FinalAttackMultiplier
        {
            get
            {
                float baseAtk = GetBaseStat(StatType.AttackDamage);
                return baseAtk > 0f ? FinalAttackDamage / baseAtk : 1f;
            }
        }
        public float FinalFlatAttackBonus => Mathf.Max(0f, FinalAttackDamage - GetBaseStat(StatType.AttackDamage));
        public float FinalStaggerMultiplier => 1f;
        public float FinalDodgeRecoveryMultiplier => 1f;
        public float FinalParryWindowBonus => 0f;

        private void Awake()
        {
            if (equipmentController == null)
            {
                equipmentController = GetComponent<EquipmentController>();
            }

            if (artifactController == null)
            {
                artifactController = GetComponent<ArtifactController>();
            }

            _healthReceiver = GetComponent<IHealthStatReceiver>();

            InitializeBaseStats();
            RecalculateStats(notifyHealthReceiver: false);
            _lastKnownMaxHealth = FinalMaxHealth;
        }

        private void OnEnable()
        {
            if (equipmentController != null)
            {
                equipmentController.OnEquipmentChanged += HandleEquipmentChanged;
            }

            if (artifactController != null)
            {
                artifactController.OnArtifactsChanged += HandleArtifactsChanged;
            }
        }

        private void OnDisable()
        {
            if (equipmentController != null)
            {
                equipmentController.OnEquipmentChanged -= HandleEquipmentChanged;
            }

            if (artifactController != null)
            {
                artifactController.OnArtifactsChanged -= HandleArtifactsChanged;
            }
        }

        private void Start()
        {
            if (_healthReceiver is Health healthComponent)
            {
                bool wasAtFullHealth = Mathf.Approximately(healthComponent.CurrentHealth, healthComponent.MaxHealth);
                healthComponent.SyncInitialMaxHealth(FinalMaxHealth, fillCurrentToMax: wasAtFullHealth);
            }

            RecalculateStats(notifyHealthReceiver: true);
        }

        private void InitializeBaseStats()
        {
            _baseStats.Clear();

            if (baseStatsAsset != null)
            {
                baseStatsAsset.PopulateDictionary(_baseStats);
            }
            else
            {
                _baseStats[StatType.MaxHealth] = fallbackMaxHealth;
                _baseStats[StatType.AttackDamage] = fallbackAttackDamage;
                _baseStats[StatType.AttackSpeed] = fallbackAttackSpeed;
                _baseStats[StatType.DamageReduction] = 0f;
                _baseStats[StatType.PoiseResistance] = 0f;
                _baseStats[StatType.KnockbackResistance] = 0f;
                _baseStats[StatType.MoveSpeed] = fallbackMoveSpeed;
                _baseStats[StatType.StaminaRegen] = fallbackStaminaRegen;
            }
        }

        private void HandleEquipmentChanged()
        {
            RecalculateStats(notifyHealthReceiver: true);
        }

        private void HandleArtifactsChanged()
        {
            RecalculateStats(notifyHealthReceiver: true);
        }

        public void RecalculateStats()
        {
            RecalculateStats(notifyHealthReceiver: true);
        }

        private void RecalculateStats(bool notifyHealthReceiver)
        {
            float previousMaxHealth = _lastKnownMaxHealth > 0f ? _lastKnownMaxHealth : GetBaseStat(StatType.MaxHealth);

            CollectAllActiveModifiers(_combinedBuffer);
            ModifierCalculator.CalculateAllStats(_baseStats, _combinedBuffer, _finalStats);

            float newMaxHealth = FinalMaxHealth;
            if (!Mathf.Approximately(previousMaxHealth, newMaxHealth))
            {
                _lastKnownMaxHealth = newMaxHealth;
                if (notifyHealthReceiver)
                {
                    _healthReceiver?.ApplyMaxHealthChange(previousMaxHealth, newMaxHealth, maxHealthPolicy);
                    OnMaxHealthChanged?.Invoke(previousMaxHealth, newMaxHealth, maxHealthPolicy);
                }
            }

            OnStatsRecalculated?.Invoke();
        }

        private void CollectAllActiveModifiers(List<IStatModifier> targetList)
        {
            targetList.Clear();

            // 1. Permanent Upgrades
            targetList.AddRange(_permanentUpgrades);

            // 2. In-Run Progression
            targetList.AddRange(_inRunProgression);

            // 3. Active Weapon Modifiers
            if (equipmentController != null && equipmentController.ActiveWeapon != null)
            {
                foreach (StatModifier mod in equipmentController.ActiveWeapon.GetScopedModifiers())
                {
                    targetList.Add(mod);
                }
            }

            // 4. Armor Modifiers
            if (equipmentController != null && equipmentController.EquippedArmor != null)
            {
                foreach (StatModifier mod in equipmentController.EquippedArmor.GetScopedModifiers())
                {
                    targetList.Add(mod);
                }
            }

            // 5. Artifact Modifiers
            if (artifactController != null)
            {
                foreach (StatModifier mod in artifactController.GetArtifactModifiers())
                {
                    targetList.Add(mod);
                }
            }

            // 6. Temporary Effects
            targetList.AddRange(_temporaryEffects);
        }

        public float GetBaseStat(StatType statType)
        {
            return _baseStats.TryGetValue(statType, out float value) ? value : 0f;
        }

        public float GetStat(StatType statType)
        {
            return _finalStats.TryGetValue(statType, out float value) ? value : GetBaseStat(statType);
        }

        // Adapter kompatibilitas untuk PlayerProgression & PermanentUpgradeSystem
        public void SetPermanentHealthBonus(float bonus)
        {
            _permanentUpgrades.RemoveAll(m => m.SourceId == "permanent_health_bonus");
            if (bonus > 0f)
            {
                _permanentUpgrades.Add(new StatModifier(StatType.MaxHealth, ModifierOperation.Additive, bonus, "permanent_health_bonus"));
            }
            RecalculateStats(notifyHealthReceiver: true);
        }

        public void SetRunLevelHealthBonus(float bonus)
        {
            _inRunProgression.RemoveAll(m => m.SourceId == "run_level_health_bonus");
            if (bonus > 0f)
            {
                _inRunProgression.Add(new StatModifier(StatType.MaxHealth, ModifierOperation.Additive, bonus, "run_level_health_bonus"));
            }
            RecalculateStats(notifyHealthReceiver: true);
        }

        public float ComputeOutgoingDamage(float rawAttackDamage)
        {
            return Mathf.Max(0f, rawAttackDamage * FinalAttackMultiplier);
        }

        public float ComputeIncomingDamage(float rawIncomingDamage)
        {
            return Mathf.Max(0f, rawIncomingDamage * (1f - Mathf.Clamp01(FinalDamageReduction)));
        }

        public void SetPermanentUpgrades(IEnumerable<IStatModifier> modifiers)
        {
            _permanentUpgrades.Clear();
            if (modifiers != null) _permanentUpgrades.AddRange(modifiers);
            RecalculateStats(notifyHealthReceiver: true);
        }

        public void SetInRunProgression(IEnumerable<IStatModifier> modifiers)
        {
            _inRunProgression.Clear();
            if (modifiers != null) _inRunProgression.AddRange(modifiers);
            RecalculateStats(notifyHealthReceiver: true);
        }

        public void AddTemporaryModifier(IStatModifier modifier)
        {
            if (modifier == null) return;
            _temporaryEffects.Add(modifier);
            RecalculateStats(notifyHealthReceiver: true);
        }

        public void RemoveTemporaryModifiersBySource(string sourceId)
        {
            if (string.IsNullOrWhiteSpace(sourceId)) return;

            int removed = _temporaryEffects.RemoveAll(m => m.SourceId == sourceId);
            if (removed > 0)
            {
                RecalculateStats(notifyHealthReceiver: true);
            }
        }

        public Dictionary<StatType, float> PreviewStatsWithCandidate(EquipmentDefinitionSO candidate)
        {
            WeaponDefinitionSO previewWeapon = equipmentController != null ? equipmentController.ActiveWeapon : null;
            ArmorDefinitionSO previewArmor = equipmentController != null ? equipmentController.EquippedArmor : null;

            if (candidate is WeaponDefinitionSO candidateWeapon)
            {
                previewWeapon = candidateWeapon;
            }
            else if (candidate is ArmorDefinitionSO candidateArmor)
            {
                previewArmor = candidateArmor;
            }

            List<IStatModifier> previewBuffer = new List<IStatModifier>(32);
            previewBuffer.AddRange(_permanentUpgrades);
            previewBuffer.AddRange(_inRunProgression);

            if (previewWeapon != null)
            {
                foreach (StatModifier mod in previewWeapon.GetScopedModifiers())
                {
                    previewBuffer.Add(mod);
                }
            }

            if (previewArmor != null)
            {
                foreach (StatModifier mod in previewArmor.GetScopedModifiers())
                {
                    previewBuffer.Add(mod);
                }
            }

            List<ArtifactDefinitionSO> previewArtifacts = new List<ArtifactDefinitionSO>();
            if (artifactController != null)
            {
                previewArtifacts.AddRange(artifactController.GetActiveArtifacts());
                if (candidate is ArtifactDefinitionSO candidateArtifact && !previewArtifacts.Contains(candidateArtifact))
                {
                    if (previewArtifacts.Count < artifactController.SlotCount)
                        previewArtifacts.Add(candidateArtifact);
                    else if (previewArtifacts.Count > 0)
                        previewArtifacts[0] = candidateArtifact;
                }
            }

            for (int i = 0; i < previewArtifacts.Count; i++)
            {
                foreach (StatModifier mod in previewArtifacts[i].GetScopedModifiers())
                {
                    previewBuffer.Add(mod);
                }
            }

            previewBuffer.AddRange(_temporaryEffects);

            Dictionary<StatType, float> result = new Dictionary<StatType, float>(_baseStats.Count);
            ModifierCalculator.CalculateAllStats(_baseStats, previewBuffer, result);
            return result;
        }
    }
}
```

## `Assets/_Project/ScriptableObjects/Rooms/EncounterCompositionSO.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

public enum EncounterPresetType
{
    Basic,      // 3 Vanguard — mengasah ritme dodge & parry
    Pressure,   // 2 Vanguard + 1 Ranger — ancaman jarak dekat & jauh
    Flanking,   // 2 Skirmisher + 1 Vanguard — menguji kesadaran posisi 360 derajat
    Heavy,      // 1 Bulwark + 2 Vanguard — memecah guard & timing serangan
    Control,    // 1 Controller + 2 Skirmisher — prioritas target & kontrol zona
    Elite       // 1 Elite + 2 Vanguard/Skirmisher — uji ketahanan build
}

[System.Serializable]
public struct SpawnTagPreference
{
    public EnemyArchetype Archetype;
    public string PreferredSpawnTag;
}

[CreateAssetMenu(fileName = "NewEncounterComposition", menuName = "TLS/Roguelike/Encounter Composition")]
public class EncounterCompositionSO : ScriptableObject
{
    public string CompositionName = "Flanking Squad";
    public EncounterPresetType PresetType = EncounterPresetType.Flanking;
    public List<EnemyArchetype> Enemies = new List<EnemyArchetype>();

    [Header("Phase 03/05 — Room Compatibility & Depth Scaling")]
    [Min(1)] public int MinRunDepth = 1;
    [Min(1)] public int MaxRunDepth = 99;
    [Min(0.01f)] public float SelectionWeight = 1f;

    [Tooltip("Kosongkan jika encounter boleh muncul di semua jenis layout ruangan.")]
    public List<ArenaLayoutArchetype> AllowedLayouts = new List<ArenaLayoutArchetype>();

    [Tooltip("Tag yang wajib dimiliki RoomDefinitionSO (opsional).")]
    public List<string> RequiredRoomTags = new List<string>();

    [Header("Spawn Point Tag Preferences (Optional)")]
    public List<SpawnTagPreference> SpawnTagPreferences = new List<SpawnTagPreference>();

    public bool IsCompatibleWith(RoomDefinitionSO roomDef, int runDepth)
    {
        if (Enemies == null || Enemies.Count == 0)
            return false;

        if (runDepth < MinRunDepth || runDepth > MaxRunDepth)
            return false;

        if (roomDef == null)
            return true;

        if (AllowedLayouts != null && AllowedLayouts.Count > 0 && !AllowedLayouts.Contains(roomDef.LayoutArchetype))
            return false;

        if (RequiredRoomTags != null)
        {
            for (int i = 0; i < RequiredRoomTags.Count; i++)
            {
                if (!roomDef.HasTag(RequiredRoomTags[i]))
                    return false;
            }
        }

        return true;
    }

    public string GetPreferredTagFor(EnemyArchetype archetype)
    {
        if (SpawnTagPreferences == null)
            return string.Empty;

        for (int i = 0; i < SpawnTagPreferences.Count; i++)
        {
            if (SpawnTagPreferences[i].Archetype == archetype)
                return SpawnTagPreferences[i].PreferredSpawnTag;
        }

        return string.Empty;
    }

    public static EncounterCompositionSO CreatePreset(EncounterPresetType type)
    {
        EncounterCompositionSO comp = CreateInstance<EncounterCompositionSO>();
        comp.PresetType = type;
        comp.CompositionName = type.ToString();

        switch (type)
        {
            case EncounterPresetType.Basic:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Vanguard, EnemyArchetype.Vanguard, EnemyArchetype.Vanguard });
                break;

            case EncounterPresetType.Pressure:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Vanguard, EnemyArchetype.Vanguard, EnemyArchetype.Ranger });
                comp.SpawnTagPreferences.Add(new SpawnTagPreference { Archetype = EnemyArchetype.Ranger, PreferredSpawnTag = "RangedPosition" });
                break;

            case EncounterPresetType.Flanking:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Skirmisher, EnemyArchetype.Skirmisher, EnemyArchetype.Vanguard });
                break;

            case EncounterPresetType.Heavy:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Bulwark, EnemyArchetype.Vanguard, EnemyArchetype.Vanguard });
                comp.MinRunDepth = 2;
                break;

            case EncounterPresetType.Control:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Controller, EnemyArchetype.Skirmisher, EnemyArchetype.Skirmisher });
                comp.MinRunDepth = 2;
                break;

            case EncounterPresetType.Elite:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Elite, EnemyArchetype.Skirmisher, EnemyArchetype.Ranger });
                comp.MinRunDepth = 3;
                break;
        }

        return comp;
    }
}
```

## `Assets/_Project/ScriptableObjects/Rooms/MapGenerationConfigSO.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MapGenConfig_Forest", menuName = "TLS/World/Map Generation Config")]
public class MapGenerationConfigSO : ScriptableObject
{
    [Header("Profile Identity")]
    public string ConfigName = "Level 01 - Forest Standard";
    public BiomeType Biome = BiomeType.Forest;
    public int GenerationVersion = 1;

    [Header("Catalog & Encounter Pool")]
    public RoomCatalogSO RoomCatalog;
    public List<EncounterCompositionSO> EncounterPool = new List<EncounterCompositionSO>();

    [Header("Seed Control")]
    [Tooltip("Jika aktif, generator selalu memakai FixedSeed untuk reproduksi layout.")]
    public bool UseFixedSeed = false;
    public int FixedSeed = 1001;

    [Header("Layer 1 — Main Path Topology")]
    [Tooltip("Jumlah ruangan Combat/Traversal di jalur utama antara Start dan Exit.")]
    [Range(2, 12)] public int MainPathLength = 4;
    [Range(0f, 1f)] public float TraversalRoomChance = 0.25f;

    [Header("Layer 1 — Optional Branches")]
    [Range(0, 5)] public int MaxBranchCount = 2;
    [Range(0f, 1f)] public float BranchSpawnProbability = 0.6f;
    [Range(1, 3)] public int MaxBranchLength = 2;
    public bool PrioritizeRewardOnDeadEnd = true;
    public bool AllowEliteInRun = false;

    [Header("Layer 2 — Spatial Placement Constraints")]
    [Min(5)] public int MaxPlacementAttempts = 40;
    [Min(1)] public int MaxBacktrackSteps = 8;
    [Tooltip("Batas radius grid dari titik Start (0,0) agar map tidak melebar ekstrem.")]
    [Min(10)] public int MaxGridRadius = 24;

    public int ResolveSeed()
    {
        if (UseFixedSeed)
            return FixedSeed;

        return System.Environment.TickCount ^ GetInstanceID();
    }

    public EncounterCompositionSO PickCompatibleEncounter(RoomDefinitionSO roomDef, int runDepth, System.Random rng)
    {
        List<EncounterCompositionSO> source = (roomDef != null && roomDef.OverrideEncounters != null && roomDef.OverrideEncounters.Count > 0)
            ? roomDef.OverrideEncounters
            : EncounterPool;

        if (source == null || source.Count == 0)
            return null;

        List<EncounterCompositionSO> valid = new List<EncounterCompositionSO>();
        double totalWeight = 0;

        for (int i = 0; i < source.Count; i++)
        {
            EncounterCompositionSO enc = source[i];
            if (enc != null && enc.IsCompatibleWith(roomDef, runDepth))
            {
                valid.Add(enc);
                totalWeight += Mathf.Max(0.01f, enc.SelectionWeight);
            }
        }

        if (valid.Count == 0)
            return null;

        double roll = (rng != null ? rng.NextDouble() : 0.5) * totalWeight;
        double cumulative = 0;

        for (int i = 0; i < valid.Count; i++)
        {
            cumulative += Mathf.Max(0.01f, valid[i].SelectionWeight);
            if (roll <= cumulative)
                return valid[i];
        }

        return valid[valid.Count - 1];
    }
}
```

## `Assets/_Project/ScriptableObjects/Rooms/RoomCatalogSO.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "RoomCatalog_Forest", menuName = "TLS/World/Room Catalog")]
public class RoomCatalogSO : ScriptableObject
{
    public BiomeType TargetBiome = BiomeType.Forest;
    public List<RoomDefinitionSO> Rooms = new List<RoomDefinitionSO>();

    public List<RoomDefinitionSO> GetValidCandidates(
        RoomRole role,
        int runDepth,
        IReadOnlyDictionary<string, int> instanceCounts = null,
        int minRequiredConnectors = 1)
    {
        List<RoomDefinitionSO> results = new List<RoomDefinitionSO>();
        if (Rooms == null)
            return results;

        for (int i = 0; i < Rooms.Count; i++)
        {
            RoomDefinitionSO def = Rooms[i];
            if (def == null || def.Prefab == null)
                continue;

            if (def.Biome != TargetBiome || def.Role != role)
                continue;

            if (!def.IsDepthAllowed(runDepth))
                continue;

            if (def.LocalConnectorDirections.Count < minRequiredConnectors)
                continue;

            if (def.MaxInstancesPerRun > 0 && instanceCounts != null &&
                instanceCounts.TryGetValue(def.RoomID, out int currentCount) &&
                currentCount >= def.MaxInstancesPerRun)
            {
                continue;
            }

            results.Add(def);
        }

        return results;
    }

    public RoomDefinitionSO PickWeightedRoom(
        RoomRole role,
        int runDepth,
        System.Random rng,
        IReadOnlyDictionary<string, int> instanceCounts = null,
        int minRequiredConnectors = 1)
    {
        List<RoomDefinitionSO> candidates = GetValidCandidates(role, runDepth, instanceCounts, minRequiredConnectors);
        if (candidates.Count == 0)
            return null;

        if (candidates.Count == 1)
            return candidates[0];

        double totalWeight = 0;
        for (int i = 0; i < candidates.Count; i++)
            totalWeight += Mathf.Max(0.01f, candidates[i].GenerationWeight);

        double roll = (rng != null ? rng.NextDouble() : 0.5) * totalWeight;
        double cumulative = 0;

        for (int i = 0; i < candidates.Count; i++)
        {
            cumulative += Mathf.Max(0.01f, candidates[i].GenerationWeight);
            if (roll <= cumulative)
                return candidates[i];
        }

        return candidates[candidates.Count - 1];
    }

    public bool ValidateAll(out List<string> reportMessages)
    {
        reportMessages = new List<string>();
        bool allPassed = true;
        HashSet<string> seenIds = new HashSet<string>();

        if (Rooms == null || Rooms.Count == 0)
        {
            reportMessages.Add("Catalog kosong: belum ada RoomDefinitionSO yang ditambahkan.");
            return false;
        }

        for (int i = 0; i < Rooms.Count; i++)
        {
            RoomDefinitionSO def = Rooms[i];
            if (def == null)
            {
                reportMessages.Add($"Index [{i}] pada catalog bernilai null.");
                allPassed = false;
                continue;
            }

            if (string.IsNullOrWhiteSpace(def.RoomID) || !seenIds.Add(def.RoomID))
            {
                reportMessages.Add($"RoomID kosong atau duplikat pada asset '{def.name}': '{def.RoomID}'.");
                allPassed = false;
            }

            def.SyncFromPrefab();
            RoomValidationReport prefabReport = RoomPrefabValidator.Validate(def.Prefab);
            if (!prefabReport.IsValid)
            {
                allPassed = false;
                for (int e = 0; e < prefabReport.Errors.Count; e++)
                    reportMessages.Add($"[{def.RoomID}] {prefabReport.Errors[e]}");
            }
        }

        return allPassed;
    }

#if UNITY_EDITOR
    [ContextMenu("Validate All Rooms In Catalog")]
    private void EditorValidateCatalog()
    {
        if (ValidateAll(out List<string> messages))
        {
            Debug.Log($"<color=#4CAF50>[PASS]</color> <b>{name}</b> valid ({Rooms.Count} room definitions).");
        }
        else
        {
            Debug.LogError($"<color=#F44336>[FAIL]</color> <b>{name}</b> memiliki {messages.Count} masalah:");
            for (int i = 0; i < messages.Count; i++)
                Debug.LogError($"   • {messages[i]}", this);
        }
    }
#endif
}
```

## `Assets/_Project/ScriptableObjects/Rooms/RoomDefinitionSO.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

public enum RoomRole
{
    Start,
    Traversal,
    Combat,
    Reward,
    Elite,
    Exit
}

[CreateAssetMenu(fileName = "RoomDef_Forest_New", menuName = "TLS/World/Room Definition")]
public class RoomDefinitionSO : ScriptableObject
{
    [Header("Identity")]
    public string RoomID = "forest_combat_open_01";
    public string DisplayName = "Forest Clearing";
    public BiomeType Biome = BiomeType.Forest;
    public RoomRole Role = RoomRole.Combat;
    public ArenaLayoutArchetype LayoutArchetype = ArenaLayoutArchetype.Open;

    [Header("Prefab Reference")]
    public GameObject Prefab;

    [Header("Tags & Encounter Compatibility")]
    public List<string> RoomTags = new List<string>();
    [Tooltip("Jika diisi, generator hanya memilih encounter dari daftar ini untuk ruangan ini.")]
    public List<EncounterCompositionSO> OverrideEncounters = new List<EncounterCompositionSO>();

    [Header("Placement & Rotation Rules")]
    public bool AllowRotate90 = true;
    public bool AllowRotate180 = true;
    public bool AllowRotate270 = true;

    [Header("Run Depth & Weighting")]
    [Min(1)] public int MinRunDepth = 1;
    [Min(1)] public int MaxRunDepth = 99;
    [Min(0.01f)] public float GenerationWeight = 1f;
    [Tooltip("0 = tidak dibatasi dalam satu run.")]
    [Min(0)] public int MaxInstancesPerRun = 0;

    [Header("Cached Prefab Metadata (Auto-Synced)")]
    [SerializeField] private Vector2Int footprintCells = new Vector2Int(2, 2);
    [SerializeField] private List<Direction> localConnectorDirections = new List<Direction>();

    public Vector2Int FootprintCells => footprintCells;
    public IReadOnlyList<Direction> LocalConnectorDirections => localConnectorDirections;

    public List<int> GetAllowedRotationAngles()
    {
        List<int> angles = new List<int>(4) { 0 };
        if (AllowRotate90) angles.Add(90);
        if (AllowRotate180) angles.Add(180);
        if (AllowRotate270) angles.Add(270);
        return angles;
    }

    public bool HasTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag) || RoomTags == null)
            return false;

        for (int i = 0; i < RoomTags.Count; i++)
        {
            if (string.Equals(RoomTags[i], tag, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public bool IsDepthAllowed(int runDepth)
    {
        return runDepth >= MinRunDepth && runDepth <= MaxRunDepth;
    }

    public void SyncFromPrefab()
    {
        if (Prefab == null)
            return;

        RoomFootprint fp = Prefab.GetComponent<RoomFootprint>();
        if (fp != null)
            footprintCells = fp.SizeInCells;

        localConnectorDirections.Clear();
        RoomConnector[] connectors = Prefab.GetComponentsInChildren<RoomConnector>(true);
        for (int i = 0; i < connectors.Length; i++)
        {
            if (connectors[i] != null)
                localConnectorDirections.Add(connectors[i].GetWorldDirection());
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (MaxRunDepth < MinRunDepth)
            MaxRunDepth = MinRunDepth;

        SyncFromPrefab();
    }
#endif
}
```

## `Assets/_Project/ScriptableObjects/Rooms/RoomModifierSO.cs`

```csharp
using UnityEngine;

public enum RoomModifierType
{
    Normal,
    BloodlustArena,     // Semua musuh di ruangan mendapat modifier Aggressive
    IronFortress,       // Semua musuh mendapat modifier Armored
    SwiftSkirmish,      // Semua musuh mendapat modifier Swift
    TacticalAmbush,     // Semua musuh mendapat modifier Tactical
    VolatileGround      // Arena memunculkan zona hazard berkala di sekitar player
}

[CreateAssetMenu(fileName = "NewRoomModifier", menuName = "TLS/Roguelike/Room Modifier")]
public class RoomModifierSO : ScriptableObject
{
    public string ModifierTitle = "Volatile Ground";
    [TextArea(2, 3)] public string Description = "Energi tidak stabil meledak secara berkala di lantai arena.";
    public RoomModifierType ModifierType = RoomModifierType.VolatileGround;

    [Header("Enemy Modifier Injection (Opsional)")]
    public bool ApplyEnemyModifierToAll = false;
    public EnemyModifierType InjectedEnemyModifier = EnemyModifierType.Aggressive;

    [Header("Environmental Hazard Settings")]
    public bool SpawnPeriodicHazards = false;
    public float HazardInterval = 4.5f;
    public float HazardRadius = 2.0f;
    public float HazardDuration = 2.8f;
    public float HazardDamagePerTick = 8f;

    public static RoomModifierSO CreateRuntime(RoomModifierType type)
    {
        RoomModifierSO mod = CreateInstance<RoomModifierSO>();
        mod.ModifierType = type;
        mod.ModifierTitle = type.ToString();

        switch (type)
        {
            case RoomModifierType.BloodlustArena:
                mod.ModifierTitle = "Bloodlust Arena";
                mod.Description = "Semua musuh bertarung lebih agresif dengan jeda serangan lebih singkat.";
                mod.ApplyEnemyModifierToAll = true;
                mod.InjectedEnemyModifier = EnemyModifierType.Aggressive;
                break;

            case RoomModifierType.IronFortress:
                mod.ModifierTitle = "Iron Fortress";
                mod.Description = "Musuh memiliki ketahanan stagger lebih tinggi dan perlindungan frontal.";
                mod.ApplyEnemyModifierToAll = true;
                mod.InjectedEnemyModifier = EnemyModifierType.Armored;
                break;

            case RoomModifierType.SwiftSkirmish:
                mod.ModifierTitle = "Swift Skirmish";
                mod.Description = "Musuh bergerak dan melakukan reposition jauh lebih cepat.";
                mod.ApplyEnemyModifierToAll = true;
                mod.InjectedEnemyModifier = EnemyModifierType.Swift;
                break;

            case RoomModifierType.TacticalAmbush:
                mod.ModifierTitle = "Tactical Ambush";
                mod.Description = "Musuh aktif mencari sudut flank dan berganti posisi setelah menyerang.";
                mod.ApplyEnemyModifierToAll = true;
                mod.InjectedEnemyModifier = EnemyModifierType.Tactical;
                break;

            case RoomModifierType.VolatileGround:
                mod.ModifierTitle = "Volatile Ground";
                mod.Description = "Zona hazard muncul di arena secara berkala selama pertarungan.";
                mod.SpawnPeriodicHazards = true;
                mod.HazardInterval = 4.5f;
                mod.HazardRadius = 2.0f;
                mod.HazardDuration = 2.8f;
                mod.HazardDamagePerTick = 8f;
                break;
        }

        return mod;
    }
}
```

## `Assets/_Project/Scripts/Camera/CinemachineRig.cs`

```csharp
using Unity.Cinemachine;
using UnityEngine;

// Kamera diletakkan di scene. Script ini tidak membuat objek baru.
public static class CinemachineRig
{
    public static CinemachineCamera FindFollow()
    {
        return Object.FindFirstObjectByType<CinemachineCamera>();
    }
}

```

## `Assets/_Project/Scripts/Camera/GroundTelegraphView.cs`

```csharp
using UnityEngine;

public class GroundTelegraphView : MonoBehaviour
{
    [Header("Referensi Child di Scene/Prefab (Wajib Di-assign)")]
    [SerializeField] private GameObject visualRoot;
    [SerializeField] private Transform outerBoundTransform;
    [SerializeField] private Transform fillProgressTransform;
    [SerializeField] private Renderer fillRenderer;

    [Header("Warna Keterbacaan Isometrik")]
    [SerializeField] private Color parryableColor = new Color(1f, 0.25f, 0.15f, 0.35f);
    [SerializeField] private Color heavyColor = new Color(1f, 0.65f, 0.05f, 0.45f);
    [SerializeField] private Color supportColor = new Color(0.25f, 0.85f, 1f, 0.35f);
    [SerializeField] private Color flashReadyColor = new Color(1f, 1f, 1f, 0.75f);

    private MaterialPropertyBlock _propBlock;
    private static readonly int ColorPropId = Shader.PropertyToID("_BaseColor");
    private static readonly int LegacyColorPropId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        _propBlock = new MaterialPropertyBlock();
        Hide();
    }

    public void Show(AttackSwingStep step, bool canBeParried)
    {
        Show(step, canBeParried, null);
    }

    public void Show(AttackSwingStep step, bool canBeParried, Vector3? worldOverridePos)
    {
        if (visualRoot == null) return;

        visualRoot.SetActive(true);

        if (step.telegraphShape == TelegraphShape.TargetedZone && worldOverridePos.HasValue)
        {
            Vector3 pos = worldOverridePos.Value;
            visualRoot.transform.position = new Vector3(pos.x, pos.y + 0.03f, pos.z);
            visualRoot.transform.rotation = Quaternion.identity;
        }
        else
        {
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.identity;
        }

        ApplyShapeScale(step);

        if (outerBoundTransform != null && fillProgressTransform != null)
            fillProgressTransform.localPosition = outerBoundTransform.localPosition + new Vector3(0f, 0.005f, 0f);

        SetProgress(0f);

        Color baseCol = step.deliveryType == AttackDeliveryType.SupportEmpower
            ? supportColor
            : (canBeParried ? parryableColor : heavyColor);

        ApplyColor(baseCol);
    }

    public void UpdateWorldPosition(Vector3 worldPos)
    {
        if (visualRoot == null || !visualRoot.activeSelf) return;
        visualRoot.transform.position = new Vector3(worldPos.x, worldPos.y + 0.03f, worldPos.z);
    }

    public void SetProgress(float normalizedProgress)
    {
        if (fillProgressTransform == null) return;

        float t = Mathf.Clamp01(normalizedProgress);
        Vector3 targetScale = outerBoundTransform != null ? outerBoundTransform.localScale : Vector3.one;

        fillProgressTransform.localScale = new Vector3(
            targetScale.x * Mathf.Max(0.05f, t),
            targetScale.y,
            targetScale.z * Mathf.Max(0.05f, t)
        );
    }

    public void TriggerStartupFlash()
    {
        ApplyColor(flashReadyColor);
    }

    public void Hide()
    {
        if (visualRoot != null)
        {
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.identity;
            visualRoot.SetActive(false);
        }
    }

    private void ApplyShapeScale(AttackSwingStep step)
    {
        if (outerBoundTransform == null) return;

        switch (step.telegraphShape)
        {
            case TelegraphShape.TargetedZone:
            {
                float radius = step.deliveryType == AttackDeliveryType.SupportEmpower
                    ? step.empowerRadius
                    : step.zoneRadius;
                float diameter = radius * 2f;
                outerBoundTransform.localScale = new Vector3(diameter, 1f, diameter);
                outerBoundTransform.localPosition = Vector3.zero;
                break;
            }

            case TelegraphShape.Circle:
            {
                float diameter = step.range * 2f;
                outerBoundTransform.localScale = new Vector3(diameter, 1f, diameter);
                outerBoundTransform.localPosition = new Vector3(0f, 0.03f, 0f);
                break;
            }

            case TelegraphShape.Line:
            {
                outerBoundTransform.localScale = new Vector3(step.width, 1f, step.range);
                outerBoundTransform.localPosition = new Vector3(0f, 0.03f, step.range * 0.5f);
                break;
            }

            case TelegraphShape.Cone:
            default:
            {
                float arcWidth = 2f * step.range * Mathf.Sin(step.angle * 0.5f * Mathf.Deg2Rad);
                outerBoundTransform.localScale = new Vector3(Mathf.Max(0.8f, arcWidth), 1f, step.range);
                outerBoundTransform.localPosition = new Vector3(0f, 0.03f, step.range * 0.5f);
                break;
            }
        }
    }

    private void ApplyColor(Color color)
    {
        if (fillRenderer == null) return;

        fillRenderer.GetPropertyBlock(_propBlock);
        _propBlock.SetColor(ColorPropId, color);
        _propBlock.SetColor(LegacyColorPropId, color);
        fillRenderer.SetPropertyBlock(_propBlock);
    }
}
```

## `Assets/_Project/Scripts/Camera/TimeEffectController.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

public struct HitstopRequest
{
    public float Duration;
    public float TimeScale;
    public int Priority;

    public HitstopRequest(float duration, float timeScale = 0.04f, int priority = 0)
    {
        Duration = Mathf.Max(0f, duration);
        TimeScale = Mathf.Clamp(timeScale, 0.01f, 1f);
        Priority = priority;
    }
}

public class TimeEffectController : MonoBehaviour
{
    public static TimeEffectController Instance { get; private set; }

    [Header("Hitstop Limits")]
    [SerializeField] private float minHitstopDuration = 0.01f;
    [SerializeField] private float maxHitstopDuration = 0.25f;
    [SerializeField] private float defaultHitstopScale = 0.04f;

    private readonly List<HitstopRequest> _activeRequests = new List<HitstopRequest>(8);
    private float _baselineTimeScale = 1f;
    private bool _isHitstopActive;

    public bool IsHitstopActive => _isHitstopActive;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        GameEvents.OnGameStateChanged += HandleGameStateChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        CancelAllHitstops(restoreScale: true);
    }

    public static void Play(float duration)
    {
        Instance?.Run(duration);
    }

    public static void PlayRequest(HitstopRequest request)
    {
        Instance?.EnqueueHitstop(request);
    }

    public void Run(float duration)
    {
        if (duration <= 0f)
            return;

        EnqueueHitstop(new HitstopRequest(duration, defaultHitstopScale, 0));
    }

    public void EnqueueHitstop(HitstopRequest request)
    {
        if (request.Duration <= 0f)
            return;

        if (IsGamePaused())
            return;

        float clampedDuration = Mathf.Clamp(request.Duration, minHitstopDuration, maxHitstopDuration);
        request.Duration = clampedDuration;

        if (!_isHitstopActive)
        {
            if (Time.timeScale <= 0.01f)
                return;

            _baselineTimeScale = Time.timeScale;
            _isHitstopActive = true;
        }

        _activeRequests.Add(request);
        ApplyStrongestActiveRequest();
    }

    public void CancelAllHitstops(bool restoreScale = true)
    {
        _activeRequests.Clear();
        if (_isHitstopActive)
        {
            _isHitstopActive = false;
            if (restoreScale && !IsGamePaused())
            {
                Time.timeScale = _baselineTimeScale <= 0.01f ? 1f : _baselineTimeScale;
            }
        }
    }

    private void Update()
    {
        if (!_isHitstopActive)
            return;

        if (IsGamePaused())
        {
            // Jangan pernah menimpa Time.timeScale saat game di-pause
            _activeRequests.Clear();
            _isHitstopActive = false;
            return;
        }

        float dt = Time.unscaledDeltaTime;
        for (int i = _activeRequests.Count - 1; i >= 0; i--)
        {
            HitstopRequest req = _activeRequests[i];
            req.Duration -= dt;
            if (req.Duration <= 0f)
                _activeRequests.RemoveAt(i);
            else
                _activeRequests[i] = req;
        }

        if (_activeRequests.Count == 0)
        {
            _isHitstopActive = false;
            Time.timeScale = _baselineTimeScale <= 0.01f ? 1f : _baselineTimeScale;
        }
        else
        {
            ApplyStrongestActiveRequest();
        }
    }

    private void ApplyStrongestActiveRequest()
    {
        if (_activeRequests.Count == 0)
            return;

        int bestPriority = int.MinValue;
        float lowestScale = 1f;

        for (int i = 0; i < _activeRequests.Count; i++)
        {
            HitstopRequest req = _activeRequests[i];
            if (req.Priority > bestPriority)
            {
                bestPriority = req.Priority;
                lowestScale = req.TimeScale;
            }
            else if (req.Priority == bestPriority && req.TimeScale < lowestScale)
            {
                lowestScale = req.TimeScale;
            }
        }

        Time.timeScale = lowestScale;
    }

    private void HandleGameStateChanged(GameState newState)
    {
        if (newState == GameState.Paused)
        {
            _activeRequests.Clear();
            _isHitstopActive = false;
            Time.timeScale = 0f;
        }
        else if (newState == GameState.InRun && Time.timeScale <= 0.01f && !_isHitstopActive)
        {
            Time.timeScale = 1f;
        }
    }

    private static bool IsGamePaused()
    {
        return GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (!IsGamePaused() && Time.timeScale < 0.2f)
            Time.timeScale = 1f;
    }
}
```

## `Assets/_Project/Scripts/Combat/CombatFeedbackRouter.cs`

```csharp
using UnityEngine;

public static class CombatFeedbackRouter
{
    private const float DefaultHitHitstop = 0.03f;
    private const float DefaultParryHitstop = 0.07f;
    private const float DefaultParryShake = 1.2f;
    private const float KillHitstopMultiplier = 1.35f;
    private const float KillShakeMultiplier = 1.25f;

    public static void EmitParryFeedback(GameObject defender, GameObject instigator)
    {
        float shake = DefaultParryShake;
        float hitstop = DefaultParryHitstop;

        AttackDefinitionSO attackDef = ResolveAttackDefinition(instigator);
        if (attackDef != null)
        {
            if (attackDef.CameraShakeIntensity > 0f)
                shake = Mathf.Max(DefaultParryShake, attackDef.CameraShakeIntensity * 1.35f);
            if (attackDef.HitstopDuration > 0f)
                hitstop = Mathf.Max(DefaultParryHitstop, attackDef.HitstopDuration * 1.5f);
        }

        CameraEventManager.TriggerCameraShake(shake);
        TimeEffectController.PlayRequest(new HitstopRequest(hitstop, 0.03f, priority: 2));
    }

    public static void EmitHitFeedback(DamageInfo info, DamageResult result, GameObject targetObject)
    {
        if (result.Outcome != DamageOutcome.Applied && result.Outcome != DamageOutcome.Killed)
            return;

        bool isKill = result.Outcome == DamageOutcome.Killed;
        AttackDefinitionSO attackDef = ResolveAttackDefinition(info.Instigator);

        float hitstop = attackDef != null ? attackDef.HitstopDuration : DefaultHitHitstop;
        float shake = attackDef != null ? attackDef.CameraShakeIntensity : 0f;

        if (shake <= 0f && targetObject != null && targetObject.CompareTag("Player"))
        {
            shake = 0.45f;
        }

        if (isKill)
        {
            hitstop *= KillHitstopMultiplier;
            shake *= KillShakeMultiplier;
        }

        if (shake > 0f)
        {
            CameraEventManager.TriggerCameraShake(shake);
        }

        if (hitstop > 0f)
        {
            int priority = isKill ? 1 : 0;
            TimeEffectController.PlayRequest(new HitstopRequest(hitstop, 0.04f, priority));
        }
    }

    private static AttackDefinitionSO ResolveAttackDefinition(GameObject instigator)
    {
        if (instigator == null)
            return null;

        AttackController playerAttack = instigator.GetComponentInParent<AttackController>();
        if (playerAttack != null && playerAttack.CurrentActiveDefinition != null)
            return playerAttack.CurrentActiveDefinition;

        return null;
    }
}
```

## `Assets/_Project/Scripts/Combat/CombatSystem.cs`

```csharp
using UnityEngine;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Player.Stats;

public class CombatSystem : MonoBehaviour
{
    public static CombatSystem Instance { get; private set; }

    CombatResolver resolver;
    int nextAttackId = 1;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        resolver = GetComponent<CombatResolver>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public int NextAttackId()
    {
        return nextAttackId++;
    }

    public DamageResult ApplyDamage(IDamageable target, DamageInfo info)
    {
        if (target == null)
            return DamageResult.Ignored;

        if (resolver != null)
            return resolver.Resolve(target, info);

        return target.TakeDamage(info);
    }

    public DamageResult ApplyDamage(Collider targetCollider, DamageInfo info)
    {
        if (targetCollider == null)
            return DamageResult.Ignored;

        IDamageable damageable = targetCollider.GetComponentInParent<IDamageable>();
        return ApplyDamage(damageable, info);
    }

    public DamageResult ApplyDamage(GameObject targetObject, DamageInfo info)
    {
        if (targetObject == null)
            return DamageResult.Ignored;

        IDamageable damageable = targetObject.GetComponentInParent<IDamageable>();
        return ApplyDamage(damageable, info);
    }
}

public class CombatResolver : MonoBehaviour
{
    private ParryResolver _parryResolver;

    private void Awake()
    {
        _parryResolver = GetComponent<ParryResolver>();
    }

    public DamageResult Resolve(IDamageable target, DamageInfo info)
    {
        if (target == null)
            return DamageResult.Ignored;

        MonoBehaviour targetBehaviour = target as MonoBehaviour;
        GameObject targetObject = targetBehaviour != null ? targetBehaviour.gameObject : null;

        if (_parryResolver != null && targetObject != null &&
            _parryResolver.TryResolve(targetObject, info, out IParryable parryable))
        {
            targetObject.GetComponent<ParryController>()?.OnParrySuccess(info.Instigator);
            targetObject.GetComponent<ArtifactController>()?.NotifyParrySuccess(info.Instigator);
            parryable?.OnParried(targetObject.transform);
            CombatFeedbackRouter.EmitParryFeedback(targetObject, info.Instigator);
            return DamageResult.Parried();
        }

        if (info.Instigator != null)
        {
            PlayerStatController attackerStats = info.Instigator.GetComponent<PlayerStatController>();
            if (attackerStats != null)
            {
                info.Amount = attackerStats.ComputeOutgoingDamage(info.Amount);
                info.Stagger *= attackerStats.FinalStaggerMultiplier;
            }
        }

        if (targetObject != null)
        {
            PlayerStatController defenderStats = targetObject.GetComponent<PlayerStatController>();
            if (defenderStats != null)
            {
                info.Amount = defenderStats.ComputeIncomingDamage(info.Amount);
            }
        }

        DamageResult result = target.TakeDamage(info);
        if (result.Outcome == DamageOutcome.Applied || result.Outcome == DamageOutcome.Killed)
        {
            if (targetObject != null && info.Stagger > 0f)
                targetObject.GetComponent<StaggerComponent>()?.Add(info.Stagger);

            CombatFeedbackRouter.EmitHitFeedback(info, result, targetObject);
        }

        return result;
    }
}
```

## `Assets/_Project/Scripts/Combat/DamageInfo.cs`

```csharp
using UnityEngine;

public struct DamageInfo
{
    public float Amount;
    public GameObject Instigator;
    public Transform HitPoint;
    public bool CanBeParried;
    public float Stagger;
    public int AttackId;

    public static DamageInfo Create(float amount, GameObject instigator, bool canBeParried = true)
    {
        return new DamageInfo
        {
            Amount = amount,
            Instigator = instigator,
            CanBeParried = canBeParried,
            AttackId = 0
        };
    }
}

```

## `Assets/_Project/Scripts/Combat/DamageResult.cs`

```csharp
public enum DamageOutcome
{
    Applied,
    Blocked,
    Parried,
    Ignored,
    Killed
}

public struct DamageResult
{
    public DamageOutcome Outcome;
    public float AppliedAmount;
    public float RemainingHealth;

    public static DamageResult Ignored => new DamageResult { Outcome = DamageOutcome.Ignored };
    public static DamageResult Blocked => new DamageResult { Outcome = DamageOutcome.Blocked };

    public static DamageResult Applied(float amount, float remaining)
    {
        return new DamageResult
        {
            Outcome = DamageOutcome.Applied,
            AppliedAmount = amount,
            RemainingHealth = remaining
        };
    }

    public static DamageResult Killed(float amount)
    {
        return new DamageResult
        {
            Outcome = DamageOutcome.Killed,
            AppliedAmount = amount,
            RemainingHealth = 0f
        };
    }

    public static DamageResult Parried()
    {
        return new DamageResult { Outcome = DamageOutcome.Parried };
    }
}

```

## `Assets/_Project/Scripts/Combat/Health.cs`

```csharp
using System;
using UnityEngine;
using TheLastSasak.Player.Stats;

public class Health : MonoBehaviour, IDamageable, IHealthStatReceiver, IPoolable
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public bool IsDead { get; private set; }
    public PoolLeaseId CurrentLeaseId { get; private set; }

    public event Action<float, float> OnHealthChanged;
    public event Action OnDied;

    private InvulnerabilityHandler _invulnerability;

    private void Awake()
    {
        _invulnerability = GetComponent<InvulnerabilityHandler>();
        if (currentHealth <= 0f)
            currentHealth = maxHealth;
    }

    public void Configure(float max)
    {
        maxHealth = Mathf.Max(1f, max);
        ResetHealth();
    }

    public void SyncInitialMaxHealth(float initialMax, bool fillCurrentToMax)
    {
        maxHealth = Mathf.Max(1f, initialMax);
        if (!IsDead)
        {
            currentHealth = fillCurrentToMax
                ? maxHealth
                : Mathf.Clamp(currentHealth, 1f, maxHealth);
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void ApplyMaxHealthChange(float previousMaxHealth, float newMaxHealth, MaxHealthRecalculationPolicy policy)
    {
        float clampedMax = Mathf.Max(1f, newMaxHealth);
        float effectivePrevMax = previousMaxHealth > 0f ? previousMaxHealth : maxHealth;
        maxHealth = clampedMax;

        if (!IsDead)
        {
            float resolved = HealthPolicyUtility.ResolveNewCurrentHealth(
                currentHealth,
                effectivePrevMax,
                maxHealth,
                policy);
            currentHealth = Mathf.Clamp(resolved, 1f, maxHealth);
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void SetMaxHealth(float newMax, bool healDifference = false)
    {
        float clampedMax = Mathf.Max(1f, newMax);
        float diff = clampedMax - maxHealth;
        maxHealth = clampedMax;

        if (!IsDead)
        {
            if (healDifference && diff > 0f)
                currentHealth = Mathf.Min(maxHealth, currentHealth + diff);
            else
                currentHealth = Mathf.Clamp(currentHealth, 1f, maxHealth);
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void ResetHealth()
    {
        IsDead = false;
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void OnRentFromPool(PoolLeaseId leaseId)
    {
        CurrentLeaseId = leaseId;
        ResetHealth();
    }

    public void OnReturnToPool()
    {
        CurrentLeaseId = default;
    }

    public DamageResult TakeDamage(DamageInfo damageInfo)
    {
        if (IsDead)
            return DamageResult.Ignored;

        if (_invulnerability != null && _invulnerability.IsInvulnerable)
            return DamageResult.Blocked;

        currentHealth = Mathf.Max(0f, currentHealth - damageInfo.Amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
        {
            IsDead = true;
            GameEvents.RaiseEntityDied(this);
            OnDied?.Invoke();
            return DamageResult.Killed(damageInfo.Amount);
        }

        return DamageResult.Applied(damageInfo.Amount, currentHealth);
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
}
```

## `Assets/_Project/Scripts/Combat/HitboxController.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

public class HitboxController : MonoBehaviour
{
    readonly Collider[] hits = new Collider[24];
    int lastAttackId = -1;
    readonly HashSet<int> hitIds = new HashSet<int>();

    public void BeginAttack(int attackId)
    {
        lastAttackId = attackId;
        hitIds.Clear();
    }

    public int Overlap(Vector3 origin, float radius, LayerMask mask, Collider[] buffer)
    {
        return Physics.OverlapSphereNonAlloc(origin, radius, buffer, mask, QueryTriggerInteraction.Collide);
    }

    public bool TryHit(Collider col, int attackId)
    {
        if (col == null)
            return false;

        if (attackId != lastAttackId)
        {
            lastAttackId = attackId;
            hitIds.Clear();
        }

        Health targetHealth = col.GetComponentInParent<Health>();
        int id = targetHealth != null
            ? targetHealth.GetInstanceID()
            : (col.attachedRigidbody != null ? col.attachedRigidbody.GetInstanceID() : col.gameObject.GetInstanceID());

        return hitIds.Add(id);
    }

    public Collider[] Buffer => hits;
}
```

## `Assets/_Project/Scripts/Combat/Interfaces/IDamageable.cs`

```csharp
public interface IDamageable
{
    DamageResult TakeDamage(DamageInfo damageInfo);
}

```

## `Assets/_Project/Scripts/Combat/Interfaces/IParryable.cs`

```csharp
using UnityEngine;

public interface IParryable
{
    void OnParried(Transform parrySource);
}

```

## `Assets/_Project/Scripts/Combat/ParryResolver.cs`

```csharp
using UnityEngine;

public class ParryResolver : MonoBehaviour
{
    public bool TryResolve(GameObject defender, DamageInfo info, out IParryable parryable)
    {
        parryable = null;
        if (defender == null || !info.CanBeParried)
            return false;

        ParryWindow window = defender.GetComponent<ParryWindow>();
        if (window == null || !window.IsActive)
            return false;

        if (info.Instigator != null)
        {
            info.Instigator.TryGetComponent(out parryable);
            if (parryable == null)
                parryable = info.Instigator.GetComponentInParent<IParryable>();
        }

        return true;
    }
}

```

## `Assets/_Project/Scripts/Combat/ParryWindow.cs`

```csharp
using UnityEngine;

public class ParryWindow : MonoBehaviour
{
    [SerializeField] float duration = 0.2f;

    public bool IsActive { get; private set; }
    float remaining;

    public float Duration
    {
        get => duration;
        set => duration = Mathf.Max(0.05f, value);
    }

    public void Open()
    {
        remaining = duration;
        IsActive = true;
        enabled = true;
    }

    public void Close()
    {
        remaining = 0f;
        IsActive = false;
    }

    void Update()
    {
        if (!IsActive)
            return;

        remaining -= Time.deltaTime;
        if (remaining <= 0f)
            Close();
    }
}

```

## `Assets/_Project/Scripts/Core/ArenaHazardZone.cs`

```csharp
using UnityEngine;

public class ArenaHazardZone : MonoBehaviour
{
    private GameObject _owner;
    private float _radius;
    private float _damagePerTick;
    private float _duration;
    private float _tickInterval;
    private LayerMask _playerLayerMask;
    private int _attackId;

    private float _elapsed;
    private float _tickTimer;
    private readonly Collider[] _hitBuffer = new Collider[4];

    public static ArenaHazardZone Create(
        Vector3 position,
        float radius,
        float damagePerTick,
        float duration,
        float tickInterval,
        GameObject owner,
        LayerMask playerMask,
        GameObject customPrefab = null)
    {
        GameObject root;
        if (customPrefab != null)
        {
            root = Instantiate(customPrefab, position, Quaternion.identity);
        }
        else
        {
            root = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            root.name = "RuntimeHazardZone";
            Collider col = root.GetComponent<Collider>();
            if (col != null) Destroy(col);

            root.transform.position = new Vector3(position.x, position.y + 0.02f, position.z);
            root.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);

            Renderer rend = root.GetComponent<Renderer>();
            if (rend != null)
            {
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                rend.GetPropertyBlock(block);
                Color hazardCol = new Color(0.65f, 0.15f, 0.9f, 0.55f);
                block.SetColor("_BaseColor", hazardCol);
                block.SetColor("_Color", hazardCol);
                rend.SetPropertyBlock(block);
            }
        }

        ArenaHazardZone zone = root.GetComponent<ArenaHazardZone>();
        if (zone == null)
            zone = root.AddComponent<ArenaHazardZone>();

        zone.Initialize(radius, damagePerTick, duration, tickInterval, owner, playerMask);
        return zone;
    }

    private void Initialize(float radius, float damage, float duration, float tickInterval, GameObject owner, LayerMask mask)
    {
        _radius = Mathf.Max(0.4f, radius);
        _damagePerTick = damage;
        _duration = Mathf.Max(0.2f, duration);
        _tickInterval = Mathf.Max(0.2f, tickInterval);
        _owner = owner;
        _playerLayerMask = mask;
        _tickTimer = 0.05f; // Tick awal segera setelah muncul
        _attackId = CombatSystem.Instance != null ? CombatSystem.Instance.NextAttackId() : 0;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _elapsed += dt;
        if (_elapsed >= _duration)
        {
            Destroy(gameObject);
            return;
        }

        _tickTimer -= dt;
        if (_tickTimer <= 0f)
        {
            _tickTimer = _tickInterval;
            ApplyZoneTick();
        }
    }

    private void ApplyZoneTick()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, _radius, _hitBuffer, _playerLayerMask);
        for (int i = 0; i < count; i++)
        {
            Collider col = _hitBuffer[i];
            if (col == null) continue;

            DamageInfo info = new DamageInfo
            {
                Amount = _damagePerTick,
                Instigator = _owner != null ? _owner : gameObject,
                HitPoint = transform,
                CanBeParried = false,
                Stagger = 8f,
                AttackId = _attackId
            };

            if (CombatSystem.Instance != null)
            {
                CombatSystem.Instance.ApplyDamage(col, info);
            }
            else
            {
                IDamageable dmg = col.GetComponentInParent<IDamageable>();
                dmg?.TakeDamage(info);
            }
        }
    }
}
```

## `Assets/_Project/Scripts/Core/EntityFactory.cs`

```csharp
// Jangan dipakai untuk membuat Player/Enemy/Projectile di runtime.
// Contoh lengkap sudah ada di scene CombatTest, ForestRun, Hub, dan MainMenu.
public static class EntityFactory
{
}

```

## `Assets/_Project/Scripts/Core/EventChannels/GameEvents.cs`

```csharp
using System;
using UnityEngine;

public static class GameEvents
{
    public static event Action<GameState> OnGameStateChanged;
    public static event Action OnPlayerDied;
    public static event Action<RoomController> OnRoomCleared;
    public static event Action<RoomController> OnRoomInstanceCleared;
    public static event Action<RoomController> OnRoomEntered;
    public static event Action<Health> OnEntityDied;
    public static event Action<int> OnCurrencyChanged;
    public static event Action<int, int> OnExperienceChanged;

    // Lifecycle Run Events (Phase 01 & 04)
    public static event Action<RunId, string> OnRunStarted;
    public static event Action<RunId, RunEndReason> OnRunEnded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticEventsOnLoad()
    {
        ClearAll();
    }

    public static void RaiseGameStateChanged(GameState state) => OnGameStateChanged?.Invoke(state);
    public static void RaisePlayerDied() => OnPlayerDied?.Invoke();
    public static void RaiseRoomCleared(RoomController room) => OnRoomCleared?.Invoke(room);
    public static void RaiseRoomInstanceCleared(RoomController room) => OnRoomInstanceCleared?.Invoke(room);
    public static void RaiseRoomEntered(RoomController room) => OnRoomEntered?.Invoke(room);
    public static void RaiseEntityDied(Health health) => OnEntityDied?.Invoke(health);
    public static void RaiseCurrencyChanged(int amount) => OnCurrencyChanged?.Invoke(amount);
    public static void RaiseExperienceChanged(int currentExp, int level) => OnExperienceChanged?.Invoke(currentExp, level);

    public static void RaiseRunStarted(RunId runId, string sceneName) => OnRunStarted?.Invoke(runId, sceneName);
    public static void RaiseRunEnded(RunId runId, RunEndReason reason) => OnRunEnded?.Invoke(runId, reason);

    public static void ClearAll()
    {
        OnGameStateChanged = null;
        OnPlayerDied = null;
        OnRoomCleared = null;
        OnRoomInstanceCleared = null;
        OnRoomEntered = null;
        OnEntityDied = null;
        OnCurrencyChanged = null;
        OnExperienceChanged = null;
        OnRunStarted = null;
        OnRunEnded = null;
    }
}
```

## `Assets/_Project/Scripts/Core/GameEventPayloads.cs`

```csharp
using System;

[Serializable]
public readonly struct RunId : IEquatable<RunId>
{
    public readonly int Value;

    public RunId(int value)
    {
        Value = value;
    }

    public bool IsValid => Value > 0;
    public bool Equals(RunId other) => Value == other.Value;
    public override bool Equals(object obj) => obj is RunId other && Equals(other);
    public override int GetHashCode() => Value;
    public override string ToString() => Value > 0 ? $"Run#{Value}" : "Run#None";

    public static bool operator ==(RunId left, RunId right) => left.Equals(right);
    public static bool operator !=(RunId left, RunId right) => !left.Equals(right);
}

[Serializable]
public readonly struct PoolLeaseId : IEquatable<PoolLeaseId>
{
    public readonly int Value;

    public PoolLeaseId(int value)
    {
        Value = value;
    }

    public bool IsValid => Value > 0;
    public bool Equals(PoolLeaseId other) => Value == other.Value;
    public override bool Equals(object obj) => obj is PoolLeaseId other && Equals(other);
    public override int GetHashCode() => Value;
    public override string ToString() => Value > 0 ? $"Lease#{Value}" : "Lease#None";

    public static bool operator ==(PoolLeaseId left, PoolLeaseId right) => left.Equals(right);
    public static bool operator !=(PoolLeaseId left, PoolLeaseId right) => !left.Equals(right);
}

public enum RunEndReason
{
    None = 0,
    PlayerDied = 1,
    Completed = 2,
    AbandonedToHub = 3,
    AbandonedToMenu = 4,
    Restarted = 5
}
```

## `Assets/_Project/Scripts/Core/GameManager.cs`

```csharp
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Scene Names")]
    public string MainMenuScene = "MainMenu";
    public string HubScene = "Hub";
    public string CombatScene = "CombatTest";
    public string ForestRunScene = "ForestRun";

    public GameState CurrentState { get; private set; } = GameState.MainMenu;
    public RunId CurrentRunId { get; private set; }
    public string ActiveRunSceneName { get; private set; }

    private int _runCounter;
    private string _pendingSceneTarget;
    private GameState _pendingStateAfterLoad;
    private bool _hasPendingTransition;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Scene activeScene = SceneManager.GetActiveScene();
        SyncInitialStateFromScene(activeScene.name);
    }

    private void OnEnable()
    {
        GameEvents.OnPlayerDied += HandlePlayerDied;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        GameEvents.OnPlayerDied -= HandlePlayerDied;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    public void SetState(GameState newState)
    {
        if (CurrentState == newState)
            return;

        CurrentState = newState;
        GameEvents.RaiseGameStateChanged(CurrentState);
    }

    public void StartGame()
    {
        BeginRunInScene(CombatScene);
    }

    public void StartForestRun()
    {
        BeginRunInScene(ForestRunScene);
    }

public void StartForest() => StartForestRun();

    public void BeginRunInScene(string runSceneName)
    {
        if (string.IsNullOrWhiteSpace(runSceneName))
            runSceneName = CombatScene;

        EndCurrentRunIfActive(RunEndReason.Restarted);

        ActiveRunSceneName = runSceneName;
        _runCounter++;
        CurrentRunId = new RunId(_runCounter);

        if (ExperienceSystem.Instance != null)
            ExperienceSystem.Instance.ResetRun();

        Time.timeScale = 1f;
        TransitionToScene(runSceneName, GameState.InRun);
    }

    public void RestartRun()
    {
        string targetRunScene = !string.IsNullOrWhiteSpace(ActiveRunSceneName)
            ? ActiveRunSceneName
            : SceneManager.GetActiveScene().name;

        if (targetRunScene == MainMenuScene || targetRunScene == HubScene)
            targetRunScene = CombatScene;

        BeginRunInScene(targetRunScene);
    }

    public void LoadHub()
    {
        EndCurrentRunIfActive(RunEndReason.AbandonedToHub);
        Time.timeScale = 1f;
        TransitionToScene(HubScene, GameState.Hub);
    }

    public void OpenHub() => LoadHub();

    public void ReturnToMainMenu()
    {
        EndCurrentRunIfActive(RunEndReason.AbandonedToMenu);
        Time.timeScale = 1f;
        TransitionToScene(MainMenuScene, GameState.MainMenu);
    }

    public void CompleteRunVictory()
    {
        if (CurrentState != GameState.InRun)
            return;

        EndCurrentRunIfActive(RunEndReason.Completed);
        SetState(GameState.Victory);
    }

    private void HandlePlayerDied()
    {
        if (CurrentState == GameState.GameOver)
            return;

        EndCurrentRunIfActive(RunEndReason.PlayerDied);
        SetState(GameState.GameOver);
    }

    private void EndCurrentRunIfActive(RunEndReason reason)
    {
        if (!CurrentRunId.IsValid)
            return;

        RunId endedRun = CurrentRunId;
        CurrentRunId = default;
        GameEvents.RaiseRunEnded(endedRun, reason);
    }

    private void TransitionToScene(string sceneName, GameState stateAfterLoad)
    {
        _pendingSceneTarget = sceneName;
        _pendingStateAfterLoad = stateAfterLoad;
        _hasPendingTransition = true;
        SceneManager.LoadScene(sceneName);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (_hasPendingTransition && scene.name == _pendingSceneTarget)
        {
            _hasPendingTransition = false;
            SetState(_pendingStateAfterLoad);

            if (_pendingStateAfterLoad == GameState.InRun && CurrentRunId.IsValid)
            {
                GameEvents.RaiseRunStarted(CurrentRunId, scene.name);
            }
            return;
        }

        // Mendukung pengujian langsung dari Editor (Play langsung di CombatTest / ForestRun / Hub)
        SyncInitialStateFromScene(scene.name);
    }

    private void SyncInitialStateFromScene(string sceneName)
    {
        if (sceneName == MainMenuScene)
        {
            SetState(GameState.MainMenu);
        }
        else if (sceneName == HubScene)
        {
            SetState(GameState.Hub);
        }
        else
        {
            ActiveRunSceneName = sceneName;
            if (!CurrentRunId.IsValid)
            {
                _runCounter++;
                CurrentRunId = new RunId(_runCounter);
            }
            SetState(GameState.InRun);
            GameEvents.RaiseRunStarted(CurrentRunId, sceneName);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
```

## `Assets/_Project/Scripts/Core/GameplayLayers.cs`

```csharp
using UnityEngine;

public static class GameplayLayers
{
    public static int Player => LayerMask.NameToLayer("Player");
    public static int Enemy => LayerMask.NameToLayer("Enemy");
    public static int Environment => LayerMask.NameToLayer("Environment");
    public static int PlayerHitbox => LayerMask.NameToLayer("PlayerHitbox");
    public static int EnemyHitbox => LayerMask.NameToLayer("EnemyHitbox");
    public static int Projectile => LayerMask.NameToLayer("Projectile");
    public static int Collectible => LayerMask.NameToLayer("Collectible");
    public static int Interactable => LayerMask.NameToLayer("Interactable");

    public static int EnemyMask => Mask(Enemy);
    public static int PlayerMask => Mask(Player);

    public static int Mask(int layer)
    {
        return layer >= 0 ? 1 << layer : 0;
    }

    public static void TrySet(GameObject go, int layer)
    {
        if (go != null && layer >= 0)
            go.layer = layer;
    }
}

```

## `Assets/_Project/Scripts/Core/GameState.cs`

```csharp
public enum GameState
{
    MainMenu,
    Loading,
    Hub,
    InRun,
    Paused,
    Victory,
    GameOver
}
```

## `Assets/_Project/Scripts/Core/SceneBootstrap.cs`

```csharp
// SceneBootstrap sengaja tidak membuat GameObject.
// Contoh lengkap sudah dipasang di scene MainMenu, CombatTest, ForestRun, dan Hub.
public static class SceneBootstrap
{
}

```

## `Assets/_Project/Scripts/Diagnostics/SystemDiagnosticsRunner.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheLastSasak.Player.Stats;
using TheLastSasak.Systems.Save;

namespace TheLastSasak.Diagnostics
{
    public class SystemDiagnosticsRunner : MonoBehaviour
    {
        [Header("Auto Run")]
        [SerializeField] private bool runSmokeCheckOnStart = true;

        [Header("Pool Stress Test Settings")]
        [SerializeField] private GameObject stressTestPrefab;
        [SerializeField] private int stressSpawnCount = 100;

        private void Start()
        {
            if (runSmokeCheckOnStart)
            {
                RunFullSmokeCheck();
            }
        }

        [ContextMenu("1. Run Full Smoke Check")]
        public void RunFullSmokeCheck()
        {
            List<string> warnings = new List<string>();
            List<string> errors = new List<string>();

            string activeScene = SceneManager.GetActiveScene().name;
            Debug.Log($"[TLS Diagnostics] Memulai Smoke Check pada scene: '{activeScene}'...");

            VerifySingletons(warnings, errors);
            VerifyPlayerAuthority(warnings, errors);
            VerifyEconomyAndSave(warnings, errors);
            VerifyFeedbackControllers(warnings, errors);

            if (errors.Count == 0 && warnings.Count == 0)
            {
                Debug.Log($"[TLS Diagnostics] PASS — Semua sistem inti pada '{activeScene}' bersih dan tersinkronisasi.");
            }
            else
            {
                for (int i = 0; i < warnings.Count; i++)
                    Debug.LogWarning($"[TLS Diagnostics][WARN] {warnings[i]}");

                for (int i = 0; i < errors.Count; i++)
                    Debug.LogError($"[TLS Diagnostics][ERROR] {errors[i]}");
            }
        }

        private void VerifySingletons(List<string> warnings, List<string> errors)
        {
            if (GameManager.Instance == null)
                warnings.Add("GameManager.Instance tidak ditemukan di scene ini (normal jika scene menu terisolasi).");

            if (ObjectPoolManager.Instance == null)
                warnings.Add("ObjectPoolManager.Instance tidak ditemukan di scene ini.");

            if (CombatSystem.Instance == null)
                warnings.Add("CombatSystem.Instance tidak ditemukan di scene ini.");
        }

        private void VerifyPlayerAuthority(List<string> warnings, List<string> errors)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                warnings.Add("Objek dengan tag 'Player' tidak ditemukan di scene aktif.");
                return;
            }

            Health health = player.GetComponent<Health>();
            PlayerStatController stats = player.GetComponent<PlayerStatController>();

            if (health == null)
                errors.Add("Player tidak memiliki komponen Health.");

            if (stats == null)
                errors.Add("Player tidak memiliki komponen PlayerStatController.");

            if (health != null && stats != null)
            {
                if (!Mathf.Approximately(health.MaxHealth, stats.FinalMaxHealth))
                {
                    errors.Add($"Desync MaxHealth terdeteksi! Health.MaxHealth={health.MaxHealth} vs PlayerStatController.FinalMaxHealth={stats.FinalMaxHealth}.");
                }
            }
        }

        private void VerifyEconomyAndSave(List<string> warnings, List<string> errors)
        {
            if (SaveSystem.Instance == null)
            {
                warnings.Add("SaveSystem.Instance tidak ditemukan di scene ini.");
            }

            if (CurrencyWallet.Instance == null)
            {
                warnings.Add("CurrencyWallet.Instance tidak ditemukan di scene ini.");
            }
            else if (CurrencyWallet.Instance.SoulsCoin < 0)
            {
                errors.Add($"CurrencyWallet.SoulsCoin bernilai negatif: {CurrencyWallet.Instance.SoulsCoin}.");
            }
        }

        private void VerifyFeedbackControllers(List<string> warnings, List<string> errors)
        {
            if (TimeEffectController.Instance == null)
            {
                warnings.Add("TimeEffectController.Instance tidak ditemukan; hitstop tidak akan aktif.");
            }
            else if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.InRun && Time.timeScale <= 0.01f)
            {
                errors.Add($"GameState sedang InRun tetapi Time.timeScale={Time.timeScale} (terjebak slow-mo/pause).");
            }
        }

        [ContextMenu("2. Run Pool Stress Test (Get & Release)")]
        public void RunPoolStressTest()
        {
            if (ObjectPoolManager.Instance == null)
            {
                Debug.LogError("[TLS Diagnostics] Gagal menjalankan Pool Stress Test: ObjectPoolManager.Instance null.");
                return;
            }

            if (stressTestPrefab == null)
            {
                Debug.LogWarning("[TLS Diagnostics] Isi field 'stressTestPrefab' terlebih dahulu di Inspector untuk menjalankan Pool Stress Test.");
                return;
            }

            int count = Mathf.Clamp(stressSpawnCount, 1, 500);
            List<GameObject> rented = new List<GameObject>(count);

            float startTime = Time.realtimeSinceStartup;

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = new Vector3((i % 10) * 1.5f, 0f, (i / 10) * 1.5f);
                GameObject obj = ObjectPoolManager.Instance.Get(stressTestPrefab, pos, Quaternion.identity);
                if (obj != null)
                {
                    rented.Add(obj);
                }
            }

            for (int i = 0; i < rented.Count; i++)
            {
                ObjectPoolManager.Instance.Release(rented[i]);
            }

            float elapsedMs = (Time.realtimeSinceStartup - startTime) * 1000f;
            Debug.Log($"[TLS Diagnostics] Pool Stress Test selesai: {rented.Count}/{count} objek di-rent & di-release dalam {elapsedMs:F2} ms.");
        }
    }
}
```
