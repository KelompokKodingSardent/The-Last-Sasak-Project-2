using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Central combat math for The Last Sasak balance sheet.
    /// Defense mitigation: DEF / (DEF + 50). Weapon upgrades: +12% BaseDamage per level (max 10).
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
    }
}
