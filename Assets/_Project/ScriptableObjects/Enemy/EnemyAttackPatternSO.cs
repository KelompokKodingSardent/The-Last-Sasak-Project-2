using System;
using System.Collections.Generic;
using TheLastSasak.Data;
using UnityEngine;

public enum TelegraphShape
{
    Cone,
    Circle,
    Line,
    TargetedZone
}

public enum AttackDeliveryType
{
    Melee,
    Projectile,
    TargetedZone,
    SupportEmpower
}

[Serializable]
public class AttackSwingStep
{
    [Header("Tipe Eksekusi (Phase 3)")]
    public AttackDeliveryType deliveryType = AttackDeliveryType.Melee;

    [Header("Timing (Detik)")]
    [Tooltip("Durasi peringatan visual di lantai sebelum serangan dimulai")]
    public float telegraphDuration = 0.45f;
    [Tooltip("Durasi ancang-ancang animasi setelah telegraph selesai")]
    public float startupDuration = 0.12f;
    [Tooltip("Durasi hitbox aktif / pelepasan serangan")]
    public float executionDuration = 0.10f;
    [Tooltip("Jeda setelah tahap ini selesai")]
    public float recoveryDuration = 0.35f;

    [Header("Area & Telegraph")]
    public TelegraphShape telegraphShape = TelegraphShape.Cone;
    public float range = 2.2f;
    [Range(15f, 360f)]
    public float angle = 95f;
    public float width = 1.2f;

    [Header("Combat & Movement")]
    public float damageMultiplier = 1.0f;
    public float staggerDamage = 15f;
    [Tooltip("Dorongan maju (+) atau mundur/retreat (-) saat startup")]
    public float lungeDistance = 0.6f;
    public float lungeDuration = 0.12f;
    public bool lockRotationOnStartup = true;

    [Header("Phase 3 — Projectile Settings (Ranger)")]
    [Min(1)] public int projectileCount = 1;
    [Range(0f, 120f)] public float projectileSpreadAngle = 18f;

    [Header("Phase 3 — Targeted Zone / Hazard (Ranger & Controller)")]
    public float zoneRadius = 2.0f;
    [Tooltip("0 = ledakan instan saat execution (Ground Mark), >0 = hazard bertahan di arena")]
    public float zonePersistDuration = 0f;
    public float zoneTickInterval = 0.65f;
    public bool trackPlayerDuringTelegraph = true;
    [Tooltip("Opsional: prefab VFX hazard. Jika kosong, memakai visual ground zone otomatis")]
    public GameObject customHazardPrefab;

    [Header("Phase 3 — Support Empower (Controller)")]
    public float empowerRadius = 7.5f;
    public float empowerDuration = 5.0f;
    public float empowerSpeedMultiplier = 1.25f;
    public float empowerDamageMultiplier = 1.20f;
}

[CreateAssetMenu(fileName = "NewAttackPattern", menuName = "TheLastSasak/Combat/Enemy Attack Pattern")]
public class EnemyAttackPatternSO : ScriptableObject
{
    [Header("Identitas Pattern")]
    public string patternName = "Quick Slash";
    [Range(1, 100)]
    public int selectionWeight = 50;
    public float cooldown = 1.5f;

    [Header("Syarat Jarak (Approach)")]
    public float minTriggerRange = 0.5f;
    public float maxTriggerRange = 2.4f;

    [Header("Aturan Interaksi Player")]
    public bool canBeParried = true;
    public float parryStaggerBonus = 35f;
    public float baseDamage = 12f;

    [Header("Rangkaian Tahap Serangan (1 = Single, 2+ = Combo/Burst)")]
    public List<AttackSwingStep> swings = new List<AttackSwingStep>();

    [Header("Post-Attack Reposition")]
    public bool repositionAfterAttack = false;
    public float repositionDistance = 1.8f;

    [Header("Phase 4 — Multi-Stage Gate & Attack Chain")]
    [Min(1)] public int minBossPhase = 1;
    [Min(1)] public int maxBossPhase = 99;
    [Tooltip("Opsional: pattern lanjutan yang langsung dieksekusi setelah recovery tanpa kembali ke Approach")]
    public EnemyAttackPatternSO chainFollowUpPattern;
    [Range(0f, 1f)] public float chainFollowUpChance = 0f;
    [Min(1)] public int chainRequiredPhase = 1;

    // -------------------------------------------------------------------------
    // Remake §20 attack pattern contract (T-19)
    // -------------------------------------------------------------------------

    [Header("Remake Attack Contract (§20 / §8)")]
    [Tooltip("Threat class for Parry / Guard / Reflect resolution.")]
    [SerializeField] private AttackThreatClass remakeThreatClass = AttackThreatClass.StandardParryableMelee;

    [Tooltip("Multi-channel telegraph readability class (color is never sole cue).")]
    [SerializeField] private TelegraphClass remakeTelegraphClass = TelegraphClass.Parryable;

    [Tooltip("Geometric telegraph indicator shape for remake readability.")]
    [SerializeField] private TelegraphShapeType remakeTelegraphShapeType = TelegraphShapeType.Cone;

    [Tooltip("True when this pattern is a Vertical Slice Level 1 authored attack.")]
    [SerializeField] private bool isVerticalSliceLevel1Pattern;

    [Tooltip("Light knockback on valid hit (Acid Komodo Bite §20.1).")]
    [SerializeField] private float lightKnockbackOnHit;

    [Tooltip("Babirusa §20.2: Stun duration when charge collides with designated pillars.")]
    [SerializeField] private float pillarCollisionStunSeconds;

    [Tooltip("Concrete Orangutan §20.3: projectile is reflectable by Parry.")]
    [SerializeField] private bool projectileReflectableByParry;

    public AttackThreatClass RemakeThreatClass => remakeThreatClass;
    public TelegraphClass RemakeTelegraphClass => remakeTelegraphClass;
    public TelegraphShapeType RemakeTelegraphShapeType => remakeTelegraphShapeType;
    public bool IsVerticalSliceLevel1Pattern => isVerticalSliceLevel1Pattern;
    public float LightKnockbackOnHit => lightKnockbackOnHit;
    public float PillarCollisionStunSeconds => pillarCollisionStunSeconds;
    public bool ProjectileReflectableByParry => projectileReflectableByParry;

    /// <summary>
    /// Editor / generator write path for remake Level 1 attack patterns (§20.1–20.4).
    /// Configures a single swing with the authored telegraph duration and remake threat/readability.
    /// </summary>
    public void EditorConfigureRemakeLevel1Pattern(
        string name,
        float authoredBaseDamage,
        float telegraphDurationSeconds,
        AttackDeliveryType delivery,
        TelegraphShape legacyShape,
        TelegraphShapeType shapeType,
        AttackThreatClass threat,
        TelegraphClass telegraphClass,
        float rangeMeters,
        float angleDegrees,
        float widthMeters,
        float knockback,
        float pillarStunSeconds,
        bool reflectableProjectile,
        float minRange,
        float maxRange,
        float patternCooldown)
    {
        patternName = name;
        baseDamage = authoredBaseDamage;
        selectionWeight = 100;
        cooldown = patternCooldown;
        minTriggerRange = minRange;
        maxTriggerRange = maxRange;
        canBeParried = threat != AttackThreatClass.UnparryableAttack
                       && threat != AttackThreatClass.EnvironmentalHazard;
        remakeThreatClass = threat;
        remakeTelegraphClass = telegraphClass;
        remakeTelegraphShapeType = shapeType;
        isVerticalSliceLevel1Pattern = true;
        lightKnockbackOnHit = Mathf.Max(0f, knockback);
        pillarCollisionStunSeconds = Mathf.Max(0f, pillarStunSeconds);
        projectileReflectableByParry = reflectableProjectile;

        if (swings == null)
            swings = new List<AttackSwingStep>();
        swings.Clear();

        var step = new AttackSwingStep
        {
            deliveryType = delivery,
            telegraphDuration = telegraphDurationSeconds,
            startupDuration = 0.10f,
            executionDuration = 0.12f,
            recoveryDuration = 0.30f,
            telegraphShape = legacyShape,
            range = rangeMeters,
            angle = angleDegrees,
            width = widthMeters,
            damageMultiplier = 1f,
            staggerDamage = authoredBaseDamage,
            lungeDistance = delivery == AttackDeliveryType.Melee ? 0.55f : 0f,
            lungeDuration = 0.10f,
            lockRotationOnStartup = true,
            projectileCount = delivery == AttackDeliveryType.Projectile ? 1 : 1,
            projectileSpreadAngle = 0f,
            zoneRadius = 0f,
            zonePersistDuration = 0f,
            trackPlayerDuringTelegraph = delivery == AttackDeliveryType.Projectile
        };

        swings.Add(step);
    }
}