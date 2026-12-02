using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Central combat math for The Last Sasak balance sheet.
    /// Defense mitigation: DEF / (DEF + 50). Weapon upgrades: +12% BaseDamage per level (max 10).
    /// Final HP formula §11.1: Base × A × (1+ΣAdd) × C × S × R_target × P_boss.
    /// Final Poise formula §12.1: BasePoise × AttackPoiseMult × WeaponPoiseMod × MarkMod.
    /// </summary>
    public static class CombatCalculator
    {
        public const float BaseHP = 100f;
        public const float BaseATK = 5f;
        public const float BaseSTR = 10f;
        public const float BaseDEF = 5f;
        public const float BaseMoveSpeed = 5.0f;
        public const float BaseAttackSpeed = 1.0f;

        public const float DefenseConstant = 50f;
        public const float WeaponUpgradeDamagePerLevel = 0.12f;
        public const int MaxWeaponUpgradeLevel = 10;

        public const float TargetStateNormalMultiplier = 1.00f;
        public const float TargetStateStunnedMultiplier = 1.50f;
        public const float TargetStateBackstabMultiplier = 1.50f;

        /// <summary>DamageReduction = DEF / (DEF + 50).</summary>
        public static float GetDamageReduction(float defense)
        {
            float def = Mathf.Max(0f, defense);
            return def / (def + DefenseConstant);
        }

        public static float ApplyDefenseMitigation(float rawDamage, float defense)
        {
            float reduction = GetDamageReduction(defense);
            return Mathf.Max(0f, rawDamage * (1f - reduction));
        }

        /// <summary>RawHit = (BaseATK + WeaponBaseDamage) * (1 + TotalModSTR) * CritMultiplierIfCrit.</summary>
        public static float CalculateOutgoingHitDamage(
            float weaponBaseDamage,
            float totalModSTR,
            bool isCrit,
            float critMultiplier,
            float baseAtk = BaseATK)
        {
            float raw = (baseAtk + Mathf.Max(0f, weaponBaseDamage)) * (1f + totalModSTR);
            if (isCrit)
                raw *= Mathf.Max(1f, critMultiplier);
            return raw;
        }

        /// <summary>Raw DPS = WeaponBaseDamage * EffectiveAttackSpeed * (1 + CritChance * (CritMultiplier - 1)).</summary>
        public static float CalculateRawDps(
            float weaponBaseDamage,
            float attackSpeed,
            float critChance,
            float critMultiplier)
        {
            float critFactor = 1f + Mathf.Clamp01(critChance) * (Mathf.Max(1f, critMultiplier) - 1f);
            return Mathf.Max(0f, weaponBaseDamage) * Mathf.Max(0.01f, attackSpeed) * critFactor;
        }

        /// <summary>Upgrade cost for level n (1..10): Round(100 * 1.4^(n-1)).</summary>
        public static int GetUpgradeCost(int upgradeLevel)
        {
            int n = Mathf.Clamp(upgradeLevel, 1, MaxWeaponUpgradeLevel);
            return Mathf.RoundToInt(100f * Mathf.Pow(1.4f, n - 1));
        }

        public static int GetCumulativeUpgradeCost(int upToLevelInclusive)
        {
            int total = 0;
            int max = Mathf.Clamp(upToLevelInclusive, 0, MaxWeaponUpgradeLevel);
            for (int n = 1; n <= max; n++)
                total += GetUpgradeCost(n);
            return total;
        }

        /// <summary>Scaled weapon damage after upgrade levels (each level +12% of base).</summary>
        public static float GetUpgradedWeaponDamage(float baseDamage, int upgradeLevel)
        {
            int level = Mathf.Clamp(upgradeLevel, 0, MaxWeaponUpgradeLevel);
            return baseDamage * (1f + WeaponUpgradeDamagePerLevel * level);
        }

        public static readonly int[] UpgradeCostTable =
        {
            100, 140, 196, 274, 384, 538, 753, 1054, 1476, 2066
        };

        public const int CumulativeUpgradeCost = 6981;

        /// <summary>
        /// §11.2 — Stun and Backstab are non-stacking; use the highest applicable multiplier.
        /// </summary>
        public static float GetTargetStateMultiplier(DamageTargetState state)
        {
            switch (state)
            {
                case DamageTargetState.Stunned:
                    return TargetStateStunnedMultiplier;
                case DamageTargetState.Backstab:
                    return TargetStateBackstabMultiplier;
                default:
                    return TargetStateNormalMultiplier;
            }
        }

        public static float GetTargetStateMultiplier(bool isStunned, bool isBackstab)
        {
            if (isStunned || isBackstab)
                return TargetStateStunnedMultiplier;
            return TargetStateNormalMultiplier;
        }

        /// <summary>§11.3 Tirta Suci R_target vs Wisha Karat.</summary>
        public static float GetTirtaSuciTargetModifier(bool applyVsWishaKarat)
        {
            return applyVsWishaKarat
                ? CombatTaxonomy.TirtaSuciTargetModifierVsWishaKarat
                : CombatTaxonomy.TirtaSuciTargetModifierDefault;
        }

        /// <summary>
        /// FinalDamage = BaseWeaponDamage × A × (1 + ΣAdditiveBonuses) × C × S × R_target × P_boss
        /// </summary>
        public static float ComputeFinalDamage(
            float baseWeaponDamage,
            float attackMultiplier,
            float additiveBonusSum,
            float criticalMultiplier,
            float targetStateMultiplier,
            float targetTypeModifier,
            float bossPhaseModifier)
        {
            float a = attackMultiplier > 0f ? attackMultiplier : 1f;
            float c = criticalMultiplier > 0f ? criticalMultiplier : 1f;
            float s = targetStateMultiplier > 0f ? targetStateMultiplier : 1f;
            float r = targetTypeModifier > 0f ? targetTypeModifier : 1f;
            float p = bossPhaseModifier > 0f ? bossPhaseModifier : 1f;
            float additive = 1f + additiveBonusSum;
            return Mathf.Max(0f, baseWeaponDamage * a * additive * c * s * r * p);
        }

        public static float ComputeFinalDamage(in DamageInfo info, float targetTypeModifier)
        {
            float crit = info.IsCritical
                ? Mathf.Max(1f, info.CriticalMultiplier > 0f ? info.CriticalMultiplier : 1f)
                : 1f;

            return ComputeFinalDamage(
                info.Amount,
                info.AttackMultiplier > 0f ? info.AttackMultiplier : 1f,
                info.AdditiveBonusSum,
                crit,
                GetTargetStateMultiplier(info.TargetState),
                targetTypeModifier,
                info.BossPhaseModifier > 0f ? info.BossPhaseModifier : 1f);
        }

        /// <summary>
        /// FinalPoiseDamage = BaseWeaponPoiseDamage × AttackPoiseMultiplier × WeaponPoiseModifier × MarkModifier
        /// Critical HP does not automatically increase poise (§12.1).
        /// </summary>
        public static float ComputeFinalPoiseDamage(
            float baseWeaponPoiseDamage,
            float attackPoiseMultiplier,
            float weaponPoiseModifier,
            float markModifier)
        {
            float a = attackPoiseMultiplier > 0f ? attackPoiseMultiplier : 1f;
            float w = weaponPoiseModifier > 0f ? weaponPoiseModifier : 1f;
            float m = markModifier > 0f ? markModifier : 1f;
            return Mathf.Max(0f, baseWeaponPoiseDamage * a * w * m);
        }

        public static float ComputeFinalPoiseDamage(in DamageInfo info)
        {
            float basePoise = info.PoiseDamage > 0f ? info.PoiseDamage : info.Stagger;
            return ComputeFinalPoiseDamage(
                basePoise,
                info.PoiseAttackMultiplier > 0f ? info.PoiseAttackMultiplier : 1f,
                info.WeaponPoiseModifier > 0f ? info.WeaponPoiseModifier : 1f,
                info.MarkPoiseModifier > 0f ? info.MarkPoiseModifier : 1f);
        }
    }
}
