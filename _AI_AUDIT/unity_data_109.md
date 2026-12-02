# unity_data — Part 109


## `Docs/ivenstuff/todo2.md`

```markdown
Implementasi **Phase 2 — Equipment Core Refactoring** memusatkan seluruh state perlengkapan di `EquipmentController` sebagai *single source of truth*, memisahkan data runtime di `PlayerEquipmentState`, mengubah `ItemSwitching` menjadi *input adapter* murni, dan mengganti `Instantiate`/`Destroy` dengan aktivasi objek *scene-authored* di `EquipmentVisualController`.

### Struktur Target Phase 2

```text
Assets/_Project/Scripts/Items/Equipment/
├── PlayerEquipmentState.cs
├── EquipmentContracts.cs
├── EquipmentController.cs
├── ItemSwitching.cs
├── EquipmentVisualController.cs
└── WeaponCombatAdapter.cs

```

---

### 1. Runtime State & Kontrak Integrasi (`Items/Equipment/`)

#### `PlayerEquipmentState.cs`

Menyimpan state perlengkapan aktif saat runtime tanpa mencampurkan struktur *save/load* maupun logika UI.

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

#### `EquipmentContracts.cs`

Kontrak penghubung ke `PlayerActionController` dan `InventoryController` (Phase 3) agar `EquipmentController` tetap *decoupled* dan langsung dapat diuji sebelum Inventory selesai dibangun.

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

---

### 2. Single Source of Truth (`EquipmentController.cs`)

Mengelola seluruh transaksi *equip*, *unequip*, dan *switching* beserta validasi *action state* dan event notifikasi.

```csharp
using System;
using UnityEngine;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.Items.Equipment
{
    public class EquipmentController : MonoBehaviour
    {
        [Header("Initial Loadout (Optional / Testing)")]
        [SerializeField] private WeaponDefinitionSO startingWeaponSlot1;
        [SerializeField] private WeaponDefinitionSO startingWeaponSlot2;
        [SerializeField] private WeaponSlotType startingActiveSlot = WeaponSlotType.Slot1;
        [SerializeField] private ArmorDefinitionSO startingArmor;

        [Header("Validation Options")]
        [Tooltip("Jika aktif dan Inventory belum terpasang, equip tetap diizinkan untuk pengujian.")]
        [SerializeField] private bool allowEquipWithoutInventoryInEditor = true;

        [Header("Runtime State (Read Only)")]
        [SerializeField] private PlayerEquipmentState state = new PlayerEquipmentState();

        private IWeaponSwitchGate _actionGate;
        private IItemOwnershipQuery _ownershipQuery;

        // Events (Point 4.5)
        public event Action<WeaponSlotType, WeaponDefinitionSO> OnWeaponEquipped;
        public event Action<WeaponSlotType, WeaponDefinitionSO> OnWeaponUnequipped;
        public event Action<WeaponSlotType, WeaponDefinitionSO> OnWeaponSwitched;
        public event Action<ArmorDefinitionSO> OnArmorEquipped;
        public event Action<ArmorDefinitionSO> OnArmorUnequipped;
        public event Action OnEquipmentChanged;

        public PlayerEquipmentState State => state;
        public WeaponSlotType ActiveWeaponSlot => state.ActiveWeaponSlot;
        public WeaponDefinitionSO ActiveWeapon => state.GetActiveWeapon();
        public ArmorDefinitionSO EquippedArmor => state.EquippedArmor;

        private void Awake()
        {
            _actionGate = GetComponent<IWeaponSwitchGate>();
            _ownershipQuery = GetComponent<IItemOwnershipQuery>();
        }

        private void Start()
        {
            ApplyInitialLoadout();
        }

        public void SetActionGate(IWeaponSwitchGate actionGate)
        {
            _actionGate = actionGate;
        }

        public void SetOwnershipQuery(IItemOwnershipQuery ownershipQuery)
        {
            _ownershipQuery = ownershipQuery;
        }

        public void ApplyInitialLoadout()
        {
            state.Clear();

            if (startingWeaponSlot1 != null)
            {
                state.SetWeapon(WeaponSlotType.Slot1, startingWeaponSlot1);
                OnWeaponEquipped?.Invoke(WeaponSlotType.Slot1, startingWeaponSlot1);
            }

            if (startingWeaponSlot2 != null)
            {
                state.SetWeapon(WeaponSlotType.Slot2, startingWeaponSlot2);
                OnWeaponEquipped?.Invoke(WeaponSlotType.Slot2, startingWeaponSlot2);
            }

            if (startingArmor != null)
            {
                state.SetArmor(startingArmor);
                OnArmorEquipped?.Invoke(startingArmor);
            }

            if (state.GetWeapon(startingActiveSlot) != null)
            {
                state.SetActiveWeaponSlot(startingActiveSlot);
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

        public bool TryEquipWeapon(WeaponSlotType slot, WeaponDefinitionSO weapon)
        {
            if (slot != WeaponSlotType.Slot1 && slot != WeaponSlotType.Slot2)
            {
                Debug.LogWarning($"[EquipmentController] Target slot tidak valid: {slot}.", this);
                return false;
            }

            if (weapon == null)
            {
                Debug.LogWarning("[EquipmentController] Gagal equip: WeaponDefinitionSO null.", this);
                return false;
            }

            if (!CanModifyEquipment())
            {
                return false;
            }

            if (!VerifyOwnership(weapon))
            {
                Debug.LogWarning($"[EquipmentController] Item '{weapon.ItemId}' tidak dimiliki di Inventory.", this);
                return false;
            }

            // Aturan v1.0: Satu definisi weapon tidak boleh terpasang di kedua slot sekaligus
            WeaponSlotType existingSlot = state.FindSlotOfWeapon(weapon);
            if (existingSlot != WeaponSlotType.None && existingSlot != slot)
            {
                Debug.LogWarning($"[EquipmentController] '{weapon.ItemId}' sudah terpasang di {existingSlot}.", this);
                return false;
            }

            WeaponDefinitionSO previousInSlot = state.GetWeapon(slot);
            if (previousInSlot == weapon)
            {
                return true;
            }

            state.SetWeapon(slot, weapon);
            OnWeaponEquipped?.Invoke(slot, weapon);

            // Otomatis aktifkan slot jika belum ada senjata aktif, atau perbarui jika slot aktif baru saja diganti
            if (state.ActiveWeaponSlot == WeaponSlotType.None || state.ActiveWeaponSlot == slot)
            {
                state.SetActiveWeaponSlot(slot);
                OnWeaponSwitched?.Invoke(state.ActiveWeaponSlot, state.GetActiveWeapon());
            }

            OnEquipmentChanged?.Invoke();
            return true;
        }

        public bool TryUnequipWeapon(WeaponSlotType slot)
        {
            if (slot != WeaponSlotType.Slot1 && slot != WeaponSlotType.Slot2)
            {
                return false;
            }

            WeaponDefinitionSO currentWeapon = state.GetWeapon(slot);
            if (currentWeapon == null)
            {
                return false;
            }

            if (!CanModifyEquipment())
            {
                return false;
            }

            state.SetWeapon(slot, null);
            OnWeaponUnequipped?.Invoke(slot, currentWeapon);

            if (state.ActiveWeaponSlot == slot)
            {
                WeaponSlotType fallbackSlot = slot == WeaponSlotType.Slot1
                    ? WeaponSlotType.Slot2
                    : WeaponSlotType.Slot1;

                WeaponSlotType nextActive = state.GetWeapon(fallbackSlot) != null
                    ? fallbackSlot
                    : WeaponSlotType.None;

                state.SetActiveWeaponSlot(nextActive);
                OnWeaponSwitched?.Invoke(state.ActiveWeaponSlot, state.GetActiveWeapon());
            }

            OnEquipmentChanged?.Invoke();
            return true;
        }

        public bool TrySwitchWeaponSlot(WeaponSlotType targetSlot)
        {
            if (targetSlot != WeaponSlotType.Slot1 && targetSlot != WeaponSlotType.Slot2)
            {
                return false;
            }

            if (state.ActiveWeaponSlot == targetSlot)
            {
                return false;
            }

            // Tolak perpindahan ke slot yang kosong
            WeaponDefinitionSO targetWeapon = state.GetWeapon(targetSlot);
            if (targetWeapon == null)
            {
                return false;
            }

            // Point 2.4: Validasi PlayerActionController.CanSwitchWeapon()
            if (_actionGate != null && !_actionGate.CanSwitchWeapon())
            {
                return false;
            }

            state.SetActiveWeaponSlot(targetSlot);
            OnWeaponSwitched?.Invoke(state.ActiveWeaponSlot, targetWeapon);
            OnEquipmentChanged?.Invoke();
            return true;
        }

        public bool TryToggleWeaponSlot()
        {
            WeaponSlotType nextSlot = state.ActiveWeaponSlot == WeaponSlotType.Slot1
                ? WeaponSlotType.Slot2
                : WeaponSlotType.Slot1;

            return TrySwitchWeaponSlot(nextSlot);
        }

        public bool TryEquipArmor(ArmorDefinitionSO armor)
        {
            if (armor == null)
            {
                Debug.LogWarning("[EquipmentController] Gagal equip: ArmorDefinitionSO null.", this);
                return false;
            }

            if (!CanModifyEquipment())
            {
                return false;
            }

            if (!VerifyOwnership(armor))
            {
                Debug.LogWarning($"[EquipmentController] Armor '{armor.ItemId}' tidak dimiliki di Inventory.", this);
                return false;
            }

            if (state.EquippedArmor == armor)
            {
                return true;
            }

            state.SetArmor(armor);
            OnArmorEquipped?.Invoke(armor);
            OnEquipmentChanged?.Invoke();
            return true;
        }

        public bool TryUnequipArmor()
        {
            ArmorDefinitionSO previousArmor = state.EquippedArmor;
            if (previousArmor == null)
            {
                return false;
            }

            if (!CanModifyEquipment())
            {
                return false;
            }

            state.SetArmor(null);
            OnArmorUnequipped?.Invoke(previousArmor);
            OnEquipmentChanged?.Invoke();
            return true;
        }

        public WeaponDefinitionSO GetActiveWeapon()
        {
            return state.GetActiveWeapon();
        }

        public PlayerEquipmentState GetEquipmentState()
        {
            return state;
        }

        private bool CanModifyEquipment()
        {
            if (_actionGate == null)
            {
                return true;
            }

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
    }
}

```

---

### 3. Input Adapter Murni (`ItemSwitching.cs`)

Menghapus kepemilikan `AttackDefinitionSO[] Attacks`, `Index` terpisah, dan *runtime fallback*. `ItemSwitching` hanya menerjemahkan input pemain menjadi perintah ke `EquipmentController`.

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

---

### 4. Scene-Authored Visual Controller (`EquipmentVisualController.cs`)

Mengatur visibilitas model senjata dan armor yang sudah dipasang di Hierarchy (`WeaponSocket` dan `ArmorSocket`) tanpa `Instantiate` atau `Destroy`.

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

        [Tooltip("Opsional: daftarkan child visual di dalam WeaponSlot_01 jika satu slot bisa menampung lebih dari satu jenis senjata.")]
        [SerializeField] private List<VisualEntry> slot01Visuals = new List<VisualEntry>();

        [Tooltip("Opsional: daftarkan child visual di dalam WeaponSlot_02 jika satu slot bisa menampung lebih dari satu jenis senjata.")]
        [SerializeField] private List<VisualEntry> slot02Visuals = new List<VisualEntry>();

        [Header("Armor Socket (Scene-Authored)")]
        [SerializeField] private Renderer armorRenderer;
        [SerializeField] private Material defaultArmorMaterial;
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
            if (equipmentController == null) return;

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
            if (equipmentController == null) return;

            ArmorDefinitionSO armor = equipmentController.EquippedArmor;

            if (armorRenderer != null)
            {
                armorRenderer.sharedMaterial = (armor != null && armor.ArmorMaterial != null)
                    ? armor.ArmorMaterial
                    : defaultArmorMaterial;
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
                if (obj == null) continue;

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

---

### 5. Combat & Animator Adapter (`WeaponCombatAdapter.cs`)

Menjamin `AttackController` dan `Animator` selalu tersinkronisasi dengan `ActiveWeapon` dari `EquipmentController` tanpa membuat `EquipmentController` bergantung langsung pada logika serangan.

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

        // Referensikan AttackController milik proyek Anda di sini
        // [SerializeField] private AttackController attackController;

        private RuntimeAnimatorController _baseAnimatorController;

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

        private void HandleWeaponSwitched(WeaponSlotType activeSlot, WeaponDefinitionSO activeWeapon)
        {
            ApplyAnimatorOverride(activeWeapon);
            ApplyCombatLoadout(activeWeapon);
        }

        private void ApplyAnimatorOverride(WeaponDefinitionSO weapon)
        {
            if (playerAnimator == null) return;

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
            // Hubungkan ke AttackController Anda saat integrasi Phase 4:
            // if (attackController == null) return;
            // if (weapon != null)
            //     attackController.SetWeaponLoadout(weapon);
            // else
            //     attackController.ClearWeaponLoadout();
        }
    }
}

```

---

### 6. Panduan Wiring di Prefab Player (`CombatTest.unity`)

1. **Hierarchy Socket Player:**
```text
Player
├── WeaponSocket
│   ├── WeaponSlot_01
│   │   └── KlewangVisual
│   └── WeaponSlot_02
│       └── PedangCepatVisual
└── ArmorSocket
    └── ArmorVisual

```


2. **Komponen pada Root `Player`:**
* Pasang `EquipmentController`, `ItemSwitching`, `EquipmentVisualController`, dan `WeaponCombatAdapter`.
* Pada `EquipmentController`, isi `Starting Weapon Slot 1` dengan `Weapon_Klewang` dan `Starting Weapon Slot 2` dengan `Weapon_PedangCepat`.
* Pada `EquipmentVisualController`, drag `WeaponSlot_01` ke `Weapon Slot 01 Root` dan `WeaponSlot_02` ke `Weapon Slot 02 Root`.


3. **Integrasi `PlayerActionController`:**
* Implementasikan `IWeaponSwitchGate` pada `PlayerActionController` (mengembalikan `false` saat sedang *attacking*, *staggered*, atau *dodging*) agar pergantian senjata otomatis ditolak saat animasi serangan berlangsung.
```

## `Docs/ivenstuff/todo3.md`

```markdown
Implementasi **Phase 3 — Inventory Core** memisahkan penyimpanan data (`InventoryModel` dan `InventorySlot`), logika transaksi (`InventoryController`), serta jembatan komponen Unity (`Inventory.cs`) yang langsung terhubung dengan `IItemOwnershipQuery` milik `EquipmentController`.

### Struktur Target Phase 3

```text
Assets/_Project/Scripts/Items/Inventory/
├── InventoryItem.cs
├── InventorySlot.cs
├── InventoryModel.cs
├── InventoryController.cs
└── Inventory.cs

```

---

### 1. Item Entry & Slot Data (`InventoryItem.cs` & `InventorySlot.cs`)

#### `InventoryItem.cs`

Menggantikan struktur lama (`Id`, `DisplayName`, `Souls`, `Exp`) dengan referensi immutable ke `ItemDefinitionSO` dan jumlah kepemilikan. `Souls` dan `Exp` dikeluarkan sepenuhnya agar tetap dikelola oleh `CurrencyWallet` dan `ExperienceSystem`.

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

#### `InventorySlot.cs`

Merepresentasikan satu kotak penyimpanan dalam grid 20 slot.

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

---

### 2. Pure C# Storage State (`InventoryModel.cs`)

Menyimpan array `InventorySlot`, menghitung kapasitas kosong, dan menegakkan aturan *stacking* serta kepemilikan tunggal *equipment* v1.0 tanpa ketergantungan pada `MonoBehaviour`.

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

---

### 3. Transaction & Event Controller (`InventoryController.cs`)

Menangani seluruh kontrak metode transaksi (`CanAddItem`, `TryAddItem`, `TryRemoveItem`, `FindItem`, `HasItem`, `GetItemCount`, `GetSlots`) beserta 3 skenario penambahan item (penuh seluruhnya, masuk sebagian, atau ditolak karena penuh).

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
    }
}

```

---

### 4. MonoBehaviour Component Facade (`Inventory.cs`)

Mempertahankan kompatibilitas komponen `Inventory` di prefab `Player`, menyediakan konfigurasi kapasitas 20 slot di Inspector, dan mengimplementasikan `IItemOwnershipQuery` agar `EquipmentController` otomatis memvalidasi kepemilikan item sebelum *equip*.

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

---

### 5. Checklist Wiring & Validasi Phase 3

1. **Integrasi Otomatis di Prefab `Player`:**
* Pastikan komponen `Inventory` dan `EquipmentController` berada pada GameObject root `Player` yang sama.
* Pada `EquipmentController.Awake()`, `GetComponent<IItemOwnershipQuery>()` otomatis terhubung ke `Inventory`.
* Matikan `Allow Equip Without Inventory In Editor` pada `EquipmentController` untuk menguji kasus **E08 (Equip Unowned Item ditolak)** secara langsung.


2. **Skenario Pengujian Point 3.5 (I01–I06):**
* **Null / Invalid (`I06`):** `TryAddItem(null, 1)` dan `TryAddItem(item, 0)` mengembalikan `false` tanpa memicu `OnInventoryChanged`.
* **Stacking & Overflow (`I02`, `I03`):** Menambahkan item dengan `MaxStackSize = 5` sebanyak `7` mengisi Slot 0 = `5` dan Slot 1 = `2`.
* **Partial Add & Full (`I04`):** Saat tersisa 1 slot kosong untuk item dengan `MaxStackSize = 5`, `TryAddItem(item, 8, out int added)` mengembalikan `true` dengan `added == 5`, lalu pemanggilan berikutnya mengembalikan `false` dengan `added == 0`.
* **Remove Atomik (`I05`):** Meminta `TryRemoveItem(item, 10)` saat stok hanya `7` mengembalikan `false` dan tidak mengurangi stok sama sekali.
```

## `Docs/ivenstuff/todo4.md`

```markdown
Implementasi **Phase 4 — Equipment Integration & Visual Management** menghubungkan `Inventory` (Phase 3) dengan `EquipmentController` (Phase 2), menyinkronkan `AttackController` dan `Animator` melalui `WeaponCombatAdapter`, serta memastikan visual senjata dan armor *scene-authored* selalu selaras sejak frame pertama.

### Struktur Target Phase 4

```text
Assets/_Project/Scripts/Items/Equipment/
├── EquipmentTransactionHandler.cs   (Baru: Pipeline validasi equip/unequip & sinkronisasi Inventory)
├── IWeaponCombatReceiver.cs         (Baru: Kontrak adapter ke AttackController)
├── WeaponCombatAdapter.cs           (Diperbarui: Sinkronisasi ComboChain, AnimatorOverride & initial state)
├── EquipmentVisualController.cs     (Diperbarui: Sinkronisasi WeaponSocket, ArmorRenderer & initial state)
├── PlayerActionGateAdapter.cs       (Baru: Jembatan validasi PlayerActionController ke IWeaponSwitchGate)
└── EquipmentController.cs           (Penambahan: ForceUnequip untuk validasi kepemilikan)

```

---

### 1. Pipeline Transaksi Inventory ke Equipment (`EquipmentTransactionHandler.cs`)

Menjalankan alur validasi **Point 4.1** secara berurutan (`Select Item` → `Check Ownership` → `Check Category` → `Validate Slot` → `Check Action State` → `Apply Equipment` → `Notify Systems`) dan otomatis melepas equipment apabila item tersebut dihapus dari `Inventory`.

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

        private void Awake()
        {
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
                    // Akan diarahkan ke ArtifactController pada Phase 5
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

#### Penambahan pada `EquipmentController.cs` (Phase 2)

Tambahkan dua metode berikut ke `EquipmentController` agar penghapusan paksa saat item hilang dari Inventory tidak terblokir oleh *combat action state*:

```csharp
// Tambahkan di dalam class EquipmentController (Assets/_Project/Scripts/Items/Equipment/EquipmentController.cs)
public void ForceUnequipWeapon(WeaponSlotType slot)
{
    if (slot != WeaponSlotType.Slot1 && slot != WeaponSlotType.Slot2) return;

    WeaponDefinitionSO currentWeapon = state.GetWeapon(slot);
    if (currentWeapon == null) return;

    state.SetWeapon(slot, null);
    OnWeaponUnequipped?.Invoke(slot, currentWeapon);

    if (state.ActiveWeaponSlot == slot)
    {
        WeaponSlotType fallbackSlot = slot == WeaponSlotType.Slot1
            ? WeaponSlotType.Slot2
            : WeaponSlotType.Slot1;

        WeaponSlotType nextActive = state.GetWeapon(fallbackSlot) != null
            ? fallbackSlot
            : WeaponSlotType.None;

        state.SetActiveWeaponSlot(nextActive);
        OnWeaponSwitched?.Invoke(state.ActiveWeaponSlot, state.GetActiveWeapon());
    }

    OnEquipmentChanged?.Invoke();
}

public void ForceUnequipArmor()
{
    ArmorDefinitionSO previousArmor = state.EquippedArmor;
    if (previousArmor == null) return;

    state.SetArmor(null);
    OnArmorUnequipped?.Invoke(previousArmor);
    OnEquipmentChanged?.Invoke();
}

```

---

### 2. Combat & Animator Adapter (`IWeaponCombatReceiver.cs` & `WeaponCombatAdapter.cs`)

Menghubungkan `EquipmentController` dengan `AttackController` dan `Animator` secara deterministik (Point 4.2). Setiap kali senjata aktif dipasang atau diganti, `ComboChain` dan `AnimatorOverrideController` diperbarui secara bersamaan.

#### `IWeaponCombatReceiver.cs`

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

```

#### `WeaponCombatAdapter.cs`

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

#### Contoh Penerapan `IWeaponCombatReceiver` di `AttackController.cs`

Tambahkan implementasi interface ini pada `AttackController` yang sudah ada agar menerima `ComboChain` langsung dari `WeaponDefinitionSO` tanpa menyimpan salinan loadout sendiri:

```csharp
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

---

### 3. Scene-Authored Visual Controller (`EquipmentVisualController.cs`)

Pembaruan penuh untuk **Point 4.3** dan **Point 4.4**:

* Menyinkronkan visual pada `Start()` agar tidak terjadi *desync* jika `EquipmentController.Start()` berjalan lebih dulu.
* Mendukung pergantian `Material` pada satu atau banyak `Renderer` armor sekaligus, serta pergantian child mesh (`ArmorVisualId`) di dalam `ArmorSocket`.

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

---

### 4. Action State Gate Adapter (`PlayerActionGateAdapter.cs`)

Menghubungkan `EquipmentController` dengan `PlayerActionController` (Point 2.4 & Point 4.1) sehingga pergantian senjata maupun armor ditolak ketika pemain sedang menyerang, *dodge*, terkena *stagger*, atau mati.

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

---

### 5. Panduan Setup Prefab `Player` untuk Validasi Phase 4 (E01–E10)

1. **Susunan Hierarchy `Player`:**
```text
Player
├── WeaponSocket
│   ├── WeaponSlot_01
│   │   ├── KlewangVisual       (VisualId: "KlewangVisual")
│   │   └── PedangCepatVisual   (VisualId: "PedangCepatVisual")
│   └── WeaponSlot_02
│       ├── KlewangVisual       (VisualId: "KlewangVisual")
│       └── PedangCepatVisual   (VisualId: "PedangCepatVisual")
└── ArmorSocket
    └── ArmorVisual             (Renderer dipasang ke Armor Renderers)

```


*Dengan menaruh kedua model visual di `WeaponSlot_01` dan `WeaponSlot_02`, pemain bebas memasang `Weapon_Klewang` maupun `Weapon_PedangCepat` ke slot mana saja dari Inventory tanpa perlu `Instantiate`.*
2. **Komponen pada Root `Player`:**
* `Inventory` (isi `Starting Items` dengan `Weapon_Klewang`, `Weapon_PedangCepat`, dan `Armor_BesiAmbat` untuk uji coba).
* `EquipmentController` (matikan `Allow Equip Without Inventory In Editor` agar kepemilikan wajib divalidasi lewat `Inventory`).
* `EquipmentTransactionHandler` (menghubungkan `Inventory` dan `EquipmentController`).
* `EquipmentVisualController` (isi `Slot 01 Visuals`, `Slot 02 Visuals`, dan `Armor Renderers`).
* `WeaponCombatAdapter` (referensikan `Player Animator` dan `AttackController`).
* `PlayerActionGateAdapter` (aktif otomatis lewat `GetComponent<IWeaponSwitchGate>()` di `EquipmentController.Awake()`).
```

## `Docs/ivenstuff/todo5.md`

```markdown
Implementasi **Phase 5 — Stat Modifier, Armor & Artifact** memusatkan seluruh kalkulasi atribut pemain di `PlayerStatController`, menjaga seluruh `ScriptableObject` tetap *immutable* saat runtime, dan menerapkan kebijakan perubahan `MaxHealth` tanpa *auto-heal*.

### Struktur Target Phase 5

```text
Assets/_Project/Scripts/
├── Items/
│   ├── Modifiers/
│   │   └── ModifierCalculator.cs
│   ├── Artifact/
│   │   └── ArtifactController.cs
│   └── Equipment/
│       └── EquipmentTransactionHandler.cs  (Update routing Artifact)
└── Player/
    └── Stats/
        ├── PlayerBaseStatsSO.cs
        ├── MaxHealthPolicy.cs
        └── PlayerStatController.cs

```

---

### 1. Deterministic Modifier Calculator (`Items/Modifiers/ModifierCalculator.cs`)

Menghitung nilai akhir setiap statistik dengan urutan deterministik sesuai rumus:

$$\text{FinalStat} = (\text{Base} + \sum \text{Additive}) \times \prod (1 + \text{Multiplicative})$$

Jika terdapat modifier bertipe `Override`, nilai `Override` terakhir menggantikan hasil kalkulasi standar sebelum diterapkan batas minimum/maksimum (`StatBounds`).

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

---

### 2. Artifact Controller (`Items/Artifact/ArtifactController.cs`)

Mengelola slot artefak secara terpisah dari `EquipmentController`, memvalidasi kepemilikan via `IItemOwnershipQuery`, mencegah duplikasi artefak yang sama pada dua slot sekaligus (test **S08**), dan meneruskan daftar modifier ke `PlayerStatController`.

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
    }
}

```

---

### 3. Player Base Stats & Max Health Policy (`Player/Stats/`)

#### `PlayerBaseStatsSO.cs`

Asset konfigurasi nilai dasar pemain (`Player Base Stats: 1` pada Phase 1) sehingga nilai dasar tidak di-*hardcode* di dalam script.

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

#### `MaxHealthPolicy.cs`

Mengatur perilaku HP saat `MaxHealth` berubah akibat pemasangan/pelepasan armor atau artefak (**Point 5.5**).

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

---

### 4. Central Stat Hub (`Player/Stats/PlayerStatController.cs`)

Satu-satunya sumber kebenaran statistik akhir. Menggabungkan *Base Stats*, *Permanent Upgrades*, *In-Run Progression*, *Active Weapon*, *Equipped Armor*, *Equipped Artifacts*, dan *Temporary Effects*, serta menyediakan kalkulasi pratinjau tanpa mutasi untuk `StatComparisonUI` di Phase 8.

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

        /// <summary>
        /// Mengumpulkan modifier sesuai urutan arsitektur Bagian III Point 8.2.
        /// </summary>
        private void CollectAllActiveModifiers(List<IStatModifier> targetList)
        {
            targetList.Clear();

            // 1. Permanent Upgrades
            targetList.AddRange(_permanentUpgrades);

            // 2. In-Run Progression
            targetList.AddRange(_inRunProgression);

            // 3. Active Weapon Modifiers (hanya senjata yang sedang aktif di tangan)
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

        // API untuk Permanent Upgrades, In-Run Progression & Temporary Effects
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

        /// <summary>
        /// Menghitung pratinjau statistik untuk UI perbandingan (Phase 8) tanpa mengubah state aktif.
        /// </summary>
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

            if (artifactController != null)
            {
                foreach (StatModifier mod in artifactController.GetArtifactModifiers())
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

---

### 5. Integrasi Artifact ke `EquipmentTransactionHandler.cs` (Phase 4)

Perbarui `EquipmentTransactionHandler.cs` agar `TryEquipFromInventory` dan otomatis *unequip* saat item dibuang juga mendukung `ItemCategory.Artifact`:

```csharp
// 1. Tambahkan field dependency di EquipmentTransactionHandler.cs:
// [SerializeField] private TheLastSasak.Items.Artifact.ArtifactController artifactController;

// 2. Di dalam Awake():
// if (artifactController == null) artifactController = GetComponent<TheLastSasak.Items.Artifact.ArtifactController>();
// if (artifactController != null && inventory != null) artifactController.SetOwnershipQuery(inventory);

// 3. Di dalam switch (item.Category) pada TryEquipFromInventory():
case ItemCategory.Artifact:
    if (item is not ArtifactDefinitionSO artifact || artifactController == null)
    {
        return false;
    }
    return artifactController.TryEquipArtifactAuto(artifact);

// 4. Di dalam HandleInventoryItemRemoved():
else if (removedItem is ArtifactDefinitionSO artifact && artifactController != null)
{
    artifactController.ForceUnequipArtifact(artifact);
}

```

---

### 6. Panduan Wiring & Validasi Phase 5 (S01–S09)

1. **Asset `PlayerBaseStats_Default`:**
* Buat via menu **Create - The Last Sasak - Stats - Player Base Stats** di `Assets/_Project/ScriptableObjects/Stats/`.
* Pasang asset tersebut ke komponen `PlayerStatController` pada root `Player`.


2. **Komponen pada Root `Player`:**
* Tambahkan `ArtifactController` (`Max Artifact Slots = 2`) dan `PlayerStatController`.
* Implementasikan `IHealthStatReceiver` pada komponen `Health` pemain menggunakan `HealthPolicyUtility.ResolveNewCurrentHealth(...)` agar saat `Armor_BesiAmbat` (+20 `MaxHealth`) dipasang pada kondisi HP `50/100`, HP menjadi `50/120` (**S07**).


3. **Verifikasi Contoh Perhitungan Deterministik (S06):**
* Base `MaxHealth = 100` + `Armor_BesiAmbat` (`+20 Additive`) + `Artifact_BatuAmbang` (`+25 Additive`) = **145**.
* Base `AttackDamage = 25` × `Artifact_PecahanArwah` (`+0.15 Multiplicative`) = $25 \times 1.15 =$ **28.75**.
```
