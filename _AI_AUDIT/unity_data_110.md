# unity_data — Part 110


## `Docs/ivenstuff/todo6.md`

```markdown
Implementasi **Phase 6 — Loot & Reward Integration** menghubungkan perolehan item, *Souls*, dan *EXP* dari dunia permainan ke sistem masing-masing tanpa mencampurkan tanggung jawab `Inventory`, menjaga agar item tidak hilang saat *Inventory* penuh, dan mendukung siklus *object pooling* yang bersih.

### Struktur Target Phase 6

```text
Assets/_Project/Scripts/Items/Loot/
├── LootRewardContracts.cs
├── LootDefinitionSO.cs
├── LootPickup.cs
├── LootCollector.cs
├── LootDropController.cs
└── RewardCollector.cs

```

---

### 1. Kontrak Reward & Interaksi (`LootRewardContracts.cs`)

Menghubungkan sistem loot ke `CurrencyWallet`, `ExperienceSystem`, dan `PlayerInteract` milik proyek tanpa membuat ketergantungan sirkular.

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

---

### 2. Konfigurasi Data Loot (`LootDefinitionSO.cs`)

Mendefinisikan identitas loot, jenis reward (`Item`, `Currency`, atau `Experience`), jumlah, visual *pickup*, dan kondisi pengambilan (**Point 9.1** & **Point 6.2**).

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

---

### 3. World Pickup & Pooling Lifecycle (`LootPickup.cs`)

Menangani pengambilan objek loot di dunia permainan dengan empat jaminan utama (**Point 9.3** & **Test L01–L06**):

1. **Anti Double-Reward (`L05`):** Flag `_isCollected` mencegah transaksi ganda pada frame yang sama.
2. **Inventory Penuh Aman (`L02`):** Jika `Inventory` penuh, pickup tetap berada di dunia dan tidak hilang.
3. **Partial Stack Preservation:** Jika tumpukan hanya muat sebagian (misalnya 2 dari 5), `_remainingAmount` berkurang menjadi 3 dan objek tetap menunggu di dunia.
4. **Reset State Pooling (`L06`):** `ResetPickupState()` membersihkan sisa status lama setiap kali pickup dipakai ulang dari pool.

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

---

### 4. Player Loot Collector (`LootCollector.cs`)

Dipasang pada root `Player`. Memeriksa `RewardType` dan menyalurkan setiap hadiah ke sistem pemiliknya tanpa pernah memasukkan *Souls* atau *EXP* ke `Inventory`.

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

---

### 5. Loot Drop Controller & Object Pool (`LootDropController.cs`)

Mengelola *spawn* pickup dari tabel drop musuh, peti, atau *encounter*, serta mendaur ulang instance `LootPickup` melalui pool internal per prefab (**Point 9.2** & **Point 6.5**).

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

---

### 6. Enemy Death Reward Coordinator (`RewardCollector.cs`)

Dipasang pada musuh atau peti. Memisahkan distribusi *EXP* dan *Souls* langsung saat musuh mati dari *item drop* fisik di dunia, serta mencegah pemberian hadiah dua kali ketika event kematian terpicu ulang (**Point 6.4** & **Test L05**).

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

---

### 7. Panduan Wiring & Validasi Phase 6 (L01–L06)

1. **Adapter pada Sistem Lama:**
* Tambahkan `: ICurrencyReceiver` pada `CurrencyWallet` dan arahkan `AddCurrency(int amount)` ke metode penambahan *Souls* yang sudah ada.
* Tambahkan `: IExperienceReceiver` pada `ExperienceSystem` dan arahkan `AddExperience(int amount)` ke metode penambahan *EXP* yang sudah ada.


2. **Setup Prefab `Player` & Scene:**
* Tambahkan `LootCollector` pada root `Player` (pastikan tag GameObject `Player` adalah `"Player"` dan memiliki `Collider` untuk trigger).
* Buat GameObject `LootDropController` di scene `CombatTest.unity` dan pasang script `LootDropController`.


3. **Pembuatan Asset `LootDefinitionSO` di `Assets/_Project/ScriptableObjects/Loot/`:**
* `Loot_Klewang`: `RewardType = Item`, `ItemDefinition = Weapon_Klewang`, `Amount = 1`.
* `Loot_Souls_Small`: `RewardType = Currency`, `Amount = 50`.
* `Loot_Exp_Small`: `RewardType = Experience`, `Amount = 100`.


4. **Checklist Pengujian L01–L06:**
* **L01 & L02:** Penuhi 20 slot `Inventory` dengan item lain, lalu tabrak `Loot_Klewang` — pickup tetap di scene dan tidak hilang; kosongkan 1 slot lalu tabrak ulang — item masuk ke `Inventory` dan pickup nonaktif.
* **L03 & L04:** Ambil `Loot_Souls_Small` dan `Loot_Exp_Small` — *Souls* dan *EXP* bertambah, jumlah slot terpakai di `Inventory` tetap `0`.
* **L05 & L06:** Panggil `RewardCollector.DistributeRewards()` dua kali berturut-turut — hadiah hanya masuk sekali; ambil pickup hasil drop dua siklus berturut-turut — instance dari pool kembali bersih tanpa sisa `RemainingAmount` lama.
```

## `Docs/ivenstuff/todo7.md`

```markdown
Implementasi **Phase 7 — Persistence & Save/Load** memperluas penyimpanan JSON lokal (`tls_save.json`) menggunakan ID item permanen (`ItemId`), validasi resolusi aset melalui `ItemCatalogSO`, migrasi versi save (`SaveVersion`), dan urutan validasi 10 langkah saat *load* tanpa menyimpan referensi `ScriptableObject` maupun `FinalStats` secara langsung.

### Struktur Target Phase 7

```text
Assets/_Project/Scripts/Systems/Save/
├── InventorySaveData.cs
├── EquipmentSaveData.cs          (Mencakup EquipmentSaveData & ArtifactSaveData)
├── TLS_SaveData.cs               (Root schema tls_save.json & SaveVersion)
├── SaveVersionMigrator.cs        (Penanganan migrasi versi save lama — Test P06)
├── ItemPersistenceCoordinator.cs (Validasi 10 langkah, resolusi ItemCatalogSO & ownership check)
└── SaveSystem.cs                 (Read/Write JSON atomik & lifecycle coordinator)

```

---

### 1. Struktur Data Save (`Systems/Save/`)

#### `InventorySaveData.cs`

Menyimpan indeks slot (`SlotIndex`), `ItemId`, dan `Quantity` agar tata letak 20 slot grid pemain tetap konsisten setelah permainan dimuat ulang (**Test P01** & **P02**).

```csharp
using System;
using System.Collections.Generic;

namespace TheLastSasak.Systems.Save
{
    [Serializable]
    public struct InventorySlotSaveEntry
    {
        public int SlotIndex;
        public string ItemId;
        public int Quantity;

        public InventorySlotSaveEntry(int slotIndex, string itemId, int quantity)
        {
            SlotIndex = slotIndex;
            ItemId = itemId;
            Quantity = quantity;
        }
    }

    [Serializable]
    public class InventorySaveData
    {
        public int Capacity = 20;
        public List<InventorySlotSaveEntry> Items = new List<InventorySlotSaveEntry>();

        public void EnsureInitialized()
        {
            if (Capacity <= 0) Capacity = 20;
            Items ??= new List<InventorySlotSaveEntry>();
        }
    }
}

```

#### `EquipmentSaveData.cs`

Memisahkan data persistensi `EquipmentSaveData` (senjata & armor) dan `ArtifactSaveData` (slot artefak) dari state runtime `PlayerEquipmentState`.

```csharp
using System;
using System.Collections.Generic;

namespace TheLastSasak.Systems.Save
{
    [Serializable]
    public class ArtifactSaveData
    {
        public int MaxSlots = 2;
        public List<string> ArtifactIds = new List<string>();

        public void EnsureInitialized()
        {
            if (MaxSlots <= 0) MaxSlots = 2;
            ArtifactIds ??= new List<string>();
        }
    }

    [Serializable]
    public class EquipmentSaveData
    {
        public string WeaponSlot1Id = string.Empty;
        public string WeaponSlot2Id = string.Empty;
        public int ActiveWeaponSlot = 0; // 0 = None, 1 = Slot1, 2 = Slot2
        public string ArmorId = string.Empty;
        public ArtifactSaveData Artifacts = new ArtifactSaveData();

        public void EnsureInitialized()
        {
            WeaponSlot1Id ??= string.Empty;
            WeaponSlot2Id ??= string.Empty;
            ArmorId ??= string.Empty;
            Artifacts ??= new ArtifactSaveData();
            Artifacts.EnsureInitialized();
        }
    }
}

```

#### `TLS_SaveData.cs`

Struktur root `tls_save.json` yang memisahkan `CurrencyData` (*Souls* permanen), `PlayerProgressionData`, `InventorySaveData`, `EquipmentSaveData`, dan `SettingsData` (**Point 10.2**).

```csharp
using System;
using System.Collections.Generic;

namespace TheLastSasak.Systems.Save
{
    [Serializable]
    public class PlayerProgressionSaveData
    {
        public int PermanentLevel = 1;
        public List<string> PermanentUpgradeIds = new List<string>();

        public void EnsureInitialized()
        {
            if (PermanentLevel < 1) PermanentLevel = 1;
            PermanentUpgradeIds ??= new List<string>();
        }
    }

    [Serializable]
    public class CurrencySaveData
    {
        public int Souls = 0;
    }

    [Serializable]
    public class SettingsSaveData
    {
        public float MasterVolume = 1.0f;
        public float SfxVolume = 1.0f;
        public float MusicVolume = 1.0f;
    }

    [Serializable]
    public class TLS_SaveData
    {
        public const int LatestSaveVersion = 1;

        public int SaveVersion = LatestSaveVersion;
        public string LastSavedUtc = string.Empty;

        public PlayerProgressionSaveData PlayerProgressionData = new PlayerProgressionSaveData();
        public CurrencySaveData CurrencyData = new CurrencySaveData();
        public InventorySaveData InventorySaveData = new InventorySaveData();
        public EquipmentSaveData EquipmentSaveData = new EquipmentSaveData();
        public SettingsSaveData SettingsData = new SettingsSaveData();

        public void EnsureValidStructure()
        {
            PlayerProgressionData ??= new PlayerProgressionSaveData();
            PlayerProgressionData.EnsureInitialized();

            CurrencyData ??= new CurrencySaveData();
            if (CurrencyData.Souls < 0) CurrencyData.Souls = 0;

            InventorySaveData ??= new InventorySaveData();
            InventorySaveData.EnsureInitialized();

            EquipmentSaveData ??= new EquipmentSaveData();
            EquipmentSaveData.EnsureInitialized();

            SettingsData ??= new SettingsSaveData();
        }
    }
}

```

---

### 2. Migrasi Versi Save (`SaveVersionMigrator.cs`)

Menangani file save dari versi skema lama (misalnya `SaveVersion == 0` sebelum integrasi Item Domain v1.0) atau menolak versi masa depan yang tidak kompatibel (**Point 7.4** & **Test P06**).

```csharp
using UnityEngine;

namespace TheLastSasak.Systems.Save
{
    public static class SaveVersionMigrator
    {
        public static bool TryMigrateToLatest(TLS_SaveData data, out string migrationReport)
        {
            if (data == null)
            {
                migrationReport = "SaveData null.";
                return false;
            }

            data.EnsureValidStructure();

            if (data.SaveVersion > TLS_SaveData.LatestSaveVersion)
            {
                migrationReport = $"SaveVersion {data.SaveVersion} lebih baru dari versi aplikasi ({TLS_SaveData.LatestSaveVersion}).";
                Debug.LogError($"[SaveVersionMigrator] {migrationReport}");
                return false;
            }

            int originalVersion = data.SaveVersion;

            // Migrasi dari v0 (pre-Item Domain) ke v1
            if (data.SaveVersion < 1)
            {
                MigrateV0ToV1(data);
                data.SaveVersion = 1;
            }

            // Tambahkan langkah migrasi berikutnya di sini saat LatestSaveVersion naik:
            // if (data.SaveVersion == 1) { MigrateV1ToV2(data); data.SaveVersion = 2; }

            migrationReport = originalVersion == TLS_SaveData.LatestSaveVersion
                ? $"SaveVersion {data.SaveVersion} valid."
                : $"Migrasi SaveVersion {originalVersion} ke {data.SaveVersion} berhasil.";

            if (originalVersion != TLS_SaveData.LatestSaveVersion)
            {
                Debug.Log($"[SaveVersionMigrator] {migrationReport}");
            }

            return true;
        }

        private static void MigrateV0ToV1(TLS_SaveData data)
        {
            // Normalisasi seluruh ItemId lama ke format huruf kecil tanpa spasi
            for (int i = 0; i < data.InventorySaveData.Items.Count; i++)
            {
                InventorySlotSaveEntry entry = data.InventorySaveData.Items[i];
                if (!string.IsNullOrWhiteSpace(entry.ItemId))
                {
                    entry.ItemId = entry.ItemId.Trim().ToLowerInvariant();
                    data.InventorySaveData.Items[i] = entry;
                }
            }

            if (!string.IsNullOrWhiteSpace(data.EquipmentSaveData.WeaponSlot1Id))
            {
                data.EquipmentSaveData.WeaponSlot1Id = data.EquipmentSaveData.WeaponSlot1Id.Trim().ToLowerInvariant();
            }

            if (!string.IsNullOrWhiteSpace(data.EquipmentSaveData.WeaponSlot2Id))
            {
                data.EquipmentSaveData.WeaponSlot2Id = data.EquipmentSaveData.WeaponSlot2Id.Trim().ToLowerInvariant();
            }

            if (!string.IsNullOrWhiteSpace(data.EquipmentSaveData.ArmorId))
            {
                data.EquipmentSaveData.ArmorId = data.EquipmentSaveData.ArmorId.Trim().ToLowerInvariant();
            }
        }
    }
}

```

---

### 3. Penambahan Hook Restore pada Phase 2, 3 & 5

Agar pemulihan data dari save tidak terhalang oleh validasi *combat action state* maupun *starting items* default, tambahkan metode `Restore*` berikut ke masing-masing controller:

#### A. Tambahan pada `InventoryController.cs` (Phase 3)

```csharp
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

```

#### B. Tambahan pada `EquipmentController.cs` (Phase 2)

```csharp
// Tambahkan di dalam class EquipmentController:
public void RestoreEquipmentState(
    WeaponDefinitionSO slot1,
    WeaponDefinitionSO slot2,
    WeaponSlotType activeSlot,
    ArmorDefinitionSO armor)
{
    state.Clear();

    if (slot1 != null)
    {
        state.SetWeapon(WeaponSlotType.Slot1, slot1);
        OnWeaponEquipped?.Invoke(WeaponSlotType.Slot1, slot1);
    }

    if (slot2 != null && slot2 != slot1)
    {
        state.SetWeapon(WeaponSlotType.Slot2, slot2);
        OnWeaponEquipped?.Invoke(WeaponSlotType.Slot2, slot2);
    }

    if (armor != null)
    {
        state.SetArmor(armor);
        OnArmorEquipped?.Invoke(armor);
    }

    if (state.GetWeapon(activeSlot) != null)
    {
        state.SetActiveWeaponSlot(activeSlot);
    }
    else if (state.WeaponSlot1 != null)
    {
        state.SetActiveWeaponSlot(WeaponSlotType.Slot1);
    }
    else if (state.WeaponSlot2 != null)
    {
        state.SetActiveWeaponSlot(WeaponSlotType.Slot2);
    }
    else
    {
        state.SetActiveWeaponSlot(WeaponSlotType.None);
    }

    OnWeaponSwitched?.Invoke(state.ActiveWeaponSlot, state.GetActiveWeapon());
    OnEquipmentChanged?.Invoke();
}

```

#### C. Tambahan pada `ArtifactController.cs` (Phase 5)

```csharp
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

```

---

### 4. Item Persistence Coordinator (`ItemPersistenceCoordinator.cs`)

Menjalankan urutan **Point 10.3 (Langkah 3–10)**: memvalidasi struktur data, me-resolve `ItemId` via `ItemCatalogSO`, membuang ID tidak dikenal dengan aman (**Test P05**), memulihkan `Inventory`, memvalidasi kepemilikan sebelum memasang `Equipment` & `Artifacts`, dan memicu kalkulasi ulang `PlayerStatController`.

```csharp
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Catalog;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Items.Inventory;
using TheLastSasak.Player.Stats;

namespace TheLastSasak.Systems.Save
{
    public class ItemPersistenceCoordinator : MonoBehaviour
    {
        [Header("Catalog Reference (Required)")]
        [SerializeField] private ItemCatalogSO itemCatalog;

        [Header("Domain Controllers")]
        [SerializeField] private Inventory inventory;
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private ArtifactController artifactController;
        [SerializeField] private PlayerStatController playerStatController;

        [Header("Persistence Policy (Point 10.4)")]
        [Tooltip("Aktifkan jika koleksi Inventory & Equipment bertahan antar sesi/run.")]
        [SerializeField] private bool persistInventoryAndEquipment = true;

        public bool PersistInventoryAndEquipment
        {
            get => persistInventoryAndEquipment;
            set => persistInventoryAndEquipment = value;
        }

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<Inventory>();
            if (equipmentController == null) equipmentController = GetComponent<EquipmentController>();
            if (artifactController == null) artifactController = GetComponent<ArtifactController>();
            if (playerStatController == null) playerStatController = GetComponent<PlayerStatController>();
        }

        public void CaptureToSaveData(TLS_SaveData saveData)
        {
            if (saveData == null) return;
            saveData.EnsureValidStructure();

            if (!persistInventoryAndEquipment)
            {
                saveData.InventorySaveData.Items.Clear();
                saveData.EquipmentSaveData = new EquipmentSaveData();
                return;
            }

            CaptureInventory(saveData.InventorySaveData);
            CaptureEquipmentAndArtifacts(saveData.EquipmentSaveData);
        }

        public void ApplyFromSaveData(TLS_SaveData saveData)
        {
            if (saveData == null) return;
            saveData.EnsureValidStructure();

            if (itemCatalog == null)
            {
                Debug.LogError("[ItemPersistenceCoordinator] ItemCatalogSO belum dipasang! Pemulihan item dibatalkan.", this);
                return;
            }

            if (!persistInventoryAndEquipment)
            {
                return;
            }

            // Langkah 4, 5 & 6: Resolve ItemId via ItemCatalogSO & pulihkan Inventory
            RestoreInventory(saveData.InventorySaveData);

            // Langkah 7 & 8: Pulihkan Equipment & Artifacts dengan validasi kepemilikan Inventory
            RestoreEquipmentAndArtifacts(saveData.EquipmentSaveData);

            // Langkah 9: Hitung ulang FinalStats dari konfigurasi & modifier aktif (tidak pernah dari JSON)
            if (playerStatController != null)
            {
                playerStatController.RecalculateStats();
            }
        }

        private void CaptureInventory(InventorySaveData invSave)
        {
            invSave.Items.Clear();
            if (inventory == null) return;

            invSave.Capacity = inventory.Capacity;
            IReadOnlyList<InventorySlot> slots = inventory.GetSlots();

            for (int i = 0; i < slots.Count; i++)
            {
                InventorySlot slot = slots[i];
                if (slot != null && !slot.IsEmpty && slot.ItemDefinition != null)
                {
                    invSave.Items.Add(new InventorySlotSaveEntry(
                        slot.SlotIndex,
                        slot.ItemDefinition.ItemId,
                        slot.Quantity));
                }
            }
        }

        private void CaptureEquipmentAndArtifacts(EquipmentSaveData eqSave)
        {
            eqSave.WeaponSlot1Id = string.Empty;
            eqSave.WeaponSlot2Id = string.Empty;
            eqSave.ActiveWeaponSlot = 0;
            eqSave.ArmorId = string.Empty;
            eqSave.Artifacts.ArtifactIds.Clear();

            if (equipmentController != null)
            {
                PlayerEquipmentState state = equipmentController.State;
                eqSave.WeaponSlot1Id = state.WeaponSlot1 != null ? state.WeaponSlot1.ItemId : string.Empty;
                eqSave.WeaponSlot2Id = state.WeaponSlot2 != null ? state.WeaponSlot2.ItemId : string.Empty;
                eqSave.ActiveWeaponSlot = (int)state.ActiveWeaponSlot;
                eqSave.ArmorId = state.EquippedArmor != null ? state.EquippedArmor.ItemId : string.Empty;
            }

            if (artifactController != null)
            {
                eqSave.Artifacts.MaxSlots = artifactController.SlotCount;
                for (int i = 0; i < artifactController.SlotCount; i++)
                {
                    ArtifactDefinitionSO art = artifactController.GetArtifactInSlot(i);
                    eqSave.Artifacts.ArtifactIds.Add(art != null ? art.ItemId : string.Empty);
                }
            }
        }

        private void RestoreInventory(InventorySaveData invSave)
        {
            if (inventory == null) return;

            var resolvedEntries = new List<(int slotIndex, ItemDefinitionSO item, int quantity)>(invSave.Items.Count);

            for (int i = 0; i < invSave.Items.Count; i++)
            {
                InventorySlotSaveEntry entry = invSave.Items[i];
                if (string.IsNullOrWhiteSpace(entry.ItemId) || entry.Quantity <= 0)
                {
                    continue;
                }

                // Langkah 4 & 5: Validasi ID di ItemCatalogSO; laporkan & lewati jika tidak ditemukan (P05)
                if (!itemCatalog.TryGetItem(entry.ItemId, out ItemDefinitionSO definition))
                {
                    Debug.LogWarning($"[ItemPersistence] ItemId tidak ditemukan di catalog dan dilewati: '{entry.ItemId}'.", this);
                    continue;
                }

                int clampedQuantity = Mathf.Clamp(entry.Quantity, 1, definition.MaxStackSize);
                resolvedEntries.Add((entry.SlotIndex, definition, clampedQuantity));
            }

            inventory.Controller.RestoreFromSaveEntries(
                resolvedEntries,
                inventory.Controller.Model.AllowDuplicateEquipment);
        }

        private void RestoreEquipmentAndArtifacts(EquipmentSaveData eqSave)
        {
            if (equipmentController != null)
            {
                WeaponDefinitionSO slot1 = ResolveOwnedEquipment<WeaponDefinitionSO>(eqSave.WeaponSlot1Id, "WeaponSlot1");
                WeaponDefinitionSO slot2 = ResolveOwnedEquipment<WeaponDefinitionSO>(eqSave.WeaponSlot2Id, "WeaponSlot2");
                ArmorDefinitionSO armor = ResolveOwnedEquipment<ArmorDefinitionSO>(eqSave.ArmorId, "ArmorSlot");

                WeaponSlotType activeSlot = eqSave.ActiveWeaponSlot switch
                {
                    1 => WeaponSlotType.Slot1,
                    2 => WeaponSlotType.Slot2,
                    _ => WeaponSlotType.None
                };

                equipmentController.RestoreEquipmentState(slot1, slot2, activeSlot, armor);
            }

            if (artifactController != null && eqSave.Artifacts != null)
            {
                List<string> savedIds = eqSave.Artifacts.ArtifactIds;
                ArtifactDefinitionSO[] resolvedArtifacts = new ArtifactDefinitionSO[savedIds.Count];

                for (int i = 0; i < savedIds.Count; i++)
                {
                    resolvedArtifacts[i] = ResolveOwnedEquipment<ArtifactDefinitionSO>(savedIds[i], $"ArtifactSlot[{i}]");
                }

                artifactController.RestoreArtifactState(resolvedArtifacts);
            }
        }

        private T ResolveOwnedEquipment<T>(string itemId, string slotLabel) where T : EquipmentDefinitionSO
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return null;
            }

            if (!itemCatalog.TryGetItem<T>(itemId, out T definition))
            {
                Debug.LogWarning($"[ItemPersistence] Referensi {slotLabel} ('{itemId}') tidak valid atau tidak ada di catalog.", this);
                return null;
            }

            // Langkah 8: Validasi item yang terpasang benar-benar dimiliki di Inventory
            if (inventory != null && !inventory.HasItem(definition))
            {
                Debug.LogWarning($"[ItemPersistence] Item '{itemId}' pada {slotLabel} tidak dimiliki di Inventory; dilepas otomatis.", this);
                return null;
            }

            return definition;
        }
    }
}

```

---

### 5. SaveSystem Integration (`SaveSystem.cs`)

Mengelola pembacaan dan penulisan `tls_save.json` secara atomik (menulis ke file sementara `.tmp` terlebih dahulu agar file save tidak rusak jika aplikasi tertutup tiba-tiba) serta mengoordinasikan *currency*, *progression*, dan `ItemPersistenceCoordinator`.

```csharp
using System;
using System.IO;
using UnityEngine;

namespace TheLastSasak.Systems.Save
{
    public interface ISaveableSystem
    {
        void WriteToSave(TLS_SaveData data);
        void ReadFromSave(TLS_SaveData data);
    }

    public class SaveSystem : MonoBehaviour
    {
        [Header("File Settings")]
        [SerializeField] private string saveFileName = "tls_save.json";
        [SerializeField] private bool prettyPrintJson = true;
        [SerializeField] private bool autoLoadOnStart = false;

        [Header("Dependencies")]
        [SerializeField] private ItemPersistenceCoordinator itemPersistence;

        private readonly System.Collections.Generic.List<ISaveableSystem> _externalSaveables =
            new System.Collections.Generic.List<ISaveableSystem>();

        private TLS_SaveData _currentSaveData = new TLS_SaveData();

        public event Action<TLS_SaveData> OnGameSaved;
        public event Action<TLS_SaveData> OnGameLoaded;

        public string SaveFilePath => Path.Combine(Application.persistentDataPath, saveFileName);
        public TLS_SaveData CurrentSaveData => _currentSaveData;

        private void Awake()
        {
            if (itemPersistence == null)
            {
                itemPersistence = FindFirstObjectByType<ItemPersistenceCoordinator>();
            }
        }

        private void Start()
        {
            if (autoLoadOnStart && HasSaveFile())
            {
                LoadGame();
            }
        }

        public void RegisterSaveable(ISaveableSystem saveable)
        {
            if (saveable != null && !_externalSaveables.Contains(saveable))
            {
                _externalSaveables.Add(saveable);
            }
        }

        public void UnregisterSaveable(ISaveableSystem saveable)
        {
            if (saveable != null)
            {
                _externalSaveables.Remove(saveable);
            }
        }

        public bool HasSaveFile()
        {
            return File.Exists(SaveFilePath);
        }

        [ContextMenu("Save Game")]
        public bool SaveGame()
        {
            try
            {
                _currentSaveData ??= new TLS_SaveData();
                _currentSaveData.SaveVersion = TLS_SaveData.LatestSaveVersion;
                _currentSaveData.LastSavedUtc = DateTime.UtcNow.ToString("o");
                _currentSaveData.EnsureValidStructure();

                for (int i = 0; i < _externalSaveables.Count; i++)
                {
                    _externalSaveables[i]?.WriteToSave(_currentSaveData);
                }

                if (itemPersistence != null)
                {
                    itemPersistence.CaptureToSaveData(_currentSaveData);
                }

                string json = JsonUtility.ToJson(_currentSaveData, prettyPrintJson);
                WriteAtomicText(SaveFilePath, json);

                OnGameSaved?.Invoke(_currentSaveData);
                Debug.Log($"[SaveSystem] Berhasil menyimpan ke: {SaveFilePath}", this);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Gagal menyimpan game: {ex.Message}", this);
                return false;
            }
        }

        [ContextMenu("Load Game")]
        public bool LoadGame()
        {
            if (!HasSaveFile())
            {
                Debug.LogWarning($"[SaveSystem] File save tidak ditemukan di: {SaveFilePath}", this);
                return false;
            }

            try
            {
                // Langkah 1: Baca JSON
                string json = File.ReadAllText(SaveFilePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    Debug.LogError("[SaveSystem] File tls_save.json kosong.", this);
                    return false;
                }

                TLS_SaveData loadedData = JsonUtility.FromJson<TLS_SaveData>(json);
                if (loadedData == null)
                {
                    Debug.LogError("[SaveSystem] Gagal parse JSON tls_save.json.", this);
                    return false;
                }

                // Langkah 2 & 3: Periksa SaveVersion & validasi struktur data
                if (!SaveVersionMigrator.TryMigrateToLatest(loadedData, out _))
                {
                    return false;
                }

                _currentSaveData = loadedData;

                // Pulihkan sistem eksternal (CurrencyWallet, PlayerProgression, Settings)
                for (int i = 0; i < _externalSaveables.Count; i++)
                {
                    _externalSaveables[i]?.ReadFromSave(_currentSaveData);
                }

                // Langkah 4–10: Resolusi ItemCatalogSO, Inventory, Equipment, Artifacts & RecalculateStats
                if (itemPersistence != null)
                {
                    itemPersistence.ApplyFromSaveData(_currentSaveData);
                }

                OnGameLoaded?.Invoke(_currentSaveData);
                Debug.Log("[SaveSystem] Berhasil memuat tls_save.json.", this);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Gagal memuat game: {ex.Message}", this);
                return false;
            }
        }

        [ContextMenu("Delete Save File")]
        public void DeleteSaveFile()
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
                Debug.Log($"[SaveSystem] File save dihapus: {SaveFilePath}", this);
            }
        }

        private static void WriteAtomicText(string targetPath, string content)
        {
            string directory = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = targetPath + ".tmp";
            File.WriteAllText(tempPath, content);

            if (File.Exists(targetPath))
            {
                File.Delete(targetPath);
            }

            File.Move(tempPath, targetPath);
        }
    }
}

```

---

### 6. Panduan Wiring & Validasi Phase 7 (P01–P06)

1. **Setup di Scene (`CombatTest.unity` / `Hub.unity`):**
* Pasang `ItemPersistenceCoordinator` pada root `Player` dan hubungkan `ItemCatalog_Main` ke field `Item Catalog`.
* Pasang `SaveSystem` pada manager scene (atau `GameBootstrap`) dan referensikan `ItemPersistenceCoordinator`.
* Implementasikan `ISaveableSystem` pada `CurrencyWallet` (membaca/menulis `data.CurrencyData.Souls`) dan `PlayerProgression` (membaca/menulis `data.PlayerProgressionData`).


2. **Checklist Pengujian P01–P06:**
* **P01 & P02:** Isi beberapa slot `Inventory` (misalnya `weapon.klewang`, `weapon.pedang_cepat`, `armor.besi_ambat`, `artifact.batu_ambang`), jalankan **Context Menu - Save Game**, bersihkan inventory, lalu jalankan **Load Game** — seluruh item dan indeks slot pulih.
* **P03 & P04:** Pasang senjata pada Slot 1 dan Slot 2, aktifkan Slot 2, pasang armor dan artefak, simpan lalu muat ulang — `EquipmentVisualController`, `WeaponCombatAdapter`, dan `PlayerStatController.FinalStats` pulih identik.
* **P05:** Edit manual salah satu `ItemId` di `tls_save.json` menjadi `"weapon.tidak_ada"`, lalu muat ulang — log peringatan muncul tanpa *exception* dan item lain tetap pulih.
* **P06:** Ubah `"SaveVersion": 0` dan isi `"ItemId": " WEAPON.KLEWANG "` di `tls_save.json`, lalu muat ulang — `SaveVersionMigrator` menormalisasi ID ke huruf kecil dan memperbarui versi ke `1`.
```

## `Docs/ivenstuff/todo8.md`

```markdown
Implementasi **Phase 8 — Inventory & Equipment UI** memisahkan lapisan presentasi sepenuhnya dari penyimpanan data dan kalkulasi statistik. Seluruh komponen UI hanya mengirim perintah ke `EquipmentTransactionHandler`, `EquipmentController`, dan `ArtifactController`, lalu memperbarui tampilan saat menerima event perubahan state.

### Struktur Target Phase 8

```text
Assets/_Project/Scripts/UI/
├── Inventory/
│   ├── ItemCategoryFilter.cs
│   ├── InventorySlotUI.cs
│   ├── InventoryUI.cs
│   ├── ItemDetailUI.cs
│   └── InventoryFeedbackUI.cs
└── Equipment/
    ├── EquipmentSlotUI.cs
    ├── EquipmentUI.cs
    └── StatComparisonUI.cs

```

---

### 1. Category Filter & Feedback Toast (`UI/Inventory/`)

#### `ItemCategoryFilter.cs`

Mengatur filter tab kategori (`All | Weapon | Armor | Artifact`) sesuai **Point 11.1**.

```csharp
using System;
using UnityEngine;
using UnityEngine.UI;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.UI.Inventory
{
    public enum InventoryFilterMode
    {
        All = 0,
        Weapon = 1,
        Armor = 2,
        Artifact = 3
    }

    public class ItemCategoryFilter : MonoBehaviour
    {
        [Header("Filter Buttons")]
        [SerializeField] private Button allButton;
        [SerializeField] private Button weaponButton;
        [SerializeField] private Button armorButton;
        [SerializeField] private Button artifactButton;

        [Header("Visual Highlight")]
        [SerializeField] private Color activeTabColor = new Color(0.92f, 0.78f, 0.42f, 1f);
        [SerializeField] private Color inactiveTabColor = new Color(0.25f, 0.25f, 0.28f, 1f);

        private InventoryFilterMode _currentFilter = InventoryFilterMode.All;

        public event Action<InventoryFilterMode> OnFilterChanged;

        public InventoryFilterMode CurrentFilter => _currentFilter;

        private void Awake()
        {
            if (allButton != null) allButton.onClick.AddListener(() => SetFilter(InventoryFilterMode.All));
            if (weaponButton != null) weaponButton.onClick.AddListener(() => SetFilter(InventoryFilterMode.Weapon));
            if (armorButton != null) armorButton.onClick.AddListener(() => SetFilter(InventoryFilterMode.Armor));
            if (artifactButton != null) artifactButton.onClick.AddListener(() => SetFilter(InventoryFilterMode.Artifact));
        }

        private void Start()
        {
            RefreshTabVisuals();
        }

        private void OnDestroy()
        {
            if (allButton != null) allButton.onClick.RemoveAllListeners();
            if (weaponButton != null) weaponButton.onClick.RemoveAllListeners();
            if (armorButton != null) armorButton.onClick.RemoveAllListeners();
            if (artifactButton != null) artifactButton.onClick.RemoveAllListeners();
        }

        public void SetFilter(InventoryFilterMode newFilter)
        {
            if (_currentFilter == newFilter)
            {
                return;
            }

            _currentFilter = newFilter;
            RefreshTabVisuals();
            OnFilterChanged?.Invoke(_currentFilter);
        }

        public bool Matches(ItemDefinitionSO item)
        {
            if (item == null)
            {
                return _currentFilter == InventoryFilterMode.All;
            }

            return _currentFilter switch
            {
                InventoryFilterMode.All => true,
                InventoryFilterMode.Weapon => item.Category == ItemCategory.Weapon,
                InventoryFilterMode.Armor => item.Category == ItemCategory.Armor,
                InventoryFilterMode.Artifact => item.Category == ItemCategory.Artifact,
                _ => true
            };
        }

        private void RefreshTabVisuals()
        {
            UpdateButtonColor(allButton, _currentFilter == InventoryFilterMode.All);
            UpdateButtonColor(weaponButton, _currentFilter == InventoryFilterMode.Weapon);
            UpdateButtonColor(armorButton, _currentFilter == InventoryFilterMode.Armor);
            UpdateButtonColor(artifactButton, _currentFilter == InventoryFilterMode.Artifact);
        }

        private void UpdateButtonColor(Button button, bool isActive)
        {
            if (button != null && button.targetGraphic != null)
            {
                button.targetGraphic.color = isActive ? activeTabColor : inactiveTabColor;
            }
        }
    }
}

```

#### `InventoryFeedbackUI.cs`

Menampilkan notifikasi transaksi (berhasil dipasang, dilepas, ditolak karena *combat state*, atau *inventory* penuh).

```csharp
using System.Collections;
using TMPro;
using UnityEngine;

namespace TheLastSasak.UI.Inventory
{
    public class InventoryFeedbackUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text messageText;

        [Header("Colors & Timing")]
        [SerializeField] private Color infoColor = new Color(0.92f, 0.90f, 0.84f, 1f);
        [SerializeField] private Color warningColor = new Color(0.95f, 0.42f, 0.35f, 1f);
        [SerializeField] private float displayDuration = 2.0f;
        [SerializeField] private float fadeDuration = 0.35f;

        private Coroutine _activeRoutine;

        private void Awake()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
        }

        public void ShowInfo(string message)
        {
            ShowMessage(message, infoColor);
        }

        public void ShowWarning(string message)
        {
            ShowMessage(message, warningColor);
        }

        private void ShowMessage(string message, Color color)
        {
            if (messageText == null || canvasGroup == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
            }

            messageText.text = message;
            messageText.color = color;
            _activeRoutine = StartCoroutine(AnimateToast());
        }

        private IEnumerator AnimateToast()
        {
            canvasGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(displayDuration);

            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                yield return null;
            }

            canvasGroup.alpha = 0f;
            _activeRoutine = null;
        }
    }
}

```

---

### 2. Inventory Slot & Grid Controller (`UI/Inventory/`)

#### `InventorySlotUI.cs`

Komponen tiap kotak pada grid 20 slot: menampilkan icon, jumlah tumpukan, indikator *Equipped*, dan sorotan seleksi.

```csharp
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Inventory;

namespace TheLastSasak.UI.Inventory
{
    public class InventorySlotUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Button slotButton;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text quantityText;
        [SerializeField] private GameObject equippedBadge;
        [SerializeField] private GameObject selectionHighlight;

        private InventorySlot _boundSlot;
        private Action<InventorySlotUI> _onClicked;

        public InventorySlot BoundSlot => _boundSlot;
        public ItemDefinitionSO ItemDefinition => _boundSlot != null && !_boundSlot.IsEmpty ? _boundSlot.ItemDefinition : null;

        private void Awake()
        {
            if (slotButton != null)
            {
                slotButton.onClick.AddListener(HandleClick);
            }
        }

        private void OnDestroy()
        {
            if (slotButton != null)
            {
                slotButton.onClick.RemoveListener(HandleClick);
            }
        }

        public void Bind(InventorySlot slot, bool isEquipped, bool isSelected, Action<InventorySlotUI> onClicked)
        {
            _boundSlot = slot;
            _onClicked = onClicked;

            bool hasItem = slot != null && !slot.IsEmpty && slot.ItemDefinition != null;

            if (iconImage != null)
            {
                iconImage.enabled = hasItem && slot.ItemDefinition.Icon != null;
                iconImage.sprite = hasItem ? slot.ItemDefinition.Icon : null;
            }

            if (quantityText != null)
            {
                bool showQuantity = hasItem && slot.Quantity > 1;
                quantityText.gameObject.SetActive(showQuantity);
                if (showQuantity)
                {
                    quantityText.text = slot.Quantity.ToString();
                }
            }

            if (equippedBadge != null)
            {
                equippedBadge.SetActive(hasItem && isEquipped);
            }

            SetSelected(hasItem && isSelected);
        }

        public void SetSelected(bool selected)
        {
            if (selectionHighlight != null)
            {
                selectionHighlight.SetActive(selected);
            }
        }

        private void HandleClick()
        {
            _onClicked?.Invoke(this);
        }
    }
}

```

#### `InventoryUI.cs`

Membangun grid 20 slot dari `Inventory.GetSlots()`, mendengarkan perubahan `Inventory`, `EquipmentController`, dan `ArtifactController`, serta meneruskan item terpilih ke `ItemDetailUI` dan `StatComparisonUI`.

```csharp
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Items.Inventory;
using TheLastSasak.UI.Equipment;
using PlayerInventory = TheLastSasak.Items.Inventory.Inventory;

namespace TheLastSasak.UI.Inventory
{
    public class InventoryUI : MonoBehaviour
    {
        [Header("Domain Dependencies")]
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private ArtifactController artifactController;

        [Header("UI Sub-Views")]
        [SerializeField] private Transform slotGridContainer;
        [SerializeField] private InventorySlotUI slotPrefab;
        [SerializeField] private ItemCategoryFilter categoryFilter;
        [SerializeField] private ItemDetailUI itemDetailUI;
        [SerializeField] private StatComparisonUI statComparisonUI;
        [SerializeField] private TMP_Text capacityCounterText;

        private readonly List<InventorySlotUI> _spawnedSlots = new List<InventorySlotUI>();
        private ItemDefinitionSO _selectedItem;

        public ItemDefinitionSO SelectedItem => _selectedItem;

        private void Awake()
        {
            if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
            if (equipmentController == null) equipmentController = FindFirstObjectByType<EquipmentController>();
            if (artifactController == null) artifactController = FindFirstObjectByType<ArtifactController>();
        }

        private void OnEnable()
        {
            if (inventory != null) inventory.OnInventoryChanged += RefreshGrid;
            if (equipmentController != null) equipmentController.OnEquipmentChanged += RefreshGrid;
            if (artifactController != null) artifactController.OnArtifactsChanged += RefreshGrid;
            if (categoryFilter != null) categoryFilter.OnFilterChanged += HandleFilterChanged;

            RefreshGrid();
        }

        private void OnDisable()
        {
            if (inventory != null) inventory.OnInventoryChanged -= RefreshGrid;
            if (equipmentController != null) equipmentController.OnEquipmentChanged -= RefreshGrid;
            if (artifactController != null) artifactController.OnArtifactsChanged -= RefreshGrid;
            if (categoryFilter != null) categoryFilter.OnFilterChanged -= HandleFilterChanged;
        }

        private void HandleFilterChanged(InventoryFilterMode _)
        {
            RefreshGrid();
        }

        public void SelectItem(ItemDefinitionSO item)
        {
            _selectedItem = item;
            UpdateSelectionHighlights();

            if (itemDetailUI != null)
            {
                itemDetailUI.ShowItem(item);
            }

            if (statComparisonUI != null)
            {
                statComparisonUI.ShowComparison(item as EquipmentDefinitionSO);
            }
        }

        public void RefreshGrid()
        {
            if (inventory == null || slotGridContainer == null || slotPrefab == null)
            {
                return;
            }

            IReadOnlyList<InventorySlot> allSlots = inventory.GetSlots();
            InventoryFilterMode filterMode = categoryFilter != null
                ? categoryFilter.CurrentFilter
                : InventoryFilterMode.All;

            // Kumpulkan slot yang ditampilkan berdasarkan filter
            List<InventorySlot> visibleSlots = new List<InventorySlot>(allSlots.Count);
            int usedCount = 0;

            for (int i = 0; i < allSlots.Count; i++)
            {
                InventorySlot slot = allSlots[i];
                if (!slot.IsEmpty)
                {
                    usedCount++;
                }

                if (filterMode == InventoryFilterMode.All)
                {
                    visibleSlots.Add(slot);
                }
                else if (!slot.IsEmpty && categoryFilter != null && categoryFilter.Matches(slot.ItemDefinition))
                {
                    visibleSlots.Add(slot);
                }
            }

            EnsureSlotPoolSize(visibleSlots.Count);

            // Reset seleksi jika item terpilih tidak lagi ada di inventory
            if (_selectedItem != null && !inventory.HasItem(_selectedItem))
            {
                _selectedItem = null;
            }

            for (int i = 0; i < _spawnedSlots.Count; i++)
            {
                InventorySlotUI slotUI = _spawnedSlots[i];
                if (i < visibleSlots.Count)
                {
                    slotUI.gameObject.SetActive(true);
                    InventorySlot data = visibleSlots[i];
                    bool equipped = !data.IsEmpty && IsItemCurrentlyEquipped(data.ItemDefinition);
                    bool selected = !data.IsEmpty && data.ItemDefinition == _selectedItem;
                    slotUI.Bind(data, equipped, selected, HandleSlotClicked);
                }
                else
                {
                    slotUI.gameObject.SetActive(false);
                }
            }

            if (capacityCounterText != null)
            {
                capacityCounterText.text = $"{usedCount} / {inventory.Capacity}";
            }

            if (itemDetailUI != null)
            {
                itemDetailUI.ShowItem(_selectedItem);
            }

            if (statComparisonUI != null)
            {
                statComparisonUI.ShowComparison(_selectedItem as EquipmentDefinitionSO);
            }
        }

        private void EnsureSlotPoolSize(int requiredCount)
        {
            while (_spawnedSlots.Count < requiredCount)
            {
                InventorySlotUI instance = Instantiate(slotPrefab, slotGridContainer);
                _spawnedSlots.Add(instance);
            }
        }

        private void HandleSlotClicked(InventorySlotUI clickedSlot)
        {
            if (clickedSlot == null || clickedSlot.ItemDefinition == null)
            {
                SelectItem(null);
                return;
            }

            SelectItem(clickedSlot.ItemDefinition);
        }

        private void UpdateSelectionHighlights()
        {
            for (int i = 0; i < _spawnedSlots.Count; i++)
            {
                InventorySlotUI slotUI = _spawnedSlots[i];
                if (slotUI.gameObject.activeSelf)
                {
                    slotUI.SetSelected(slotUI.ItemDefinition != null && slotUI.ItemDefinition == _selectedItem);
                }
            }
        }

        private bool IsItemCurrentlyEquipped(ItemDefinitionSO item)
        {
            if (item == null) return false;

            if (equipmentController != null)
            {
                if (item is WeaponDefinitionSO weapon && equipmentController.State.IsWeaponEquipped(weapon))
                {
                    return true;
                }

                if (item is ArmorDefinitionSO armor && equipmentController.EquippedArmor == armor)
                {
                    return true;
                }
            }

            if (artifactController != null && item is ArtifactDefinitionSO artifact)
            {
                return artifactController.IsArtifactEquipped(artifact);
            }

            return false;
        }
    }
}

```

---

### 3. Item Detail & Contextual Actions (`UI/Inventory/ItemDetailUI.cs`)

Menampilkan informasi lengkap item yang dipilih beserta tombol aksi kontekstual sesuai kategori (**Point 11.2**):

* **Weapon:** `[Equip Slot 1]`, `[Equip Slot 2]`, dan `[Unequip]` apabila sedang terpasang.
* **Armor:** `[Equip]` atau `[Unequip]`.
* **Artifact:** `[Equip Slot 1]`, `[Equip Slot 2]`, atau `[Unequip]`.

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;

namespace TheLastSasak.UI.Inventory
{
    public class ItemDetailUI : MonoBehaviour
    {
        [Header("Domain Dependencies")]
        [SerializeField] private EquipmentTransactionHandler transactionHandler;
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private ArtifactController artifactController;
        [SerializeField] private InventoryFeedbackUI feedbackUI;

        [Header("Detail Views")]
        [SerializeField] private GameObject contentRoot;
        [SerializeField] private Image itemIconImage;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private TMP_Text categoryText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text equippedStatusText;

        [Header("Action Buttons")]
        [SerializeField] private Button primaryEquipButton;
        [SerializeField] private TMP_Text primaryEquipLabel;
        [SerializeField] private Button secondaryEquipButton;
        [SerializeField] private TMP_Text secondaryEquipLabel;
        [SerializeField] private Button unequipButton;

        private ItemDefinitionSO _currentItem;

        private void Awake()
        {
            if (transactionHandler == null) transactionHandler = FindFirstObjectByType<EquipmentTransactionHandler>();
            if (equipmentController == null) equipmentController = FindFirstObjectByType<EquipmentController>();
            if (artifactController == null) artifactController = FindFirstObjectByType<ArtifactController>();

            if (primaryEquipButton != null) primaryEquipButton.onClick.AddListener(HandlePrimaryEquipClick);
            if (secondaryEquipButton != null) secondaryEquipButton.onClick.AddListener(HandleSecondaryEquipClick);
            if (unequipButton != null) unequipButton.onClick.AddListener(HandleUnequipClick);
        }

        private void OnDestroy()
        {
            if (primaryEquipButton != null) primaryEquipButton.onClick.RemoveAllListeners();
            if (secondaryEquipButton != null) secondaryEquipButton.onClick.RemoveAllListeners();
            if (unequipButton != null) unequipButton.onClick.RemoveAllListeners();
        }

        public void ShowItem(ItemDefinitionSO item)
        {
            _currentItem = item;

            if (item == null)
            {
                if (contentRoot != null) contentRoot.SetActive(false);
                return;
            }

            if (contentRoot != null) contentRoot.SetActive(true);

            if (itemIconImage != null)
            {
                Sprite displaySprite = item is ArtifactDefinitionSO art ? art.ArtifactVisual : item.Icon;
                itemIconImage.enabled = displaySprite != null;
                itemIconImage.sprite = displaySprite;
            }

            if (itemNameText != null)
            {
                itemNameText.text = item.DisplayName;
            }

            if (categoryText != null)
            {
                categoryText.text = item.Category.ToString().ToUpperInvariant();
            }

            if (descriptionText != null)
            {
                descriptionText.text = item is ArtifactDefinitionSO artifact
                    ? artifact.PassiveDescription
                    : item.Description;
            }

            ConfigureActionButtons(item);
        }

        private void ConfigureActionButtons(ItemDefinitionSO item)
        {
            SetButtonVisible(primaryEquipButton, false);
            SetButtonVisible(secondaryEquipButton, false);
            SetButtonVisible(unequipButton, false);

            if (equippedStatusText != null)
            {
                equippedStatusText.text = string.Empty;
            }

            if (item is WeaponDefinitionSO weapon && equipmentController != null)
            {
                WeaponSlotType equippedSlot = equipmentController.State.FindSlotOfWeapon(weapon);
                bool isEquipped = equippedSlot != WeaponSlotType.None;

                if (equippedStatusText != null)
                {
                    equippedStatusText.text = isEquipped ? $"Terpasang di Weapon {equippedSlot}" : string.Empty;
                }

                if (equippedSlot != WeaponSlotType.Slot1)
                {
                    SetButtonVisible(primaryEquipButton, true);
                    if (primaryEquipLabel != null) primaryEquipLabel.text = "Equip Slot 1";
                }

                if (equippedSlot != WeaponSlotType.Slot2)
                {
                    SetButtonVisible(secondaryEquipButton, true);
                    if (secondaryEquipLabel != null) secondaryEquipLabel.text = "Equip Slot 2";
                }

                SetButtonVisible(unequipButton, isEquipped);
            }
            else if (item is ArmorDefinitionSO armor && equipmentController != null)
            {
                bool isEquipped = equipmentController.EquippedArmor == armor;

                if (equippedStatusText != null)
                {
                    equippedStatusText.text = isEquipped ? "Terpasang di Armor Slot" : string.Empty;
                }

                SetButtonVisible(primaryEquipButton, !isEquipped);
                if (primaryEquipLabel != null) primaryEquipLabel.text = "Equip Armor";
                SetButtonVisible(unequipButton, isEquipped);
            }
            else if (item is ArtifactDefinitionSO artifact && artifactController != null)
            {
                int slotIndex = artifactController.FindSlotOfArtifact(artifact);
                bool isEquipped = slotIndex != -1;

                if (equippedStatusText != null)
                {
                    equippedStatusText.text = isEquipped ? $"Terpasang di Artifact Slot {slotIndex + 1}" : string.Empty;
                }

                if (slotIndex != 0)
                {
                    SetButtonVisible(primaryEquipButton, true);
                    if (primaryEquipLabel != null) primaryEquipLabel.text = "Equip Slot 1";
                }

                if (slotIndex != 1 && artifactController.SlotCount >= 2)
                {
                    SetButtonVisible(secondaryEquipButton, true);
                    if (secondaryEquipLabel != null) secondaryEquipLabel.text = "Equip Slot 2";
                }

                SetButtonVisible(unequipButton, isEquipped);
            }
        }

        private void HandlePrimaryEquipClick()
        {
            if (_currentItem == null) return;

            bool success = false;
            if (_currentItem is WeaponDefinitionSO && transactionHandler != null)
            {
                success = transactionHandler.TryEquipFromInventory(_currentItem, WeaponSlotType.Slot1);
            }
            else if (_currentItem is ArmorDefinitionSO && transactionHandler != null)
            {
                success = transactionHandler.TryEquipFromInventory(_currentItem);
            }
            else if (_currentItem is ArtifactDefinitionSO artifact && artifactController != null)
            {
                success = artifactController.TryEquipArtifact(0, artifact);
            }

            NotifyTransactionResult(success, $"{_currentItem.DisplayName} terpasang.", "Gagal memasang perlengkapan.");
        }

        private void HandleSecondaryEquipClick()
        {
            if (_currentItem == null) return;

            bool success = false;
            if (_currentItem is WeaponDefinitionSO && transactionHandler != null)
            {
                success = transactionHandler.TryEquipFromInventory(_currentItem, WeaponSlotType.Slot2);
            }
            else if (_currentItem is ArtifactDefinitionSO artifact && artifactController != null)
            {
                success = artifactController.TryEquipArtifact(1, artifact);
            }

            NotifyTransactionResult(success, $"{_currentItem.DisplayName} terpasang ke Slot 2.", "Gagal memasang perlengkapan.");
        }

        private void HandleUnequipClick()
        {
            if (_currentItem == null) return;

            bool success = false;
            if (_currentItem is WeaponDefinitionSO weapon && equipmentController != null)
            {
                WeaponSlotType slot = equipmentController.State.FindSlotOfWeapon(weapon);
                if (slot != WeaponSlotType.None)
                {
                    success = equipmentController.TryUnequipWeapon(slot);
                }
            }
            else if (_currentItem is ArmorDefinitionSO && equipmentController != null)
            {
                success = equipmentController.TryUnequipArmor();
            }
            else if (_currentItem is ArtifactDefinitionSO artifact && artifactController != null)
            {
                int slotIndex = artifactController.FindSlotOfArtifact(artifact);
                if (slotIndex != -1)
                {
                    success = artifactController.TryUnequipArtifact(slotIndex);
                }
            }

            NotifyTransactionResult(success, $"{_currentItem.DisplayName} dilepas.", "Tidak dapat melepas perlengkapan sekarang.");
        }

        private void NotifyTransactionResult(bool success, string successMsg, string failMsg)
        {
            if (feedbackUI == null) return;

            if (success)
            {
                feedbackUI.ShowInfo(successMsg);
            }
            else
            {
                feedbackUI.ShowWarning(failMsg);
            }
        }

        private static void SetButtonVisible(Button button, bool visible)
        {
            if (button != null)
            {
                button.gameObject.SetActive(visible);
            }
        }
    }
}

```

---

### 4. Equipment Slots & Stat Comparison (`UI/Equipment/`)

#### `EquipmentSlotUI.cs`

Komponen tiap slot perlengkapan (`Weapon Slot 1`, `Weapon Slot 2`, `Armor Slot`, `Artifact Slot 1`, `Artifact Slot 2`).

```csharp
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.UI.Equipment
{
    public class EquipmentSlotUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text slotHeaderText;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private Image iconImage;
        [SerializeField] private GameObject activeWeaponBadge;
        [SerializeField] private Button selectSlotButton;
        [SerializeField] private Button unequipSlotButton;

        private EquipmentDefinitionSO _equippedItem;
        private Action<EquipmentDefinitionSO> _onSelectCallback;
        private Action _onUnequipCallback;

        private void Awake()
        {
            if (selectSlotButton != null) selectSlotButton.onClick.AddListener(HandleSelect);
            if (unequipSlotButton != null) unequipSlotButton.onClick.AddListener(HandleUnequip);
        }

        private void OnDestroy()
        {
            if (selectSlotButton != null) selectSlotButton.onClick.RemoveAllListeners();
            if (unequipSlotButton != null) unequipSlotButton.onClick.RemoveAllListeners();
        }

        public void Bind(
            string slotTitle,
            EquipmentDefinitionSO item,
            bool isActiveWeapon,
            Action<EquipmentDefinitionSO> onSelect,
            Action onUnequip)
        {
            _equippedItem = item;
            _onSelectCallback = onSelect;
            _onUnequipCallback = onUnequip;

            bool hasItem = item != null;

            if (slotHeaderText != null)
            {
                slotHeaderText.text = slotTitle;
            }

            if (itemNameText != null)
            {
                itemNameText.text = hasItem ? item.DisplayName : "Kosong";
            }

            if (iconImage != null)
            {
                Sprite sprite = item is ArtifactDefinitionSO art ? art.ArtifactVisual : (hasItem ? item.Icon : null);
                iconImage.enabled = sprite != null;
                iconImage.sprite = sprite;
            }

            if (activeWeaponBadge != null)
            {
                activeWeaponBadge.SetActive(hasItem && isActiveWeapon);
            }

            if (unequipSlotButton != null)
            {
                unequipSlotButton.gameObject.SetActive(hasItem);
            }
        }

        private void HandleSelect()
        {
            _onSelectCallback?.Invoke(_equippedItem);
        }

        private void HandleUnequip()
        {
            _onUnequipCallback?.Invoke();
        }
    }
}

```

#### `EquipmentUI.cs`

Mengatur kelima slot perlengkapan dan tombol pergantian senjata aktif (**Point 11.2**).

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.UI.Inventory;

namespace TheLastSasak.UI.Equipment
{
    public class EquipmentUI : MonoBehaviour
    {
        [Header("Domain Dependencies")]
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private ArtifactController artifactController;
        [SerializeField] private InventoryUI inventoryUI;
        [SerializeField] private InventoryFeedbackUI feedbackUI;

        [Header("Equipment Slot Views")]
        [SerializeField] private EquipmentSlotUI weaponSlot1UI;
        [SerializeField] private EquipmentSlotUI weaponSlot2UI;
        [SerializeField] private EquipmentSlotUI armorSlotUI;
        [SerializeField] private EquipmentSlotUI artifactSlot1UI;
        [SerializeField] private EquipmentSlotUI artifactSlot2UI;

        [Header("Active Weapon Controls")]
        [SerializeField] private Button switchActiveWeaponButton;
        [SerializeField] private TMP_Text activeWeaponLabel;

        private void Awake()
        {
            if (equipmentController == null) equipmentController = FindFirstObjectByType<EquipmentController>();
            if (artifactController == null) artifactController = FindFirstObjectByType<ArtifactController>();
            if (inventoryUI == null) inventoryUI = FindFirstObjectByType<InventoryUI>();

            if (switchActiveWeaponButton != null)
            {
                switchActiveWeaponButton.onClick.AddListener(HandleSwitchWeaponClick);
            }
        }

        private void OnEnable()
        {
            if (equipmentController != null) equipmentController.OnEquipmentChanged += RefreshEquipmentSlots;
            if (artifactController != null) artifactController.OnArtifactsChanged += RefreshEquipmentSlots;

            RefreshEquipmentSlots();
        }

        private void OnDisable()
        {
            if (equipmentController != null) equipmentController.OnEquipmentChanged -= RefreshEquipmentSlots;
            if (artifactController != null) artifactController.OnArtifactsChanged -= RefreshEquipmentSlots;
        }

        private void OnDestroy()
        {
            if (switchActiveWeaponButton != null)
            {
                switchActiveWeaponButton.onClick.RemoveAllListeners();
            }
        }

        public void RefreshEquipmentSlots()
        {
            if (equipmentController != null)
            {
                PlayerEquipmentState state = equipmentController.State;

                if (weaponSlot1UI != null)
                {
                    weaponSlot1UI.Bind(
                        "Weapon Slot 1",
                        state.WeaponSlot1,
                        state.ActiveWeaponSlot == WeaponSlotType.Slot1,
                        HandleSlotSelected,
                        () => equipmentController.TryUnequipWeapon(WeaponSlotType.Slot1));
                }

                if (weaponSlot2UI != null)
                {
                    weaponSlot2UI.Bind(
                        "Weapon Slot 2",
                        state.WeaponSlot2,
                        state.ActiveWeaponSlot == WeaponSlotType.Slot2,
                        HandleSlotSelected,
                        () => equipmentController.TryUnequipWeapon(WeaponSlotType.Slot2));
                }

                if (armorSlotUI != null)
                {
                    armorSlotUI.Bind(
                        "Armor",
                        state.EquippedArmor,
                        false,
                        HandleSlotSelected,
                        () => equipmentController.TryUnequipArmor());
                }

                if (activeWeaponLabel != null)
                {
                    WeaponDefinitionSO active = state.GetActiveWeapon();
                    activeWeaponLabel.text = active != null
                        ? $"Active: {active.DisplayName} ({state.ActiveWeaponSlot})"
                        : "Active: Tidak Ada";
                }
            }

            if (artifactController != null)
            {
                if (artifactSlot1UI != null)
                {
                    artifactSlot1UI.Bind(
                        "Artifact 1",
                        artifactController.GetArtifactInSlot(0),
                        false,
                        HandleSlotSelected,
                        () => artifactController.TryUnequipArtifact(0));
                }

                if (artifactSlot2UI != null)
                {
                    artifactSlot2UI.Bind(
                        "Artifact 2",
                        artifactController.GetArtifactInSlot(1),
                        false,
                        HandleSlotSelected,
                        () => artifactController.TryUnequipArtifact(1));
                }
            }
        }

        private void HandleSlotSelected(EquipmentDefinitionSO item)
        {
            if (inventoryUI != null && item != null)
            {
                inventoryUI.SelectItem(item);
            }
        }

        private void HandleSwitchWeaponClick()
        {
            if (equipmentController == null) return;

            bool switched = equipmentController.TryToggleWeaponSlot();
            if (!switched && feedbackUI != null)
            {
                feedbackUI.ShowWarning("Tidak dapat mengganti senjata saat ini.");
            }
        }
    }
}

```

#### `StatComparisonUI.cs` & Hook Pratinjau Artefak

Menampilkan tabel perbandingan `Current` vs `New` beserta selisih (`Changes`) langsung dari hasil kalkulasi `PlayerStatController` tanpa menulis angka secara manual di UI (**Point 11.3**).

Tambahkan dulu dukungan `ArtifactDefinitionSO` di dalam `PlayerStatController.PreviewStatsWithCandidate` (Phase 5):

```csharp
// Tambahkan di PlayerStatController.PreviewStatsWithCandidate() sebelum mengumpulkan artifact modifiers:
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

```

Kemudian gunakan `StatComparisonUI.cs`:

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Modifiers;
using TheLastSasak.Player.Stats;

namespace TheLastSasak.UI.Equipment
{
    public class StatComparisonUI : MonoBehaviour
    {
        [Serializable]
        public struct StatRowView
        {
            public StatType statType;
            public string displayLabel;
            public bool isPercentage;
            public GameObject rowRoot;
            public TMP_Text labelText;
            public TMP_Text currentValueText;
            public TMP_Text newValueText;
            public TMP_Text deltaText;
        }

        [Header("Domain Dependency")]
        [SerializeField] private PlayerStatController playerStatController;

        [Header("Stat Rows")]
        [SerializeField] private List<StatRowView> statRows = new List<StatRowView>();

        [Header("Delta Colors")]
        [SerializeField] private Color positiveColor = new Color(0.35f, 0.88f, 0.45f, 1f);
        [SerializeField] private Color negativeColor = new Color(0.92f, 0.36f, 0.32f, 1f);
        [SerializeField] private Color neutralColor = new Color(0.75f, 0.75f, 0.75f, 1f);

        private EquipmentDefinitionSO _candidateItem;

        private void Awake()
        {
            if (playerStatController == null)
            {
                playerStatController = FindFirstObjectByType<PlayerStatController>();
            }
        }

        private void OnEnable()
        {
            if (playerStatController != null)
            {
                playerStatController.OnStatsRecalculated += RefreshDisplay;
            }

            RefreshDisplay();
        }

        private void OnDisable()
        {
            if (playerStatController != null)
            {
                playerStatController.OnStatsRecalculated -= RefreshDisplay;
            }
        }

        public void ShowComparison(EquipmentDefinitionSO candidate)
        {
            _candidateItem = candidate;
            RefreshDisplay();
        }

        public void RefreshDisplay()
        {
            if (playerStatController == null)
            {
                return;
            }

            Dictionary<StatType, float> previewStats = _candidateItem != null
                ? playerStatController.PreviewStatsWithCandidate(_candidateItem)
                : null;

            for (int i = 0; i < statRows.Count; i++)
            {
                StatRowView row = statRows[i];
                float currentVal = playerStatController.GetStat(row.statType);
                float nextVal = previewStats != null && previewStats.TryGetValue(row.statType, out float pVal)
                    ? pVal
                    : currentVal;

                float delta = nextVal - currentVal;
                bool hasChange = Mathf.Abs(delta) > 0.001f;

                if (row.labelText != null && !string.IsNullOrEmpty(row.displayLabel))
                {
                    row.labelText.text = row.displayLabel;
                }

                if (row.currentValueText != null)
                {
                    row.currentValueText.text = FormatStatValue(currentVal, row.isPercentage);
                }

                if (row.newValueText != null)
                {
                    row.newValueText.text = previewStats != null
                        ? FormatStatValue(nextVal, row.isPercentage)
                        : "-";
                }

                if (row.deltaText != null)
                {
                    if (!hasChange || previewStats == null)
                    {
                        row.deltaText.text = "-";
                        row.deltaText.color = neutralColor;
                    }
                    else
                    {
                        string sign = delta > 0f ? "+" : "";
                        row.deltaText.text = $"{sign}{FormatStatValue(delta, row.isPercentage)}";
                        row.deltaText.color = delta > 0f ? positiveColor : negativeColor;
                    }
                }
            }
        }

        private static string FormatStatValue(float value, bool isPercentage)
        {
            if (isPercentage)
            {
                return $"{value * 100f:0.#}%";
            }

            return Mathf.Approximately(value % 1f, 0f)
                ? $"{value:0}"
                : $"{value:0.##}";
        }
    }
}

```

---

### 5. Panduan Wiring Prefab & Canvas UI (`Assets/_Project/Prefabs/UI/`)

1. **Prefab `InventorySlotUI.prefab`:**
* Buat UI `Button` dengan child `IconImage` (`Image`), `QuantityText` (`TextMeshProUGUI`), `EquippedBadge` (`GameObject` kecil bertuliskan `"E"`), dan `SelectionHighlight` (`Image` border).
* Pasang script `InventorySlotUI` dan referensikan keempat elemen tersebut.


2. **Hierarki Canvas `InventoryEquipmentCanvas`:**
```text
InventoryEquipmentCanvas
├── LeftPanel_Equipment
│   ├── EquipmentUI (pasang EquipmentUI.cs)
│   │   ├── WeaponSlot1_UI  (EquipmentSlotUI)
│   │   ├── WeaponSlot2_UI  (EquipmentSlotUI)
│   │   ├── ArmorSlot_UI    (EquipmentSlotUI)
│   │   ├── ArtifactSlot1_UI (EquipmentSlotUI)
│   │   ├── ArtifactSlot2_UI (EquipmentSlotUI)
│   │   └── SwitchWeaponButton
│   └── StatComparisonPanel (StatComparisonUI)
│       └── Rows: AttackDamage, AttackSpeed, MaxHealth, DamageReduction (isPercentage = true), PoiseResistance
├── CenterPanel_Inventory
│   ├── CategoryFilterBar (ItemCategoryFilter: All, Weapon, Armor, Artifact)
│   ├── CapacityText ("4 / 20")
│   └── SlotGrid (GridLayoutGroup + InventoryUI.cs, hubungkan InventorySlotUI.prefab)
├── RightPanel_Detail
│   └── ItemDetailPanel (ItemDetailUI: Icon, Name, Category, Description, Primary/Secondary/Unequip Buttons)
└── FeedbackToast (InventoryFeedbackUI + CanvasGroup)

```


3. **Verifikasi Alur Interaksi:**
* Klik item di `SlotGrid` → `ItemDetailUI` menampilkan tombol aksi sesuai kategori dan `StatComparisonUI` menampilkan selisih atribut (`+` hijau / `-` merah).
* Klik `Equip Slot 1` / `Equip Slot 2` → `InventorySlotUI` langsung memunculkan badge `Equipped`, `EquipmentUI` memperbarui slot terpasang, dan model senjata di tangan `Player` langsung berganti.
```

## `Docs/Map-doc/evaluation.md`

```markdown
Totalnya ada **13 phase** (Phase 00 sampai Phase 12), tapi tenang—**hampir semua script arsitektur intinya baru saja selesai.**

Sisa pekerjaan yang belum tersentuh tinggal merakit prefab fisiknya di Unity Editor, alat bantu debug, dan *polishing* akhir.

| Phase | Fokus Pengerjaan | Status |
| --- | --- | --- |
| **Phase 00** | World Foundation Audit & Perbaikan Bug P0 (Pooling, NavMesh, Event) | ✅ Selesai |
| **Phase 01** | Kunci Standar Spasial (Grid 12×12, Pivot `(0,0,0)`, Elevasi `Y=0`) | ✅ Selesai |
| **Phase 02** | Sistem Modul Ruangan (`RoomFootprint`, `RoomConnector`, `Validator`) | ✅ Selesai |
| **Phase 03** | Katalog & Konfigurasi (`RoomDefinitionSO`, `RoomCatalogSO`, `ConfigSO`) | ✅ Selesai |
| **Phase 04** | **Pembuatan 6 Greybox Room Prefab di Unity Editor** | ⏳ **Tinggal rakit di Unity** |
| **Phase 05** | Integrasi Encounter & Spawn Bertag (`EnemySpawnPoint`, `EncounterController`) | ✅ Selesai |
| **Phase 06** | Generator Topologi Graph (`RoomGraph`, `RoomGraphGenerator`) | ✅ Selesai |
| **Phase 07** | Solver Penempatan Spasial (`RoomPlacementSolver`) | ✅ Selesai |
| **Phase 08** | Perakitan Dunia (`RoomPrefabAssembler`, `WorldGenerationCoordinator`) | ✅ Selesai |
| **Phase 09** | Validasi Peta & Runtime NavMesh (`MapValidator`) | ✅ Selesai |
| **Phase 10** | Progres Ruangan & Traversal Pintu (`RoomController`, `RoomManager`, `RoomExit`) | ✅ Selesai |
| **Phase 11** | **Debug Overlay & Gizmo Visualizer (Uji Seed & Regenerate Cepat)** | ⬜ Opsional / Berikutnya |
| **Phase 12** | **Art Pass (Props Hutan), Optimasi Batching & Profiling Rilis** | ⬜ Tahap Akhir |

Secara kode C#, tulang punggung generator prosedural **The Last Sasak** sudah lengkap dari ujung pembuatan graph sampai pintu keluar lantai. Langkah paling krusial berikutnya adalah **Phase 04** (membuat prefab greybox di Unity) supaya seluruh script tersebut bisa langsung kamu tekan tombol *Play* dan diuji coba.
```

## `Docs/Map-doc/hudlist.md`

```markdown
Implementasi **Phase 11 — Debug Overlay & Graph Visualizer** menyediakan alat uji cepat di runtime (`OnGUI`, tanpa perlu setup Canvas UI) dan visualisasi topologi graph di Scene View agar kamu bisa menguji berbagai seed, memeriksa cabang jalur, dan memverifikasi alur `Start` → `Exit` dalam hitungan detik.

### 1. `WorldDebugHUD.cs`

Menampilkan panel kontrol di pojok kiri atas layar saat Play Mode (bisa disembunyikan/ditampilkan dengan tombol **`F1`**). Mendukung input seed manual, regenerasi seed acak, pembersihan encounter aktif secara instan untuk pengujian traversal pintu, serta teleportasi cepat ke ruang `Exit`.

```csharp
using UnityEngine;
using UnityEngine.AI;

public class WorldDebugHUD : MonoBehaviour
{
    [Header("References (Auto-Resolved if Empty)")]
    public WorldGenerationCoordinator WorldCoordinator;
    public RoomManager RoomManagerRef;

    [Header("HUD Settings")]
    public KeyCode ToggleKey = KeyCode.F1;
    public bool StartExpanded = true;

    private bool isExpanded;
    private string seedInputText = "1001";
    private string statusMessage = "Siap.";
    private GUIStyle panelStyle;
    private GUIStyle headerStyle;
    private GUIStyle labelStyle;

    private void Awake()
    {
        isExpanded = StartExpanded;

        if (WorldCoordinator == null)
            WorldCoordinator = FindFirstObjectByType<WorldGenerationCoordinator>();

        if (RoomManagerRef == null)
            RoomManagerRef = FindFirstObjectByType<RoomManager>();
    }

    private void OnEnable()
    {
        if (WorldCoordinator != null)
            WorldCoordinator.OnWorldGenerated += HandleWorldGenerated;
    }

    private void Start()
    {
        if (WorldCoordinator != null && WorldCoordinator.CurrentMap != null)
            HandleWorldGenerated(WorldCoordinator.CurrentMap);
    }

    private void OnDisable()
    {
        if (WorldCoordinator != null)
            WorldCoordinator.OnWorldGenerated -= HandleWorldGenerated;
    }

    private void Update()
    {
        if (Input.GetKeyDown(ToggleKey))
            isExpanded = !isExpanded;
    }

    private void HandleWorldGenerated(GeneratedMapData mapData)
    {
        if (mapData == null)
            return;

        seedInputText = mapData.Seed.ToString();
        statusMessage = $"Generated ({mapData.RoomList.Count} rooms, attempt #{mapData.AttemptIndex + 1})";
    }

    private void OnGUI()
    {
        EnsureStyles();

        if (!isExpanded)
        {
            if (GUI.Button(new Rect(12f, 12f, 150f, 28f), $"World Debug [{ToggleKey}]"))
                isExpanded = true;
            return;
        }

        const float width = 320f;
        const float height = 345f;
        GUILayout.BeginArea(new Rect(12f, 12f, width, height), panelStyle);

        // Header Bar
        GUILayout.BeginHorizontal();
        GUILayout.Label($"THE LAST SASAK — WORLD DEBUG [{ToggleKey}]", headerStyle);
        if (GUILayout.Button("—", GUILayout.Width(28f)))
            isExpanded = false;
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);

        // Seed Input & Regeneration Controls
        GUILayout.BeginHorizontal();
        GUILayout.Label("Seed:", labelStyle, GUILayout.Width(45f));
        seedInputText = GUILayout.TextField(seedInputText, GUILayout.Width(135f));
        if (GUILayout.Button("Generate", GUILayout.Width(115f)))
            GenerateFromInputSeed();
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Random Seed & Generate"))
            GenerateRandomSeed();

        if (GUILayout.Button("Reset Run", GUILayout.Width(95f)))
            ResetRun();
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);

        // Map & Topology Telemetry
        GeneratedMapData map = WorldCoordinator != null ? WorldCoordinator.CurrentMap : null;
        int depth = RoomManagerRef != null ? RoomManagerRef.RunDepth : 1;

        if (map != null && map.Graph != null)
        {
            int mainCount = 0;
            int branchCount = 0;
            for (int i = 0; i < map.Graph.Nodes.Count; i++)
            {
                if (map.Graph.Nodes[i].IsMainPath)
                    mainCount++;
                else
                    branchCount++;
            }

            GUILayout.Label($"Run Depth: {depth}   |   Active Seed: {map.Seed}", labelStyle);
            GUILayout.Label($"Total Rooms: {map.RoomList.Count} (Main: {mainCount}, Branch: {branchCount})", labelStyle);
            GUILayout.Label($"Graph Edges: {map.Graph.Edges.Count}", labelStyle);
        }
        else
        {
            GUILayout.Label($"Run Depth: {depth}   |   Map: Belum ter-generate", labelStyle);
        }

        GUILayout.Space(6f);

        // Current Active Room Info
        RoomController activeRoom = RoomManagerRef != null ? RoomManagerRef.CurrentRoom : null;
        if (activeRoom != null)
        {
            string encounterName = activeRoom.CuratedComposition != null
                ? activeRoom.CuratedComposition.CompositionName
                : "None";

            GUILayout.Label($"Current Room: #{activeRoom.NodeId:00} [{activeRoom.Role}]", labelStyle);
            GUILayout.Label($"Room State: {activeRoom.State} | Layout: {activeRoom.LayoutArchetype}", labelStyle);
            GUILayout.Label($"Encounter: {encounterName}", labelStyle);
        }
        else
        {
            GUILayout.Label("Current Room: Di luar trigger ruangan", labelStyle);
        }

        GUILayout.Space(8f);

        // QA Traversal Helpers
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Force Clear Room"))
            ForceClearCurrentRoom(activeRoom);

        if (GUILayout.Button("Teleport to Exit"))
            TeleportPlayerToExit(map);
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);
        GUILayout.Label($"Status: {statusMessage}", labelStyle);

        GUILayout.EndArea();
    }

    private void GenerateFromInputSeed()
    {
        if (WorldCoordinator == null)
        {
            statusMessage = "WorldGenerationCoordinator tidak ditemukan.";
            return;
        }

        if (!int.TryParse(seedInputText, out int parsedSeed))
            parsedSeed = seedInputText.GetHashCode();

        bool ok = WorldCoordinator.GenerateWorld(parsedSeed);
        if (!ok)
            statusMessage = $"Gagal generate seed {parsedSeed}.";
    }

    private void GenerateRandomSeed()
    {
        if (WorldCoordinator == null)
        {
            statusMessage = "WorldGenerationCoordinator tidak ditemukan.";
            return;
        }

        int randomSeed = UnityEngine.Random.Range(1000, 999999);
        seedInputText = randomSeed.ToString();
        bool ok = WorldCoordinator.GenerateWorld(randomSeed);
        if (!ok)
            statusMessage = $"Gagal generate random seed {randomSeed}.";
    }

    private void ResetRun()
    {
        if (RoomManagerRef != null)
            RoomManagerRef.ResetRun();
        else if (WorldCoordinator != null)
            WorldCoordinator.GenerateWorld();
    }

    private void ForceClearCurrentRoom(RoomController activeRoom)
    {
        if (activeRoom == null)
        {
            statusMessage = "Tidak ada ruangan aktif untuk di-clear.";
            return;
        }

        GameEvents.RaiseRoomCleared(activeRoom);
        statusMessage = $"Room #{activeRoom.NodeId:00} dipaksa Cleared.";
    }

    private void TeleportPlayerToExit(GeneratedMapData map)
    {
        if (map == null || map.ExitRoom == null || WorldCoordinator == null || WorldCoordinator.PlayerTransform == null)
        {
            statusMessage = "ExitRoom atau PlayerTransform tidak tersedia.";
            return;
        }

        Vector3 dest = map.ExitRoom.GetWorldCenter();
        if (NavMesh.SamplePosition(dest, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            dest = hit.position;

        Transform player = WorldCoordinator.PlayerTransform;
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null)
            cc.enabled = false;

        player.position = dest;

        if (cc != null)
            cc.enabled = true;

        NavMeshAgent agent = player.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled)
            agent.Warp(dest);

        statusMessage = "Player dipindahkan ke ExitRoom.";
    }

    private void EnsureStyles()
    {
        if (panelStyle != null)
            return;

        Texture2D bgTex = new Texture2D(1, 1);
        bgTex.SetPixel(0, 0, new Color(0.08f, 0.1f, 0.12f, 0.88f));
        bgTex.Apply();

        panelStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = bgTex },
            padding = new RectOffset(10, 10, 8, 8)
        };

        headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            fontSize = 11,
            normal = { textColor = new Color(0.45f, 0.92f, 0.62f) }
        };

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            normal = { textColor = Color.white }
        };
    }
}

```

---

### 2. `WorldGraphGizmoDrawer.cs`

Menggambar node ruangan, koneksi edge jalur utama vs cabang opsional, titik sambungan pintu aktif, dan label informasi node langsung di Scene View.

```csharp
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class WorldGraphGizmoDrawer : MonoBehaviour
{
    [Header("References")]
    public WorldGenerationCoordinator WorldCoordinator;

    [Header("Gizmo Display Toggles")]
    public bool DrawGraphOverlay = true;
    public bool DrawNodeLabels = true;
    public bool DrawConnectorLinks = true;
    public bool ColorByRuntimeState = false;

    [Header("Visual Offsets")]
    [SerializeField] private float verticalOffset = 3.5f;
    [SerializeField] private float nodeSphereRadius = 1.15f;

    private void OnValidate()
    {
        if (WorldCoordinator == null)
            WorldCoordinator = GetComponent<WorldGenerationCoordinator>();
    }

    private void OnDrawGizmos()
    {
        if (!DrawGraphOverlay)
            return;

        if (WorldCoordinator == null)
            WorldCoordinator = GetComponent<WorldGenerationCoordinator>();

        if (WorldCoordinator == null || WorldCoordinator.CurrentMap == null)
            return;

        GeneratedMapData map = WorldCoordinator.CurrentMap;
        RoomGraph graph = map.Graph;
        if (graph == null)
            return;

        // 1. Gambar Garis Koneksi Edge Antar-Ruangan
        for (int i = 0; i < graph.Edges.Count; i++)
        {
            RoomEdgeData edge = graph.Edges[i];
            if (!map.TryGetRoom(edge.FromNodeId, out AssembledRoomInstance fromRoom) ||
                !map.TryGetRoom(edge.ToNodeId, out AssembledRoomInstance toRoom))
            {
                continue;
            }

            Vector3 posA = fromRoom.GetWorldCenter() + Vector3.up * verticalOffset;
            Vector3 posB = toRoom.GetWorldCenter() + Vector3.up * verticalOffset;

            Color edgeColor = edge.IsMainPathEdge
                ? new Color(1f, 0.85f, 0.2f, 0.95f)   // Emas untuk jalur utama
                : new Color(0.25f, 0.85f, 1f, 0.9f);   // Biru muda untuk cabang opsional

            DrawThickLine(posA, posB, edgeColor, edge.IsMainPathEdge ? 4f : 2.5f);

            // Gambar titik tengah edge sebagai penanda arah koneksi
            Vector3 mid = Vector3.Lerp(posA, posB, 0.5f);
            Gizmos.color = edgeColor;
            Gizmos.DrawSphere(mid, 0.35f);
        }

        // 2. Gambar Node Ruangan & Label Metadata
        for (int i = 0; i < map.RoomList.Count; i++)
        {
            AssembledRoomInstance room = map.RoomList[i];
            if (room == null || room.NodeData == null)
                continue;

            Vector3 nodePos = room.GetWorldCenter() + Vector3.up * verticalOffset;
            Color nodeColor = ResolveNodeColor(room);

            Gizmos.color = nodeColor;
            Gizmos.DrawSphere(nodePos, nodeSphereRadius);
            Gizmos.DrawLine(room.GetWorldCenter(), nodePos);

            if (DrawConnectorLinks && room.Connectors != null)
            {
                for (int c = 0; c < room.Connectors.Length; c++)
                {
                    RoomConnector conn = room.Connectors[c];
                    if (conn != null && conn.IsConnected)
                    {
                        Gizmos.color = new Color(0.2f, 1f, 0.45f, 0.9f);
                        Gizmos.DrawWireCube(conn.transform.position + Vector3.up * 2f, new Vector3(1.2f, 4f, 1.2f));
                    }
                }
            }

#if UNITY_EDITOR
            if (DrawNodeLabels)
            {
                string stateSuffix = Application.isPlaying && room.Controller != null
                    ? $"\n[{room.Controller.State}]"
                    : string.Empty;

                string pathTag = room.NodeData.IsMainPath ? "MAIN" : "BRANCH";
                string labelText = $"#{room.NodeId:00} {room.NodeData.Role} (D:{room.NodeData.Depth} | {pathTag}){stateSuffix}";

                GUIStyle style = new GUIStyle(EditorStyles.boldLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11,
                    normal = { textColor = Color.white }
                };

                Handles.Label(nodePos + Vector3.up * 1.6f, labelText, style);
            }
#endif
        }
    }

    private Color ResolveNodeColor(AssembledRoomInstance room)
    {
        if (ColorByRuntimeState && Application.isPlaying && room.Controller != null)
        {
            switch (room.Controller.State)
            {
                case RoomState.ActiveCombat:
                    return new Color(1f, 0.2f, 0.2f, 0.95f);
                case RoomState.Cleared:
                case RoomState.RewardReady:
                    return new Color(0.2f, 0.9f, 0.4f, 0.95f);
                default:
                    return new Color(0.6f, 0.65f, 0.7f, 0.9f);
            }
        }

        switch (room.NodeData.Role)
        {
            case RoomRole.Start:
                return new Color(0.15f, 0.95f, 0.55f, 0.95f);
            case RoomRole.Exit:
                return new Color(0.95f, 0.25f, 0.65f, 0.95f);
            case RoomRole.Elite:
                return new Color(0.7f, 0.25f, 0.95f, 0.95f);
            case RoomRole.Reward:
                return new Color(1f, 0.8f, 0.15f, 0.95f);
            case RoomRole.Traversal:
                return new Color(0.35f, 0.75f, 0.95f, 0.95f);
            default:
                return new Color(0.95f, 0.42f, 0.2f, 0.95f);
        }
    }

    private static void DrawThickLine(Vector3 a, Vector3 b, Color color, float thickness)
    {
#if UNITY_EDITOR
        Color prev = Handles.color;
        Handles.color = color;
        Handles.DrawAAPolyLine(thickness, a, b);
        Handles.color = prev;
#else
        Gizmos.color = color;
        Gizmos.DrawLine(a, b);
#endif
    }
}

```

---

### Cara Pasang di Scene `WorldGenerationTest`

1. Pilih GameObject **`WorldSystems`** di Hierarchy.
2. Klik **Add Component** dan tambahkan **`WorldDebugHUD`** serta **`WorldGraphGizmoDrawer`**.
3. Saat kamu klik **Play**, panel debug langsung muncul di pojok kiri atas (tekan **`F1`** untuk buka/tutup) dan garis graph emas/biru beserta label node langsung terlihat di **Scene View**.
```
