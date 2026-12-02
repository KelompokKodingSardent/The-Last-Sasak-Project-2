using TheLastSasak.Data;
using UnityEngine;

/// <summary>
/// Incoming damage packet for <see cref="DamageResolver"/> (Re-make §11.1).
/// <see cref="Amount"/> is treated as Base Weapon Damage entering the pipeline;
/// the resolver writes the final HP amount back before applying.
/// Poise is carried separately and resolved independently (§12.1).
/// </summary>
public enum DamageTargetState
{
    Normal = 0,
    Stunned = 1,
    Backstab = 2
}

public struct DamageInfo
{
    public float Amount;
    public GameObject Instigator;
    public Transform HitPoint;
    public bool CanBeParried;
    public float Stagger;
    public int AttackId;

    /// <summary>Attack multiplier A (default 1).</summary>
    public float AttackMultiplier;

    /// <summary>Sum of additive bonuses Σ (e.g. 0.15 = +15%).</summary>
    public float AdditiveBonusSum;

    public bool IsCritical;
    public float CriticalMultiplier;

    public DamageTargetState TargetState;

    /// <summary>Independent poise/stagger packet (§12.1). When &lt;= 0, falls back to <see cref="Stagger"/>.</summary>
    public float PoiseDamage;

    public float PoiseAttackMultiplier;
    public float WeaponPoiseModifier;
    public float MarkPoiseModifier;

    /// <summary>When true, apply Tirta Suci R_target vs Wisha Karat (§11.3).</summary>
    public bool ApplyTirtaSuciVsWishaKarat;

    /// <summary>Explicit environmental / hazard token (still must go through DamageResolver).</summary>
    public bool IsEnvironmentalHazard;

    /// <summary>Boss phase outgoing modifier P_boss (default 1).</summary>
    public float BossPhaseModifier;

    /// <summary>
    /// When true, skip Shield absorption (§11.7). Default false — Shield absorbs eligible damage first.
    /// </summary>
    public bool IgnoresShield;

    /// <summary>
    /// When true, <see cref="ThreatClass"/> was authored explicitly; otherwise
    /// <see cref="CombatTaxonomy.InferThreatClass"/> derives it (§8.3).
    /// </summary>
    public bool HasThreatClass;

    /// <summary>Incoming threat classification for Parry / Guard (§8.3).</summary>
    public AttackThreatClass ThreatClass;

    /// <summary>Marks a cinematic boss parry opportunity attack (§8.3 / §9.1).</summary>
    public bool IsCinematicBossAttack;

    /// <summary>
    /// Anomaly Mark element to apply after direct HP resolves (§16.1–16.3 / T-62).
    /// <see cref="AnomalyElement.None"/> skips Mark application.
    /// </summary>
    public AnomalyElement AnomalyElementToApply;

    /// <summary>
    /// When true, <see cref="DamageResolver"/> skips Mark / Disorder processing
    /// (Anomaly DoT, Petir bounce, Disorder AoE packets).
    /// </summary>
    public bool SkipAnomalyMarkProcessing;

    /// <summary>
    /// §2.3 Zero Body-Contact Damage — when true, <see cref="DamageResolver"/> / Health
    /// authorities ignore the packet. Body colliders must never set this and deal damage;
    /// use Active Hitbox, authorized projectile, or explicit environmental hazard instead.
    /// </summary>
    public bool IsBodyContactDamage;

    public static DamageInfo Create(float amount, GameObject instigator, bool canBeParried = true)
    {
        return new DamageInfo
        {
            Amount = amount,
            Instigator = instigator,
            CanBeParried = canBeParried,
            AttackId = 0,
            AttackMultiplier = 1f,
            AdditiveBonusSum = 0f,
            IsCritical = false,
            CriticalMultiplier = 1f,
            TargetState = DamageTargetState.Normal,
            PoiseDamage = 0f,
            PoiseAttackMultiplier = 1f,
            WeaponPoiseModifier = 1f,
            MarkPoiseModifier = 1f,
            ApplyTirtaSuciVsWishaKarat = false,
            IsEnvironmentalHazard = false,
            BossPhaseModifier = 1f,
            IgnoresShield = false,
            HasThreatClass = false,
            ThreatClass = AttackThreatClass.StandardParryableMelee,
            IsCinematicBossAttack = false,
            AnomalyElementToApply = AnomalyElement.None,
            SkipAnomalyMarkProcessing = false,
            IsBodyContactDamage = false
        };
    }
}
