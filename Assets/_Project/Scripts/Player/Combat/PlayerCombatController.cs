using System.Collections;
using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Player.Health;
using TheLastSasak.Player.Stats;
using UnityEngine;

/// <summary>
/// Sole player action-timeline authority (Re-make §6.1–6.5 / §10.2 / §34.4 / §41.2 / T-52).
/// Animator / <see cref="ProceduralWeaponAnimator"/> are visual only — damage, cancels, and combo
/// windows come from normalized <see cref="AttackComboSO"/> progress (or legacy AttackDefinitionSO bridge).
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(0)]
public class PlayerCombatController : MonoBehaviour, TheLastSasak.Items.Equipment.IWeaponSwitchGate
{
    const float DefaultMeleeRange = 1.4f;
    const float DefaultMeleeRadius = 0.85f;

    [Header("Wiring")]
    [SerializeField] Transform attackPoint;
    [SerializeField] LayerMask targetMask;
    [SerializeField] AttackDefinitionSO fallbackDefinition;
    [SerializeField] AttackComboSO[] fallbackRemakeCombos;
    [SerializeField] GameObject windProjectilePrefab;
    [SerializeField] ProjectilePool projectilePool;

    [Header("Local Time (§6.5)")]
    [SerializeField] [Min(0.01f)] float localActionTimeScale = 1f;

    public PlayerActionState State { get; private set; } = PlayerActionState.Idle;
    public int CurrentComboStep { get; private set; }
    public bool IsInComboWindow { get; private set; }
    public float ActionProgress { get; private set; }
    public AttackComboSO CurrentCombo { get; private set; }
    public AttackDefinitionSO CurrentActiveDefinition { get; private set; }
    public AttackInstanceId CurrentAttackInstanceId { get; private set; }
    public bool CanChainNextAttack =>
        State == PlayerActionState.Attacking && IsInComboWindow && HasNextComboStage();

    PlayerInputReader input;
    PlayerInputBuffer inputBuffer;
    PlayerFacingController facing;
    PlayerMotor motor;
    PlayerStatController stats;
    EquipmentController equipment;
    ArtifactController artifact;
    HitboxController hitbox;
    PlayerAnimationController anim;
    ProceduralWeaponAnimator proceduralWeapon;
    MeleeSlashVfx slashVfx;
    ParryDodgeController parryDodge;
    CounterOpportunityController counterOpportunity;
#pragma warning disable CS0618
    DodgeController dodge;
    ParryController parry;
#pragma warning restore CS0618
    PlayerHealthComponent playerHealth;
    Health legacyHealth;

    Coroutine attackRoutine;
    AttackDefinitionSO[] legacyChain;
    AttackComboSO[] remakeChain;
    AttackDefinitionSO slash1;
    AttackDefinitionSO slash2;
    AttackDefinitionSO slash3;
    AttackDefinitionSO spiritShot;
    bool actionExecutedThisFrame;
    bool hitResolvedThisActivePulse;
    bool finisherEffectFiredThisAttack;
    bool counterOpportunityAvailable;
    bool cinematicBossParryActive;
    bool mandatoryHitReactionActive;
    AttackComboSO[] runtimeKerisCombos;
    AttackComboSO[] runtimeKujangCombos;
    bool equipmentEventsBound;
    readonly Collider[] groundSlamOverlapBuffer = new Collider[48];
    TelegraphIndicator groundSlamTelegraph;

    void Awake()
    {
        CacheRefs();
        BindEquipmentEvents();
        if (attackPoint == null)
            attackPoint = transform;
        if (targetMask == 0)
            targetMask = GameplayLayers.EnemyMask;
        if (fallbackDefinition == null)
            fallbackDefinition = AttackDefinitionSO.CreateRuntime("Slash", WeaponDefinitionSO.KerisBaseHpDamage, WeaponDefinitionSO.KerisAttackRangeMeters);
    }

    void OnDestroy()
    {
        UnbindEquipmentEvents();
    }

    void CacheRefs()
    {
        input = GetComponent<PlayerInputReader>();
        inputBuffer = GetComponent<PlayerInputBuffer>();
        if (inputBuffer == null)
            inputBuffer = gameObject.AddComponent<PlayerInputBuffer>();
        facing = GetComponent<PlayerFacingController>();
        motor = GetComponent<PlayerMotor>();
        stats = GetComponent<PlayerStatController>();
        equipment = GetComponent<EquipmentController>();
        artifact = GetComponent<ArtifactController>();
        hitbox = GetComponent<HitboxController>();
        anim = GetComponent<PlayerAnimationController>();
        proceduralWeapon = GetComponent<ProceduralWeaponAnimator>();
        slashVfx = GetComponent<MeleeSlashVfx>();
        parryDodge = GetComponent<ParryDodgeController>();
        if (parryDodge == null)
            parryDodge = gameObject.AddComponent<ParryDodgeController>();
        counterOpportunity = GetComponent<CounterOpportunityController>();
        if (counterOpportunity == null)
            counterOpportunity = gameObject.AddComponent<CounterOpportunityController>();
#pragma warning disable CS0618
        dodge = GetComponent<DodgeController>();
        parry = GetComponent<ParryController>();
#pragma warning restore CS0618
        playerHealth = GetComponent<PlayerHealthComponent>();
        legacyHealth = GetComponent<Health>();
        if (projectilePool == null)
            projectilePool = Object.FindFirstObjectByType<ProjectilePool>();
    }

    void BindEquipmentEvents()
    {
        if (equipment == null || equipmentEventsBound)
            return;

        equipment.OnWeaponSwitched += HandleEquipmentChanged;
        equipment.OnEquipmentChanged += HandleEquipmentChangedNoArgs;
        equipmentEventsBound = true;
    }

    void UnbindEquipmentEvents()
    {
        if (equipment == null || !equipmentEventsBound)
            return;

        equipment.OnWeaponSwitched -= HandleEquipmentChanged;
        equipment.OnEquipmentChanged -= HandleEquipmentChangedNoArgs;
        equipmentEventsBound = false;
    }

    void HandleEquipmentChanged(WeaponSlotType slot, WeaponDefinitionSO weapon) => NotifyEquipmentChanged();

    void HandleEquipmentChangedNoArgs() => NotifyEquipmentChanged();

    /// <summary>Called when active weapon / loadout changes so the remake combo chain refreshes (T-59).</summary>
    public void NotifyEquipmentChanged()
    {
        remakeChain = null;
        legacyChain = null;
        RefreshComboChains();
    }

    /// <summary>Set when a Counter Opportunity window opens (T-54/T-55/T-56).</summary>
    public void SetCounterOpportunityAvailable(bool available) => counterOpportunityAvailable = available;

    public bool IsCounterOpportunityAvailable => counterOpportunityAvailable;

    /// <summary>T-56 cinematic boss parry lock (§10.2 #3 / §15.5).</summary>
    public void SetCinematicBossParryActive(bool active)
    {
        cinematicBossParryActive = active;
        if (active)
            inputBuffer?.NotifyCinematicBossParryEntered();
        else
            inputBuffer?.NotifyCinematicBossParryExited();
    }

    /// <summary>Mandatory hit reaction lock (§10.2 #2 / §15.5).</summary>
    public void SetMandatoryHitReactionActive(bool active)
    {
        mandatoryHitReactionActive = active;
        if (active)
            inputBuffer?.NotifyMandatoryHitReactionEntered();
        else
            inputBuffer?.NotifyMandatoryHitReactionExited();
    }

    public bool IsMandatoryHitReactionActive => mandatoryHitReactionActive;
    public bool IsCinematicBossParryActive => cinematicBossParryActive;

    /// <summary>§15.5 artifact activation gate against the current action timeline.</summary>
    public bool CanActivateArtifact()
    {
        if (State == PlayerActionState.Dead)
            return false;
        if (mandatoryHitReactionActive || cinematicBossParryActive)
            return false;
        if (inputBuffer != null && (inputBuffer.IsKnockdownLocked || inputBuffer.IsDeadLocked))
            return false;

        switch (State)
        {
            case PlayerActionState.Idle:
                return true;
            case PlayerActionState.Attacking:
                // Light: only through authorized cancel (reuse dash-cancel window as approved transition).
                // Heavy: rejected until recovery (no in-action cancel to artifact).
                if (CurrentCombo != null && CurrentCombo.AttackCategory == AttackCategory.Heavy)
                    return false;
                return CanCancelAttackToDash() || IsInComboWindow;
            case PlayerActionState.Dodging:
            case PlayerActionState.Parrying:
                return false;
            default:
                return false;
        }
    }

    void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.OnDied += HandleDeath;
        if (legacyHealth != null)
            legacyHealth.OnDied += HandleDeath;
    }

    void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnDied -= HandleDeath;
        if (legacyHealth != null)
            legacyHealth.OnDied -= HandleDeath;
    }

    /// <summary>
    /// Called by legacy <see cref="AttackController"/> AdapterWrap so prefab-serialized fields survive.
    /// </summary>
    public void BindLegacyAttackWiring(Transform point, LayerMask mask, AttackDefinitionSO definition)
    {
        if (point != null)
            attackPoint = point;
        if (mask != 0)
            targetMask = mask;
        if (definition != null)
            fallbackDefinition = definition;
    }

    /// <summary>§6.5 — cinematic local time domain. 1 = normal gameplay time.</summary>
    public void SetLocalActionTimeScale(float scale)
    {
        localActionTimeScale = Mathf.Max(0.01f, scale);
    }

    public float GetLocalActionTimeScale() => localActionTimeScale;

    void Update()
    {
        actionExecutedThisFrame = false;

        if (input == null)
            return;

        // §10.2 — at most one new player action per frame, resolved by priority gate.
        PlayerBufferedAction frameAction = inputBuffer != null
            ? inputBuffer.ResolveFrameAction(
                death: State == PlayerActionState.Dead,
                mandatoryHitReaction: mandatoryHitReactionActive,
                cinematicBossParry: cinematicBossParryActive,
                dash: input.DodgePressed || input.HasBufferedAction(BufferedActionType.Dodge),
                parry: input.ParryPressed || input.HasBufferedAction(BufferedActionType.Parry),
                counterOpportunity: counterOpportunityAvailable &&
                                    (input.AttackPressed || input.HasBufferedAction(BufferedActionType.Attack)),
                attack: input.AttackPressed || input.HasBufferedAction(BufferedActionType.Attack),
                artifact: input.ArtifactPressed || (inputBuffer != null && inputBuffer.Has(PlayerBufferedAction.Artifact)))
            : PlayerBufferedAction.None;

        if (frameAction == PlayerBufferedAction.Death || State == PlayerActionState.Dead)
            return;

        if (frameAction == PlayerBufferedAction.MandatoryHitReaction ||
            frameAction == PlayerBufferedAction.CinematicBossParry)
            return;

        if (equipment != null && input.WeaponSlotPressed >= 0 && !input.ArtifactPressed)
            equipment.TrySwitchWeaponSlot(input.WeaponSlotPressed);

        switch (frameAction)
        {
            case PlayerBufferedAction.Dash:
                TryPriorityDash();
                break;
            case PlayerBufferedAction.Parry:
                TryPriorityParry();
                break;
            case PlayerBufferedAction.CounterOpportunity:
                TryPriorityCounter();
                break;
            case PlayerBufferedAction.Attack:
                // Manual Attack during an open window still prefers the counter (§5.3 / §8.5).
                if (counterOpportunityAvailable && TryPriorityCounter())
                    break;
                TryPriorityAttack();
                break;
            case PlayerBufferedAction.Artifact:
                TryPriorityArtifact();
                break;
        }
    }

    bool TryPriorityDash()
    {
        if (actionExecutedThisFrame)
            return false;
        if (!CanEnter(PlayerActionState.Dodging))
        {
            // Keep dash buffered during eligible cancel windows (§45.1).
            if (input.DodgePressed)
                inputBuffer?.TryBuffer(PlayerBufferedAction.Dash);
            return false;
        }
        bool dashed = parryDodge != null
            ? parryDodge.TryDodge()
#pragma warning disable CS0618
            : dodge != null && dodge.TryDodge();
#pragma warning restore CS0618
        if (!dashed)
            return false;

        input.ConsumeDodge();
        inputBuffer?.TryConsume(PlayerBufferedAction.Dash);
        actionExecutedThisFrame = true;
        return true;
    }

    bool TryPriorityParry()
    {
        if (actionExecutedThisFrame)
            return false;
        if (!CanEnter(PlayerActionState.Parrying))
        {
            if (input.ParryPressed)
                inputBuffer?.TryBuffer(PlayerBufferedAction.Parry);
            return false;
        }

        bool parried = parryDodge != null
            ? parryDodge.TryParry()
#pragma warning disable CS0618
            : parry != null && parry.TryParry();
#pragma warning restore CS0618
        if (!parried)
            return false;

        input.ConsumeParry();
        inputBuffer?.TryConsume(PlayerBufferedAction.Parry);
        actionExecutedThisFrame = true;
        return true;
    }

    bool TryPriorityCounter()
    {
        if (actionExecutedThisFrame)
            return false;
        if (counterOpportunity == null)
            counterOpportunity = GetComponent<CounterOpportunityController>();
        if (counterOpportunity == null || !counterOpportunity.TryExecuteCounter())
            return false;

        input?.ConsumeAttack();
        actionExecutedThisFrame = true;
        return true;
    }

    bool TryPriorityAttack()
    {
        if (actionExecutedThisFrame)
            return false;
        if (!CanEnter(PlayerActionState.Attacking))
        {
            if (input.AttackPressed)
                inputBuffer?.TryBuffer(PlayerBufferedAction.Attack);
            return false;
        }
        return TryAttack();
    }

    bool TryPriorityArtifact()
    {
        if (actionExecutedThisFrame)
            return false;

        if (!CanActivateArtifact())
        {
            // §15.5 — never silently interrupt; keep buffered only if an approved transition may open.
            if (State == PlayerActionState.Attacking &&
                CurrentCombo != null &&
                CurrentCombo.AttackCategory != AttackCategory.Heavy)
            {
                inputBuffer?.TryBuffer(PlayerBufferedAction.Artifact);
            }
            return false;
        }

        if (artifact == null)
            return false;

        // ArtifactController owns §15.5 cancel + cooldown / effects (T-61).
        // Do not cancel the attack timeline until activation succeeds.
        bool activated = false;
        if (input.Artifact1Pressed || input.WeaponSlotPressed == 0)
            activated = TryActivateArtifactSlot(0);
        else if (input.Artifact2Pressed || input.WeaponSlotPressed == 1)
            activated = TryActivateArtifactSlot(1);
        else
            activated = TryActivateArtifactSlot(0) || TryActivateArtifactSlot(1);

        if (!activated)
            return false;

        inputBuffer?.TryConsume(PlayerBufferedAction.Artifact);
        actionExecutedThisFrame = true;
        return true;
    }

    bool TryActivateArtifactSlot(int slot)
    {
        return artifact != null && artifact.TryRequestActivation(slot);
    }

    public bool CanEnter(PlayerActionState next)
    {
        if (State == PlayerActionState.Dead)
            return false;

        // Counter Opportunity may interrupt into Attacking from Idle / post-Parry / Dash recovery (§5.3 / §8.5).
        if (next == PlayerActionState.Attacking && counterOpportunityAvailable)
            return true;

        if (State == PlayerActionState.Idle)
            return true;

        if (State == PlayerActionState.Attacking)
        {
            if (next == PlayerActionState.Attacking)
                return CanChainNextAttack;

            if (next == PlayerActionState.Dodging)
                return CanCancelAttackToDash();

            if (next == PlayerActionState.Parrying)
                return CanCancelAttackToParry();

            return false;
        }

        return false;
    }

    /// <summary>
    /// Plays an authored / runtime counter combo and consumes no light-chain step (T-56).
    /// </summary>
    public bool TryPlayCounterAttack(AttackComboSO counterCombo, CounterOpportunityKind kind)
    {
        if (counterCombo == null || State == PlayerActionState.Dead)
            return false;

        if (!counterOpportunityAvailable && kind != CounterOpportunityKind.None)
            return false;

        if (attackRoutine != null)
            StopCoroutine(attackRoutine);

        CancelAttackInternal(clearState: false);

        CurrentComboStep = 1;
        CurrentCombo = counterCombo;
        CurrentActiveDefinition = fallbackDefinition;
        IsInComboWindow = false;
        ActionProgress = 0f;
        hitResolvedThisActivePulse = false;
        finisherEffectFiredThisAttack = false;
        actionExecutedThisFrame = true;
        counterOpportunityAvailable = false;

        attackRoutine = StartCoroutine(AttackTimelineRoutine(counterCombo, null));
        return true;
    }

    public bool CanSwitchWeapon()
    {
        if (State == PlayerActionState.Dead || State == PlayerActionState.Dodging || State == PlayerActionState.Parrying)
            return false;

        if (State == PlayerActionState.Attacking)
            return IsInComboWindow;

        return true;
    }

    public bool CanChangeEquipment() => CanSwitchWeapon();

    public void SetState(PlayerActionState state)
    {
        if (State == PlayerActionState.Attacking && state != PlayerActionState.Attacking)
            CancelAttackInternal(clearState: false);

        State = state;
        inputBuffer?.InvalidateForStateTransition(state);

        if (motor != null)
            motor.SetMovementEnabled(
                state == PlayerActionState.Idle ||
                state == PlayerActionState.Attacking ||
                state == PlayerActionState.Parrying);

        if (input != null)
            input.Enabled = state != PlayerActionState.Dead;

        // §34.4 — Animator parameters follow gameplay state; timeline remains authoritative.
        if (state == PlayerActionState.Idle)
            anim?.NotifyActionTimelineIdle();
        else if (state == PlayerActionState.Dead)
            anim?.PlayDead();
    }

    public bool TryAttack()
    {
        if (!CanEnter(PlayerActionState.Attacking))
            return false;

        RefreshComboChains();

        int nextStep;
        AttackComboSO nextCombo = null;
        AttackDefinitionSO nextLegacy = null;

        if (State == PlayerActionState.Attacking && CanChainNextAttack)
        {
            nextStep = CurrentComboStep + 1;
            TryGetComboStage(nextStep - 1, out nextCombo, out nextLegacy);
        }
        else
        {
            nextStep = 1;
            TryGetComboStage(0, out nextCombo, out nextLegacy);
        }

        if (nextCombo == null && nextLegacy == null)
            return false;

        input?.ConsumeAttack();

        if (attackRoutine != null)
            StopCoroutine(attackRoutine);

        CurrentComboStep = nextStep;
        CurrentCombo = nextCombo;
        CurrentActiveDefinition = nextLegacy != null ? nextLegacy : fallbackDefinition;
        IsInComboWindow = false;
        ActionProgress = 0f;
        hitResolvedThisActivePulse = false;
        finisherEffectFiredThisAttack = false;
        actionExecutedThisFrame = true;

        attackRoutine = StartCoroutine(AttackTimelineRoutine(nextCombo, nextLegacy));
        return true;
    }

    public void CancelAttack()
    {
        CancelAttackInternal(clearState: true);
    }

    void CancelAttackInternal(bool clearState)
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        IsInComboWindow = false;
        CurrentComboStep = 0;
        CurrentCombo = null;
        CurrentActiveDefinition = null;
        hitbox?.EndAttack();
        CurrentAttackInstanceId = AttackInstanceId.Invalid;
        ActionProgress = 0f;
        facing?.SetRotationLocked(false);
        slashVfx?.EndSlash();
        anim?.NotifyActionTimelineIdle();

        if (clearState && State == PlayerActionState.Attacking)
            State = PlayerActionState.Idle;
    }

    IEnumerator AttackTimelineRoutine(AttackComboSO combo, AttackDefinitionSO legacy)
    {
        SetState(PlayerActionState.Attacking);

        facing?.SnapToAimDirection();
        facing?.SetRotationLocked(true);

        ApplyAttackLunge(combo, legacy);
        PlayAttackPresentation(combo, legacy);

        CurrentAttackInstanceId = AttackInstanceId.Next();
        hitbox?.BeginAttack(CurrentAttackInstanceId);
        int attackId = CurrentAttackInstanceId.IsValid
            ? (int)CurrentAttackInstanceId.Value
            : 0;

        float speedMult = stats != null ? Mathf.Max(0.1f, stats.FinalAttackSpeed) : 1f;
        ResolveTimelineWindows(
            combo,
            legacy,
            speedMult,
            out float totalDuration,
            out Vector2 startupRange,
            out Vector2 activeRange,
            out Vector2 comboRange,
            out Vector2 dashCancelRange,
            out Vector2 parryCancelRange,
            out float damageMul,
            out float poiseMul,
            out float hitstop,
            out float trauma);

        float elapsed = 0f;
        bool wasHitboxActive = false;

        while (elapsed < totalDuration && State == PlayerActionState.Attacking)
        {
            float dt = Time.deltaTime * localActionTimeScale;
            elapsed += dt;
            ActionProgress = Mathf.Clamp01(elapsed / totalDuration);

            bool inCombo = AttackComboSO.IsInNormalizedRange(ActionProgress, comboRange);
            if (inCombo && !IsInComboWindow)
            {
                IsInComboWindow = true;
                facing?.SetRotationLocked(false);
            }
            else if (!inCombo)
            {
                IsInComboWindow = false;
            }

            bool hitboxActive = AttackComboSO.IsInNormalizedRange(ActionProgress, activeRange);
            if (hitboxActive)
            {
                if (!wasHitboxActive)
                    hitResolvedThisActivePulse = false;
                ResolveHits(combo, legacy, attackId, damageMul, poiseMul, hitstop, trauma);
            }
            wasHitboxActive = hitboxActive;

            // Stash cancel windows for CanEnter queries during this frame.
            _activeDashCancel = dashCancelRange;
            _activeParryCancel = parryCancelRange;
            _hasActiveCancelWindows = true;

            if (TryExecuteBufferedCombo())
                yield break;

            yield return null;
        }

        CleanupAttackState();
    }

    Vector2 _activeDashCancel;
    Vector2 _activeParryCancel;
    bool _hasActiveCancelWindows;

    bool CanCancelAttackToDash()
    {
        if (CurrentCombo != null)
            return CurrentCombo.CanCancelToDash(ActionProgress);
        if (_hasActiveCancelWindows)
            return AttackComboSO.IsInNormalizedRange(ActionProgress, _activeDashCancel);
        return CurrentActiveDefinition == null || CurrentActiveDefinition.CanCancelToDodge;
    }

    bool CanCancelAttackToParry()
    {
        if (CurrentCombo != null)
            return CurrentCombo.CanCancelToParry(ActionProgress);
        if (_hasActiveCancelWindows)
            return AttackComboSO.IsInNormalizedRange(ActionProgress, _activeParryCancel);
        return CurrentActiveDefinition == null || CurrentActiveDefinition.CanCancelToParry;
    }

    void ResolveTimelineWindows(
        AttackComboSO combo,
        AttackDefinitionSO legacy,
        float speedMult,
        out float totalDuration,
        out Vector2 startupRange,
        out Vector2 activeRange,
        out Vector2 comboRange,
        out Vector2 dashCancelRange,
        out Vector2 parryCancelRange,
        out float damageMul,
        out float poiseMul,
        out float hitstop,
        out float trauma)
    {
        if (combo != null)
        {
            totalDuration = Mathf.Max(0.05f, combo.TotalActionDuration / speedMult);
            startupRange = combo.StartupRange;
            activeRange = combo.ActiveRange;
            comboRange = combo.ComboTransitionRange;
            dashCancelRange = combo.CancelToDashRange;
            parryCancelRange = combo.CancelToParryRange;
            damageMul = combo.DamageMultiplier;
            poiseMul = combo.PoiseMultiplier;
            hitstop = combo.HitstopDuration;
            trauma = combo.TraumaAmount;
            return;
        }

        if (legacy != null)
        {
            legacy.GetNormalizedTimeline(
                out float absoluteTotal,
                out startupRange,
                out activeRange,
                out comboRange,
                out dashCancelRange,
                out parryCancelRange);
            totalDuration = Mathf.Max(0.05f, absoluteTotal / speedMult);
            damageMul = legacy.ResolvedDamageMultiplier;
            poiseMul = legacy.ResolvedPoiseMultiplier;
            hitstop = legacy.ResolvedHitstopDuration;
            trauma = legacy.ResolvedTraumaAmount;
            return;
        }

        totalDuration = 0.3f;
        startupRange = new Vector2(0f, 0.25f);
        activeRange = new Vector2(0.25f, 0.55f);
        comboRange = new Vector2(0.45f, 1f);
        AttackComboSO.ComputeLightCancelWindows(activeRange, out dashCancelRange, out parryCancelRange);
        damageMul = CombatTaxonomy.LightAttackDamageMultiplier;
        poiseMul = CombatTaxonomy.LightAttackPoiseMultiplier;
        hitstop = HitstopScheduler.LightHitstopDuration;
        trauma = 0.35f;
    }

    void ApplyAttackLunge(AttackComboSO combo, AttackDefinitionSO legacy)
    {
        if (motor == null)
            return;

        // §6.2 — only weapons/attacks that authorize lungeDistance may displace (§4.7 / T-60).
        if (combo != null && combo.LungeDistance > 0f)
        {
            float authorizedDistance = Mathf.Min(combo.LungeDistance, PlayerMotor.MicroLungeMaxTargetDistanceMeters);
            float duration = Mathf.Clamp(combo.TotalActionDuration * 0.25f, 0.05f, 0.12f);
            Vector3 direction = ResolveMicroLungeDirection(authorizedDistance);
            motor.ApplyAuthorizedLunge(direction, authorizedDistance, duration);
            return;
        }

        if (legacy != null && legacy.ForwardLungeSpeed > 0f)
        {
            // Legacy bridge: convert speed×duration into an authorized distance when possible.
            float duration = Mathf.Max(0.02f, legacy.ForwardLungeDuration);
            float distance = Mathf.Min(
                legacy.ForwardLungeSpeed * duration,
                PlayerMotor.MicroLungeMaxTargetDistanceMeters);
            if (distance <= 0.001f)
                return;

            Vector3 direction = ResolveMicroLungeDirection(distance);
            motor.ApplyAuthorizedLunge(direction, distance, duration);
        }
    }

    /// <summary>
    /// §4.7 Badik micro-lunge targeting: nearest front enemy within 45° / 2.2 m.
    /// Targets behind the player are never selected; falls back to facing when none qualify.
    /// </summary>
    Vector3 ResolveMicroLungeDirection(float searchDistance)
    {
        Vector3 facingDir = GetPlanarFacing();
        float radius = Mathf.Clamp(searchDistance, 0.1f, PlayerMotor.MicroLungeMaxTargetDistanceMeters);

        Collider[] buffer = hitbox != null ? hitbox.Buffer : null;
        int count;
        if (hitbox != null)
        {
            count = hitbox.Overlap(transform.position + Vector3.up * 0.9f, radius, targetMask, buffer);
        }
        else
        {
            buffer = Physics.OverlapSphere(
                transform.position + Vector3.up * 0.9f,
                radius,
                targetMask,
                QueryTriggerInteraction.Collide);
            count = buffer != null ? buffer.Length : 0;
        }

        float bestDist = float.MaxValue;
        Vector3 bestDir = facingDir;

        for (int i = 0; i < count; i++)
        {
            Collider col = buffer[i];
            if (col == null || col.transform.IsChildOf(transform))
                continue;

            Vector3 toTarget = col.bounds.center - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            if (dist < 0.05f || dist > PlayerMotor.MicroLungeMaxTargetDistanceMeters)
                continue;

            if (!PlayerMotor.IsValidMicroLungeAimDirection(facingDir, toTarget))
                continue;

            if (dist >= bestDist)
                continue;

            bestDist = dist;
            bestDir = toTarget / dist;
        }

        return bestDir.sqrMagnitude > 0.0001f ? bestDir.normalized : facingDir;
    }

    void PlayAttackPresentation(AttackComboSO combo, AttackDefinitionSO legacy)
    {
        AttackCategory category = combo != null ? combo.AttackCategory : AttackCategory.Light;

        // §34.2–34.4 — Animator is visual-only; Light → Upper Body, Heavy/Cinematic → Full Body.
        anim?.PlayAttack(category);

        float visualDuration = combo != null
            ? combo.TotalActionDuration
            : legacy != null ? legacy.ResolvedTotalActionDuration : 0.22f;

        proceduralWeapon?.PlayAttack(category, visualDuration);

        bool isBow = equipment != null &&
                     equipment.ActiveWeapon != null &&
                     equipment.ActiveWeapon.WeaponType == WeaponType.Bow;
        if (!isBow)
            slashVfx?.BeginSlash(CurrentComboStep, CurrentAttackInstanceId);
    }

    bool TryExecuteBufferedCombo()
    {
        if (CanChainNextAttack && input != null && input.HasBufferedAction(BufferedActionType.Attack))
            return TryAttack();
        return false;
    }

    void CleanupAttackState()
    {
        IsInComboWindow = false;
        CurrentComboStep = 0;
        CurrentCombo = null;
        CurrentActiveDefinition = null;
        hitbox?.EndAttack();
        CurrentAttackInstanceId = AttackInstanceId.Invalid;
        ActionProgress = 0f;
        _hasActiveCancelWindows = false;
        facing?.SetRotationLocked(false);
        slashVfx?.EndSlash();
        anim?.NotifyActionTimelineIdle();

        if (State == PlayerActionState.Attacking)
            SetState(PlayerActionState.Idle);

        attackRoutine = null;
    }

    void RefreshComboChains()
    {
        EnsureRuntimeLegacyAttacks();
        EnsureRuntimeKerisCombos();
        EnsureRuntimeKujangCombos();

        remakeChain = null;
        legacyChain = null;

        WeaponDefinitionSO weapon = equipment != null ? equipment.ActiveWeapon : null;
        if (weapon != null && weapon.WeaponType == WeaponType.Bow)
        {
            legacyChain = new[] { spiritShot };
            return;
        }

        if (weapon != null && weapon.HasRemakeComboChain)
        {
            remakeChain = CopyRemakeChain(weapon.RemakeComboChain);
            return;
        }

        if (fallbackRemakeCombos != null && fallbackRemakeCombos.Length > 0)
        {
            remakeChain = fallbackRemakeCombos;
            return;
        }

        if (weapon != null && weapon.ComboChain != null && weapon.ComboChain.Count > 0)
        {
            legacyChain = new AttackDefinitionSO[weapon.ComboChain.Count];
            for (int i = 0; i < weapon.ComboChain.Count; i++)
                legacyChain[i] = weapon.ComboChain[i];
            return;
        }

        // Kujang fallback — 3-hit remake chain + ground slam finisher (§13.1 / §13.3).
        if (weapon != null && weapon.WeaponType == WeaponType.Kujang)
        {
            remakeChain = runtimeKujangCombos;
            return;
        }

        // Keris / default VS fallback — 5-hit remake chain (§13.1–13.2).
        if (weapon == null
            || weapon.WeaponType == WeaponType.Keris
            || weapon.WeaponType == WeaponType.Sword
            || weapon.WeaponType == WeaponType.Dagger)
        {
            remakeChain = runtimeKerisCombos;
            return;
        }

        legacyChain = new[] { slash1, slash2, slash3 };
    }

    void EnsureRuntimeKerisCombos()
    {
        if (runtimeKerisCombos != null && runtimeKerisCombos.Length == WeaponDefinitionSO.KerisComboHits)
            return;

        // Absolute seed timings scaled to §13.1 total 1.65s (same ratios as GenerateVerticalSliceWeapons).
        const float scale = WeaponDefinitionSO.KerisTotalComboDurationSeconds / 2.01f;
        runtimeKerisCombos = new[]
        {
            CreateRuntimeKerisLight("keris_light_01_rt", 0.08f, 0.12f, 0.18f, 0.45f, 0.16f, 0.03f, 0.45f, scale),
            CreateRuntimeKerisLight("keris_light_02_rt", 0.07f, 0.11f, 0.17f, 0.42f, 0.18f, 0.03f, 0.50f, scale),
            CreateRuntimeKerisLight("keris_light_03_rt", 0.07f, 0.12f, 0.16f, 0.40f, 0.20f, 0.035f, 0.55f, scale),
            CreateRuntimeKerisLight("keris_light_04_rt", 0.06f, 0.13f, 0.16f, 0.38f, 0.22f, 0.04f, 0.60f, scale),
            CreateRuntimeKerisHeavy("keris_heavy_finisher_rt", 0.14f, 0.16f, 0.28f, 0.70f, 0.35f, 0.05f, 0.90f, scale)
        };
    }

    void EnsureRuntimeKujangCombos()
    {
        if (runtimeKujangCombos != null && runtimeKujangCombos.Length == WeaponDefinitionSO.KujangComboHits)
            return;

        // Absolute timings sum to §13.1 Kujang 1.75s (same as GenerateVerticalSliceWeapons).
        runtimeKujangCombos = new[]
        {
            CreateRuntimeKerisLight("kujang_light_01_rt", 0.12f, 0.16f, 0.22f, 0.48f, 0.22f, 0.04f, 0.55f, 1f),
            CreateRuntimeKerisLight("kujang_light_02_rt", 0.11f, 0.17f, 0.24f, 0.45f, 0.26f, 0.045f, 0.65f, 1f),
            CreateRuntimeKerisHeavy("kujang_heavy_ground_slam_rt", 0.18f, 0.22f, 0.33f, 0.72f, 0.18f, 0.06f, 1.10f, 1f)
        };
    }

    static AttackComboSO CreateRuntimeKerisLight(
        string id,
        float startup,
        float active,
        float recovery,
        float comboStart,
        float lunge,
        float hitstop,
        float trauma,
        float scale)
    {
        AttackComboSO.BuildNormalizedPhases(
            startup * scale, active * scale, recovery * scale,
            out float total, out Vector2 startupRange, out Vector2 activeRange);
        AttackComboSO.ComputeLightCancelWindows(activeRange, out Vector2 dash, out Vector2 parry);

        AttackComboSO so = ScriptableObject.CreateInstance<AttackComboSO>();
        so.EditorConfigure(
            id,
            AttackCategory.Light,
            total,
            startupRange,
            activeRange,
            new Vector2(Mathf.Clamp01(comboStart), 1f),
            dash,
            parry,
            CombatTaxonomy.LightAttackDamageMultiplier,
            CombatTaxonomy.LightAttackPoiseMultiplier,
            lunge,
            hitstop,
            trauma);
        return so;
    }

    static AttackComboSO CreateRuntimeKerisHeavy(
        string id,
        float startup,
        float active,
        float recovery,
        float comboStart,
        float lunge,
        float hitstop,
        float trauma,
        float scale)
    {
        AttackComboSO.BuildNormalizedPhases(
            startup * scale, active * scale, recovery * scale,
            out float total, out Vector2 startupRange, out Vector2 activeRange);
        AttackComboSO.ComputeHeavyCancelWindows(activeRange, out Vector2 dash, out Vector2 parry);

        AttackComboSO so = ScriptableObject.CreateInstance<AttackComboSO>();
        so.EditorConfigure(
            id,
            AttackCategory.Heavy,
            total,
            startupRange,
            activeRange,
            new Vector2(Mathf.Clamp01(comboStart), 1f),
            dash,
            parry,
            CombatTaxonomy.HeavyFinisherDamageMultiplier,
            CombatTaxonomy.HeavyFinisherPoiseMultiplier,
            lunge,
            hitstop,
            trauma);
        return so;
    }

    static AttackComboSO[] CopyRemakeChain(IReadOnlyList<AttackComboSO> source)
    {
        if (source == null || source.Count == 0)
            return null;
        var copy = new AttackComboSO[source.Count];
        for (int i = 0; i < source.Count; i++)
            copy[i] = source[i];
        return copy;
    }

    bool TryGetComboStage(int zeroBasedIndex, out AttackComboSO combo, out AttackDefinitionSO legacy)
    {
        combo = null;
        legacy = null;

        if (remakeChain != null && zeroBasedIndex >= 0 && zeroBasedIndex < remakeChain.Length)
        {
            combo = remakeChain[zeroBasedIndex];
            if (combo != null)
                return true;
        }

        if (legacyChain != null && zeroBasedIndex >= 0 && zeroBasedIndex < legacyChain.Length)
        {
            legacy = legacyChain[zeroBasedIndex];
            if (legacy != null)
            {
                combo = legacy.RemakeCombo;
                return true;
            }
        }

        if (zeroBasedIndex == 0)
        {
            legacy = fallbackDefinition;
            combo = legacy != null ? legacy.RemakeCombo : null;
            return legacy != null || combo != null;
        }

        return false;
    }

    bool HasNextComboStage()
    {
        if (CurrentActiveDefinition != null && CurrentActiveDefinition.NextAttack != null)
            return true;
        return TryGetComboStage(CurrentComboStep, out _, out _);
    }

    void ResolveHits(
        AttackComboSO combo,
        AttackDefinitionSO legacy,
        int attackId,
        float damageMul,
        float poiseMul,
        float hitstop,
        float trauma)
    {
        WeaponDefinitionSO weapon = equipment != null ? equipment.ActiveWeapon : null;
        if (weapon != null && weapon.WeaponType == WeaponType.Bow)
        {
            if (!hitResolvedThisActivePulse)
            {
                FireSpiritArrow(legacy, damageMul);
                hitResolvedThisActivePulse = true;
            }
            return;
        }

        if (hitbox == null)
            return;

        float range = ResolveMeleeRange(weapon, legacy);
        float radius = legacy != null ? legacy.Radius : DefaultMeleeRadius;
        float halfAngle = ResolveHalfAttackAngle(weapon);

        Vector3 origin = (attackPoint != null && attackPoint != transform)
            ? attackPoint.position
            : transform.position + Vector3.up * 0.9f + GetPlanarFacing() * Mathf.Min(range, 1.2f);

        AttackInstanceId attackInstance = CurrentAttackInstanceId.IsValid
            ? CurrentAttackInstanceId
            : (attackId > 0 ? AttackInstanceId.FromRaw((uint)attackId) : AttackInstanceId.Invalid);

        int count = hitbox.Overlap(origin, radius, targetMask, hitbox.Buffer);
        for (int i = 0; i < count; i++)
        {
            Collider col = hitbox.Buffer[i];
            if (col == null || col.transform.IsChildOf(transform))
                continue;
            if (!IsInsideAttackCone(col, halfAngle, range))
                continue;
            if (!hitbox.TryHit(col, attackInstance))
                continue;

            float baseDamage = weapon != null
                ? weapon.BaseDamage
                : (legacy != null ? legacy.Damage : WeaponDefinitionSO.KerisBaseHpDamage);
            float damage = baseDamage * Mathf.Max(0f, damageMul);
            bool isCrit = false;
            if (weapon != null)
                damage = ApplyWeaponCritical(weapon, damage, out isCrit);
            if (artifact != null)
                damage = artifact.EvaluateContextualDamage(damage, col.gameObject);

            float basePoise = weapon != null && weapon.BasePoiseDamage > 0f
                ? weapon.BasePoiseDamage
                : (legacy != null ? legacy.Stagger : WeaponDefinitionSO.KerisBasePoiseDamage);
            float poise = basePoise * Mathf.Max(0f, poiseMul);

            DamageInfo info = DamageInfo.Create(damage, gameObject);
            info.AttackId = attackInstance.IsValid ? (int)attackInstance.Value : attackId;
            info.Stagger = poise;
            info.PoiseDamage = poise;
            info.PoiseAttackMultiplier = poiseMul;
            info.IsCritical = isCrit;
            if (isCrit)
                info.CriticalMultiplier = weapon != null ? weapon.CritMultiplier : 1f;

            DamageResult result = ResolveDamage(col, info);
            if (result.Outcome == DamageOutcome.Applied
                || result.Outcome == DamageOutcome.Killed
                || result.Outcome == DamageOutcome.PhaseGated)
            {
                ApplyHitFeel(col.gameObject, hitstop, trauma, origin, col);
            }
        }

        if (!finisherEffectFiredThisAttack && ShouldFireKerisWindProjectile(weapon, combo))
        {
            FireKerisWindProjectile(weapon, damageMul);
            finisherEffectFiredThisAttack = true;
        }

        if (!finisherEffectFiredThisAttack && ShouldExecuteKujangGroundSlam(weapon, combo))
        {
            ExecuteKujangGroundSlam(weapon, damageMul, poiseMul, hitstop, trauma);
            finisherEffectFiredThisAttack = true;
        }
    }

    static float ResolveMeleeRange(WeaponDefinitionSO weapon, AttackDefinitionSO legacy)
    {
        if (weapon != null && weapon.Range > 0f)
            return weapon.Range;
        if (legacy != null && legacy.Range > 0f)
            return legacy.Range;
        if (weapon != null && weapon.WeaponType == WeaponType.Kujang)
            return WeaponDefinitionSO.KujangAttackRangeMeters;
        return WeaponDefinitionSO.KerisAttackRangeMeters;
    }

    static float ResolveHalfAttackAngle(WeaponDefinitionSO weapon)
    {
        float angle;
        if (weapon != null && weapon.AttackAngleDegrees > 0f)
            angle = weapon.AttackAngleDegrees;
        else if (weapon != null && weapon.WeaponType == WeaponType.Kujang)
            angle = WeaponDefinitionSO.KujangAttackAngleDegrees;
        else
            angle = WeaponDefinitionSO.KerisAttackAngleDegrees;
        return Mathf.Max(1f, angle * 0.5f);
    }

    Vector3 GetPlanarFacing()
    {
        Vector3 dir = facing != null ? facing.FacingDirection : transform.forward;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f)
            dir = transform.forward;
        dir.y = 0f;
        return dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
    }

    bool IsInsideAttackCone(Collider col, float halfAngleDegrees, float maxRange)
    {
        Vector3 toTarget = col.bounds.center - transform.position;
        toTarget.y = 0f;
        float planarDist = toTarget.magnitude;
        if (planarDist > maxRange + 0.35f)
            return false;
        if (planarDist < 0.05f)
            return true;

        return Vector3.Angle(GetPlanarFacing(), toTarget / planarDist) <= halfAngleDegrees;
    }

    bool ShouldFireKerisWindProjectile(WeaponDefinitionSO weapon, AttackComboSO combo)
    {
        if (weapon == null || weapon.FinisherKind != WeaponFinisherKind.WindProjectile)
            return false;

        if (weapon.WeaponType != WeaponType.Keris && weapon.WeaponType != WeaponType.Sword)
            return false;

        int finisherStep = weapon.ComboHitCount > 0
            ? weapon.ComboHitCount
            : (remakeChain != null ? remakeChain.Length : WeaponDefinitionSO.KerisComboHits);

        if (CurrentComboStep == finisherStep)
            return true;

        return combo != null && combo.AttackCategory == AttackCategory.Heavy;
    }

    bool ShouldExecuteKujangGroundSlam(WeaponDefinitionSO weapon, AttackComboSO combo)
    {
        if (weapon == null)
            return false;

        bool isGroundSlamFinisher = weapon.FinisherKind == WeaponFinisherKind.GroundSlam
                                    || weapon.WeaponType == WeaponType.Kujang;
        if (!isGroundSlamFinisher)
            return false;

        if (weapon.WeaponType != WeaponType.Kujang && weapon.FinisherKind != WeaponFinisherKind.GroundSlam)
            return false;

        int finisherStep = weapon.ComboHitCount > 0
            ? weapon.ComboHitCount
            : (remakeChain != null ? remakeChain.Length : WeaponDefinitionSO.KujangComboHits);

        if (CurrentComboStep == finisherStep)
            return true;

        return combo != null && combo.AttackCategory == AttackCategory.Heavy;
    }

    float ApplyWeaponCritical(WeaponDefinitionSO weapon, float damage, out bool isCrit)
    {
        isCrit = false;
        if (weapon == null)
            return damage;

        float chance = Mathf.Clamp01(weapon.CritChance);
        if (chance <= 0f)
            return damage;

        if (Random.value > chance)
            return damage;

        isCrit = true;
        return damage * Mathf.Max(1f, weapon.CritMultiplier);
    }

    DamageResult ResolveDamage(Collider col, DamageInfo info)
    {
        if (DamageResolver.Instance != null)
            return DamageResolver.Instance.Resolve(col, info);

        if (CombatSystem.Instance != null)
            return CombatSystem.Instance.ApplyDamage(col, info);

        Debug.LogError($"[{nameof(PlayerCombatController)}] No DamageResolver — hit blocked (§11.1 / §46.3).", this);
        return DamageResult.Ignored;
    }

    void ApplyHitFeel(GameObject target, float hitstop, float trauma, Vector3 origin, Collider col)
    {
        if (hitstop > 0f)
        {
            if (HitstopScheduler.Instance != null)
            {
                HitstopScheduler.Instance.Play(target, hitstop);
                HitstopScheduler.Instance.Play(gameObject, hitstop);
            }
            else
            {
                // Legacy bridge already routes through HitstopScheduler when T-31 adapter is live.
                TimeEffectController.Play(hitstop);
            }
        }

        if (trauma > 0f)
            CameraEventManager.TriggerCameraShake(trauma);

        CombatImpactVfx.PlayAt(col != null ? col.ClosestPoint(origin) : origin);
    }

    void FireSpiritArrow(AttackDefinitionSO legacy, float damageMul)
    {
        ProjectilePool pool = ResolveProjectilePool();
        if (pool == null)
            return;

        float damage = (legacy != null ? legacy.Damage : 14f) * Mathf.Max(0f, damageMul);
        Vector3 origin = attackPoint != null
            ? attackPoint.position
            : transform.position + Vector3.up * 1.1f;
        Vector3 dir = GetPlanarAim();

        // Projectile owns a dedicated AttackInstanceId for its flight lifetime so
        // HitboxController.EndAttack at swing cleanup cannot wipe in-flight hit sets (§7.1).
        pool.Spawn(origin, dir, gameObject, true, damage, AttackInstanceId.Next(), 1, true);
        slashVfx?.PlayMuzzle(origin, dir);
    }

    void FireKerisWindProjectile(WeaponDefinitionSO weapon, float damageMul)
    {
        float range = weapon != null && weapon.FinisherProjectileRange > 0f
            ? weapon.FinisherProjectileRange
            : WeaponDefinitionSO.KerisWindProjectileRangeMeters;
        float baseDamage = weapon != null
            ? weapon.BaseDamage
            : WeaponDefinitionSO.KerisBaseHpDamage;
        float damage = baseDamage * Mathf.Max(0f, damageMul);
        if (weapon != null)
            damage = ApplyWeaponCritical(weapon, damage, out _);

        Vector3 origin = attackPoint != null
            ? attackPoint.position
            : transform.position + Vector3.up * 1.0f;
        Vector3 dir = GetPlanarAim();
        AttackInstanceId windAttackId = AttackInstanceId.Next();

        Projectile projectile = SpawnWindProjectile(origin, dir);
        if (projectile == null)
            return;

        float poise = weapon != null && weapon.BasePoiseDamage > 0f
            ? weapon.BasePoiseDamage * CombatTaxonomy.HeavyFinisherPoiseMultiplier
            : WeaponDefinitionSO.KerisBasePoiseDamage * CombatTaxonomy.HeavyFinisherPoiseMultiplier;

        projectile.LaunchWindWave(
            dir,
            gameObject,
            damage,
            range,
            windAttackId,
            distinctTargetCap: 16,
            poiseDamage: poise);
        slashVfx?.PlayMuzzle(origin, dir);
        slashVfx?.BeginSlash(CurrentComboStep, windAttackId);
    }

    /// <summary>
    /// §13.3 Kujang third-hit ground impact — baseline radius 2.8 m, full circle AoE.
    /// Uses a dedicated <see cref="AttackInstanceId"/> + <see cref="AttackHitRegistry"/>; HP via DamageResolver.
    /// </summary>
    void ExecuteKujangGroundSlam(
        WeaponDefinitionSO weapon,
        float damageMul,
        float poiseMul,
        float hitstop,
        float trauma)
    {
        float radius = weapon != null && weapon.FinisherAoERadius > 0f
            ? weapon.FinisherAoERadius
            : WeaponDefinitionSO.KujangGroundSlamRadiusMeters;

        // damageMul / poiseMul already include Heavy finisher multipliers from AttackComboSO.
        float baseDamage = weapon != null
            ? weapon.BaseDamage
            : WeaponDefinitionSO.KujangBaseHpDamage;
        float damage = baseDamage * Mathf.Max(0f, damageMul);
        bool isCrit = false;
        if (weapon != null)
            damage = ApplyWeaponCritical(weapon, damage, out isCrit);

        float basePoise = weapon != null && weapon.BasePoiseDamage > 0f
            ? weapon.BasePoiseDamage
            : WeaponDefinitionSO.KujangBasePoiseDamage;
        float poise = basePoise * Mathf.Max(0f, poiseMul);

        Vector3 origin = transform.position;
        AttackInstanceId slamId = AttackInstanceId.Next();

        PlayGroundSlamTelegraph(origin, radius);

        int count = Physics.OverlapSphereNonAlloc(
            origin + Vector3.up * 0.5f,
            radius,
            groundSlamOverlapBuffer,
            targetMask,
            QueryTriggerInteraction.Collide);

        for (int i = 0; i < count; i++)
        {
            Collider col = groundSlamOverlapBuffer[i];
            if (col == null || col.transform.IsChildOf(transform))
                continue;

            EntityRuntimeToken token = AttackHitRegistry.ResolveTargetToken(col);
            if (token.IsValid)
            {
                if (!AttackHitRegistry.Shared.TryRegisterHit(slamId, token))
                    continue;
            }
            else if (hitbox != null && !hitbox.TryHit(col, slamId))
            {
                continue;
            }

            DamageInfo info = DamageInfo.Create(damage, gameObject);
            info.AttackId = slamId.IsValid ? (int)slamId.Value : CurrentComboStep;
            info.Stagger = poise;
            info.PoiseDamage = poise;
            info.PoiseAttackMultiplier = poiseMul;
            info.IsCritical = isCrit;
            if (isCrit)
                info.CriticalMultiplier = weapon != null ? weapon.CritMultiplier : WeaponDefinitionSO.KujangCritMultiplier;
            info.HasThreatClass = true;
            info.ThreatClass = AttackThreatClass.StandardParryableMelee;

            DamageResult result = ResolveDamage(col, info);
            if (result.Outcome == DamageOutcome.Applied
                || result.Outcome == DamageOutcome.Killed
                || result.Outcome == DamageOutcome.PhaseGated)
            {
                ApplyHitFeel(col.gameObject, hitstop, trauma, origin, col);
            }
        }

        AttackHitRegistry.Shared.ClearAttack(slamId);
        slashVfx?.BeginSlash(CurrentComboStep, slamId);
        CameraEventManager.TriggerCameraShake(Mathf.Max(trauma, 0.85f));
    }

    void PlayGroundSlamTelegraph(Vector3 origin, float radius)
    {
        if (groundSlamTelegraph == null)
            groundSlamTelegraph = GetComponent<TelegraphIndicator>();
        if (groundSlamTelegraph == null)
            groundSlamTelegraph = gameObject.AddComponent<TelegraphIndicator>();

        groundSlamTelegraph.ShowExpandingRing(origin, radius, 0.22f);
    }

    Projectile SpawnWindProjectile(Vector3 origin, Vector3 direction)
    {
        Quaternion rotation = direction.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(direction)
            : Quaternion.identity;

        GameObject prefab = windProjectilePrefab;
        if (prefab == null && projectilePool != null)
            prefab = projectilePool.Prefab;
        if (prefab == null)
        {
            ProjectilePool pool = ResolveProjectilePool();
            prefab = pool != null ? pool.Prefab : null;
        }

        if (prefab == null)
            return null;

        GameObject go = PoolManager.Instance != null
            ? PoolManager.Instance.Get(prefab, origin, rotation)
            : Object.Instantiate(prefab, origin, rotation);

        return go != null ? go.GetComponent<Projectile>() : null;
    }

    ProjectilePool ResolveProjectilePool()
    {
        if (projectilePool != null)
            return projectilePool;
        projectilePool = Object.FindFirstObjectByType<ProjectilePool>();
        return projectilePool;
    }

    Vector3 GetPlanarAim()
    {
        Vector3 dir = facing != null ? facing.AimDirection : transform.forward;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f)
            dir = GetPlanarFacing();
        return dir.normalized;
    }

    void EnsureRuntimeLegacyAttacks()
    {
        if (slash1 != null)
            return;

        // Legacy 3-step bridge retained for non-Keris weapons without remake chains.
        slash1 = AttackDefinitionSO.CreateRuntime("Keris Slash 1", WeaponDefinitionSO.KerisBaseHpDamage, WeaponDefinitionSO.KerisAttackRangeMeters);
        slash1.Startup = 0.05f;
        slash1.Active = 0.09f;
        slash1.Recovery = 0.1f;
        slash1.Stagger = WeaponDefinitionSO.KerisBasePoiseDamage;
        slash1.Radius = 0.85f;
        slash1.HitstopDuration = 0.03f;
        slash1.CameraShakeIntensity = 0.35f;
        slash1.ComboWindowStartNormalized = 0.38f;
        slash1.ForwardLungeSpeed = 3.2f;

        slash2 = AttackDefinitionSO.CreateRuntime("Keris Slash 2", WeaponDefinitionSO.KerisBaseHpDamage, WeaponDefinitionSO.KerisAttackRangeMeters);
        slash2.Startup = 0.05f;
        slash2.Active = 0.09f;
        slash2.Recovery = 0.1f;
        slash2.Stagger = WeaponDefinitionSO.KerisBasePoiseDamage;
        slash2.Radius = 0.9f;
        slash2.HitstopDuration = 0.035f;
        slash2.CameraShakeIntensity = 0.45f;
        slash2.ComboWindowStartNormalized = 0.38f;
        slash2.ForwardLungeSpeed = 3.6f;

        slash3 = AttackDefinitionSO.CreateRuntime("Keris Finisher", WeaponDefinitionSO.KerisBaseHpDamage * CombatTaxonomy.HeavyFinisherDamageMultiplier, WeaponDefinitionSO.KerisAttackRangeMeters);
        slash3.Startup = 0.08f;
        slash3.Active = 0.12f;
        slash3.Recovery = 0.18f;
        slash3.Stagger = WeaponDefinitionSO.KerisBasePoiseDamage * CombatTaxonomy.HeavyFinisherPoiseMultiplier;
        slash3.Radius = 1.05f;
        slash3.HitstopDuration = 0.05f;
        slash3.CameraShakeIntensity = 0.9f;
        slash3.ForwardLungeSpeed = 5f;
        slash3.ForwardLungeDuration = 0.1f;

        spiritShot = AttackDefinitionSO.CreateRuntime("Spirit Arrow", 14f, 14f);
        spiritShot.Startup = 0.08f;
        spiritShot.Active = 0.04f;
        spiritShot.Recovery = 0.22f;
        spiritShot.Stagger = 12f;
        spiritShot.HitstopDuration = 0.02f;
        spiritShot.CameraShakeIntensity = 0.2f;
        spiritShot.ForwardLungeSpeed = 0f;
    }

    void HandleDeath()
    {
        inputBuffer?.NotifyDeath();
        input?.ClearBuffer();
        CancelAttackInternal(clearState: false);
        SetState(PlayerActionState.Dead);
        anim?.PlayDead();
    }

    void OnDrawGizmosSelected()
    {
        AttackDefinitionSO def = CurrentActiveDefinition != null ? CurrentActiveDefinition : fallbackDefinition;
        if (def == null)
            return;

        Vector3 origin = (attackPoint != null && attackPoint != transform)
            ? attackPoint.position
            : transform.position + Vector3.up * 0.9f + transform.forward * def.Range;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(origin, def.Radius);
    }
}
