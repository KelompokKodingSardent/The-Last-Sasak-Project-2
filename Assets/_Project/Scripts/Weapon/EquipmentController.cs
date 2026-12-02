using System;
using TheLastSasak.Data;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Player.Stats;
using UnityEngine;

namespace TheLastSasak.Items.Equipment
{
    /// <summary>
    /// Player weapon/armor slots. Remake combat reads <see cref="ActiveWeapon"/> /
    /// <see cref="WeaponDefinitionSO.RemakeComboChain"/> via PlayerCombatController (T-52 / T-59).
    /// </summary>
    public class EquipmentController : MonoBehaviour
    {
        [Header("Initial Loadout (Optional)")]
        [SerializeField] private WeaponDefinitionSO initialWeaponSlot1;
        [SerializeField] private WeaponDefinitionSO initialWeaponSlot2;
        [SerializeField] private ArmorDefinitionSO initialArmor;

        [Header("Scene-Authored Weapon Visuals")]
        [SerializeField] private GameObject weaponSlot1Visual;
        [SerializeField] private GameObject weaponSlot2Visual;

        [Header("Armor Visual")]
        [SerializeField] private Renderer armorRenderer;

        [Header("Legacy Fallback")]
        [SerializeField] private AttackDefinitionSO[] loadout;

        private readonly PlayerEquipmentState state = new PlayerEquipmentState();

        private PlayerStatController statController;
#pragma warning disable CS0618
        private PlayerActionController actionController;
#pragma warning restore CS0618
        private IWeaponSwitchGate weaponSwitchGate;
        private PlayerCombatController combatController;
        private Animator animator;
        private RuntimeAnimatorController defaultAnimatorController;
        private Material defaultArmorMaterial;

        public PlayerEquipmentState State => state;
        public WeaponDefinitionSO WeaponSlot1 => state.WeaponSlot1;
        public WeaponDefinitionSO WeaponSlot2 => state.WeaponSlot2;
        public WeaponDefinitionSO ActiveWeapon => state.GetActiveWeapon();
        public WeaponSlotType ActiveWeaponSlot => state.ActiveWeaponSlot;
        public ArmorDefinitionSO EquippedArmor => state.EquippedArmor;
        public AttackDefinitionSO[] Loadout => loadout;

        [Header("Hub vs Run (§14 / T-112)")]
        [Tooltip("When false (in-run), armor swaps are blocked — pause shows build summary only.")]
        [SerializeField] private bool allowArmorModification = true;

        public bool AllowArmorModification
        {
            get => allowArmorModification;
            set => allowArmorModification = value;
        }

        public event Action<WeaponSlotType, WeaponDefinitionSO> OnWeaponEquipped;
        public event Action<WeaponSlotType, WeaponDefinitionSO> OnWeaponUnequipped;
        public event Action<WeaponSlotType, WeaponDefinitionSO> OnWeaponSwitched;
        public event Action<ArmorDefinitionSO> OnArmorEquipped;
        public event Action<ArmorDefinitionSO> OnArmorUnequipped;
        public event Action<ArmorSlot, ArmorDefinitionSO> OnArmorSlotChanged;
        public event Action OnEquipmentChanged;

        private void Awake()
        {
            statController = GetComponent<PlayerStatController>();
#pragma warning disable CS0618
            actionController = GetComponent<PlayerActionController>();
#pragma warning restore CS0618
            combatController = GetComponent<PlayerCombatController>();
            weaponSwitchGate = GetComponent<IWeaponSwitchGate>();
            animator = GetComponentInChildren<Animator>();

            if (animator != null)
                defaultAnimatorController = animator.runtimeAnimatorController;

            if (armorRenderer != null)
                defaultArmorMaterial = armorRenderer.sharedMaterial;
        }

        private void Start()
        {
            if (state.WeaponSlot1 == null && initialWeaponSlot1 != null)
                state.SetWeapon(WeaponSlotType.Slot1, initialWeaponSlot1);

            if (state.WeaponSlot2 == null && initialWeaponSlot2 != null)
                state.SetWeapon(WeaponSlotType.Slot2, initialWeaponSlot2);

            if (state.ActiveWeaponSlot == WeaponSlotType.None)
            {
                if (state.WeaponSlot1 != null)
                    state.SetActiveWeaponSlot(WeaponSlotType.Slot1);
                else if (state.WeaponSlot2 != null)
                    state.SetActiveWeaponSlot(WeaponSlotType.Slot2);
            }

            if (state.EquippedArmor == null && initialArmor != null)
                state.SetArmor(initialArmor);

            RefreshPresentationAndStats();
            NotifyCombatEquipmentChanged();
        }

        public bool TryEquipWeapon(WeaponSlotType slot, WeaponDefinitionSO weapon)
        {
            if (weapon == null || (slot != WeaponSlotType.Slot1 && slot != WeaponSlotType.Slot2))
                return false;

            if (!CanModifyEquipment())
                return false;

            state.SetWeapon(slot, weapon);
            OnWeaponEquipped?.Invoke(slot, weapon);

            if (state.ActiveWeaponSlot == WeaponSlotType.None)
            {
                state.SetActiveWeaponSlot(slot);
                OnWeaponSwitched?.Invoke(slot, weapon);
            }

            RefreshPresentationAndStats();
            OnEquipmentChanged?.Invoke();
            NotifyCombatEquipmentChanged();
            return true;
        }

        public bool TryUnequipWeapon(WeaponSlotType slot)
        {
            if (!CanModifyEquipment())
                return false;

            ForceUnequipWeapon(slot);
            return true;
        }

        public void ForceUnequipWeapon(WeaponSlotType slot)
        {
            if (slot != WeaponSlotType.Slot1 && slot != WeaponSlotType.Slot2)
                return;

            WeaponDefinitionSO currentWeapon = state.GetWeapon(slot);
            if (currentWeapon == null)
                return;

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

            RefreshPresentationAndStats();
            OnEquipmentChanged?.Invoke();
            NotifyCombatEquipmentChanged();
        }

        public bool TrySwitchWeaponSlot(WeaponSlotType targetSlot)
        {
            if (targetSlot != WeaponSlotType.Slot1 && targetSlot != WeaponSlotType.Slot2)
                return false;

            if (state.ActiveWeaponSlot == targetSlot)
                return false;

            if (state.GetWeapon(targetSlot) == null)
                return false;

            if (!CanModifyEquipment())
                return false;

            state.SetActiveWeaponSlot(targetSlot);
            RefreshPresentationAndStats();
            OnWeaponSwitched?.Invoke(targetSlot, state.GetActiveWeapon());
            OnEquipmentChanged?.Invoke();
            NotifyCombatEquipmentChanged();
            return true;
        }

        public bool TrySwitchWeaponSlot(int zeroBasedSlotIndex)
        {
            WeaponSlotType targetSlot = zeroBasedSlotIndex switch
            {
                0 => WeaponSlotType.Slot1,
                1 => WeaponSlotType.Slot2,
                _ => WeaponSlotType.None
            };
            return TrySwitchWeaponSlot(targetSlot);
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
            if (armor == null || !CanModifyEquipment() || !allowArmorModification)
                return false;

            ArmorSlot slot = armor.ArmorSlot != ArmorSlot.None ? armor.ArmorSlot : ArmorSlot.Chest;
            return TryEquipArmorSlot(slot, armor);
        }

        /// <summary>§14.1 — equip into Head / Chest / Thigh / Legs (Hub only by default).</summary>
        public bool TryEquipArmorSlot(ArmorSlot slot, ArmorDefinitionSO armor)
        {
            if (slot == ArmorSlot.None || armor == null || !CanModifyEquipment() || !allowArmorModification)
                return false;

            if (!state.TrySetArmorSlot(slot, armor))
                return false;

            RefreshPresentationAndStats();
            OnArmorEquipped?.Invoke(armor);
            OnArmorSlotChanged?.Invoke(slot, armor);
            OnEquipmentChanged?.Invoke();
            NotifyCombatEquipmentChanged();
            return true;
        }

        public bool TryUnequipArmor()
        {
            if (!CanModifyEquipment() || !allowArmorModification)
                return false;

            ForceUnequipArmor();
            return true;
        }

        public bool TryUnequipArmorSlot(ArmorSlot slot)
        {
            if (slot == ArmorSlot.None || !CanModifyEquipment() || !allowArmorModification)
                return false;

            ArmorDefinitionSO previous = state.GetArmor(slot);
            if (previous == null)
                return false;

            state.TrySetArmorSlot(slot, null);
            RefreshPresentationAndStats();
            OnArmorUnequipped?.Invoke(previous);
            OnArmorSlotChanged?.Invoke(slot, null);
            OnEquipmentChanged?.Invoke();
            NotifyCombatEquipmentChanged();
            return true;
        }

        public void ForceUnequipArmor()
        {
            ArmorDefinitionSO previousArmor = state.EquippedArmor;
            if (previousArmor == null && !HasAnyRemakeArmor())
                return;

            state.SetArmor(null);
            RefreshPresentationAndStats();
            if (previousArmor != null)
                OnArmorUnequipped?.Invoke(previousArmor);
            OnEquipmentChanged?.Invoke();
            NotifyCombatEquipmentChanged();
        }

        public ArmorDefinitionSO GetArmor(ArmorSlot slot) => state.GetArmor(slot);

        public void SetHubEquipmentMode(bool hubMode)
        {
            allowArmorModification = hubMode;
        }

        bool HasAnyRemakeArmor()
        {
            return state.HeadArmor != null || state.ChestArmor != null ||
                   state.ThighArmor != null || state.LegsArmor != null;
        }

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
                state.SetActiveWeaponSlot(activeSlot);
            else if (state.WeaponSlot1 != null)
                state.SetActiveWeaponSlot(WeaponSlotType.Slot1);
            else if (state.WeaponSlot2 != null)
                state.SetActiveWeaponSlot(WeaponSlotType.Slot2);
            else
                state.SetActiveWeaponSlot(WeaponSlotType.None);

            RefreshPresentationAndStats();
            OnWeaponSwitched?.Invoke(state.ActiveWeaponSlot, state.GetActiveWeapon());
            OnEquipmentChanged?.Invoke();
            NotifyCombatEquipmentChanged();
        }

        /// <summary>
        /// True when active weapon is Keris (or VS Keris-configured) with wind-projectile finisher (§13.2).
        /// </summary>
        public bool ActiveWeaponIsKeris()
        {
            WeaponDefinitionSO weapon = ActiveWeapon;
            return weapon != null && weapon.WeaponType == WeaponType.Keris;
        }

        /// <summary>
        /// True when active weapon is Kujang with ground-slam finisher (§13.3 / T-64).
        /// </summary>
        public bool ActiveWeaponIsKujang()
        {
            WeaponDefinitionSO weapon = ActiveWeapon;
            return weapon != null && weapon.WeaponType == WeaponType.Kujang;
        }

        /// <summary>Active remake combo length, or 0 when unset.</summary>
        public int ActiveRemakeComboHitCount()
        {
            WeaponDefinitionSO weapon = ActiveWeapon;
            if (weapon == null)
                return 0;
            if (weapon.ComboHitCount > 0)
                return weapon.ComboHitCount;
            return weapon.HasRemakeComboChain ? weapon.RemakeComboChain.Count : 0;
        }

        private bool CanModifyEquipment()
        {
            if (weaponSwitchGate != null)
                return weaponSwitchGate.CanChangeEquipment();

            if (combatController != null)
                return combatController.CanChangeEquipment();

#pragma warning disable CS0618
            return actionController == null || actionController.CanSwitchWeapon();
#pragma warning restore CS0618
        }

        private void NotifyCombatEquipmentChanged()
        {
            if (combatController == null)
                combatController = GetComponent<PlayerCombatController>();
            combatController?.NotifyEquipmentChanged();
        }

        private void RefreshPresentationAndStats()
        {
            ApplyWeaponPresentation();
            ApplyArmorPresentation();
            statController?.RecalculateStats();
        }

        private void ApplyWeaponPresentation()
        {
            if (weaponSlot1Visual != null)
                weaponSlot1Visual.SetActive(state.ActiveWeaponSlot == WeaponSlotType.Slot1 && state.WeaponSlot1 != null);

            if (weaponSlot2Visual != null)
                weaponSlot2Visual.SetActive(state.ActiveWeaponSlot == WeaponSlotType.Slot2 && state.WeaponSlot2 != null);

            WeaponDefinitionSO active = state.GetActiveWeapon();

            if (animator != null)
            {
                animator.runtimeAnimatorController = (active != null && active.AnimatorOverride != null)
                    ? active.AnimatorOverride
                    : defaultAnimatorController;
            }

            if (active != null && active.ComboChain != null && active.ComboChain.Count > 0)
            {
                loadout = System.Linq.Enumerable.ToArray(active.ComboChain);
            }
        }

        private void ApplyArmorPresentation()
        {
            if (armorRenderer == null)
                return;

            if (state.EquippedArmor != null && state.EquippedArmor.ArmorMaterial != null)
                armorRenderer.sharedMaterial = state.EquippedArmor.ArmorMaterial;
            else if (defaultArmorMaterial != null)
                armorRenderer.sharedMaterial = defaultArmorMaterial;
        }

        private IItemOwnershipQuery ownershipQuery;

        public void SetOwnershipQuery(IItemOwnershipQuery query)
        {
            ownershipQuery = query;
        }
    }
}
