using System;
using System.Collections;
using TheLastSasak.Data;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Player.Stats;
using TheLastSasak.Presentation;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Sole Parry (+ Dash/Dodge host) authority on Player Root (Re-make §8.1–8.5 / §45.2 / T-54).
/// One Parry activation processes at most one incoming attack. Dash displacement stays on
/// <see cref="PlayerMotor"/>; Perfect Dodge validation lands in T-55.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-20)]
public class ParryDodgeController : MonoBehaviour
{
    [Header("Parry Timeline (§8.2)")]
    [FormerlySerializedAs("ActiveDuration")]
    [SerializeField] float startupDuration = CombatTaxonomy.ParryStartupSeconds;
    [SerializeField] float perfectParryDuration = CombatTaxonomy.PerfectParryWindowSeconds;
    [SerializeField] float normalGuardDuration = CombatTaxonomy.NormalGuardWindowSeconds;
    [SerializeField] float whiffRecoveryDuration = CombatTaxonomy.ParryWhiffRecoverySeconds;
    [SerializeField] float counterOpportunityDuration = CombatTaxonomy.ParryCounterOpportunitySeconds;

    [Header("Parry Poise (fallback when attack has no pattern bonus)")]
    [FormerlySerializedAs("BaseParryStagger")]
    [SerializeField] float baseParryPoise = 15f;

    [Header("Legacy Recovery (Adapter)")]
    [FormerlySerializedAs("Recovery")]
    [SerializeField] float legacyRecovery = 0.15f;

    PlayerCombatController combat;
#pragma warning disable CS0618 // AdapterWrap fallback until legacy component is removed from prefabs
    PlayerActionController legacyActions;
#pragma warning restore CS0618
    PlayerFacingController facing;
    PlayerStatController stats;
    PlayerMotor motor;
    PlayerInputReader input;
    PlayerMovementConfig movementConfig;
    InvulnerabilityHandler invuln;
    ArtifactController artifact;
    PlayerAnimationController anim;
    ParryWindow window;
    PerfectDodgeValidator perfectDodgeValidator;

    Coroutine parryRoutine;
    Coroutine dodgeRoutine;
    float dodgeCooldown;
    float counterOpportunityRemaining;
    CounterOpportunityKind activeCounterKind = CounterOpportunityKind.None;
    bool activationResolved;

    public ParryWindow.Phase CurrentParryPhase =>
        window != null ? window.CurrentPhase : ParryWindow.Phase.Inactive;

    public bool IsParryActive => window != null && window.IsActive;
    public bool IsPerfectWindowActive => window != null && window.IsPerfectActive;
    public bool IsGuardWindowActive => window != null && window.IsGuardActive;
    public bool IsDashing => combat != null
        ? combat.State == PlayerActionState.Dodging
        : (legacyActions != null && legacyActions.State == PlayerActionState.Dodging);

    public bool IsCounterOpportunityActive =>
        activeCounterKind != CounterOpportunityKind.None && counterOpportunityRemaining > 0f;

    public CounterOpportunityKind ActiveCounterKind =>
        IsCounterOpportunityActive ? activeCounterKind : CounterOpportunityKind.None;

    public float CounterOpportunityRemaining =>
        IsCounterOpportunityActive ? counterOpportunityRemaining : 0f;

    public event Action<CounterOpportunityKind, GameObject> OnCounterOpportunityOpened;
    public event Action OnCounterOpportunityClosed;
    public event Action<GameObject, ParryResolveKind, AttackThreatClass> OnParryResolved;
    public event Action<GameObject> OnCinematicBossParrySuccess;

    void Awake()
    {
        CacheRefs();
        EnsureWindow();
    }

    void CacheRefs()
    {
        combat = GetComponent<PlayerCombatController>();
#pragma warning disable CS0618
        legacyActions = GetComponent<PlayerActionController>();
#pragma warning restore CS0618
        facing = GetComponent<PlayerFacingController>();
        stats = GetComponent<PlayerStatController>();
        motor = GetComponent<PlayerMotor>();
        input = GetComponent<PlayerInputReader>();
        invuln = GetComponent<InvulnerabilityHandler>();
        artifact = GetComponent<ArtifactController>();
        anim = GetComponent<PlayerAnimationController>();
        window = GetComponent<ParryWindow>();
        perfectDodgeValidator = GetComponent<PerfectDodgeValidator>();

        if (motor != null)
            movementConfig = motor.Config;
    }

    void EnsureWindow()
    {
        if (window == null)
            window = GetComponent<ParryWindow>();
        if (window == null)
            window = gameObject.AddComponent<ParryWindow>();
    }

    void Start()
    {
        if (movementConfig == null && motor != null)
            movementConfig = motor.Config;
    }

    void Update()
    {
        if (dodgeCooldown > 0f)
            dodgeCooldown -= Time.deltaTime;

        TickCounterOpportunity();

        if (parryRoutine == null &&
            window != null &&
            !window.IsActive &&
            GetActionState() == PlayerActionState.Parrying &&
            !IsCounterOpportunityActive)
        {
            SetActionState(PlayerActionState.Idle);
        }
    }

    public void BindMovementConfig(PlayerMovementConfig config)
    {
        movementConfig = config;
    }

    /// <summary>Starts a Parry activation (§8.1–8.2). Returns false if action gate rejects.</summary>
    public bool TryParry()
    {
        if (!CanEnterParry())
            return false;

        EnsureWindow();
        CacheRefs();

        float windowBonus = stats != null ? stats.FinalParryWindowBonus : 0f;
        float perfect = Mathf.Max(0.06f, perfectParryDuration + windowBonus);
        float startup = Mathf.Max(0f, startupDuration);
        float guard = Mathf.Max(0f, normalGuardDuration);
        float whiff = Mathf.Max(0f, whiffRecoveryDuration);
        if (whiff <= 0f && legacyRecovery > 0f)
            whiff = legacyRecovery;

        if (parryRoutine != null)
            StopCoroutine(parryRoutine);

        ClearCounterOpportunity();
        activationResolved = false;

        window.BeginTimeline(startup, perfect, guard, whiff);
        facing?.SnapToAimDirection();
        SetActionState(PlayerActionState.Parrying);
        anim?.PlayParry();

        parryRoutine = StartCoroutine(ParryLifecycleRoutine());
        return true;
    }

    /// <summary>
    /// Evaluates an incoming hit against the active Parry timeline.
    /// Perfect/Guard consume the activation (§8.1). Bypass does not.
    /// </summary>
    public ParryResolveResult EvaluateIncoming(in DamageInfo info)
    {
        EnsureWindow();

        if (window == null || !window.IsActive || window.HasConsumedHit || activationResolved)
            return ParryResolveResult.None;

        AttackThreatClass threat = CombatTaxonomy.InferThreatClass(in info);

        if (!CombatTaxonomy.CanPerfectParry(threat) && !CombatTaxonomy.CanNormalGuard(threat))
        {
            return new ParryResolveResult
            {
                Kind = ParryResolveKind.Bypass,
                ThreatClass = threat,
                GuardDamageTakenMultiplier = 1f
            };
        }

        bool inPerfect = window.IsPerfectActive && CombatTaxonomy.CanPerfectParry(threat);
        bool inGuard = !inPerfect && window.IsGuardActive && CombatTaxonomy.CanNormalGuard(threat);
        if (!inPerfect && !inGuard)
            return ParryResolveResult.None;

        IParryable parryable = ParryResolver.FindParryable(info.Instigator);
        ParryResolveKind kind = inPerfect ? ParryResolveKind.PerfectParry : ParryResolveKind.NormalGuard;

        window.ConsumeHit();
        activationResolved = true;

        bool cinematic = inPerfect && threat == AttackThreatClass.CinematicBossAttack;
        bool grantCounter = inPerfect &&
                            (threat == AttackThreatClass.StandardParryableMelee ||
                             threat == AttackThreatClass.CinematicBossAttack);

        // Side effects (anim, counter, OnParried) are applied by DamageResolver via NotifyIncomingResolved.
        return new ParryResolveResult
        {
            Kind = kind,
            ThreatClass = threat,
            Parryable = parryable,
            ConsumedActivation = true,
            GrantsCounterOpportunity = grantCounter,
            TriggersCinematicBossParry = cinematic,
            GuardDamageTakenMultiplier = inPerfect
                ? 0f
                : CombatTaxonomy.NormalGuardDamageTakenMultiplier
        };
    }

    /// <summary>
    /// Player-side reaction after <see cref="DamageResolver"/> accepts a Perfect/Guard result.
    /// </summary>
    public void NotifyIncomingResolved(GameObject instigator, ParryResolveResult result)
    {
        if (result.Kind != ParryResolveKind.PerfectParry && result.Kind != ParryResolveKind.NormalGuard)
            return;

        ApplyResolvedActivation(instigator, result);
    }

    /// <summary>Legacy success hook — treats as Perfect Parry against a standard melee threat.</summary>
    public void NotifyLegacyParrySuccess(GameObject instigator)
    {
        if (activationResolved)
        {
            anim?.PlayParrySuccess();
            return;
        }

        EnsureWindow();
        if (window != null && window.IsActive && !window.HasConsumedHit)
            window.ConsumeHit();

        activationResolved = true;
        var result = new ParryResolveResult
        {
            Kind = ParryResolveKind.PerfectParry,
            ThreatClass = AttackThreatClass.StandardParryableMelee,
            Parryable = ParryResolver.FindParryable(instigator),
            ConsumedActivation = true,
            GrantsCounterOpportunity = true,
            TriggersCinematicBossParry = false,
            GuardDamageTakenMultiplier = 0f
        };
        ApplyResolvedActivation(instigator, result);
    }

    void ApplyResolvedActivation(GameObject instigator, ParryResolveResult result)
    {
        if (parryRoutine != null)
        {
            StopCoroutine(parryRoutine);
            parryRoutine = null;
        }

        if (result.Kind == ParryResolveKind.PerfectParry)
        {
            anim?.PlayParrySuccess();

            if (result.GrantsCounterOpportunity)
            {
                CounterOpportunityKind kind = result.TriggersCinematicBossParry
                    ? CounterOpportunityKind.CinematicBossParry
                    : CounterOpportunityKind.PerfectParry;
                OpenCounterOpportunity(kind, instigator);
            }

            if (result.TriggersCinematicBossParry)
            {
                OnCinematicBossParrySuccess?.Invoke(instigator);
                CinematicActionController.TryPlayBossParry(gameObject, instigator);
            }

            ApplyFallbackParryPoise(instigator);
        }

        // Successful Perfect/Guard ends the Parrying action state (§8.1).
        if (GetActionState() == PlayerActionState.Parrying)
            SetActionState(PlayerActionState.Idle);

        OnParryResolved?.Invoke(instigator, result.Kind, result.ThreatClass);
    }

    void ApplyFallbackParryPoise(GameObject instigator)
    {
        if (instigator == null || baseParryPoise <= 0f)
            return;

        // Pattern-authored stagger is applied via IParryable.OnParried → EnemyBrain.
        // Fallback only when the instigator has a raw StaggerComponent and no brain event ran.
        StaggerComponent stagger = instigator.GetComponentInParent<StaggerComponent>();
        if (stagger == null)
            return;

        EnemyAttackController attack = instigator.GetComponentInParent<EnemyAttackController>();
        if (attack != null)
            return;

        stagger.Add(baseParryPoise * CombatTaxonomy.PerfectParryPoiseDamageMultiplier, true);
    }

    public void OpenCounterOpportunity(CounterOpportunityKind kind, GameObject source)
    {
        float duration = kind == CounterOpportunityKind.PerfectDodge
            ? CombatTaxonomy.PerfectDodgeCounterOpportunitySeconds
            : counterOpportunityDuration;
        OpenCounterOpportunity(kind, source, duration);
    }

    public void OpenCounterOpportunity(CounterOpportunityKind kind, GameObject source, float durationSeconds)
    {
        if (kind == CounterOpportunityKind.None)
            return;

        activeCounterKind = kind;
        counterOpportunityRemaining = Mathf.Max(0.01f, durationSeconds);
        combat?.SetCounterOpportunityAvailable(true);
        OnCounterOpportunityOpened?.Invoke(kind, source);
    }

    public void NotifyCounterConsumed()
    {
        ClearCounterOpportunity();
    }

    public void ClearCounterOpportunity()
    {
        bool had = IsCounterOpportunityActive;
        activeCounterKind = CounterOpportunityKind.None;
        counterOpportunityRemaining = 0f;
        combat?.SetCounterOpportunityAvailable(false);
        if (had)
            OnCounterOpportunityClosed?.Invoke();
    }

    void TickCounterOpportunity()
    {
        if (!IsCounterOpportunityActive)
            return;

        // Freeze opportunity countdown during localized cinematic presentation (§9.1 / T-57).
        if (CinematicActionController.Instance != null && CinematicActionController.Instance.IsPlaying)
            return;

        counterOpportunityRemaining -= Time.deltaTime;
        if (counterOpportunityRemaining > 0f)
            return;

        ClearCounterOpportunity();
    }

    IEnumerator ParryLifecycleRoutine()
    {
        // Wait until window self-closes (whiff path) or success consumed it.
        while (window != null && window.IsActive)
            yield return null;

        if (!activationResolved && GetActionState() == PlayerActionState.Parrying)
            SetActionState(PlayerActionState.Idle);

        parryRoutine = null;
    }

    bool CanEnterParry()
    {
        if (combat != null)
            return combat.CanEnter(PlayerActionState.Parrying);
        if (legacyActions != null)
            return legacyActions.CanEnter(PlayerActionState.Parrying);
        return GetActionState() == PlayerActionState.Idle;
    }

    PlayerActionState GetActionState()
    {
        if (combat != null)
            return combat.State;
        if (legacyActions != null)
            return legacyActions.State;
        return PlayerActionState.Idle;
    }

    void SetActionState(PlayerActionState state)
    {
        if (combat != null)
            combat.SetState(state);
        else
            legacyActions?.SetState(state);
    }

    // --- Dash / Dodge host (§5.1–5.4 / T-55) ---

    /// <summary>
    /// Starts a dash via <see cref="PlayerMotor.AddDash"/> (§5.1).
    /// I-Frames and Perfect Dodge remain separate (§5.2); empty-space dashes never award counters.
    /// </summary>
    public bool TryDodge()
    {
        if (dodgeCooldown > 0f || motor == null)
            return false;

        if (combat != null)
        {
            if (!combat.CanEnter(PlayerActionState.Dodging))
                return false;
        }
        else if (legacyActions != null && !legacyActions.CanEnter(PlayerActionState.Dodging))
        {
            return false;
        }

        if (movementConfig == null && motor != null)
            movementConfig = motor.Config;

        Vector3 dir = facing != null && input != null && input.Move.sqrMagnitude > 0.01f
            ? facing.GetCameraRelativeMove(input.Move)
            : transform.forward;

        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f)
            dir = transform.forward;
        dir.Normalize();

        float duration = movementConfig != null
            ? movementConfig.DashDuration
            : PlayerMovementConfig.RemakeDashDurationSeconds;
        float distance = movementConfig != null
            ? movementConfig.DashDistance
            : PlayerMovementConfig.RemakeDashDistanceMeters;
        float iframe = movementConfig != null
            ? movementConfig.DashIFrames
            : PlayerMovementConfig.RemakeDashIFramesSeconds;
        float baseCooldown = movementConfig != null
            ? movementConfig.DashReuseLockout
            : PlayerMovementConfig.RemakeDashReuseLockoutSeconds;
        float recoveryMult = stats != null ? Mathf.Max(0.25f, stats.FinalDodgeRecoveryMultiplier) : 1f;

        if (dodgeRoutine != null)
            StopCoroutine(dodgeRoutine);

        // Cancel leftover Parry window when dashing out of Parrying cancel.
        if (window != null && window.IsActive)
            window.Close();
        if (parryRoutine != null)
        {
            StopCoroutine(parryRoutine);
            parryRoutine = null;
        }

        if (perfectDodgeValidator == null)
            perfectDodgeValidator = GetComponent<PerfectDodgeValidator>();
        if (perfectDodgeValidator == null)
            perfectDodgeValidator = gameObject.AddComponent<PerfectDodgeValidator>();

        // Snapshot pre-Dash hurtbox BEFORE motor displacement (§5.3 / §45.3).
        perfectDodgeValidator.BeginDashValidation(iframe);

        SetActionState(PlayerActionState.Dodging);
        facing?.FaceDirection(dir, instant: true);
        motor.AddDash(dir * distance, duration);
        invuln?.Activate(iframe, InvulnerabilityHandler.InvulnerabilitySource.DashIFrames);
        artifact?.NotifyDodgeSuccess();
        anim?.PlayDodge();

        dodgeCooldown = baseCooldown / recoveryMult;
        dodgeRoutine = StartCoroutine(DodgeRoutine(duration));
        return true;
    }

    IEnumerator DodgeRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);

        perfectDodgeValidator?.EndDashValidation();

        if (GetActionState() == PlayerActionState.Dodging)
            SetActionState(PlayerActionState.Idle);

        dodgeRoutine = null;
    }
}
