namespace TheLastSasak.Items.Modifiers
{
    /// <summary>
    /// Player / equipment stat channels. Append new values only — never reorder
    /// (OWNERSHIP_MAP §5 serialization rule).
    /// </summary>
    public enum StatType
    {
        MaxHealth = 0,
        AttackDamage = 1,
        AttackSpeed = 2,
        DamageReduction = 3,
        PoiseResistance = 4,
        KnockbackResistance = 5,
        MoveSpeed = 6,
        StaminaRegen = 7,
        /// <summary>Remake §14.2 Head affix channel (fractional crit chance, e.g. +0.12).</summary>
        CriticalChance = 8,
        /// <summary>
        /// Remake §14.2 Thigh affix channel. Multiplicative value is applied as
        /// <c>lockout * (1 + value)</c> (baseline −0.15 → 0.85× Dash reuse lockout).
        /// </summary>
        DashLockoutReduction = 9
    }

    public enum ModifierOperation
    {
        Additive,       // Base + Value
        Multiplicative, // * (1 + Value) atau faktor pengali sesuai konvensi PlayerStatController
        Override        // Mengganti nilai akhir (gunakan hanya untuk kondisi khusus)
    }
}