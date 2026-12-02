using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Data;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Modifiers;

namespace TheLastSasak.Items.Equipment
{
    public enum WeaponSlotType
    {
        None = 0,
        Slot1 = 1,
        Slot2 = 2
    }

    /// <summary>
    /// Serializable player equipment loadout (weapons + remake four armor slots, Re-make §14 / T-15).
    /// Legacy single <see cref="EquippedArmor"/> field is preserved for pre-remake callers /
    /// save bridges. Remake authority is Head / Chest / Thigh / Legs via <see cref="GetArmor"/>.
    /// </summary>
    [Serializable]
    public class PlayerEquipmentState
    {
        [SerializeField] private WeaponDefinitionSO weaponSlot1;
        [SerializeField] private WeaponDefinitionSO weaponSlot2;
        [SerializeField] private WeaponSlotType activeWeaponSlot = WeaponSlotType.None;

        [Tooltip("Legacy single-piece armor field. Prefer remake four-slot APIs (GetArmor / SetArmorSlot).")]
        [SerializeField] private ArmorDefinitionSO equippedArmor;

        [Header("Remake Armor Slots (§14.1)")]
        [SerializeField] private ArmorDefinitionSO headArmor;
        [SerializeField] private ArmorDefinitionSO chestArmor;
        [SerializeField] private ArmorDefinitionSO thighArmor;
        [SerializeField] private ArmorDefinitionSO legsArmor;

        public WeaponDefinitionSO WeaponSlot1 => weaponSlot1;
        public WeaponDefinitionSO WeaponSlot2 => weaponSlot2;
        public WeaponSlotType ActiveWeaponSlot => activeWeaponSlot;

        /// <summary>
        /// Legacy single armor accessor. Returns the legacy field when set; otherwise falls back
        /// to Chest, then any remake slot, so existing UI / save / visual code keeps working.
        /// </summary>
        public ArmorDefinitionSO EquippedArmor
        {
            get
            {
                if (equippedArmor != null)
                    return equippedArmor;
                if (chestArmor != null)
                    return chestArmor;
                if (headArmor != null)
                    return headArmor;
                if (thighArmor != null)
                    return thighArmor;
                return legsArmor;
            }
        }

        public ArmorDefinitionSO HeadArmor => headArmor;
        public ArmorDefinitionSO ChestArmor => chestArmor;
        public ArmorDefinitionSO ThighArmor => thighArmor;
        public ArmorDefinitionSO LegsArmor => legsArmor;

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

        /// <summary>
        /// Legacy single-armor write. Syncs remake slot when the piece declares an <see cref="ArmorSlot"/>.
        /// Clears all remake slots when <paramref name="armor"/> is null.
        /// </summary>
        public void SetArmor(ArmorDefinitionSO armor)
        {
            if (armor == null)
            {
                equippedArmor = null;
                headArmor = null;
                chestArmor = null;
                thighArmor = null;
                legsArmor = null;
                return;
            }

            ArmorSlot slot = armor.ArmorSlot;
            if (slot != ArmorSlot.None)
            {
                if (!TrySetArmorSlot(slot, armor))
                {
                    // Fallback: keep legacy field only so pre-remake callers do not throw.
                    equippedArmor = armor;
                    return;
                }

                equippedArmor = slot == ArmorSlot.Chest ? armor : equippedArmor ?? armor;
                return;
            }

            equippedArmor = armor;
        }

        /// <summary>
        /// Remake four-slot write (§14.1). Rejects null slot, slot/piece mismatch, and
        /// duplicate Main Affix categories across equipped pieces.
        /// </summary>
        public bool TrySetArmorSlot(ArmorSlot slot, ArmorDefinitionSO armor)
        {
            if (slot == ArmorSlot.None)
                return false;

            if (armor != null)
            {
                if (armor.ArmorSlot != ArmorSlot.None && armor.ArmorSlot != slot)
                    return false;

                if (armor.MainAffixCategory != ArmorAffixCategory.None &&
                    WouldDuplicateAffixCategory(slot, armor.MainAffixCategory))
                    return false;
            }

            SetArmorSlotInternal(slot, armor, clearOtherSlotsOfSameRef: true);

            // Keep legacy field in sync for Chest (primary visual) or when clearing that slot.
            if (slot == ArmorSlot.Chest)
                equippedArmor = armor;
            else if (equippedArmor != null && armor == null && ReferenceEquals(GetArmor(slot), null))
            {
                // no-op: other slots unchanged
            }
            else if (armor != null && equippedArmor == null && slot == ArmorSlot.Chest)
                equippedArmor = armor;

            return true;
        }

        public void SetArmorSlot(ArmorSlot slot, ArmorDefinitionSO armor)
        {
            if (!TrySetArmorSlot(slot, armor))
            {
                throw new ArgumentException(
                    $"Cannot equip armor '{armor?.ItemId ?? "null"}' into slot {slot} " +
                    "(slot mismatch or duplicate affix category).",
                    nameof(armor));
            }
        }

        public ArmorDefinitionSO GetArmor(ArmorSlot slot)
        {
            return slot switch
            {
                ArmorSlot.Head => headArmor,
                ArmorSlot.Chest => chestArmor,
                ArmorSlot.Thigh => thighArmor,
                ArmorSlot.Legs => legsArmor,
                _ => null
            };
        }

        public bool IsArmorEquipped(ArmorDefinitionSO armor)
        {
            if (armor == null)
                return false;

            return equippedArmor == armor
                   || headArmor == armor
                   || chestArmor == armor
                   || thighArmor == armor
                   || legsArmor == armor;
        }

        public ArmorSlot FindSlotOfArmor(ArmorDefinitionSO armor)
        {
            if (armor == null)
                return ArmorSlot.None;
            if (headArmor == armor)
                return ArmorSlot.Head;
            if (chestArmor == armor)
                return ArmorSlot.Chest;
            if (thighArmor == armor)
                return ArmorSlot.Thigh;
            if (legsArmor == armor)
                return ArmorSlot.Legs;
            if (equippedArmor == armor && armor.ArmorSlot != ArmorSlot.None)
                return armor.ArmorSlot;
            if (equippedArmor == armor)
                return ArmorSlot.Chest;
            return ArmorSlot.None;
        }

        /// <summary>Yields every non-null remake slot piece (Head→Legs order).</summary>
        public IEnumerable<ArmorDefinitionSO> EnumerateEquippedArmorPieces()
        {
            if (headArmor != null)
                yield return headArmor;
            if (chestArmor != null)
                yield return chestArmor;
            if (thighArmor != null)
                yield return thighArmor;
            if (legsArmor != null)
                yield return legsArmor;

            // Legacy-only piece (no remake slot authored) still contributes once.
            if (equippedArmor != null
                && equippedArmor != headArmor
                && equippedArmor != chestArmor
                && equippedArmor != thighArmor
                && equippedArmor != legsArmor)
            {
                yield return equippedArmor;
            }
        }

        /// <summary>
        /// Collects scoped armor <see cref="StatModifier"/>s from all equipped pieces.
        /// Prefer this over reading only <see cref="EquippedArmor"/> once four-slot loadouts land.
        /// </summary>
        public void CollectArmorStatModifiers(List<StatModifier> target)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            foreach (ArmorDefinitionSO armor in EnumerateEquippedArmorPieces())
            {
                foreach (StatModifier mod in armor.GetScopedModifiers())
                    target.Add(mod);
            }
        }

        /// <summary>
        /// Sums fractional Main Affix values for <paramref name="category"/> across equipped pieces,
        /// then clamps with the §14.2 +40% same-category cap (signed magnitude for Dash Lockout).
        /// Flat Maximum HP is excluded (use <see cref="SumFlatMaximumHpAffix"/>).
        /// </summary>
        public float ComputeCappedSameCategoryFractionalBonus(ArmorAffixCategory category)
        {
            if (category == ArmorAffixCategory.None || category == ArmorAffixCategory.MaximumHp)
                return 0f;

            float combined = 0f;
            foreach (ArmorDefinitionSO armor in EnumerateEquippedArmorPieces())
            {
                if (armor.MainAffixCategory == category)
                    combined += armor.MainAffixValue;
            }

            if (category == ArmorAffixCategory.DashLockoutReduction)
                return ClampSignedFractionalBonus(combined, ArmorDefinitionSO.RemakeSameCategoryAffixStackCap);

            return ArmorDefinitionSO.ClampSameCategoryAffixBonus(combined);
        }

        /// <summary>Sum of flat Maximum HP Main Affixes across equipped pieces (uncapped flat).</summary>
        public float SumFlatMaximumHpAffix()
        {
            float sum = 0f;
            foreach (ArmorDefinitionSO armor in EnumerateEquippedArmorPieces())
            {
                if (armor.MainAffixCategory == ArmorAffixCategory.MaximumHp)
                    sum += armor.MainAffixValue;
            }

            return sum;
        }

        /// <summary>
        /// Effective Dash reuse lockout after equipped Thigh / DashLockoutReduction affixes
        /// (capped same-category fractional bonus applied as <c>base * (1 + capped)</c>).
        /// </summary>
        public float ComputeEffectiveDashLockoutSeconds(float baseLockoutSeconds)
        {
            float clamped = ComputeCappedSameCategoryFractionalBonus(ArmorAffixCategory.DashLockoutReduction);
            return ArmorDefinitionSO.ApplyDashLockoutReduction(baseLockoutSeconds, clamped);
        }

        /// <summary>
        /// Effective move-speed multiplier factor from Legs / MovementSpeed affixes:
        /// <c>1 + cappedCombined</c>.
        /// </summary>
        public float ComputeMovementSpeedAffixFactor()
        {
            float capped = ComputeCappedSameCategoryFractionalBonus(ArmorAffixCategory.MovementSpeed);
            return 1f + capped;
        }

        /// <summary>
        /// Effective additive critical-chance bonus from Head / CriticalChance affixes (capped).
        /// </summary>
        public float ComputeCriticalChanceAffixBonus()
        {
            return ComputeCappedSameCategoryFractionalBonus(ArmorAffixCategory.CriticalChance);
        }

        /// <summary>
        /// Theoretical Max HP = base + flat Chest Maximum HP affixes (§14.2 / T-14 cross-ref).
        /// </summary>
        public float ComputeMaxHealthWithArmorAffixes(float baseMaxHp)
        {
            return baseMaxHp + SumFlatMaximumHpAffix();
        }

        /// <summary>
        /// True when equipping <paramref name="category"/> into <paramref name="targetSlot"/>
        /// would collide with another equipped piece's Main Affix category (§14.2 distinct rule).
        /// </summary>
        public bool WouldDuplicateAffixCategory(ArmorSlot targetSlot, ArmorAffixCategory category)
        {
            if (category == ArmorAffixCategory.None)
                return false;

            foreach (ArmorDefinitionSO armor in EnumerateEquippedArmorPieces())
            {
                ArmorSlot occupied = FindSlotOfArmor(armor);
                if (occupied == targetSlot)
                    continue;
                if (armor.MainAffixCategory == category)
                    return true;
            }

            return false;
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
            headArmor = null;
            chestArmor = null;
            thighArmor = null;
            legsArmor = null;
        }

        private void SetArmorSlotInternal(ArmorSlot slot, ArmorDefinitionSO armor, bool clearOtherSlotsOfSameRef)
        {
            if (clearOtherSlotsOfSameRef && armor != null)
            {
                if (headArmor == armor && slot != ArmorSlot.Head)
                    headArmor = null;
                if (chestArmor == armor && slot != ArmorSlot.Chest)
                    chestArmor = null;
                if (thighArmor == armor && slot != ArmorSlot.Thigh)
                    thighArmor = null;
                if (legsArmor == armor && slot != ArmorSlot.Legs)
                    legsArmor = null;
            }

            switch (slot)
            {
                case ArmorSlot.Head:
                    headArmor = armor;
                    break;
                case ArmorSlot.Chest:
                    chestArmor = armor;
                    break;
                case ArmorSlot.Thigh:
                    thighArmor = armor;
                    break;
                case ArmorSlot.Legs:
                    legsArmor = armor;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(slot), slot, "Armor slot tidak valid.");
            }
        }

        /// <summary>
        /// Preserves sign while clamping absolute magnitude to <paramref name="cap"/> (e.g. −0.50 → −0.40).
        /// Used for Dash Lockout Reduction where the sheet value is negative.
        /// </summary>
        public static float ClampSignedFractionalBonus(float combinedFractionalBonus, float cap)
        {
            float absCap = Mathf.Abs(cap);
            if (combinedFractionalBonus > absCap)
                return absCap;
            if (combinedFractionalBonus < -absCap)
                return -absCap;
            return combinedFractionalBonus;
        }
    }
}
