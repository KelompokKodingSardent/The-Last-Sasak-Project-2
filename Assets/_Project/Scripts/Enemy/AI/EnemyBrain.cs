using System.Collections.Generic;
using System.Reflection;
using TheLastSasak.Data;
using TheLastSasak.Enemy;
using TheLastSasak.Enemy.Combat;
using UnityEngine;

/// <summary>
/// Serialized runtime state machine for <see cref="EnemyBrain"/> (Remake §19.0–19.2 / §17.1–17.2).
/// Ordinals 0–9 are frozen for prefab/scene safety; Spawn / HitReactionRecovery append only.
/// Prefer Remake labels via <see cref="EnemyState"/> + <see cref="EnemyStateMapping"/>.
/// </summary>
public enum EnemyBrainState
{
    /// <summary>Legacy dormant; treated as post-spawn idle when player not yet detected.</summary>
    Idle = 0,
    Approach = 1,
    /// <summary>§19.0 CombatPositioning.</summary>
    Positioning = 2,
    Telegraph = 3,
    /// <summary>§19.0 Windup.</summary>
    Startup = 4,
    /// <summary>§19.0 ActiveHitbox.</summary>
    Execution = 5,
    Recovery = 6,
    Staggered = 7,
    /// <summary>§19.0 Surround / Reposition (token denied or post-attack).</summary>
    Reposition = 8,
    Dead = 9,
    /// <summary>§19.0 Spawn entry (appended — does not reorder legacy ordinals).</summary>
    Spawn = 10,
    /// <summary>§17.2 Ordinary HitReactionRecovery 0.45s (non-extending).</summary>
    HitReactionRecovery = 11
}

[RequireComponent(typeof(EnemyMovement))]
[RequireComponent(typeof(EnemyAttackController))]
[RequireComponent(typeof(Health))]
public class EnemyBrain : MonoBehaviour
{
    /// <summary>§19.2 Outer-ring decision interval (seconds). Movement/visuals stay per-frame.</summary>
    public const float OuterRingDecisionIntervalSeconds = 0.10f;

    /// <summary>§24.2 Spawn Grace — matches SpawnFairnessValidator (no tokens/projectiles/damage).</summary>
    public const float SpawnSettleSeconds = TheLastSasak.World.Spawning.SpawnFairnessValidator.SpawnGraceDurationSeconds;
    [Header("Definisi Archetype (Wajib Di-assign)")]
    [SerializeField] private EnemyDefinitionSO definition;

    [Header("Phase 4 — Enemy Modifiers (Opsional)")]
    [SerializeField] private List<EnemyModifierSO> initialModifiers = new List<EnemyModifierSO>();

    [Header("Debug State (Read-Only)")]
    [SerializeField] private EnemyBrainState currentState = EnemyBrainState.Spawn;
    [SerializeField] private int currentStage = 1;
    [SerializeField] private int staggerBreakCount = 0;
    [SerializeField] private EnemyTacticalRole currentRoleDebug = EnemyTacticalRole.Hold;
    [SerializeField] private CombatSector currentSectorDebug = CombatSector.Front;
    [SerializeField] private string currentPatternDebug;
    [SerializeField] private bool isEmpoweredDebug;
    [SerializeField] private bool isGuardActiveDebug;
    [SerializeField] private bool isOuterRingDebug;
    [SerializeField] private EnemyState remakeStateDebug = EnemyState.Spawn;

    private EnemyMovement _movement;
    private EnemyAttackController _attackController;
    private Health _health;
    private EnemyHealthPoise _healthPoise;
    private StaggerComponent _stagger;
    private Transform _playerTarget;

    private readonly Dictionary<EnemyAttackPatternSO, float> _patternCooldowns = new Dictionary<EnemyAttackPatternSO, float>();
    private readonly List<EnemyAttackPatternSO> _activePatterns = new List<EnemyAttackPatternSO>();
    private readonly List<EnemyAttackPatternSO> _runtimeFallbackPatterns = new List<EnemyAttackPatternSO>();
    private readonly List<EnemyModifierSO> _activeModifiers = new List<EnemyModifierSO>();

    private EnemyAttackPatternSO _selectedPattern;
    private int _currentSwingIndex;
    private float _stateTimer;
    private float _stateDuration;
    private float _decisionTimer;
    private float _outerRingDecisionTimer;
    private float _sideDashCooldownTimer;
    private float _strafeSign = 1f;
    private float _strafeSwitchTimer;
    private bool _isSideDashReposition;
    private bool _isSurroundReposition;
    private Vector3 _repositionDestination;

    // Phase 3: Controller Empower Buff State
    private float _empowerTimer;
    private float _empowerSpeedMultiplier = 1f;
    private float _empowerDamageMultiplier = 1f;

    // Phase 4: Boss Stage & Modifier Multipliers
    private float _stageMoveSpeedMult = 1f;
    private float _stageCooldownMult = 1f;
    private float _stageDecisionMult = 1f;
    private float _stageDamageMult = 1f;

    private float _modMoveSpeedMult = 1f;
    private float _modRepositionSpeedMult = 1f;
    private float _modCooldownMult = 1f;
    private float _modDecisionMult = 1f;
    private float _modDamageMult = 1f;
    private float _modBonusStaggerRes = 0f;
    private float _modBonusFlankChance = 0f;
    private float _modBonusChainChance = 0f;
    private bool _modGrantGuard;
    private bool _modGrantSideDash;
    private bool _modForceReposition;

    private float _initialMaxStagger = 100f;

    // Cached reflection untuk membaca rasio HP dari Health.cs tanpa ketergantungan nama field
    private FieldInfo _healthCurField;
    private FieldInfo _healthMaxField;
    private PropertyInfo _healthCurProp;
    private PropertyInfo _healthMaxProp;

    public EnemyBrainState CurrentState => currentState;
    public EnemyState RemakeState => EnemyStateMapping.ToRemake(currentState);
    public int CurrentStage => currentStage;
    public bool IsEliteOrBoss => definition != null &&
        (definition.IsEliteOrBoss || definition.Archetype == EnemyArchetype.Elite || definition.Archetype == EnemyArchetype.Boss);

    /// <summary>§19.0 Telegraph / Windup / ActiveHitbox commit window.</summary>
    public bool IsInAttackPipeline => EnemyStateMapping.IsAttackPipeline(currentState);

    /// <summary>True while ordinary HitReactionRecovery or elite/boss Staggered blocks decisions.</summary>
    public bool IsInHitReactionOrStagger =>
        currentState == EnemyBrainState.HitReactionRecovery || currentState == EnemyBrainState.Staggered;

    /// <summary>§19.1 interrupt reason for cleanup + recovery/death transition.</summary>
    public enum InterruptReason : byte
    {
        Parried = 0,
        HitReaction = 1,
        Stagger = 2,
        Death = 3,
        External = 4,
        Reset = 5
    }

    public float SpeedMultiplier => (_empowerTimer > 0f ? _empowerSpeedMultiplier : 1f) * _stageMoveSpeedMult * _modMoveSpeedMult;
    public float RepositionSpeedMultiplier => (_empowerTimer > 0f ? _empowerSpeedMultiplier : 1f) * _stageMoveSpeedMult * _modRepositionSpeedMult;
    public float DamageMultiplier => (_empowerTimer > 0f ? _empowerDamageMultiplier : 1f) * _stageDamageMult * _modDamageMult;

    public EnemyDefinitionSO Definition
    {
        get => definition;
        set => Bind(value);
    }

    private void Awake()
    {
        _movement = GetComponent<EnemyMovement>();
        _attackController = GetComponent<EnemyAttackController>();
        _health = GetComponent<Health>();
        _healthPoise = GetComponent<EnemyHealthPoise>();
        _stagger = GetComponent<StaggerComponent>();
        _strafeSign = Random.value > 0.5f ? 1f : -1f;

        if (_stagger != null)
            _initialMaxStagger = _stagger.MaxStagger;

        CacheHealthReflection();
    }

    private void OnEnable()
    {
        if (_health != null)
            _health.OnDied += HandleDied;

        if (_healthPoise != null)
        {
            _healthPoise.OnDied += HandleDied;
            _healthPoise.OnHitReactionStarted += HandleOrdinaryHitReaction;
            _healthPoise.OnPoiseBroken += HandlePoiseBroken;
            _healthPoise.OnStunEnded += HandleStunEnded;
        }

        _attackController.OnAttackParried += HandleParried;

        if (_stagger != null)
            _stagger.OnStaggered += HandleStaggerBroken;

        if (CombatDirector.Instance != null)
            CombatDirector.Instance.RegisterEnemy(this);
    }

    private void OnDisable()
    {
        if (_health != null)
            _health.OnDied -= HandleDied;

        if (_healthPoise != null)
        {
            _healthPoise.OnDied -= HandleDied;
            _healthPoise.OnHitReactionStarted -= HandleOrdinaryHitReaction;
            _healthPoise.OnPoiseBroken -= HandlePoiseBroken;
            _healthPoise.OnStunEnded -= HandleStunEnded;
        }

        _attackController.OnAttackParried -= HandleParried;

        if (_stagger != null)
            _stagger.OnStaggered -= HandleStaggerBroken;

        // §19.1 — release Attack Token immediately on disable / pool return.
        ReleaseDirectorSlot();

        if (CombatDirector.Instance != null)
            CombatDirector.Instance.UnregisterEnemy(this);
    }

    private void Start()
    {
        FindPlayer();
        RebuildModifierCache();
        ApplyDefinitionStats();
        InitializePatterns();

        if (_healthPoise != null && definition != null)
            _healthPoise.ConfigureFromDefinition(definition);

        if (CombatDirector.Instance != null)
            CombatDirector.Instance.RegisterEnemy(this);

        // §19.0 Spawn → Approach
        ChangeState(EnemyBrainState.Spawn);
    }

    public void Bind(EnemyDefinitionSO newDefinition)
    {
        definition = newDefinition;
        currentStage = 1;
        staggerBreakCount = 0;
        ResetStageMultipliers();
        RebuildModifierCache();
        ApplyDefinitionStats();
        InitializePatterns();

        if (_healthPoise == null)
            _healthPoise = GetComponent<EnemyHealthPoise>();
        _healthPoise?.ConfigureFromDefinition(definition);

        ResetBrain();

        var bossPhase = GetComponent<BossPhaseController>();
        bossPhase?.Bind(definition);

        // Archetype reads Definition from brain; no bind API required.
        _ = GetComponent<EnemyArchetypeBehaviour>();
    }

    /// <summary>External stun used by charger wall collision and hazard scripts.</summary>
    public void ApplyExternalStun(float duration)
    {
        if (currentState == EnemyBrainState.Dead)
            return;

        if (_stagger != null && duration > 0.01f)
            _stagger.Add(MaxStaggerSafe(), true);

        PerformInterruptCleanup(InterruptReason.External);
    }

    /// <summary>
    /// Sync stage multipliers from <see cref="BossPhaseController"/> after a §11.4 phase gate completes (T-77).
    /// Does not re-run HP threshold evaluation — the phase controller owns the gate.
    /// </summary>
    public void SyncBossPhaseFromController(int phase, BossStageConfig cfg)
    {
        if (cfg == null)
            return;

        currentStage = Mathf.Max(1, phase);
        _stageMoveSpeedMult = cfg.moveSpeedMultiplier;
        _stageCooldownMult = cfg.cooldownMultiplier;
        _stageDecisionMult = cfg.decisionDelayMultiplier;
        _stageDamageMult = cfg.damageMultiplier;
    }

    /// <summary>True when remake BossPatternSO executors own the attack pipeline (T-77).</summary>
    public bool IsBossPatternPipelineSuppressed
    {
        get
        {
            BossPhaseController phase = GetComponent<BossPhaseController>();
            return phase != null && phase.SuppressOrdinaryAttackPipeline;
        }
    }

    /// <summary>
    /// §19.1 Interrupt Cleanup [LOCK] — when dying or interrupted during Telegraph / Windup / ActiveHitbox:
    /// (1) disable Active Hitbox, (2) release Attack Token, (3) clear pending attack,
    /// (4) prevent duplicate damage, (5) transition to recovery or death.
    /// Released projectiles keep their trajectory (§19.1).
    /// </summary>
    public void PerformInterruptCleanup(InterruptReason reason)
    {
        bool wasAttackPipeline = IsInAttackPipeline ||
                                 currentState == EnemyBrainState.Recovery ||
                                 (_attackController != null && _attackController.HasPendingAttack);

        // Steps 1, 3, 4 — hitbox off, pending cleared, duplicate-hit registry wiped.
        _attackController?.ExecuteInterruptCleanup();
        _movement?.CancelLunge();

        // Step 2 — Attack Token release via sole owner (T-38).
        ReleaseDirectorSlot();

        _selectedPattern = null;
        _currentSwingIndex = 0;
        currentPatternDebug = null;

        // Step 5 — correct recovery / death transition.
        switch (reason)
        {
            case InterruptReason.Death:
                if (currentState != EnemyBrainState.Dead)
                    ChangeState(EnemyBrainState.Dead);
                break;

            case InterruptReason.Stagger:
            case InterruptReason.External:
                if (currentState != EnemyBrainState.Dead)
                    ChangeState(EnemyBrainState.Staggered);
                break;

            case InterruptReason.HitReaction:
                if (currentState != EnemyBrainState.Dead && currentState != EnemyBrainState.HitReactionRecovery)
                    ChangeState(EnemyBrainState.HitReactionRecovery);
                break;

            case InterruptReason.Parried:
                if (currentState == EnemyBrainState.Dead || currentState == EnemyBrainState.Staggered)
                    break;
                currentState = EnemyBrainState.Recovery;
                _stateTimer = 0f;
                _stateDuration = 0.75f;
                break;

            case InterruptReason.Reset:
                // Caller (ResetBrain) owns the next state transition.
                break;

            default:
                if (wasAttackPipeline && currentState != EnemyBrainState.Dead)
                {
                    currentState = EnemyBrainState.Recovery;
                    _stateTimer = 0f;
                    _stateDuration = 0.45f;
                }
                break;
        }
    }

    private float MaxStaggerSafe()
    {
        return _stagger != null ? Mathf.Max(1f, _stagger.MaxStagger) : 100f;
    }

    // Overload kompatibilitas untuk RoomEncounterController.cs (3 argumen)
    public void Bind(EnemyDefinitionSO newDefinition, object arg2, object arg3)
    {
        if (arg2 is Transform t2) _playerTarget = t2;
        else if (arg2 is GameObject g2) _playerTarget = g2.transform;
        else if (arg2 is ProjectilePool p2) _attackController.SetProjectilePool(p2);

        if (arg3 is Transform t3) _playerTarget = t3;
        else if (arg3 is GameObject g3) _playerTarget = g3.transform;
        else if (arg3 is ProjectilePool p3) _attackController.SetProjectilePool(p3);

        Bind(newDefinition);
    }

    public void AddModifier(EnemyModifierSO modifier)
    {
        if (modifier == null || _activeModifiers.Contains(modifier)) return;
        _activeModifiers.Add(modifier);
        RecalculateModifiers();
        ApplyDefinitionStats();
        if (modifier.ExtraAttackPattern != null && !_patternCooldowns.ContainsKey(modifier.ExtraAttackPattern))
        {
            _activePatterns.Add(modifier.ExtraAttackPattern);
            _patternCooldowns.Add(modifier.ExtraAttackPattern, 0f);
        }
    }

    public void ClearModifiers()
    {
        _activeModifiers.Clear();
        RecalculateModifiers();
        ApplyDefinitionStats();
    }

    public void ApplyEmpower(float duration, float speedMult, float damageMult)
    {
        _empowerTimer = Mathf.Max(_empowerTimer, duration);
        _empowerSpeedMultiplier = Mathf.Max(_empowerSpeedMultiplier, speedMult);
        _empowerDamageMultiplier = Mathf.Max(_empowerDamageMultiplier, damageMult);
    }

    private void RebuildModifierCache()
    {
        _activeModifiers.Clear();
        if (initialModifiers != null)
        {
            for (int i = 0; i < initialModifiers.Count; i++)
            {
                if (initialModifiers[i] != null && !_activeModifiers.Contains(initialModifiers[i]))
                    _activeModifiers.Add(initialModifiers[i]);
            }
        }
        RecalculateModifiers();
    }

    private void RecalculateModifiers()
    {
        _modMoveSpeedMult = 1f;
        _modRepositionSpeedMult = 1f;
        _modCooldownMult = 1f;
        _modDecisionMult = 1f;
        _modDamageMult = 1f;
        _modBonusStaggerRes = 0f;
        _modBonusFlankChance = 0f;
        _modBonusChainChance = 0f;
        _modGrantGuard = false;
        _modGrantSideDash = false;
        _modForceReposition = false;

        for (int i = 0; i < _activeModifiers.Count; i++)
        {
            EnemyModifierSO mod = _activeModifiers[i];
            if (mod == null) continue;

            _modMoveSpeedMult *= mod.MoveSpeedMultiplier;
            _modRepositionSpeedMult *= mod.RepositionSpeedMultiplier;
            _modCooldownMult *= mod.AttackCooldownMultiplier;
            _modDecisionMult *= mod.DecisionDelayMultiplier;
            _modDamageMult *= mod.DamageMultiplier;
            _modBonusStaggerRes += mod.BonusStaggerResistance;
            _modBonusFlankChance += mod.BonusFlankRepositionChance;
            _modBonusChainChance += mod.BonusChainChance;
            if (mod.GrantFrontalGuard) _modGrantGuard = true;
            if (mod.GrantSideDash) _modGrantSideDash = true;
            if (mod.ForceRepositionAfterAttack) _modForceReposition = true;
        }
    }

    private void ResetStageMultipliers()
    {
        _stageMoveSpeedMult = 1f;
        _stageCooldownMult = 1f;
        _stageDecisionMult = 1f;
        _stageDamageMult = 1f;
    }

    private void ApplyDefinitionStats()
    {
        if (definition == null) return;

        if (_stagger != null)
        {
            _stagger.StaggerResistance = Mathf.Clamp(definition.BaseStaggerResistance + _modBonusStaggerRes, 0f, 0.85f);
            _stagger.MaxStagger = _initialMaxStagger * (1f + staggerBreakCount * definition.StaggerGrowthPerBreak);
        }
    }

    public void ResetBrain()
    {
        // Elite/Boss stun owns Staggered until OnStunEnded; do not yank out mid-stun.
        if (currentState == EnemyBrainState.Staggered && _healthPoise != null && _healthPoise.IsStunned)
            return;

        if (currentState == EnemyBrainState.Dead && _healthPoise != null && _healthPoise.IsDead)
            return;

        PerformInterruptCleanup(InterruptReason.Reset);
        _movement?.Stop();

        _sideDashCooldownTimer = 0f;
        _isSideDashReposition = false;
        _isSurroundReposition = false;
        _outerRingDecisionTimer = 0f;
        _empowerTimer = 0f;
        _empowerSpeedMultiplier = 1f;
        _empowerDamageMultiplier = 1f;

        if (_stagger != null)
        {
            if (currentState != EnemyBrainState.Staggered)
                _stagger.ResetStagger();
            _stagger.IsGuardActive = false;
        }

        var keys = new List<EnemyAttackPatternSO>(_patternCooldowns.Keys);
        foreach (var k in keys)
            _patternCooldowns[k] = 0f;

        // Pool / Bind respawn re-enters §19.0 Spawn.
        ChangeState(EnemyBrainState.Spawn);
    }

    private void InitializePatterns()
    {
        _activePatterns.Clear();
        _patternCooldowns.Clear();

        if (definition == null) return;

        if (definition.AttackPatterns != null)
        {
            foreach (var p in definition.AttackPatterns)
            {
                RegisterPatternIfValid(p);
            }
        }

        // Daftarkan juga pola serangan tambahan dari BossStages & Modifiers
        if (definition.BossStages != null)
        {
            foreach (var stage in definition.BossStages)
            {
                if (stage == null || stage.unlockedPatterns == null) continue;
                foreach (var p in stage.unlockedPatterns)
                    RegisterPatternIfValid(p);
            }
        }

        for (int i = 0; i < _activeModifiers.Count; i++)
        {
            if (_activeModifiers[i] != null)
                RegisterPatternIfValid(_activeModifiers[i].ExtraAttackPattern);
        }

        if (_activePatterns.Count == 0)
        {
            BuildRuntimeFallbackPatterns();
            foreach (var p in _runtimeFallbackPatterns)
                RegisterPatternIfValid(p);
        }
    }

    private void RegisterPatternIfValid(EnemyAttackPatternSO p)
    {
        if (p != null && p.swings != null && p.swings.Count > 0 && !_patternCooldowns.ContainsKey(p))
        {
            _activePatterns.Add(p);
            _patternCooldowns.Add(p, 0f);
        }
    }

    private void BuildRuntimeFallbackPatterns()
    {
        _runtimeFallbackPatterns.Clear();

        if (definition.Archetype == EnemyArchetype.Ranged || definition.Archetype == EnemyArchetype.Ranger)
        {
            EnemyAttackPatternSO focused = ScriptableObject.CreateInstance<EnemyAttackPatternSO>();
            focused.patternName = "Focused Shot (Runtime)";
            focused.selectionWeight = 60;
            focused.cooldown = 1.6f;
            focused.minTriggerRange = 3.2f;
            focused.maxTriggerRange = definition.AttackRange + 1.5f;
            focused.canBeParried = true;
            focused.baseDamage = definition.AttackDamage;
            focused.repositionAfterAttack = true;
            focused.repositionDistance = 2.0f;
            focused.swings.Add(new AttackSwingStep
            {
                deliveryType = AttackDeliveryType.Projectile,
                telegraphDuration = 0.55f,
                startupDuration = 0.10f,
                executionDuration = 0.08f,
                recoveryDuration = 0.45f,
                telegraphShape = TelegraphShape.Line,
                range = definition.AttackRange,
                width = 0.5f,
                projectileCount = 1
            });
            _runtimeFallbackPatterns.Add(focused);

            EnemyAttackPatternSO retreat = ScriptableObject.CreateInstance<EnemyAttackPatternSO>();
            retreat.patternName = "Retreat Shot (Runtime)";
            retreat.selectionWeight = 85;
            retreat.cooldown = 2.4f;
            retreat.minTriggerRange = 0.2f;
            retreat.maxTriggerRange = 4.5f;
            retreat.canBeParried = true;
            retreat.baseDamage = definition.AttackDamage * 0.85f;
            retreat.swings.Add(new AttackSwingStep
            {
                deliveryType = AttackDeliveryType.Projectile,
                telegraphDuration = 0.35f,
                startupDuration = 0.08f,
                executionDuration = 0.08f,
                recoveryDuration = 0.40f,
                telegraphShape = TelegraphShape.Line,
                range = 6f,
                width = 0.5f,
                projectileCount = 1,
                lungeDistance = -2.4f,
                lungeDuration = 0.22f
            });
            _runtimeFallbackPatterns.Add(retreat);
        }
        else if (definition.Archetype == EnemyArchetype.Bulwark
                 || definition.RemakeRosterArchetype == EnemyRosterArchetype.EliteTank)
        {
            // §20.4 Rust Bear claw cone fallback when authored ATK-VS_RustBear_Claw_Cone is missing.
            EnemyAttackPatternSO claw = ScriptableObject.CreateInstance<EnemyAttackPatternSO>();
            claw.patternName = "Rust Bear Claw Cone (Runtime)";
            claw.selectionWeight = 100;
            claw.cooldown = CombatTaxonomy.RustBearClawPatternCooldownSeconds;
            claw.minTriggerRange = 0.4f;
            claw.maxTriggerRange = CombatTaxonomy.RustBearClawRangeMeters + 0.4f;
            claw.canBeParried = true;
            claw.parryStaggerBonus = 35f;
            claw.baseDamage = definition.AttackDamage > 0f
                ? definition.AttackDamage
                : CombatTaxonomy.RustBearDamage;
            claw.swings.Add(new AttackSwingStep
            {
                deliveryType = AttackDeliveryType.Melee,
                telegraphDuration = CombatTaxonomy.RustBearClawTelegraphSeconds,
                startupDuration = 0.08f,
                executionDuration = CombatTaxonomy.RustBearClawActiveSeconds,
                recoveryDuration = CombatTaxonomy.RustBearClawRecoverySeconds,
                telegraphShape = TelegraphShape.Cone,
                range = CombatTaxonomy.RustBearClawRangeMeters,
                angle = CombatTaxonomy.RustBearClawAngleDegrees,
                width = 1.6f,
                staggerDamage = 22f,
                lungeDistance = 0.45f,
                lungeDuration = 0.10f
            });
            _runtimeFallbackPatterns.Add(claw);
        }
        else if (definition.Archetype == EnemyArchetype.Elite || definition.Archetype == EnemyArchetype.Boss)
        {
            // Pola 1: Double Cross Chain (Parryable)
            EnemyAttackPatternSO chainCombo = ScriptableObject.CreateInstance<EnemyAttackPatternSO>();
            chainCombo.patternName = "Elite Double Slash (Runtime)";
            chainCombo.selectionWeight = 65;
            chainCombo.cooldown = 1.6f;
            chainCombo.minTriggerRange = 0.2f;
            chainCombo.maxTriggerRange = 2.8f;
            chainCombo.canBeParried = true;
            chainCombo.parryStaggerBonus = 40f;
            chainCombo.baseDamage = definition.AttackDamage;
            chainCombo.swings.Add(new AttackSwingStep
            {
                deliveryType = AttackDeliveryType.Melee,
                telegraphDuration = 0.45f,
                startupDuration = 0.10f,
                executionDuration = 0.10f,
                recoveryDuration = 0.22f,
                telegraphShape = TelegraphShape.Cone,
                range = 2.4f,
                angle = 100f,
                staggerDamage = 18f,
                lungeDistance = 0.75f,
                lungeDuration = 0.10f
            });
            chainCombo.swings.Add(new AttackSwingStep
            {
                deliveryType = AttackDeliveryType.Melee,
                telegraphDuration = 0.32f,
                startupDuration = 0.10f,
                executionDuration = 0.12f,
                recoveryDuration = 0.65f,
                telegraphShape = TelegraphShape.Cone,
                range = 2.6f,
                angle = 115f,
                damageMultiplier = 1.2f,
                staggerDamage = 24f,
                lungeDistance = 0.95f,
                lungeDuration = 0.12f
            });

            // Pola 2: Heavy Nova Slam (Stage 2+ atau Chain Follow-up)
            EnemyAttackPatternSO novaSlam = ScriptableObject.CreateInstance<EnemyAttackPatternSO>();
            novaSlam.patternName = "Shatter Nova (Runtime)";
            novaSlam.selectionWeight = 45;
            novaSlam.cooldown = 3.0f;
            novaSlam.minTriggerRange = 0.2f;
            novaSlam.maxTriggerRange = 3.6f;
            novaSlam.canBeParried = false;
            novaSlam.baseDamage = definition.AttackDamage * 1.3f;
            novaSlam.repositionAfterAttack = true;
            novaSlam.repositionDistance = 2.2f;
            novaSlam.swings.Add(new AttackSwingStep
            {
                deliveryType = AttackDeliveryType.Melee,
                telegraphDuration = 0.72f,
                startupDuration = 0.14f,
                executionDuration = 0.15f,
                recoveryDuration = 0.85f,
                telegraphShape = TelegraphShape.Circle,
                range = 3.4f,
                staggerDamage = 35f
            });

            // Sambungkan Double Slash -> Shatter Nova di Stage 2+!
            chainCombo.chainFollowUpPattern = novaSlam;
            chainCombo.chainFollowUpChance = 0.75f;
            chainCombo.chainRequiredPhase = 2;

            _runtimeFallbackPatterns.Add(chainCombo);
            _runtimeFallbackPatterns.Add(novaSlam);
        }
        else if (definition.Archetype == EnemyArchetype.Controller)
        {
            EnemyAttackPatternSO hazard = ScriptableObject.CreateInstance<EnemyAttackPatternSO>();
            hazard.patternName = "Summon Hazard (Runtime)";
            hazard.selectionWeight = 60;
            hazard.cooldown = 3.5f;
            hazard.minTriggerRange = 1.5f;
            hazard.maxTriggerRange = definition.AttackRange + 2.0f;
            hazard.canBeParried = false;
            hazard.baseDamage = definition.AttackDamage;
            hazard.repositionAfterAttack = true;
            hazard.repositionDistance = 2.2f;
            hazard.swings.Add(new AttackSwingStep
            {
                deliveryType = AttackDeliveryType.TargetedZone,
                telegraphDuration = 0.75f,
                startupDuration = 0.12f,
                executionDuration = 0.10f,
                recoveryDuration = 0.55f,
                telegraphShape = TelegraphShape.TargetedZone,
                zoneRadius = 2.1f,
                zonePersistDuration = 3.2f,
                zoneTickInterval = 0.75f,
                trackPlayerDuringTelegraph = true
            });
            _runtimeFallbackPatterns.Add(hazard);

            EnemyAttackPatternSO empower = ScriptableObject.CreateInstance<EnemyAttackPatternSO>();
            empower.patternName = "Empower Allies (Runtime)";
            empower.selectionWeight = 40;
            empower.cooldown = 6.0f;
            empower.minTriggerRange = 1.0f;
            empower.maxTriggerRange = 14.0f;
            empower.canBeParried = false;
            empower.swings.Add(new AttackSwingStep
            {
                deliveryType = AttackDeliveryType.SupportEmpower,
                telegraphDuration = 0.65f,
                startupDuration = 0.10f,
                executionDuration = 0.10f,
                recoveryDuration = 0.50f,
                telegraphShape = TelegraphShape.TargetedZone,
                empowerRadius = 8.0f,
                empowerDuration = 5.0f,
                empowerSpeedMultiplier = 1.25f,
                empowerDamageMultiplier = 1.20f
            });
            _runtimeFallbackPatterns.Add(empower);
        }
        else
        {
            bool isSkirmisher = definition.Archetype == EnemyArchetype.Skirmisher;
            EnemyAttackPatternSO slash = ScriptableObject.CreateInstance<EnemyAttackPatternSO>();
            slash.patternName = isSkirmisher ? "Quick Cross Slash (Runtime)" : "Basic Slash (Runtime)";
            slash.selectionWeight = 100;
            slash.cooldown = definition.AttackCooldown;
            slash.minTriggerRange = 0.2f;
            slash.maxTriggerRange = definition.AttackRange + 0.45f;
            slash.canBeParried = true;
            slash.parryStaggerBonus = 35f;
            slash.baseDamage = definition.AttackDamage;
            slash.repositionAfterAttack = isSkirmisher;
            slash.repositionDistance = isSkirmisher ? 2.1f : 1.4f;
            slash.swings.Add(new AttackSwingStep
            {
                deliveryType = AttackDeliveryType.Melee,
                telegraphDuration = isSkirmisher ? 0.36f : 0.45f,
                startupDuration = 0.09f,
                executionDuration = 0.10f,
                recoveryDuration = isSkirmisher ? 0.45f : 0.55f,
                telegraphShape = TelegraphShape.Cone,
                range = definition.AttackRange,
                angle = isSkirmisher ? 80f : 95f,
                damageMultiplier = 1f,
                staggerDamage = 15f,
                lungeDistance = isSkirmisher ? 0.65f : 0.45f,
                lungeDuration = 0.10f,
                lockRotationOnStartup = true
            });
            _runtimeFallbackPatterns.Add(slash);
        }
    }

    private void FindPlayer()
    {
        if (_playerTarget != null) return;
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            _playerTarget = playerObj.transform;
    }

    private void Update()
    {
        if (currentState == EnemyBrainState.Dead || definition == null)
            return;

        if (_playerTarget == null)
        {
            FindPlayer();
            if (_playerTarget == null) return;
        }

        float dt = Time.deltaTime;
        TickCooldowns(dt);
        // §11.4 / T-77 — remake boss phase gate is owned exclusively by BossPhaseController.
        if (!IsBossPatternPipelineSuppressed)
            EvaluateBossStageTransitions();
        UpdateGuardState();
        UpdateDebugInfo();

        // §19.2 — movement/visual interpolation stays per-frame; decisions may throttle.
        switch (currentState)
        {
            case EnemyBrainState.Spawn:
                UpdateSpawn(dt);
                break;
            case EnemyBrainState.Idle:
                UpdateIdle();
                break;
            case EnemyBrainState.Approach:
                UpdateApproach(dt);
                break;
            case EnemyBrainState.Positioning:
                if (IsBossPatternPipelineSuppressed)
                {
                    // Remake boss patterns are driven by BossPhaseController (T-77).
                    UpdateApproach(dt);
                    break;
                }
                UpdatePositioning(dt);
                break;
            case EnemyBrainState.Telegraph:
                if (IsBossPatternPipelineSuppressed)
                {
                    PerformInterruptCleanup(InterruptReason.External);
                    break;
                }
                UpdateTelegraph(dt);
                break;
            case EnemyBrainState.Startup:
                UpdateStartup(dt);
                break;
            case EnemyBrainState.Execution:
                UpdateExecution(dt);
                break;
            case EnemyBrainState.Recovery:
                UpdateRecovery(dt);
                break;
            case EnemyBrainState.Staggered:
                UpdateStaggered(dt);
                break;
            case EnemyBrainState.HitReactionRecovery:
                UpdateHitReactionRecovery(dt);
                break;
            case EnemyBrainState.Reposition:
                UpdateReposition(dt);
                break;
        }
    }

    private void EvaluateBossStageTransitions()
    {
        if (!IsEliteOrBoss ||
            currentState == EnemyBrainState.Dead ||
            currentState == EnemyBrainState.Staggered ||
            currentState == EnemyBrainState.HitReactionRecovery)
            return;

        float hpRatio = GetNormalizedHealth();

        // 1. Jika ada konfigurasi BossStages di EnemyDefinitionSO
        if (definition.BossStages != null && definition.BossStages.Count > 0)
        {
            int targetStageIndex = currentStage - 2; // Stage 2 berada di index 0
            int nextIndex = currentStage - 1;

            if (nextIndex < definition.BossStages.Count)
            {
                BossStageConfig nextCfg = definition.BossStages[nextIndex];
                if (nextCfg != null)
                {
                    bool hpTriggered = hpRatio <= nextCfg.hpThresholdNormalized;
                    bool staggerTriggered = nextCfg.staggerBreaksRequired > 0 && staggerBreakCount >= nextCfg.staggerBreaksRequired;

                    if (hpTriggered || staggerTriggered)
                    {
                        EnterBossStage(currentStage + 1, nextCfg);
                    }
                }
            }
            return;
        }

        // 2. Fallback otomatis untuk Elite/Boss tanpa daftar BossStages manual (masuk Stage 2 saat HP <= 55% atau setelah 1x Stagger Break)
        if (currentStage == 1 && (hpRatio <= 0.55f || staggerBreakCount >= 1))
        {
            BossStageConfig runtimeEnrage = new BossStageConfig
            {
                stageName = "Enraged Phase",
                moveSpeedMultiplier = 1.22f,
                cooldownMultiplier = 0.72f,
                decisionDelayMultiplier = 0.65f,
                damageMultiplier = 1.18f
            };
            EnterBossStage(2, runtimeEnrage);
        }
    }

    private void EnterBossStage(int newStage, BossStageConfig cfg)
    {
        currentStage = newStage;
        _stageMoveSpeedMult = cfg.moveSpeedMultiplier;
        _stageCooldownMult = cfg.cooldownMultiplier;
        _stageDecisionMult = cfg.decisionDelayMultiplier;
        _stageDamageMult = cfg.damageMultiplier;

        // Reset cooldown pola agar pola serangan baru segera tersedia
        var keys = new List<EnemyAttackPatternSO>(_patternCooldowns.Keys);
        foreach (var k in keys)
            _patternCooldowns[k] = 0f;

        if (cfg.stageTransitionPattern != null && cfg.stageTransitionPattern.swings.Count > 0)
        {
            _attackController.AbortAttack();
            _movement.CancelLunge();
            CommitPattern(cfg.stageTransitionPattern);
        }
    }

    private void TickCooldowns(float dt)
    {
        if (_empowerTimer > 0f)
            _empowerTimer = Mathf.Max(0f, _empowerTimer - dt);

        if (_sideDashCooldownTimer > 0f)
            _sideDashCooldownTimer = Mathf.Max(0f, _sideDashCooldownTimer - dt);

        if (_patternCooldowns.Count == 0) return;

        float cdStep = dt * (_empowerTimer > 0f ? 1.25f : 1f);

        var keys = new List<EnemyAttackPatternSO>(_patternCooldowns.Keys);
        foreach (var key in keys)
        {
            if (_patternCooldowns[key] > 0f)
                _patternCooldowns[key] = Mathf.Max(0f, _patternCooldowns[key] - cdStep);
        }
    }

    private void UpdateGuardState()
    {
        if (_stagger == null) return;

        bool hasGuard = definition.HasFrontalGuard || _modGrantGuard;
        if (!hasGuard)
        {
            _stagger.IsGuardActive = false;
            return;
        }

        bool canGuard = currentState == EnemyBrainState.Idle ||
                        currentState == EnemyBrainState.Spawn ||
                        currentState == EnemyBrainState.Approach ||
                        currentState == EnemyBrainState.Positioning;

        _stagger.IsGuardActive = canGuard;
    }

    private void UpdateDebugInfo()
    {
        isEmpoweredDebug = _empowerTimer > 0f;
        isGuardActiveDebug = _stagger != null && _stagger.IsGuardActive;
        isOuterRingDebug = IsOuterRing();
        remakeStateDebug = RemakeState;

        if (CombatDirector.Instance != null)
        {
            currentRoleDebug = CombatDirector.Instance.GetAssignedRole(this);
            currentSectorDebug = CombatDirector.Instance.GetAssignedSector(this);
        }
    }

    /// <summary>
    /// Outer-ring = beyond combat band. Decisions throttle to <see cref="OuterRingDecisionIntervalSeconds"/>.
    /// </summary>
    public bool IsOuterRing()
    {
        if (definition == null || _playerTarget == null)
            return true;

        float combatBand = Mathf.Max(definition.IdealCombatDistance, definition.AttackRange)
                           + definition.SpacingTolerance
                           + 0.75f;
        return DistanceToPlayer() > combatBand;
    }

    private float DistanceToPlayer()
    {
        Vector3 diff = _playerTarget.position - transform.position;
        diff.y = 0f;
        return diff.magnitude;
    }

    private bool HasClearLineOfSightToPlayer()
    {
        if (!definition.RequireLineOfSight) return true;

        Vector3 origin = transform.position + Vector3.up * 0.9f;
        Vector3 target = _playerTarget.position + Vector3.up * 0.9f;
        Vector3 dir = target - origin;
        float dist = dir.magnitude;
        if (dist <= 0.2f) return true;

        int mask = definition.ObstacleLayerMask.value != 0
            ? definition.ObstacleLayerMask.value
            : (1 << 9);

        return !Physics.Raycast(origin, dir.normalized, dist, mask, QueryTriggerInteraction.Ignore);
    }

    private bool IsInPlayerFrontArc()
    {
        Vector3 playerForward = _playerTarget.forward;
        playerForward.y = 0f;
        if (playerForward.sqrMagnitude < 0.001f) return false;

        Vector3 toEnemy = transform.position - _playerTarget.position;
        toEnemy.y = 0f;
        if (toEnemy.sqrMagnitude < 0.001f) return true;

        float angle = Vector3.Angle(playerForward.normalized, toEnemy.normalized);
        return angle <= definition.PlayerFacingAvoidAngle;
    }

    private bool IsFlankerArchetype()
    {
        return definition.Archetype == EnemyArchetype.Skirmisher ||
               definition.PreferredZone == PreferredCombatZone.Flank ||
               definition.PreferredZone == PreferredCombatZone.Rear ||
               _modGrantSideDash;
    }

    private bool IsRangedArchetype()
    {
        return definition.PreferredZone == PreferredCombatZone.Ranged ||
               definition.Archetype == EnemyArchetype.Ranged ||
               definition.Archetype == EnemyArchetype.Ranger ||
               definition.Archetype == EnemyArchetype.Controller;
    }

    private void ApplySpacing(float dt)
    {
        if (_movement == null || definition == null)
            return;

        // T-78 — CrowdSeparationSteering owns ordinary soft-push when present (LateUpdate).
        var crowd = GetComponent<TheLastSasak.Enemy.AI.CrowdSeparationSteering>();
        if (crowd != null && crowd.isActiveAndEnabled)
            return;

        IReadOnlyList<EnemyBrain> neighbors = CombatDirector.Instance != null
            ? CombatDirector.Instance.ActiveEnemies
            : null;

        // §2.3 / T-63 fallback — soft crowd + player separation; never body-contact damage.
        if (_playerTarget != null)
        {
            _movement.ApplySoftCrowdSeparation(
                neighbors,
                definition.SeparationRadius,
                definition.SeparationStrength,
                _playerTarget.position,
                EnemyMovement.RemakePlayerSoftSeparationRadiusMeters,
                EnemyMovement.RemakePlayerSoftSeparationStrength,
                dt);
            return;
        }

        if (neighbors != null)
        {
            _movement.ApplyNeighborSeparation(
                neighbors,
                definition.SeparationRadius,
                definition.SeparationStrength,
                dt);
        }
    }

    private void ChangeState(EnemyBrainState nextState)
    {
        currentState = nextState;
        _stateTimer = 0f;
        _isSideDashReposition = false;

        switch (nextState)
        {
            case EnemyBrainState.Spawn:
                _movement?.Stop();
                _stateDuration = SpawnSettleSeconds;
                _outerRingDecisionTimer = 0f;
                TheLastSasak.World.Spawning.SpawnFairnessValidator.BeginSpawnLifecycle(gameObject);
                break;

            case EnemyBrainState.Idle:
                _movement?.Stop();
                break;

            case EnemyBrainState.Approach:
                _outerRingDecisionTimer = 0f;
                break;

            case EnemyBrainState.Positioning:
                _movement.Stop();
                float rawDelay = Random.Range(definition.AttackDecisionDelay.x, definition.AttackDecisionDelay.y);
                _decisionTimer = rawDelay * _stageDecisionMult * _modDecisionMult;
                _strafeSwitchTimer = Random.Range(0.7f, 1.3f);
                break;

            case EnemyBrainState.Telegraph:
            {
                AttackSwingStep step = _selectedPattern.swings[_currentSwingIndex];
                _stateDuration = step.telegraphDuration;
                _movement.Stop();
                _attackController.BeginTelegraph(_selectedPattern, step, _playerTarget);
                break;
            }

            case EnemyBrainState.Startup: // §19.0 Windup
            {
                AttackSwingStep step = _selectedPattern.swings[_currentSwingIndex];
                _stateDuration = step.startupDuration;
                if (step.lockRotationOnStartup && _playerTarget != null)
                    _movement.FacePositionImmediate(_playerTarget.position);

                _attackController.BeginWindup();
                _movement.PerformLunge(transform.forward, step.lungeDistance, step.lungeDuration);
                break;
            }

            case EnemyBrainState.Execution: // §19.0 ActiveHitbox
            {
                AttackSwingStep step = _selectedPattern.swings[_currentSwingIndex];
                _stateDuration = step.executionDuration;
                _attackController.BeginActiveHitbox();
                break;
            }

            case EnemyBrainState.Recovery:
            {
                AttackSwingStep step = _selectedPattern != null && _selectedPattern.swings != null
                    && _currentSwingIndex < _selectedPattern.swings.Count
                    ? _selectedPattern.swings[_currentSwingIndex]
                    : null;
                _stateDuration = step != null ? step.recoveryDuration : 0.45f;
                _attackController.EndActiveHitbox();
                break;
            }

            case EnemyBrainState.Staggered:
                // Cleanup may already have run via PerformInterruptCleanup; keep idempotent.
                _attackController.ExecuteInterruptCleanup();
                _movement.CancelLunge();
                _movement.Stop();
                ReleaseDirectorSlot();
                _selectedPattern = null;
                _stateDuration = definition != null ? definition.StaggerPunishDuration : 2f;
                break;

            case EnemyBrainState.HitReactionRecovery:
                _attackController.ExecuteInterruptCleanup();
                _movement.CancelLunge();
                _movement.Stop();
                ReleaseDirectorSlot();
                _selectedPattern = null;
                _stateDuration = EnemyHealthPoise.RemakeOrdinaryHitReactionRecoverySeconds;
                break;

            case EnemyBrainState.Reposition:
                ReleaseDirectorSlot();
                if (_isSurroundReposition && _playerTarget != null)
                {
                    float desiredDist = definition != null
                        ? Mathf.Max(definition.IdealCombatDistance, definition.AttackRange)
                        : 2f;
                    _repositionDestination = _movement.GetSurroundPoint(
                        _playerTarget.position,
                        desiredDist,
                        _strafeSign);
                    _stateDuration = 0.70f;
                    _movement.MoveTo(
                        _repositionDestination,
                        (definition != null ? definition.StrafeSpeed : 2.2f) * RepositionSpeedMultiplier);
                }
                else
                {
                    float dist = _selectedPattern != null ? _selectedPattern.repositionDistance : 2.0f;
                    _repositionDestination = _playerTarget != null
                        ? _movement.GetRepositionPoint(_playerTarget.position, dist)
                        : transform.position;
                    _stateDuration = 0.85f;
                    _movement.MoveTo(
                        _repositionDestination,
                        (definition != null ? definition.RepositionSpeed : 3.6f) * RepositionSpeedMultiplier);
                }
                break;

            case EnemyBrainState.Dead:
                _attackController.ExecuteInterruptCleanup();
                _movement.CancelLunge();
                _movement.Stop();
                ReleaseDirectorSlot();
                _selectedPattern = null;
                break;
        }

        _isSurroundReposition = false;
    }

    private void TriggerSideDashReposition()
    {
        ReleaseDirectorSlot();
        currentState = EnemyBrainState.Reposition;
        _stateTimer = 0f;
        _isSideDashReposition = true;
        _isSurroundReposition = false;
        _sideDashCooldownTimer = definition.SideDashCooldown;
        _strafeSign = -_strafeSign;

        float desiredDist = Mathf.Max(definition.IdealCombatDistance, definition.AttackRange);
        _repositionDestination = _movement.GetFlankDodgePoint(
            _playerTarget.position,
            desiredDist,
            _strafeSign,
            definition.SideDashDistance
        );

        Vector3 dashVec = _repositionDestination - transform.position;
        dashVec.y = 0f;

        _stateDuration = definition.SideDashDuration + 0.24f;
        _movement.PerformLunge(dashVec, dashVec.magnitude, definition.SideDashDuration);
    }

    /// <summary>§19.0 token denied → Surround / Reposition (orbit lateral, keep combat pressure).</summary>
    private void TriggerSurroundReposition()
    {
        _isSurroundReposition = true;
        _strafeSign = -_strafeSign;
        ChangeState(EnemyBrainState.Reposition);
    }

    private void UpdateSpawn(float dt)
    {
        _stateTimer += dt;
        if (_stateTimer < _stateDuration)
            return;

        if (_playerTarget == null)
        {
            FindPlayer();
            if (_playerTarget == null)
            {
                ChangeState(EnemyBrainState.Idle);
                return;
            }
        }

        ChangeState(EnemyBrainState.Approach);
    }

    private void UpdateIdle()
    {
        if (_playerTarget != null && DistanceToPlayer() <= definition.DetectRange)
            ChangeState(EnemyBrainState.Approach);
    }

    private void UpdateApproach(float dt)
    {
        float dist = DistanceToPlayer();
        // Per-frame locomotion / facing (§19.2).
        _movement.FacePosition(_playerTarget.position, definition.RotationSpeed);
        ApplySpacing(dt);

        bool outer = IsOuterRing();
        bool runDecision = true;
        if (outer)
        {
            _outerRingDecisionTimer -= dt;
            runDecision = _outerRingDecisionTimer <= 0f;
            if (runDecision)
                _outerRingDecisionTimer = OuterRingDecisionIntervalSeconds;
        }
        else
        {
            _outerRingDecisionTimer = 0f;
        }

        float desiredDist = Mathf.Max(definition.IdealCombatDistance, definition.AttackRange);
        Vector3 tacticalTarget = CombatDirector.Instance != null
            ? CombatDirector.Instance.GetTacticalMoveTarget(this, _playerTarget, desiredDist)
            : _playerTarget.position;

        // Always keep NavMesh pathing live so throttled decisions do not hitch movement.
        _movement.MoveTo(tacticalTarget, definition.MoveSpeed * SpeedMultiplier);

        if (!runDecision)
            return;

        if (IsRangedArchetype() && definition.MinSafeDistance > 0f && dist <= definition.MinSafeDistance)
        {
            ChangeState(EnemyBrainState.Positioning);
            return;
        }

        float distToSlot = Vector3.Distance(transform.position, tacticalTarget);
        if (dist <= desiredDist + definition.SpacingTolerance && distToSlot <= 0.95f)
            ChangeState(EnemyBrainState.Positioning);
    }

    private void UpdatePositioning(float dt)
    {
        float dist = DistanceToPlayer();
        _movement.FacePosition(_playerTarget.position, definition.RotationSpeed);
        ApplySpacing(dt);

        float maxStayDist = Mathf.Max(definition.IdealCombatDistance, definition.AttackRange) + definition.SpacingTolerance + 0.6f;
        if (dist > maxStayDist)
        {
            ChangeState(EnemyBrainState.Approach);
            return;
        }

        _strafeSwitchTimer -= dt;
        if (_strafeSwitchTimer <= 0f)
        {
            _strafeSign = -_strafeSign;
            _strafeSwitchTimer = Random.Range(0.8f, 1.5f);
        }

        if (definition.RequireLineOfSight && !HasClearLineOfSightToPlayer())
        {
            Vector3 sightPoint = _movement.GetLateralSightlinePoint(_playerTarget.position, _strafeSign, 2.5f);
            _movement.MoveTo(sightPoint, definition.StrafeSpeed * SpeedMultiplier);
            return;
        }

        if (IsRangedArchetype() && definition.MinSafeDistance > 0f && dist < definition.MinSafeDistance)
        {
            EnemyAttackPatternSO closePattern = SelectAvailablePattern(dist);
            if (closePattern != null && AttackTokenDirector.TryRequest(this))
            {
                CommitPattern(closePattern);
                return;
            }

            ChangeState(EnemyBrainState.Reposition);
            return;
        }

        float desiredDist = Mathf.Max(definition.IdealCombatDistance, definition.AttackRange);
        Vector3 slotTarget = CombatDirector.Instance != null
            ? CombatDirector.Instance.GetTacticalMoveTarget(this, _playerTarget, desiredDist)
            : transform.position;

        Vector3 toPlayer = (_playerTarget.position - transform.position).normalized;
        Vector3 lateral = Vector3.Cross(Vector3.up, toPlayer) * (_strafeSign * 0.45f);
        _movement.MoveTo(slotTarget + lateral, definition.StrafeSpeed * 0.65f * SpeedMultiplier);

        _decisionTimer -= dt;
        if (_decisionTimer > 0f) return;

        float effectiveFlankChance = Mathf.Clamp01(definition.FlankRepositionChance + _modBonusFlankChance);
        if (IsFlankerArchetype() && IsInPlayerFrontArc() && Random.value < effectiveFlankChance)
        {
            if ((definition.CanSideDash || _modGrantSideDash) && _sideDashCooldownTimer <= 0f)
            {
                TriggerSideDashReposition();
                return;
            }

            if (CombatDirector.Instance != null && CombatDirector.Instance.TryPickAlternativeFlankSector(this, _playerTarget))
            {
                ChangeState(EnemyBrainState.Approach);
                return;
            }
        }

        EnemyAttackPatternSO candidate = SelectAvailablePattern(dist);
        if (candidate == null)
        {
            _decisionTimer = 0.15f;
            return;
        }

        // §19.0 RequestToken step (transient inside CombatPositioning).
        if (!AttackTokenDirector.TryRequest(this))
        {
            if (IsFlankerArchetype() && CombatDirector.Instance != null &&
                CombatDirector.Instance.TryPickAlternativeFlankSector(this, _playerTarget))
            {
                ChangeState(EnemyBrainState.Approach);
                return;
            }

            // Denied token → Surround / Reposition (§19.0)
            TriggerSurroundReposition();
            return;
        }

        CommitPattern(candidate);
    }

    private void CommitPattern(EnemyAttackPatternSO pattern)
    {
        _selectedPattern = pattern;
        _currentSwingIndex = 0;
        currentPatternDebug = _selectedPattern.patternName;

        if (!_patternCooldowns.ContainsKey(_selectedPattern))
            _patternCooldowns.Add(_selectedPattern, 0f);

        _patternCooldowns[_selectedPattern] = _selectedPattern.cooldown * _stageCooldownMult * _modCooldownMult;
        ChangeState(EnemyBrainState.Telegraph);
    }

    private void UpdateTelegraph(float dt)
    {
        AttackSwingStep step = _selectedPattern.swings[_currentSwingIndex];

        if (!step.lockRotationOnStartup || _stateTimer < _stateDuration * 0.75f)
            _movement.FacePosition(_playerTarget.position, definition.RotationSpeed * 0.85f);

        _stateTimer += dt;
        float progress = _stateDuration > 0f ? _stateTimer / _stateDuration : 1f;
        _attackController.UpdateTelegraphProgress(progress);

        if (_stateTimer >= _stateDuration)
            ChangeState(EnemyBrainState.Startup);
    }

    private void UpdateStartup(float dt) // Windup
    {
        _stateTimer += dt;
        if (_stateTimer >= _stateDuration)
            ChangeState(EnemyBrainState.Execution);
    }

    private void UpdateExecution(float dt) // ActiveHitbox
    {
        _stateTimer += dt;
        if (_stateTimer >= _stateDuration)
            ChangeState(EnemyBrainState.Recovery);
    }

    private void UpdateRecovery(float dt)
    {
        _stateTimer += dt;
        if (_stateTimer < _stateDuration) return;

        // 1. Lanjutkan swing berikutnya dalam pattern yang sama
        if (_selectedPattern != null && _currentSwingIndex + 1 < _selectedPattern.swings.Count)
        {
            _currentSwingIndex++;
            ChangeState(EnemyBrainState.Telegraph);
            return;
        }

        // 2. Phase 4 Attack Chain: sambung langsung ke follow-up pattern jika memenuhi syarat fase & jarak
        if (_selectedPattern != null &&
            _selectedPattern.chainFollowUpPattern != null &&
            _selectedPattern.chainFollowUpPattern.swings.Count > 0 &&
            currentStage >= _selectedPattern.chainRequiredPhase)
        {
            float dist = DistanceToPlayer();
            EnemyAttackPatternSO nextChain = _selectedPattern.chainFollowUpPattern;
            float effectiveChainChance = Mathf.Clamp01(_selectedPattern.chainFollowUpChance + _modBonusChainChance);

            if (dist >= nextChain.minTriggerRange &&
                dist <= nextChain.maxTriggerRange &&
                Random.value < effectiveChainChance)
            {
                CommitPattern(nextChain);
                return;
            }
        }

        bool shouldReposition = (_selectedPattern != null && _selectedPattern.repositionAfterAttack) || _modForceReposition;
        ReleaseDirectorSlot();

        if (shouldReposition)
            ChangeState(EnemyBrainState.Reposition);
        else
            ChangeState(EnemyBrainState.Approach);
    }

    private void UpdateStaggered(float dt)
    {
        // Elite/Boss stun duration is owned by EnemyHealthPoise; wait for OnStunEnded when stunned.
        if (_healthPoise != null && _healthPoise.IsStunned)
            return;

        _stateTimer += dt;
        if (_stateTimer >= _stateDuration)
        {
            if (_stagger != null)
            {
                _stagger.ResetStagger();
                ApplyDefinitionStats();
            }

            ChangeState(EnemyBrainState.Approach);
        }
    }

    private void UpdateHitReactionRecovery(float dt)
    {
        // §17.2 — timer owned by EnemyHealthPoise; subsequent hits do not extend.
        if (_healthPoise != null && _healthPoise.IsInHitReactionRecovery)
            return;

        _stateTimer += dt;
        if (_stateTimer >= _stateDuration)
            ChangeState(EnemyBrainState.Approach);
    }

    private void UpdateReposition(float dt)
    {
        if (_playerTarget != null)
            _movement.FacePosition(_playerTarget.position, definition.RotationSpeed);
        if (!_isSideDashReposition)
            ApplySpacing(dt);

        _stateTimer += dt;

        float remaining = Vector3.Distance(transform.position, _repositionDestination);
        if ((remaining <= 0.35f && !_movement.IsLunging) || _stateTimer >= _stateDuration)
        {
            if (_isSideDashReposition)
                ChangeState(EnemyBrainState.Positioning);
            else
                ChangeState(EnemyBrainState.Approach);
        }
    }

    private EnemyAttackPatternSO SelectAvailablePattern(float currentDistance)
    {
        int totalWeight = 0;
        List<EnemyAttackPatternSO> validPatterns = new List<EnemyAttackPatternSO>();

        foreach (var pattern in _activePatterns)
        {
            if (pattern == null || pattern.swings == null || pattern.swings.Count == 0)
                continue;

            if (currentStage < pattern.minBossPhase || currentStage > pattern.maxBossPhase)
                continue;

            if (_patternCooldowns.TryGetValue(pattern, out float cd) && cd > 0f)
                continue;

            if (currentDistance < pattern.minTriggerRange || currentDistance > pattern.maxTriggerRange)
                continue;

            if (pattern.swings[0].deliveryType == AttackDeliveryType.SupportEmpower && !HasNearbyAllies(pattern.swings[0].empowerRadius))
                continue;

            validPatterns.Add(pattern);
            totalWeight += pattern.selectionWeight;
        }

        if (validPatterns.Count == 0) return null;

        int roll = Random.Range(0, totalWeight);
        int cumulative = 0;
        foreach (var pattern in validPatterns)
        {
            cumulative += pattern.selectionWeight;
            if (roll < cumulative)
                return pattern;
        }

        return validPatterns[0];
    }

    private bool HasNearbyAllies(float radius)
    {
        if (CombatDirector.Instance == null) return false;
        IReadOnlyList<EnemyBrain> enemies = CombatDirector.Instance.ActiveEnemies;
        float radiusSqr = radius * radius;

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyBrain other = enemies[i];
            if (other != null && other.gameObject != gameObject && other.CurrentState != EnemyBrainState.Dead)
            {
                if ((other.transform.position - transform.position).sqrMagnitude <= radiusSqr)
                    return true;
            }
        }
        return false;
    }

    private void HandleParried(float staggerBonus)
    {
        if (currentState == EnemyBrainState.Dead) return;

        if (_healthPoise != null && _healthPoise.Presentation == EnemyPoisePresentation.EliteBossPoise)
        {
            _healthPoise.ApplyPoiseDamage(staggerBonus, bypassStunLock: true);
            if (currentState == EnemyBrainState.Staggered || _healthPoise.IsStunned)
                return;
        }
        else if (_stagger != null)
        {
            _stagger.Add(staggerBonus, true);
            if (currentState == EnemyBrainState.Staggered)
                return;
        }

        // §19.1 — interrupt Telegraph / Windup / ActiveHitbox on Perfect Parry.
        PerformInterruptCleanup(InterruptReason.Parried);
    }

    private void HandleOrdinaryHitReaction()
    {
        if (currentState == EnemyBrainState.Dead)
            return;

        // §20.4 / §17.3 — Elite Tank resists ordinary hitstun while Poise > 0; Boss/Elite use Poise stun path.
        if (_healthPoise != null && _healthPoise.ShouldResistOrdinaryHitstun)
            return;
        if (IsEliteOrBoss)
            return;

        // §17.2 — first valid hit starts HitReactionRecovery; later hits during recovery do not re-enter/extend.
        if (currentState == EnemyBrainState.HitReactionRecovery)
            return;

        PerformInterruptCleanup(InterruptReason.HitReaction);
    }

    private void HandlePoiseBroken()
    {
        if (currentState == EnemyBrainState.Dead) return;
        staggerBreakCount++;
        PerformInterruptCleanup(InterruptReason.Stagger);
    }

    private void HandleStunEnded()
    {
        if (currentState == EnemyBrainState.Dead) return;
        if (currentState != EnemyBrainState.Staggered) return;

        if (_stagger != null)
        {
            _stagger.ResetStagger();
            ApplyDefinitionStats();
        }

        ChangeState(EnemyBrainState.Approach);
    }

    private void HandleStaggerBroken()
    {
        if (currentState == EnemyBrainState.Dead) return;

        // Prefer EnemyHealthPoise.OnPoiseBroken when present (avoids double transition).
        if (_healthPoise != null && _healthPoise.Presentation == EnemyPoisePresentation.EliteBossPoise)
            return;

        staggerBreakCount++;
        PerformInterruptCleanup(InterruptReason.Stagger);
    }

    private void HandleDied()
    {
        if (currentState == EnemyBrainState.Dead)
            return;

        // §17.2 / §19.0 / §19.1 — dead enemies immediately leave all combat states.
        PerformInterruptCleanup(InterruptReason.Death);
    }

    private void ReleaseDirectorSlot()
    {
        // §19.1 interrupt cleanup — release Attack Token immediately via sole owner.
        AttackTokenDirector.TryRelease(this);
    }

    private void CacheHealthReflection()
    {
        if (_health == null) return;
        var t = _health.GetType();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        _healthCurField = t.GetField("Current", flags) ?? t.GetField("CurrentHealth", flags) ?? t.GetField("currentHealth", flags);
        _healthMaxField = t.GetField("Max", flags) ?? t.GetField("MaxHealth", flags) ?? t.GetField("maxHealth", flags);
        _healthCurProp = t.GetProperty("Current", flags) ?? t.GetProperty("CurrentHealth", flags);
        _healthMaxProp = t.GetProperty("Max", flags) ?? t.GetProperty("MaxHealth", flags);
    }

    private float GetNormalizedHealth()
    {
        if (_healthPoise != null && _healthPoise.MaxHealth > 0f)
            return Mathf.Clamp01(_healthPoise.CurrentHealth / _healthPoise.MaxHealth);

        if (_health == null) return 1f;

        float cur = -1f;
        float max = -1f;

        if (_healthCurField != null) cur = System.Convert.ToSingle(_healthCurField.GetValue(_health));
        else if (_healthCurProp != null) cur = System.Convert.ToSingle(_healthCurProp.GetValue(_health));

        if (_healthMaxField != null) max = System.Convert.ToSingle(_healthMaxField.GetValue(_health));
        else if (_healthMaxProp != null) max = System.Convert.ToSingle(_healthMaxProp.GetValue(_health));

        if (cur >= 0f && max > 0f)
            return Mathf.Clamp01(cur / max);

        return 1f;
    }
}