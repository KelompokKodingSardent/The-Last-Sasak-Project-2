using TheLastSasak.Data;
using UnityEngine;

/// <summary>
/// Perfect Dodge validation authority (Re-make §5.2–5.3 / §45.3 / T-55).
/// Separate from Dash I-Frames: empty-space dashes never grant a counter opportunity.
/// Validates that a real attack would have intersected the pre-Dash hurtbox.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-15)]
public class PerfectDodgeValidator : MonoBehaviour
{
    [SerializeField] float validationWindowSeconds = CombatTaxonomy.PerfectDodgeValidationWindowSeconds;
    [SerializeField] float counterOpportunitySeconds = CombatTaxonomy.PerfectDodgeCounterOpportunitySeconds;
    [SerializeField] float projectileProbeRadius = 0.55f;

    ParryDodgeController parryDodge;
    CharacterController characterController;
    readonly Collider[] projectileOverlap = new Collider[16];

    Vector3 preDashCenter;
    float preDashRadius;
    float preDashHalfHeight;
    float validationRemaining;
    bool validating;
    bool awardedThisDash;
    int awardedAttackId;

    public bool IsValidating => validating && validationRemaining > 0f;
    public bool AwardedThisDash => awardedThisDash;
    public Vector3 PreDashHurtboxCenter => preDashCenter;

    void Awake()
    {
        parryDodge = GetComponent<ParryDodgeController>();
        characterController = GetComponent<CharacterController>();
        if (parryDodge == null)
            parryDodge = gameObject.AddComponent<ParryDodgeController>();
    }

    /// <summary>
    /// Captures the hurtbox at Dash start and opens the Perfect Dodge validation window.
    /// Must be called before <see cref="PlayerMotor.AddDash"/> displaces the capsule.
    /// Validation lasts at least the §5.3 window and covers the Dash I-Frame span so mid-dash
    /// negated hits can still prove pre-Dash intersection.
    /// </summary>
    public void BeginDashValidation(float dashIFrameDuration = 0f)
    {
        SnapshotHurtbox(out preDashCenter, out preDashRadius, out preDashHalfHeight);
        validationRemaining = Mathf.Max(0.01f, Mathf.Max(validationWindowSeconds, dashIFrameDuration));
        validating = true;
        awardedThisDash = false;
        awardedAttackId = 0;
    }

    public void EndDashValidation()
    {
        validating = false;
        validationRemaining = 0f;
    }

    /// <summary>
    /// Called when Dash I-Frames negate a direct attack at the current (dashed) position.
    /// Awards Perfect Dodge only if the same attack would have hit the pre-Dash hurtbox (§5.3 / §45.3).
    /// </summary>
    public void NotifyDirectAttackNegatedByIFrames(in DamageInfo info)
    {
        if (!validating || awardedThisDash)
            return;

        if (info.IsEnvironmentalHazard)
            return;

        if (info.AttackId != 0 && info.AttackId == awardedAttackId)
            return;

        if (!WouldAttackHitPreDashHurtbox(info.Instigator, info.AttackId))
            return;

        AwardPerfectDodge(info.Instigator, info.AttackId);
    }

    void FixedUpdate()
    {
        if (!validating)
            return;

        validationRemaining -= Time.fixedDeltaTime;
        if (validationRemaining <= 0f)
        {
            EndDashValidation();
            return;
        }

        if (awardedThisDash)
            return;

        if (TryValidateAgainstActiveAttacks(out GameObject source, out int attackId))
            AwardPerfectDodge(source, attackId);
    }

    void SnapshotHurtbox(out Vector3 center, out float radius, out float halfHeight)
    {
        if (characterController != null)
        {
            Transform t = characterController.transform;
            Vector3 worldCenter = t.TransformPoint(characterController.center);
            radius = Mathf.Max(0.1f, characterController.radius);
            float height = Mathf.Max(characterController.height, radius * 2f);
            halfHeight = Mathf.Max(0f, height * 0.5f - radius);
            center = worldCenter;
            return;
        }

        center = transform.position + Vector3.up;
        radius = 0.4f;
        halfHeight = 0.5f;
    }

    bool TryValidateAgainstActiveAttacks(out GameObject source, out int attackId)
    {
        source = null;
        attackId = 0;

        if (CombatDirector.Instance != null)
        {
            var enemies = CombatDirector.Instance.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBrain brain = enemies[i];
                if (brain == null)
                    continue;

                EnemyAttackController attack = brain.GetComponent<EnemyAttackController>();
                if (attack == null || !attack.IsHitboxActive)
                    continue;

                if (!attack.WouldIntersectHurtbox(preDashCenter, preDashRadius))
                    continue;

                source = attack.gameObject;
                attackId = attack.CurrentAttackId;
                return true;
            }
        }
        else
        {
            EnemyAttackController[] attacks = FindObjectsByType<EnemyAttackController>(FindObjectsSortMode.None);
            for (int i = 0; i < attacks.Length; i++)
            {
                EnemyAttackController attack = attacks[i];
                if (attack == null || !attack.IsHitboxActive)
                    continue;
                if (!attack.WouldIntersectHurtbox(preDashCenter, preDashRadius))
                    continue;

                source = attack.gameObject;
                attackId = attack.CurrentAttackId;
                return true;
            }
        }

        return TryValidateAgainstEnemyProjectiles(out source, out attackId);
    }

    bool TryValidateAgainstEnemyProjectiles(out GameObject source, out int attackId)
    {
        source = null;
        attackId = 0;

        float probe = preDashRadius + projectileProbeRadius;
        int count = Physics.OverlapSphereNonAlloc(
            preDashCenter,
            probe + preDashHalfHeight,
            projectileOverlap,
            ~0,
            QueryTriggerInteraction.Collide);

        for (int i = 0; i < count; i++)
        {
            Collider col = projectileOverlap[i];
            if (col == null)
                continue;

            Projectile projectile = col.GetComponentInParent<Projectile>();
            if (projectile == null || projectile.FromPlayer)
                continue;

            Vector3 closest = col.ClosestPoint(preDashCenter);
            if ((closest - preDashCenter).sqrMagnitude > probe * probe)
                continue;

            // Empty-space guard: projectile must still be inbound toward the pre-dash capsule.
            source = projectile.gameObject;
            attackId = 0;
            return true;
        }

        return false;
    }

    bool WouldAttackHitPreDashHurtbox(GameObject instigator, int attackId)
    {
        if (instigator == null)
            return false;

        EnemyAttackController attack = instigator.GetComponentInParent<EnemyAttackController>();
        if (attack != null)
            return attack.WouldIntersectHurtbox(preDashCenter, preDashRadius);

        Projectile projectile = instigator.GetComponentInParent<Projectile>();
        if (projectile != null && !projectile.FromPlayer)
        {
            float dist = Vector3.Distance(projectile.transform.position, preDashCenter);
            return dist <= preDashRadius + projectileProbeRadius + 0.35f;
        }

        // Fallback: if an attack reached the player while I-frames were up and we still have
        // a live validation window, require the instigator to be within a short threat radius
        // of the pre-dash capsule so empty-space dashes never reward.
        float threatRadius = preDashRadius + 2.5f;
        return (instigator.transform.position - preDashCenter).sqrMagnitude <= threatRadius * threatRadius;
    }

    void AwardPerfectDodge(GameObject source, int attackId)
    {
        if (awardedThisDash)
            return;

        awardedThisDash = true;
        awardedAttackId = attackId;
        validating = false;
        validationRemaining = 0f;

        if (parryDodge == null)
            parryDodge = GetComponent<ParryDodgeController>();

        parryDodge?.OpenCounterOpportunity(
            CounterOpportunityKind.PerfectDodge,
            source,
            counterOpportunitySeconds);
    }
}
