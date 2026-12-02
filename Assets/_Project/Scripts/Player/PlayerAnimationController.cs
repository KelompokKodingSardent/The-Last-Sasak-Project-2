using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.Player.Health;
using TheLastSasak.Player.Stats;
using UnityEngine;

/// <summary>
/// Visual-only Animator bridge (Re-make §4.5 / §34.1–34.4 / T-101).
/// Locomotion uses a facing-relative 2D blend (MoveX/MoveZ). Light attacks prefer the Upper Body
/// layer; Heavy / Dash / Parry / Cinematic force Full Body. Parameters follow gameplay state —
/// never authorize damage, hitboxes, cancels, counters, or completion via Animation Events alone.
/// </summary>
[DisallowMultipleComponent]
public class PlayerAnimationController : MonoBehaviour
{
    public const int BaseLocomotionLayer = 0;
    public const int UpperBodyLayer = 1;
    public const int FullBodyLayer = 2;

    public const string ParamSpeed = "Speed";
    public const string ParamMoveX = "MoveX";
    public const string ParamMoveZ = "MoveZ";
    public const string ParamAttackIndex = "AttackIndex";
    public const string ParamAttackSpeed = "AttackSpeed";
    public const string ParamAttackProgress = "AttackProgress";
    public const string ParamAttack = "Attack";
    public const string ParamAttackCategory = "AttackCategory";
    public const string ParamUseUpperBody = "UseUpperBody";
    public const string ParamUseFullBody = "UseFullBody";
    public const string ParamDodge = "Dodge";
    public const string ParamParry = "Parry";
    public const string ParamParrySuccess = "ParrySuccess";
    public const string ParamHit = "Hit";
    public const string ParamDead = "Dead";
    public const string ParamActionState = "ActionState";

    [Header("Wiring")]
    [SerializeField] Animator animator;
    [SerializeField] PlayerMotor motor;
    [SerializeField] PlayerFacingController facing;
    [SerializeField] PlayerCombatController combat;
    [SerializeField] PlayerStatController stats;

    [Header("Layer Weights (§34.2–34.3)")]
    [SerializeField] [Range(0f, 1f)] float upperBodyAttackWeight = 1f;
    [SerializeField] [Range(0f, 1f)] float fullBodyActionWeight = 1f;
    [SerializeField] float layerBlendSpeed = 12f;

    [Header("Locomotion (§34.1 / §4.5)")]
    [SerializeField] float speedDampTime = 0.06f;
    [SerializeField] float moveDampTime = 0.08f;

    [Tooltip("§34.4 — Animation Events must never be the sole authority for gameplay.")]
    [SerializeField] bool ignoreGameplayCriticalAnimationEvents = true;

    static readonly int SpeedHash = Animator.StringToHash(ParamSpeed);
    static readonly int MoveXHash = Animator.StringToHash(ParamMoveX);
    static readonly int MoveZHash = Animator.StringToHash(ParamMoveZ);
    static readonly int AttackIndexHash = Animator.StringToHash(ParamAttackIndex);
    static readonly int AttackSpeedHash = Animator.StringToHash(ParamAttackSpeed);
    static readonly int AttackProgressHash = Animator.StringToHash(ParamAttackProgress);
    static readonly int AttackHash = Animator.StringToHash(ParamAttack);
    static readonly int AttackCategoryHash = Animator.StringToHash(ParamAttackCategory);
    static readonly int UseUpperBodyHash = Animator.StringToHash(ParamUseUpperBody);
    static readonly int UseFullBodyHash = Animator.StringToHash(ParamUseFullBody);
    static readonly int DodgeHash = Animator.StringToHash(ParamDodge);
    static readonly int ParryHash = Animator.StringToHash(ParamParry);
    static readonly int ParrySuccessHash = Animator.StringToHash(ParamParrySuccess);
    static readonly int HitHash = Animator.StringToHash(ParamHit);
    static readonly int DeadHash = Animator.StringToHash(ParamDead);
    static readonly int ActionStateHash = Animator.StringToHash(ParamActionState);

#pragma warning disable CS0618
    AttackController attack;
#pragma warning restore CS0618
    Health health;
    PlayerHealthComponent playerHealth;

    readonly HashSet<int> validParameters = new HashSet<int>();
    float lastKnownHealth = -1f;
    float _upperBodyWeight;
    float _fullBodyWeight;
    bool _fullBodyLocked;
    AttackCategory _activeAttackCategory = AttackCategory.Light;

    public Animator Animator => animator;
    public bool IgnoreGameplayCriticalAnimationEvents => ignoreGameplayCriticalAnimationEvents;
    public AttackCategory ActiveAttackCategory => _activeAttackCategory;
    public bool IsFullBodyActionActive => _fullBodyLocked || _fullBodyWeight > 0.5f;

    void Awake()
    {
        CacheRefs();
        CacheAnimatorParameters();
        _upperBodyWeight = 0f;
        _fullBodyWeight = 0f;
        ApplyLayerWeightsImmediate();
    }

    void OnEnable()
    {
        if (playerHealth != null)
        {
            lastKnownHealth = playerHealth.CurrentHealth;
            playerHealth.OnHealthChanged += HandleHealthChanged;
        }
        else if (health != null)
        {
            lastKnownHealth = health.CurrentHealth;
            health.OnHealthChanged += HandleHealthChanged;
        }
    }

    void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged -= HandleHealthChanged;
        if (health != null)
            health.OnHealthChanged -= HandleHealthChanged;
    }

    public void RefreshAnimatorReference()
    {
        animator = GetComponentInChildren<Animator>();
        CacheAnimatorParameters();
        ApplyLayerWeightsImmediate();
    }

    void CacheRefs()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (motor == null)
            motor = GetComponent<PlayerMotor>();
        if (facing == null)
            facing = GetComponent<PlayerFacingController>();
        if (combat == null)
            combat = GetComponent<PlayerCombatController>();
#pragma warning disable CS0618
        attack = GetComponent<AttackController>();
#pragma warning restore CS0618
        if (stats == null)
            stats = GetComponent<PlayerStatController>();
        health = GetComponent<Health>();
        playerHealth = GetComponent<PlayerHealthComponent>();
    }

    void CacheAnimatorParameters()
    {
        validParameters.Clear();
        if (animator == null)
            return;

        foreach (AnimatorControllerParameter param in animator.parameters)
            validParameters.Add(param.nameHash);
    }

    void Update()
    {
        if (animator == null || motor == null)
            return;

        TickLocomotionBlend();
        TickCombatProgress();
        TickLayerWeights();
        TickActionStateParam();
    }

    void TickLocomotionBlend()
    {
        Vector3 vel = motor.PlanarVelocity;
        SetFloat(SpeedHash, vel.magnitude, speedDampTime);

        // §4.5 / §34.1 — 2D blend relative to Facing Direction (not raw transform if they diverge).
        Vector3 face = facing != null ? facing.FacingDirection : transform.forward;
        face.y = 0f;
        if (face.sqrMagnitude < 0.0001f)
            face = transform.forward;
        face.Normalize();

        Quaternion faceRot = Quaternion.LookRotation(face, Vector3.up);
        Vector3 localVel = Quaternion.Inverse(faceRot) * vel;

        float maxSpeed = stats != null && stats.FinalMoveSpeed > 0.1f ? stats.FinalMoveSpeed : 8f;
        SetFloat(MoveXHash, Mathf.Clamp(localVel.x / maxSpeed, -1f, 1f), moveDampTime);
        SetFloat(MoveZHash, Mathf.Clamp(localVel.z / maxSpeed, -1f, 1f), moveDampTime);
    }

    void TickCombatProgress()
    {
        if (combat == null || combat.State != PlayerActionState.Attacking)
            return;

        SetFloat(AttackProgressHash, combat.ActionProgress);
    }

    void TickLayerWeights()
    {
        float targetUpper = 0f;
        float targetFull = 0f;

        if (combat != null)
        {
            switch (combat.State)
            {
                case PlayerActionState.Attacking:
                    if (RequiresFullBody(_activeAttackCategory))
                        targetFull = fullBodyActionWeight;
                    else
                        targetUpper = upperBodyAttackWeight;
                    break;
                case PlayerActionState.Dodging:
                case PlayerActionState.Parrying:
                    targetFull = fullBodyActionWeight;
                    break;
                case PlayerActionState.Dead:
                    targetFull = fullBodyActionWeight;
                    break;
            }

            if (combat.IsCinematicBossParryActive)
                targetFull = fullBodyActionWeight;
        }

        if (_fullBodyLocked)
            targetFull = fullBodyActionWeight;

        float dt = Time.deltaTime;
        _upperBodyWeight = Mathf.MoveTowards(_upperBodyWeight, targetUpper, layerBlendSpeed * dt);
        _fullBodyWeight = Mathf.MoveTowards(_fullBodyWeight, targetFull, layerBlendSpeed * dt);
        ApplyLayerWeightsImmediate();
    }

    void TickActionStateParam()
    {
        if (combat == null)
            return;
        SetInt(ActionStateHash, (int)combat.State);
    }

    void ApplyLayerWeightsImmediate()
    {
        if (animator == null)
            return;

        if (animator.layerCount > UpperBodyLayer)
            animator.SetLayerWeight(UpperBodyLayer, _upperBodyWeight);
        if (animator.layerCount > FullBodyLayer)
            animator.SetLayerWeight(FullBodyLayer, _fullBodyWeight);
    }

    /// <summary>Legacy entry — treats as Light Upper Body attack.</summary>
    public void PlayAttack()
    {
        PlayAttack(AttackCategory.Light);
    }

    /// <summary>§34.2–34.3 — Light → Upper Body; Heavy/Counters → Full Body.</summary>
    public void PlayAttack(AttackCategory category)
    {
        _activeAttackCategory = category;
        int step = combat != null
            ? Mathf.Max(1, combat.CurrentComboStep)
#pragma warning disable CS0618
            : (attack != null ? Mathf.Max(1, attack.CurrentComboStep) : 1);
#pragma warning restore CS0618
        float atkSpeed = stats != null ? Mathf.Max(0.1f, stats.FinalAttackSpeed) : 1f;
        bool fullBody = RequiresFullBody(category);

        SetInt(AttackIndexHash, step);
        SetInt(AttackCategoryHash, (int)category);
        SetFloat(AttackSpeedHash, atkSpeed);
        if (combat != null)
            SetFloat(AttackProgressHash, combat.ActionProgress);

        SetBool(UseUpperBodyHash, !fullBody);
        SetBool(UseFullBodyHash, fullBody);
        _fullBodyLocked = fullBody;

        if (fullBody)
        {
            _fullBodyWeight = fullBodyActionWeight;
            _upperBodyWeight = 0f;
        }
        else
        {
            _upperBodyWeight = upperBodyAttackWeight;
        }

        ApplyLayerWeightsImmediate();
        SetTrigger(AttackHash);
    }

    public void PlayDodge()
    {
        BeginFullBodyAction();
        SetTrigger(DodgeHash);
    }

    public void PlayParry()
    {
        BeginFullBodyAction();
        SetTrigger(ParryHash);
    }

    public void PlayParrySuccess()
    {
        BeginFullBodyAction();
        SetTrigger(ParrySuccessHash);
    }

    public void PlayCinematicCounter()
    {
        PlayAttack(AttackCategory.CinematicCounter);
    }

    public void PlayHit() => SetTrigger(HitHash);

    public void PlayDead()
    {
        BeginFullBodyAction();
        SetBool(DeadHash, true);
    }

    /// <summary>Called by <see cref="PlayerCombatController"/> when the action timeline returns to Idle.</summary>
    public void NotifyActionTimelineIdle()
    {
        _fullBodyLocked = false;
        SetBool(UseUpperBodyHash, false);
        SetBool(UseFullBodyHash, false);
        SetFloat(AttackProgressHash, 0f);
    }

    /// <summary>
    /// §34.4 safety: Animation Event receivers must not apply damage / open hitboxes.
    /// Keep stubs so authored clips with leftover events do not throw MissingMethodException.
    /// </summary>
    public void AnimEvent_HitboxOn() { /* intentionally empty — HitboxController owns activation */ }
    public void AnimEvent_HitboxOff() { /* intentionally empty */ }
    public void AnimEvent_DealDamage() { /* intentionally empty — DamageResolver owns HP writes */ }
    public void AnimEvent_CancelWindow() { /* intentionally empty — PlayerCombatController owns cancels */ }
    public void AnimEvent_CounterWindow() { /* intentionally empty — CounterOpportunityController owns */ }
    public void AnimEvent_ActionComplete() { /* intentionally empty — Action Timeline owns completion */ }

    public static bool RequiresFullBody(AttackCategory category)
    {
        switch (category)
        {
            case AttackCategory.Heavy:
            case AttackCategory.ParryCounter:
            case AttackCategory.DodgeCounter:
            case AttackCategory.CinematicCounter:
                return true;
            case AttackCategory.Light:
            default:
                return false;
        }
    }

    void BeginFullBodyAction()
    {
        _fullBodyLocked = true;
        _fullBodyWeight = fullBodyActionWeight;
        _upperBodyWeight = 0f;
        SetBool(UseUpperBodyHash, false);
        SetBool(UseFullBodyHash, true);
        ApplyLayerWeightsImmediate();
    }

    void HandleHealthChanged(float current, float max)
    {
        if (lastKnownHealth > 0f && current < lastKnownHealth && current > 0f)
            PlayHit();
        lastKnownHealth = current;
    }

    void SetTrigger(int hash)
    {
        if (animator != null && validParameters.Contains(hash))
            animator.SetTrigger(hash);
    }

    void SetBool(int hash, bool value)
    {
        if (animator != null && validParameters.Contains(hash))
            animator.SetBool(hash, value);
    }

    void SetInt(int hash, int value)
    {
        if (animator != null && validParameters.Contains(hash))
            animator.SetInteger(hash, value);
    }

    void SetFloat(int hash, float value)
    {
        if (animator != null && validParameters.Contains(hash))
            animator.SetFloat(hash, value);
    }

    void SetFloat(int hash, float value, float dampTime)
    {
        if (animator != null && validParameters.Contains(hash))
            animator.SetFloat(hash, value, dampTime, Time.deltaTime);
    }
}
