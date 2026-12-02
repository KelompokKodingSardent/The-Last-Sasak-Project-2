using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Enemy.Combat;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Player.Health;
using TheLastSasak.Player.Stats;
using UnityEngine;

/// <summary>
/// Sole gameplay authority for HP writes (Re-make §11.1 / §46.3 / §47#6).
/// RenameInPlace from CombatResolver — script GUID preserved.
/// Pipeline: Source → Base → A → Additive → Crit → Target State → Resistance → Boss Phase → Final.
/// Poise is resolved independently (§12.1) and never inferred from HP crit.
/// </summary>
public class DamageResolver : MonoBehaviour
{
    public static DamageResolver Instance { get; private set; }

    /// <summary>True while Resolve is applying HP — Health.TakeDamage allows only this path.</summary>
    public static int ResolvingDepth { get; private set; }

    /// <summary>Diagnostics-only bypass (TLSDebugMenu). Gameplay must stay false.</summary>
    public static bool AllowDirectTakeDamage { get; set; }

    ParryResolver _parryResolver;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        _parryResolver = GetComponent<ParryResolver>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public DamageResult Resolve(IDamageable target, DamageInfo info)
    {
        if (target == null)
            return DamageResult.Ignored;

        // §2.3 Zero Body-Contact Damage — body colliders never deal damage.
        if (info.IsBodyContactDamage)
            return DamageResult.Ignored;

        MonoBehaviour targetBehaviour = target as MonoBehaviour;
        GameObject targetObject = targetBehaviour != null ? targetBehaviour.gameObject : null;

        if (_parryResolver != null && targetObject != null)
        {
            ParryResolveResult parry = _parryResolver.Resolve(targetObject, in info);
            if (parry.Kind == ParryResolveKind.PerfectParry)
            {
                NotifyParryAuthority(targetObject, info.Instigator, parry);
                ApplyPerfectParrySideEffects(targetObject, info, parry);
                return DamageResult.Parried();
            }

            if (parry.Kind == ParryResolveKind.NormalGuard)
            {
                NotifyParryAuthority(targetObject, info.Instigator, parry);
                ApplyNormalGuardSideEffects(targetObject, info, parry);
                info.Amount *= parry.GuardDamageTakenMultiplier > 0f
                    ? parry.GuardDamageTakenMultiplier
                    : CombatTaxonomy.NormalGuardDamageTakenMultiplier;
                // Continue into the damage pipeline with reduced amount (no counter).
            }
            // Bypass / None → full pipeline.
        }

        BossPhaseController bossPhase = targetObject != null
            ? targetObject.GetComponentInParent<BossPhaseController>()
            : null;

        if (bossPhase != null && bossPhase.IsDamageReceptionDisabled)
            return DamageResult.Blocked;

        // --- §11.1 pipeline ---
        if (info.Instigator != null)
        {
            PlayerStatController attackerStats = info.Instigator.GetComponent<PlayerStatController>();
            if (attackerStats != null)
            {
                info.Amount = attackerStats.ComputeOutgoingDamage(info.Amount);
                info.Stagger *= attackerStats.FinalStaggerMultiplier;
                if (info.PoiseDamage > 0f)
                    info.PoiseDamage *= attackerStats.FinalStaggerMultiplier;
            }
        }

        AutoDetectTargetState(ref info, targetObject);
        ApplyActiveAnomalyMarkModifiers(ref info, targetObject);

        float targetTypeModifier = CombatCalculator.GetTirtaSuciTargetModifier(
            info.ApplyTirtaSuciVsWishaKarat && IsWishaKaratTarget(targetObject));

        float finalDamage = CombatCalculator.ComputeFinalDamage(in info, targetTypeModifier);

        if (targetObject != null)
        {
            PlayerStatController defenderStats = targetObject.GetComponent<PlayerStatController>();
            if (defenderStats != null)
                finalDamage = defenderStats.ComputeIncomingDamage(finalDamage);
        }

        bool triggeredPhaseGate = false;
        if (bossPhase != null)
        {
            if (target is Health healthForGate)
            {
                finalDamage = bossPhase.ClampDamageForPhaseThreshold(
                    healthForGate, finalDamage, out triggeredPhaseGate);
            }
            else if (target is EnemyHealthPoise enemyForGate)
            {
                finalDamage = bossPhase.ClampDamageForPhaseThreshold(
                    enemyForGate.CurrentHealth,
                    enemyForGate.MaxHealth,
                    finalDamage,
                    out triggeredPhaseGate);
            }
            else if (targetObject != null)
            {
                Health healthFallback = targetObject.GetComponentInParent<Health>();
                if (healthFallback != null)
                {
                    finalDamage = bossPhase.ClampDamageForPhaseThreshold(
                        healthFallback, finalDamage, out triggeredPhaseGate);
                }
            }
        }

        info.Amount = Mathf.Max(0f, finalDamage);

        float finalPoise = CombatCalculator.ComputeFinalPoiseDamage(in info);

        ResolvingDepth++;
        DamageResult result;
        try
        {
            result = target.TakeDamage(info);
        }
        finally
        {
            ResolvingDepth = Mathf.Max(0, ResolvingDepth - 1);
        }

        if (triggeredPhaseGate && result.Outcome == DamageOutcome.Applied)
        {
            result.Outcome = DamageOutcome.PhaseGated;
            result.TriggeredBossPhaseGate = true;
            bossPhase?.NotifyPhaseGateTriggered();
        }

        if (result.Outcome == DamageOutcome.Applied
            || result.Outcome == DamageOutcome.Killed
            || result.Outcome == DamageOutcome.PhaseGated)
        {
            if (targetObject != null && finalPoise > 0f)
            {
                EnemyHealthPoise enemyPoise = targetObject.GetComponentInParent<EnemyHealthPoise>();
                if (enemyPoise != null)
                {
                    result.AppliedPoiseDamage = enemyPoise.ApplyPoiseDamage(finalPoise);
                }
                else
                {
                    StaggerComponent stagger = targetObject.GetComponentInParent<StaggerComponent>();
                    stagger?.Add(finalPoise);
                    result.AppliedPoiseDamage = finalPoise;
                }
            }

            CombatFeedbackRouter.EmitHitFeedback(info, result, targetObject);

            // §16.3 step 1 already resolved above — apply / refresh / Disorder Marks after direct HP.
            TryProcessAnomalyMarkApplication(targetObject, in info, finalDamage);
        }

        return result;
    }

    /// <summary>
    /// Reads active Mark for Tirta Suci R_target (§11.3) and Belerang poise MarkMod (§12.1 / §16.2).
    /// </summary>
    static void ApplyActiveAnomalyMarkModifiers(ref DamageInfo info, GameObject targetObject)
    {
        if (targetObject == null)
            return;

        AnomalyMarkController mark = AnomalyMarkController.FindOn(targetObject);
        if (mark == null || !mark.HasActiveMark)
            return;

        if (mark.HasTirtaSuciMark)
            info.ApplyTirtaSuciVsWishaKarat = true;

        if (mark.HasBelerangMark)
        {
            float belerangMod = mark.GetBelerangPoiseModifier();
            if (info.MarkPoiseModifier <= 0f || Mathf.Approximately(info.MarkPoiseModifier, 1f))
                info.MarkPoiseModifier = belerangMod;
            else
                info.MarkPoiseModifier *= belerangMod;
        }
    }

    /// <summary>
    /// §16.3 — after direct HP damage, route Mark application through <see cref="DisorderResolver"/>.
    /// </summary>
    static void TryProcessAnomalyMarkApplication(GameObject targetObject, in DamageInfo info, float resolvedHpDamage)
    {
        if (targetObject == null || info.SkipAnomalyMarkProcessing)
            return;
        if (info.AnomalyElementToApply == AnomalyElement.None)
            return;

        DisorderResolver disorder = DisorderResolver.Instance;
        if (disorder == null)
            return;

        float petirBase = resolvedHpDamage > 0f ? resolvedHpDamage : info.Amount;
        disorder.ProcessMarkApplication(targetObject, in info, petirBase);
    }

    static void NotifyParryAuthority(GameObject defender, GameObject instigator, ParryResolveResult parry)
    {
        ParryDodgeController authority = defender.GetComponent<ParryDodgeController>();
        if (authority != null)
        {
            authority.NotifyIncomingResolved(instigator, parry);
            return;
        }

#pragma warning disable CS0618
        defender.GetComponent<ParryController>()?.OnParrySuccess(instigator);
#pragma warning restore CS0618
    }

    void ApplyPerfectParrySideEffects(GameObject defender, in DamageInfo info, ParryResolveResult parry)
    {
        defender.GetComponent<ArtifactController>()?.NotifyParrySuccess(info.Instigator);

        if (parry.Parryable != null)
            parry.Parryable.OnParried(defender.transform, ParryInteractionKind.PerfectParry);
        else if (info.Instigator != null)
        {
            IParryable fallback = ParryResolver.FindParryable(info.Instigator);
            fallback?.OnParried(defender.transform, ParryInteractionKind.PerfectParry);
        }

        ApplyPerfectParryPoiseToAttacker(info);
        CombatFeedbackRouter.EmitParryFeedback(defender, info.Instigator);
    }

    void ApplyNormalGuardSideEffects(GameObject defender, in DamageInfo info, ParryResolveResult parry)
    {
        // Reflectable projectiles are destroyed (not reflected) on Normal Guard (§8.3).
        if (parry.ThreatClass == AttackThreatClass.ReflectableProjectile && info.Instigator != null)
        {
            Projectile projectile = info.Instigator.GetComponent<Projectile>();
            projectile?.ForceDespawn();
        }
        else if (parry.Parryable != null)
        {
            parry.Parryable.OnParried(defender.transform, ParryInteractionKind.NormalGuard);
        }
    }

    static void ApplyPerfectParryPoiseToAttacker(in DamageInfo info)
    {
        if (info.Instigator == null)
            return;

        float basePoise = info.PoiseDamage > 0f ? info.PoiseDamage : info.Stagger;
        if (basePoise <= 0f)
            return;

        float poise = basePoise * CombatTaxonomy.PerfectParryPoiseDamageMultiplier;
        EnemyHealthPoise enemyPoise = info.Instigator.GetComponentInParent<EnemyHealthPoise>();
        if (enemyPoise != null)
        {
            enemyPoise.ApplyPoiseDamage(poise);
            return;
        }

        // EnemyAttackController / EnemyBrain already apply pattern.parryStaggerBonus via OnParried.
        // Only add raw poise when no attack controller is present.
        if (info.Instigator.GetComponentInParent<EnemyAttackController>() != null)
            return;

        StaggerComponent stagger = info.Instigator.GetComponentInParent<StaggerComponent>();
        stagger?.Add(poise, true);
    }

    public DamageResult Resolve(Collider targetCollider, DamageInfo info)
    {
        if (targetCollider == null)
            return DamageResult.Ignored;

        return Resolve(ResolveDamageable(targetCollider.transform), info);
    }

    public DamageResult Resolve(GameObject targetObject, DamageInfo info)
    {
        if (targetObject == null)
            return DamageResult.Ignored;

        return Resolve(ResolveDamageable(targetObject.transform), info);
    }

    /// <summary>
    /// Prefers player/enemy authorities over legacy <see cref="Health"/> when both implement IDamageable.
    /// </summary>
    public static IDamageable ResolveDamageable(Transform root)
    {
        if (root == null)
            return null;

        PlayerHealthComponent playerHealth = root.GetComponentInParent<PlayerHealthComponent>();
        if (playerHealth != null)
            return playerHealth;

        EnemyHealthPoise enemyHealth = root.GetComponentInParent<EnemyHealthPoise>();
        if (enemyHealth != null)
            return enemyHealth;

        return root.GetComponentInParent<IDamageable>();
    }

    private static void AutoDetectTargetState(ref DamageInfo info, GameObject targetObject)
    {
        if (info.TargetState != DamageTargetState.Normal || targetObject == null)
            return;

        EnemyHealthPoise enemyPoise = targetObject.GetComponentInParent<EnemyHealthPoise>();
        if (enemyPoise != null && enemyPoise.IsStunned)
        {
            info.TargetState = DamageTargetState.Stunned;
            return;
        }

        StaggerComponent stagger = targetObject.GetComponentInParent<StaggerComponent>();
        if (stagger != null && stagger.IsStaggerBroken)
            info.TargetState = DamageTargetState.Stunned;
    }

    private static bool IsWishaKaratTarget(GameObject targetObject)
    {
        if (targetObject == null)
            return false;

        // All combat enemies are Wisha Karat (Re-make narrative) — Tirta R_target applies while Mark active.
        if (targetObject.GetComponentInParent<EnemyHealthPoise>() != null)
            return true;
        if (targetObject.GetComponentInParent<EnemyBrain>() != null)
            return true;

        try
        {
            return targetObject.CompareTag("Enemy");
        }
        catch (UnityException)
        {
            return false;
        }
    }
}
