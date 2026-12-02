using System;
using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.Core;
using TheLastSasak.Data;
using TheLastSasak.Progression;
using TheLastSasak.World.Interactables;
using TheLastSasak.World.Generation;
using UnityEngine;

namespace TheLastSasak.Systems.Progression
{
    /// <summary>
    /// Stamp acquisition source for audit / UI (Re-make §25.3 / §29.2).
    /// </summary>
    public enum StampAcquireSource : byte
    {
        None = 0,
        EliteReward = 1,
        TravelingAltar = 2,
        Vendor = 3,
        Chest = 4,
        DropTable = 5,
        DebugGrant = 6
    }

    /// <summary>
    /// Loot + Stamp equipment authority (Re-make §25.3 / §29 / §41.5 / T-94).
    /// Max equipped Stamp slots = <see cref="StampDefinitionSO.RemakeMaxEquippedSlots"/> (3).
    /// Acquisition: Elite rewards, Traveling Altar / Vendor (60 Dinar via <see cref="CurrencyWallet"/>), chests.
    /// Does not own Dinar balance — awards through <see cref="CurrencyWallet"/>. Does not own XP —
    /// awards through <see cref="ExperienceSystem"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LootEconomyManager : MonoBehaviour
    {
        public const int StampLootDomainSalt = unchecked((int)0x57A40001);
        public const int MaxStampSlots = StampDefinitionSO.RemakeMaxEquippedSlots;

        public static LootEconomyManager Instance { get; private set; }

        public static event Action<StampDefinitionSO, StampAcquireSource, int> OnStampAcquired;
        public static event Action<int, StampDefinitionSO> OnStampEquipped;
        public static event Action<int, StampDefinitionSO> OnStampUnequipped;
        public static event Action OnStampsChanged;
        public static event Action<DropTableSO, Vector3> OnDropTableResolved;

        [Header("Economy (T-22)")]
        [SerializeField] private DinarEconomyConfigSO economyConfig;

        [Header("Catalogs (T-18)")]
        [SerializeField] private StampDefinitionSO[] stampCatalog;

        [Header("Drop Tables (T-94)")]
        [SerializeField] private DropTableSO eliteLevel1DropTable;
        [SerializeField] private DropTableSO[] registeredDropTables = Array.Empty<DropTableSO>();

        [Header("Runtime Wiring")]
        [SerializeField] private VendorController[] vendors;
        [SerializeField] private bool autoBindVendorEvents = true;
        [SerializeField] private bool autoGrantEliteStampOnDeath = true;
        [SerializeField] private bool rejectDuplicateStampIds = true;

        [Header("Run Stamp Slots (§25.3 max 3)")]
        [SerializeField] private StampDefinitionSO[] equippedStamps = new StampDefinitionSO[MaxStampSlots];

        readonly List<(DropTableEntry entry, int qty)> _resolveScratch = new List<(DropTableEntry, int)>(8);
        int _lootSessionIndex;

        public DinarEconomyConfigSO EconomyConfig => economyConfig;
        public DropTableSO EliteLevel1DropTable => eliteLevel1DropTable;
        public IReadOnlyList<StampDefinitionSO> EquippedStamps => equippedStamps;
        public IReadOnlyList<StampDefinitionSO> StampCatalog => stampCatalog;
        public int EquippedStampCount
        {
            get
            {
                int count = 0;
                EnsureStampArray();
                for (int i = 0; i < equippedStamps.Length; i++)
                {
                    if (equippedStamps[i] != null)
                        count++;
                }
                return count;
            }
        }

        public int FreeStampSlotCount => MaxStampSlots - EquippedStampCount;
        public bool HasFreeStampSlot => FreeStampSlotCount > 0;
        public int VendorStampCost =>
            economyConfig != null
                ? economyConfig.VendorStampCost
                : DinarEconomyConfigSO.RemakeVendorStampCost;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            EnsureStampArray();
        }

        void OnEnable()
        {
            GameEvents.OnRunStarted += HandleRunStarted;
            if (autoBindVendorEvents)
                BindVendors(true);
        }

        void OnDisable()
        {
            GameEvents.OnRunStarted -= HandleRunStarted;
            BindVendors(false);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void HandleRunStarted(RunId runId, string sceneName)
        {
            ResetRun();
        }

        public void BindEconomyConfig(DinarEconomyConfigSO config) => economyConfig = config;

        public void BindStampCatalog(StampDefinitionSO[] catalog) => stampCatalog = catalog;

        public void BindEliteLevel1DropTable(DropTableSO table) => eliteLevel1DropTable = table;

        public void RegisterDropTable(DropTableSO table)
        {
            if (table == null)
                return;

            if (registeredDropTables == null || registeredDropTables.Length == 0)
            {
                registeredDropTables = new[] { table };
                return;
            }

            for (int i = 0; i < registeredDropTables.Length; i++)
            {
                if (registeredDropTables[i] == table)
                    return;
            }

            int len = registeredDropTables.Length;
            Array.Resize(ref registeredDropTables, len + 1);
            registeredDropTables[len] = table;
        }

        public void RegisterVendor(VendorController vendor)
        {
            if (vendor == null)
                return;

            vendors = AppendUnique(vendors, vendor);
            if (autoBindVendorEvents && isActiveAndEnabled)
                BindVendor(vendor, true);
        }

        public void ResetRun()
        {
            EnsureStampArray();
            for (int i = 0; i < equippedStamps.Length; i++)
                equippedStamps[i] = null;
            _lootSessionIndex = 0;
            OnStampsChanged?.Invoke();
        }

        public StampDefinitionSO GetStamp(int slotIndex)
        {
            EnsureStampArray();
            if (!StampDefinitionSO.IsValidSlotIndex(slotIndex))
                return null;
            return equippedStamps[slotIndex];
        }

        public bool OwnsStamp(StampDefinitionSO stamp)
        {
            return FindStampSlot(stamp) >= 0;
        }

        public bool OwnsStampId(string stampId)
        {
            if (string.IsNullOrWhiteSpace(stampId))
                return false;

            EnsureStampArray();
            for (int i = 0; i < equippedStamps.Length; i++)
            {
                StampDefinitionSO s = equippedStamps[i];
                if (s != null && string.Equals(s.StampId, stampId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        public int FindStampSlot(StampDefinitionSO stamp)
        {
            if (stamp == null)
                return -1;

            EnsureStampArray();
            for (int i = 0; i < equippedStamps.Length; i++)
            {
                if (equippedStamps[i] == stamp)
                    return i;
            }

            return -1;
        }

        public int FindFirstFreeStampSlot()
        {
            EnsureStampArray();
            for (int i = 0; i < equippedStamps.Length; i++)
            {
                if (equippedStamps[i] == null)
                    return i;
            }

            return -1;
        }

        /// <summary>
        /// Acquire and auto-equip into the first free slot. Fails when slots are full or duplicate.
        /// </summary>
        public bool TryAcquireStamp(StampDefinitionSO stamp, StampAcquireSource source)
        {
            if (stamp == null)
                return false;

            EnsureStampArray();

            if (rejectDuplicateStampIds && OwnsStamp(stamp))
                return false;

            int slot = FindFirstFreeStampSlot();
            if (slot < 0)
                return false;

            if (!TryEquipStamp(slot, stamp))
                return false;

            OnStampAcquired?.Invoke(stamp, source, slot);
            return true;
        }

        public bool TryEquipStamp(int slotIndex, StampDefinitionSO stamp)
        {
            EnsureStampArray();
            if (stamp == null || !StampDefinitionSO.IsValidSlotIndex(slotIndex))
                return false;

            if (rejectDuplicateStampIds)
            {
                int existing = FindStampSlot(stamp);
                if (existing >= 0 && existing != slotIndex)
                    return false;
            }

            StampDefinitionSO previous = equippedStamps[slotIndex];
            if (previous == stamp)
                return true;

            if (previous != null)
                OnStampUnequipped?.Invoke(slotIndex, previous);

            equippedStamps[slotIndex] = stamp;
            OnStampEquipped?.Invoke(slotIndex, stamp);
            OnStampsChanged?.Invoke();
            return true;
        }

        public bool TryUnequipStamp(int slotIndex)
        {
            EnsureStampArray();
            if (!StampDefinitionSO.IsValidSlotIndex(slotIndex))
                return false;

            StampDefinitionSO previous = equippedStamps[slotIndex];
            if (previous == null)
                return false;

            equippedStamps[slotIndex] = null;
            OnStampUnequipped?.Invoke(slotIndex, previous);
            OnStampsChanged?.Invoke();
            return true;
        }

        /// <summary>§25.3 Penghancur aggregate: product of (1 + bonus) across equipped Poise stamps.</summary>
        public float GetEquippedPoiseDamageMultiplier()
        {
            EnsureStampArray();
            float mult = 1f;
            for (int i = 0; i < equippedStamps.Length; i++)
            {
                StampDefinitionSO stamp = equippedStamps[i];
                if (stamp == null || stamp.EffectKind != StampEffectKind.PoiseDamageBonus)
                    continue;
                mult *= 1f + Mathf.Max(0f, stamp.PoiseDamageBonus);
            }

            return mult;
        }

        public float ApplyEquippedPoiseDamageBonus(float basePoiseDamage)
        {
            return basePoiseDamage * GetEquippedPoiseDamageMultiplier();
        }

        public bool HasPembelahEquipped(out StampDefinitionSO pembelah)
        {
            EnsureStampArray();
            for (int i = 0; i < equippedStamps.Length; i++)
            {
                StampDefinitionSO stamp = equippedStamps[i];
                if (stamp != null && stamp.IsPembelah)
                {
                    pembelah = stamp;
                    return true;
                }
            }

            pembelah = null;
            return false;
        }

        /// <summary>
        /// Traveling Altar / Vendor path (§25.3 / §29.2). Spends <see cref="VendorStampCost"/> Dinar
        /// then equips the stamp. Prefer this over firing purchase without equip.
        /// </summary>
        public bool TryPurchaseStampFromVendor(StampDefinitionSO stamp)
        {
            if (stamp == null)
                return false;

            if (!stamp.ObtainableFromTravelingAltar && !HasCatalogFlagOverride(stamp))
                return false;

            if (!HasFreeStampSlot)
                return false;

            if (rejectDuplicateStampIds && OwnsStamp(stamp))
                return false;

            CurrencyWallet wallet = CurrencyWallet.Instance;
            int cost = ResolveStampVendorCost(stamp);
            if (wallet == null || !wallet.CanAfford(cost) || !wallet.Spend(cost))
                return false;

            if (!TryAcquireStamp(stamp, StampAcquireSource.TravelingAltar))
            {
                // Refund if equip failed after spend (slot race / duplicate).
                wallet.AddGuaranteed(cost);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Called after <see cref="VendorController"/> already spent Dinar — equip only.
        /// </summary>
        public bool TryReceiveVendorPurchasedStamp(StampDefinitionSO stamp)
        {
            if (stamp == null)
                return false;

            if (!HasFreeStampSlot)
                return false;

            return TryAcquireStamp(stamp, StampAcquireSource.Vendor);
        }

        /// <summary>
        /// Elite death stamp reward (§25.3). Rolls <see cref="eliteLevel1DropTable"/> with loot sub-seed.
        /// Bosses are excluded (boss loot / XP handled elsewhere).
        /// <paramref name="health"/> may be null when the corpse is already despawned (WaveDirector).
        /// </summary>
        public bool TryProcessEliteDeathReward(Health health, EnemyDefinitionSO definition, Vector3 dropPosition)
        {
            if (!autoGrantEliteStampOnDeath)
                return false;

            if (health == null && definition == null)
                return false;

            if (!IsEliteEnemy(health, definition) || IsBossEnemy(health, definition))
                return false;

            if (!HasFreeStampSlot)
                return false;

            DropTableSO table = eliteLevel1DropTable;
            if (table == null)
                table = FindRegisteredEliteTableForLevel(1);

            if (table != null)
                return ResolveAndApplyDropTable(table, dropPosition, StampAcquireSource.EliteReward) > 0;

            // Fallback: first elite-obtainable stamp from catalog.
            StampDefinitionSO fallback = FindFallbackEliteStamp();
            if (fallback == null)
                return false;

            return TryAcquireStamp(fallback, StampAcquireSource.EliteReward);
        }

        public int ResolveAndApplyDropTable(DropTableSO table, Vector3 worldPosition, StampAcquireSource stampSource)
        {
            if (table == null)
                return 0;

            DeterministicRng rng = CreateLootRng();
            table.ResolveDrops(rng, _resolveScratch);

            int applied = 0;
            for (int i = 0; i < _resolveScratch.Count; i++)
            {
                DropTableEntry entry = _resolveScratch[i].entry;
                int qty = _resolveScratch[i].qty;
                if (entry == null || qty <= 0)
                    continue;

                if (ApplyDropEntry(entry, qty, worldPosition, stampSource))
                    applied++;
            }

            OnDropTableResolved?.Invoke(table, worldPosition);
            return applied;
        }

        public bool TryOpenChest(InteractableChest chest)
        {
            if (chest == null || chest.IsOpened)
                return false;

            DropTableSO table = chest.ResolvedDropTable;
            if (table == null && !string.IsNullOrWhiteSpace(chest.DropTableId))
                table = FindDropTableById(chest.DropTableId);

            if (table == null)
                return false;

            ResolveAndApplyDropTable(table, chest.transform.position, StampAcquireSource.Chest);
            return true;
        }

        public DropTableSO FindDropTableById(string tableId)
        {
            if (string.IsNullOrWhiteSpace(tableId))
                return null;

            if (eliteLevel1DropTable != null &&
                string.Equals(eliteLevel1DropTable.id, tableId, StringComparison.OrdinalIgnoreCase))
                return eliteLevel1DropTable;

            if (registeredDropTables == null)
                return null;

            for (int i = 0; i < registeredDropTables.Length; i++)
            {
                DropTableSO table = registeredDropTables[i];
                if (table != null && string.Equals(table.id, tableId, StringComparison.OrdinalIgnoreCase))
                    return table;
            }

            return null;
        }

        /// <summary>§29.3 helper — mirrors wallet / economy choice messaging.</summary>
        public bool CanAffordStampAndHeal()
        {
            CurrencyWallet wallet = CurrencyWallet.Instance;
            if (wallet == null)
                return false;

            if (economyConfig != null)
                return economyConfig.CanAffordStampAndHeal(wallet.Dinar);

            return wallet.CanAffordStampAndHeal();
        }

        bool ApplyDropEntry(DropTableEntry entry, int qty, Vector3 worldPosition, StampAcquireSource stampSource)
        {
            switch (entry.rewardKind)
            {
                case DropRewardKind.Stamp:
                {
                    StampDefinitionSO stamp = entry.stampDefinition ?? ResolveStampById(entry.itemId);
                    if (stamp == null)
                        return false;

                    if (stampSource == StampAcquireSource.EliteReward && !stamp.ObtainableFromEliteRewards)
                        return false;

                    StampAcquireSource resolvedSource = stampSource == StampAcquireSource.None
                        ? StampAcquireSource.DropTable
                        : stampSource;

                    bool any = false;
                    for (int i = 0; i < qty; i++)
                    {
                        if (!HasFreeStampSlot)
                            break;
                        if (TryAcquireStamp(stamp, resolvedSource))
                            any = true;
                    }

                    return any;
                }
                case DropRewardKind.Dinar:
                {
                    int amount = Mathf.Max(0, entry.dinarAmount) * Mathf.Max(1, qty);
                    if (amount <= 0)
                        amount = Mathf.Max(1, qty);
                    CurrencyWallet.Instance?.AddGuaranteed(amount);
                    return amount > 0;
                }
                case DropRewardKind.Experience:
                {
                    int xp = Mathf.Max(0, entry.experienceAmount) * Mathf.Max(1, qty);
                    if (xp <= 0)
                        xp = Mathf.Max(1, qty);
                    ExperienceSystem.Instance?.TrySpawnXpGem(worldPosition, xp);
                    return xp > 0;
                }
                default:
                    // Legacy itemId string drops — no inventory authority in T-94; ignore silently.
                    return false;
            }
        }

        DeterministicRng CreateLootRng()
        {
            int runSeed = 1;
            RunDirector director = RunDirector.Instance;
            if (director != null)
                runSeed = director.RunSeed;

            int seed = SeedHierarchy.HashCombine(
                SeedHierarchy.HashCombine(runSeed, StampLootDomainSalt),
                ++_lootSessionIndex);
            return new DeterministicRng(seed);
        }

        int ResolveStampVendorCost(StampDefinitionSO stamp)
        {
            if (economyConfig != null)
                return economyConfig.VendorStampCost;
            if (stamp != null && stamp.VendorDinarCost > 0)
                return stamp.VendorDinarCost;
            return DinarEconomyConfigSO.RemakeVendorStampCost;
        }

        StampDefinitionSO ResolveStampById(string stampId)
        {
            if (string.IsNullOrWhiteSpace(stampId) || stampCatalog == null)
                return null;

            for (int i = 0; i < stampCatalog.Length; i++)
            {
                StampDefinitionSO stamp = stampCatalog[i];
                if (stamp != null && string.Equals(stamp.StampId, stampId, StringComparison.OrdinalIgnoreCase))
                    return stamp;
            }

            return null;
        }

        StampDefinitionSO FindFallbackEliteStamp()
        {
            if (stampCatalog == null)
                return null;

            for (int i = 0; i < stampCatalog.Length; i++)
            {
                StampDefinitionSO stamp = stampCatalog[i];
                if (stamp != null && stamp.ObtainableFromEliteRewards && !OwnsStamp(stamp))
                    return stamp;
            }

            return null;
        }

        DropTableSO FindRegisteredEliteTableForLevel(int level)
        {
            if (registeredDropTables == null)
                return null;

            for (int i = 0; i < registeredDropTables.Length; i++)
            {
                DropTableSO table = registeredDropTables[i];
                if (table != null && table.IsEliteRewardTable && table.MatchesLevelBand(level))
                    return table;
            }

            return null;
        }

        static bool HasCatalogFlagOverride(StampDefinitionSO stamp) =>
            stamp != null && stamp.IsVerticalSliceBaseline;

        static bool IsEliteEnemy(Health health, EnemyDefinitionSO definition)
        {
            if (definition != null)
            {
                if (definition.RemakeRosterArchetype == EnemyRosterArchetype.EliteTank)
                    return true;
                if (definition.Tier == EnemyTier.Elite || definition.Tier == EnemyTier.Miniboss)
                    return true;
                if (definition.Archetype == EnemyArchetype.Elite)
                    return true;
                if (definition.IsEliteOrBoss && definition.Archetype != EnemyArchetype.Boss
                    && definition.RemakeRosterArchetype != EnemyRosterArchetype.Boss
                    && definition.Tier != EnemyTier.Boss)
                    return true;
            }

            EnemyBrain brain = health != null ? health.GetComponent<EnemyBrain>() : null;
            if (brain != null && brain.IsEliteOrBoss)
            {
                if (definition == null)
                    return brain.GetComponent<BossPhaseController>() == null;
                return !IsBossEnemy(health, definition);
            }

            return false;
        }

        static bool IsBossEnemy(Health health, EnemyDefinitionSO definition)
        {
            if (definition != null)
            {
                if (definition.Archetype == EnemyArchetype.Boss)
                    return true;
                if (definition.RemakeRosterArchetype == EnemyRosterArchetype.Boss)
                    return true;
                if (definition.IsEliteOrBoss && definition.Tier == EnemyTier.Boss)
                    return true;
            }

            return health != null && health.GetComponent<BossPhaseController>() != null;
        }

        void EnsureStampArray()
        {
            if (equippedStamps == null || equippedStamps.Length != MaxStampSlots)
            {
                StampDefinitionSO[] next = new StampDefinitionSO[MaxStampSlots];
                if (equippedStamps != null)
                {
                    int copy = Mathf.Min(equippedStamps.Length, MaxStampSlots);
                    for (int i = 0; i < copy; i++)
                        next[i] = equippedStamps[i];
                }

                equippedStamps = next;
            }
        }

        void BindVendors(bool bind)
        {
            if (vendors == null)
                return;

            for (int i = 0; i < vendors.Length; i++)
                BindVendor(vendors[i], bind);
        }

        void BindVendor(VendorController vendor, bool bind)
        {
            if (vendor == null)
                return;

            if (bind)
                vendor.OnStampPurchased.AddListener(HandleVendorStampPurchased);
            else
                vendor.OnStampPurchased.RemoveListener(HandleVendorStampPurchased);
        }

        void HandleVendorStampPurchased(StampDefinitionSO stamp)
        {
            TryReceiveVendorPurchasedStamp(stamp);
        }

        static VendorController[] AppendUnique(VendorController[] source, VendorController item)
        {
            if (source == null || source.Length == 0)
                return new[] { item };

            for (int i = 0; i < source.Length; i++)
            {
                if (source[i] == item)
                    return source;
            }

            int len = source.Length;
            Array.Resize(ref source, len + 1);
            source[len] = item;
            return source;
        }
    }
}
