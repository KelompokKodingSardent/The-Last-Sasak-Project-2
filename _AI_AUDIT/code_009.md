# code — Part 9


## `Assets/_Project/Scripts/Enemy/AI/EnemyBrain.cs`

```csharp
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public enum EnemyBrainState
{
    Idle,
    Approach,
    Positioning,
    Telegraph,
    Startup,
    Execution,
    Recovery,
    Staggered,
    Reposition,
    Dead
}

[RequireComponent(typeof(EnemyMovement))]
[RequireComponent(typeof(EnemyAttackController))]
[RequireComponent(typeof(Health))]
public class EnemyBrain : MonoBehaviour
{
    [Header("Definisi Archetype (Wajib Di-assign)")]
    [SerializeField] private EnemyDefinitionSO definition;

    [Header("Phase 4 — Enemy Modifiers (Opsional)")]
    [SerializeField] private List<EnemyModifierSO> initialModifiers = new List<EnemyModifierSO>();

    [Header("Debug State (Read-Only)")]
    [SerializeField] private EnemyBrainState currentState = EnemyBrainState.Idle;
    [SerializeField] private int currentStage = 1;
    [SerializeField] private int staggerBreakCount = 0;
    [SerializeField] private EnemyTacticalRole currentRoleDebug = EnemyTacticalRole.Hold;
    [SerializeField] private CombatSector currentSectorDebug = CombatSector.Front;
    [SerializeField] private string currentPatternDebug;
    [SerializeField] private bool isEmpoweredDebug;
    [SerializeField] private bool isGuardActiveDebug;

    private EnemyMovement _movement;
    private EnemyAttackController _attackController;
    private Health _health;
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
    private float _sideDashCooldownTimer;
    private float _strafeSign = 1f;
    private float _strafeSwitchTimer;
    private bool _isSideDashReposition;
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
    public int CurrentStage => currentStage;
    public bool IsEliteOrBoss => definition != null &&
        (definition.IsEliteOrBoss || definition.Archetype == EnemyArchetype.Elite || definition.Archetype == EnemyArchetype.Boss);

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
        _stagger = GetComponent<StaggerComponent>();
        _strafeSign = Random.value > 0.5f ? 1f : -1f;

        if (_stagger != null)
            _initialMaxStagger = _stagger.MaxStagger;

        CacheHealthReflection();
    }

    private void OnEnable()
    {
        _health.OnDied += HandleDied;
        _attackController.OnAttackParried += HandleParried;

        if (_stagger != null)
            _stagger.OnStaggered += HandleStaggerBroken;

        if (CombatDirector.Instance != null)
            CombatDirector.Instance.RegisterEnemy(this);
    }

    private void OnDisable()
    {
        _health.OnDied -= HandleDied;
        _attackController.OnAttackParried -= HandleParried;

        if (_stagger != null)
            _stagger.OnStaggered -= HandleStaggerBroken;

        if (CombatDirector.Instance != null)
            CombatDirector.Instance.UnregisterEnemy(this);
    }

    private void Start()
    {
        FindPlayer();
        RebuildModifierCache();
        ApplyDefinitionStats();
        InitializePatterns();

        if (CombatDirector.Instance != null)
            CombatDirector.Instance.RegisterEnemy(this);

        ChangeState(EnemyBrainState.Idle);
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
        ResetBrain();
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
        if (definition == null || _stagger == null) return;
        _stagger.StaggerResistance = Mathf.Clamp(definition.BaseStaggerResistance + _modBonusStaggerRes, 0f, 0.85f);
        _stagger.MaxStagger = _initialMaxStagger * (1f + staggerBreakCount * definition.StaggerGrowthPerBreak);
    }

    public void ResetBrain()
    {
        if (currentState == EnemyBrainState.Staggered)
            return;

        _attackController.AbortAttack();
        _movement.CancelLunge();
        _movement.Stop();
        ReleaseDirectorSlot();

        _selectedPattern = null;
        _currentSwingIndex = 0;
        _sideDashCooldownTimer = 0f;
        _isSideDashReposition = false;
        _empowerTimer = 0f;
        _empowerSpeedMultiplier = 1f;
        _empowerDamageMultiplier = 1f;

        if (_stagger != null)
        {
            _stagger.ResetStagger();
            _stagger.IsGuardActive = false;
        }

        var keys = new List<EnemyAttackPatternSO>(_patternCooldowns.Keys);
        foreach (var k in keys)
            _patternCooldowns[k] = 0f;

        ChangeState(EnemyBrainState.Idle);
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
        else if (definition.Archetype == EnemyArchetype.Bulwark)
        {
            EnemyAttackPatternSO bash = ScriptableObject.CreateInstance<EnemyAttackPatternSO>();
            bash.patternName = "Shield Bash (Runtime)";
            bash.selectionWeight = 55;
            bash.cooldown = 1.8f;
            bash.minTriggerRange = 0.2f;
            bash.maxTriggerRange = 2.6f;
            bash.canBeParried = true;
            bash.parryStaggerBonus = 45f;
            bash.baseDamage = definition.AttackDamage * 0.85f;
            bash.swings.Add(new AttackSwingStep
            {
                deliveryType = AttackDeliveryType.Melee,
                telegraphDuration = 0.50f,
                startupDuration = 0.12f,
                executionDuration = 0.12f,
                recoveryDuration = 0.65f,
                telegraphShape = TelegraphShape.Cone,
                range = 2.4f,
                angle = 105f,
                staggerDamage = 25f,
                lungeDistance = 0.5f,
                lungeDuration = 0.12f
            });
            _runtimeFallbackPatterns.Add(bash);

            EnemyAttackPatternSO slam = ScriptableObject.CreateInstance<EnemyAttackPatternSO>();
            slam.patternName = "Ground Slam (Runtime)";
            slam.selectionWeight = 45;
            slam.cooldown = 3.2f;
            slam.minTriggerRange = 0.2f;
            slam.maxTriggerRange = 3.2f;
            slam.canBeParried = false;
            slam.baseDamage = definition.AttackDamage * 1.25f;
            slam.swings.Add(new AttackSwingStep
            {
                deliveryType = AttackDeliveryType.Melee,
                telegraphDuration = 0.80f,
                startupDuration = 0.15f,
                executionDuration = 0.15f,
                recoveryDuration = 0.90f,
                telegraphShape = TelegraphShape.Circle,
                range = 3.1f,
                staggerDamage = 35f
            });
            _runtimeFallbackPatterns.Add(slam);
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
        EvaluateBossStageTransitions();
        UpdateGuardState();
        UpdateDebugInfo();

        switch (currentState)
        {
            case EnemyBrainState.Idle:
                UpdateIdle();
                break;
            case EnemyBrainState.Approach:
                UpdateApproach(dt);
                break;
            case EnemyBrainState.Positioning:
                UpdatePositioning(dt);
                break;
            case EnemyBrainState.Telegraph:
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
            case EnemyBrainState.Reposition:
                UpdateReposition(dt);
                break;
        }
    }

    private void EvaluateBossStageTransitions()
    {
        if (!IsEliteOrBoss || currentState == EnemyBrainState.Dead || currentState == EnemyBrainState.Staggered)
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
                        currentState == EnemyBrainState.Approach ||
                        currentState == EnemyBrainState.Positioning;

        _stagger.IsGuardActive = canGuard;
    }

    private void UpdateDebugInfo()
    {
        isEmpoweredDebug = _empowerTimer > 0f;
        isGuardActiveDebug = _stagger != null && _stagger.IsGuardActive;

        if (CombatDirector.Instance != null)
        {
            currentRoleDebug = CombatDirector.Instance.GetAssignedRole(this);
            currentSectorDebug = CombatDirector.Instance.GetAssignedSector(this);
        }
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
        if (CombatDirector.Instance == null) return;
        _movement.ApplyNeighborSeparation(
            CombatDirector.Instance.ActiveEnemies,
            definition.SeparationRadius,
            definition.SeparationStrength,
            dt
        );
    }

    private void ChangeState(EnemyBrainState nextState)
    {
        currentState = nextState;
        _stateTimer = 0f;
        _isSideDashReposition = false;

        switch (nextState)
        {
            case EnemyBrainState.Idle:
                _movement.Stop();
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

            case EnemyBrainState.Startup:
            {
                AttackSwingStep step = _selectedPattern.swings[_currentSwingIndex];
                _stateDuration = step.startupDuration;
                if (step.lockRotationOnStartup)
                    _movement.FacePositionImmediate(_playerTarget.position);

                _attackController.BeginStartup();
                _movement.PerformLunge(transform.forward, step.lungeDistance, step.lungeDuration);
                break;
            }

            case EnemyBrainState.Execution:
            {
                AttackSwingStep step = _selectedPattern.swings[_currentSwingIndex];
                _stateDuration = step.executionDuration;
                _attackController.BeginExecution();
                break;
            }

            case EnemyBrainState.Recovery:
            {
                AttackSwingStep step = _selectedPattern.swings[_currentSwingIndex];
                _stateDuration = step.recoveryDuration;
                _attackController.EndExecution();
                break;
            }

            case EnemyBrainState.Staggered:
                _attackController.AbortAttack();
                _movement.CancelLunge();
                _movement.Stop();
                ReleaseDirectorSlot();
                _stateDuration = definition.StaggerPunishDuration;
                break;

            case EnemyBrainState.Reposition:
                ReleaseDirectorSlot();
                float dist = _selectedPattern != null ? _selectedPattern.repositionDistance : 2.0f;
                _repositionDestination = _movement.GetRepositionPoint(_playerTarget.position, dist);
                _stateDuration = 0.85f;
                _movement.MoveTo(_repositionDestination, definition.RepositionSpeed * RepositionSpeedMultiplier);
                break;

            case EnemyBrainState.Dead:
                _attackController.AbortAttack();
                _movement.CancelLunge();
                _movement.Stop();
                ReleaseDirectorSlot();
                break;
        }
    }

    private void TriggerSideDashReposition()
    {
        ReleaseDirectorSlot();
        currentState = EnemyBrainState.Reposition;
        _stateTimer = 0f;
        _isSideDashReposition = true;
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

    private void UpdateIdle()
    {
        if (DistanceToPlayer() <= definition.DetectRange)
            ChangeState(EnemyBrainState.Approach);
    }

    private void UpdateApproach(float dt)
    {
        float dist = DistanceToPlayer();
        _movement.FacePosition(_playerTarget.position, definition.RotationSpeed);
        ApplySpacing(dt);

        if (IsRangedArchetype() && definition.MinSafeDistance > 0f && dist <= definition.MinSafeDistance)
        {
            ChangeState(EnemyBrainState.Positioning);
            return;
        }

        float desiredDist = Mathf.Max(definition.IdealCombatDistance, definition.AttackRange);
        Vector3 tacticalTarget = CombatDirector.Instance != null
            ? CombatDirector.Instance.GetTacticalMoveTarget(this, _playerTarget, desiredDist)
            : _playerTarget.position;

        float distToSlot = Vector3.Distance(transform.position, tacticalTarget);

        if (dist <= desiredDist + definition.SpacingTolerance && distToSlot <= 0.95f)
        {
            ChangeState(EnemyBrainState.Positioning);
            return;
        }

        _movement.MoveTo(tacticalTarget, definition.MoveSpeed * SpeedMultiplier);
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
            if (closePattern != null && (CombatDirector.Instance == null || CombatDirector.Instance.TryRequestAttackSlot(this)))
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

        if (CombatDirector.Instance != null && !CombatDirector.Instance.TryRequestAttackSlot(this))
        {
            if (IsFlankerArchetype() && CombatDirector.Instance.TryPickAlternativeFlankSector(this, _playerTarget))
            {
                ChangeState(EnemyBrainState.Approach);
                return;
            }

            _decisionTimer = 0.22f;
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

    private void UpdateStartup(float dt)
    {
        _stateTimer += dt;
        if (_stateTimer >= _stateDuration)
            ChangeState(EnemyBrainState.Execution);
    }

    private void UpdateExecution(float dt)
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
        _stateTimer += dt;
        if (_stateTimer >= _stateDuration)
        {
            if (_stagger != null)
            {
                _stagger.ResetStagger();
                ApplyDefinitionStats(); // Perbarui MaxStagger sesuai StaggerGrowthPerBreak
            }

            ChangeState(EnemyBrainState.Approach);
        }
    }

    private void UpdateReposition(float dt)
    {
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

        if (_stagger != null)
        {
            _stagger.Add(staggerBonus, true);
            if (currentState == EnemyBrainState.Staggered)
                return;
        }

        _attackController.AbortAttack();
        _movement.CancelLunge();
        ReleaseDirectorSlot();
        _selectedPattern = null;
        _stateDuration = 0.75f;
        currentState = EnemyBrainState.Recovery;
        _stateTimer = 0f;
    }

    private void HandleStaggerBroken()
    {
        if (currentState == EnemyBrainState.Dead) return;
        staggerBreakCount++;
        ChangeState(EnemyBrainState.Staggered);
    }

    private void HandleDied()
    {
        ChangeState(EnemyBrainState.Dead);
    }

    private void ReleaseDirectorSlot()
    {
        if (CombatDirector.Instance != null)
            CombatDirector.Instance.ReleaseAttackSlot(this);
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
```

## `Assets/_Project/Scripts/Enemy/AI/EnemyMovement.cs`

```csharp
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyMovement : MonoBehaviour
{
    private NavMeshAgent _agent;
    private Coroutine _lungeRoutine;

    public bool IsMoving => _agent != null && _agent.enabled && _agent.velocity.sqrMagnitude > 0.05f;
    public bool IsLunging => _lungeRoutine != null;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _agent.updateRotation = false; // Rotasi dikontrol manual agar responsif saat telegraph
    }

    public void MoveTo(Vector3 destination, float speed)
    {
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh) return;

        _agent.isStopped = false;
        _agent.speed = speed;
        _agent.SetDestination(destination);
    }

    public void Stop()
    {
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh) return;

        _agent.isStopped = true;
        _agent.ResetPath();
    }

    public void FacePosition(Vector3 worldTarget, float rotationSpeed)
    {
        Vector3 dir = worldTarget - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;

        Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
    }

    public void FacePositionImmediate(Vector3 worldTarget)
    {
        Vector3 dir = worldTarget - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;

        transform.rotation = Quaternion.LookRotation(dir.normalized);
    }

    /// <summary>
    /// Mendukung jarak positif (lunge maju) maupun negatif (retreat backstep).
    /// </summary>
    public void PerformLunge(Vector3 direction, float distance, float duration)
    {
        if (Mathf.Abs(distance) <= 0.01f || duration <= 0.01f) return;

        if (_lungeRoutine != null)
            StopCoroutine(_lungeRoutine);

        Vector3 moveDir = direction.normalized * Mathf.Sign(distance);
        _lungeRoutine = StartCoroutine(LungeRoutine(moveDir, Mathf.Abs(distance), duration));
    }

    public void CancelLunge()
    {
        if (_lungeRoutine != null)
        {
            StopCoroutine(_lungeRoutine);
            _lungeRoutine = null;
        }
    }

    private IEnumerator LungeRoutine(Vector3 dir, float distance, float duration)
    {
        Stop();
        float elapsed = 0f;
        float speed = distance / duration;

        while (elapsed < duration)
        {
            float dt = Time.deltaTime;
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.Move(dir * (speed * dt));
            }
            elapsed += dt;
            yield return null;
        }

        _lungeRoutine = null;
    }

    public void ApplyNeighborSeparation(IReadOnlyList<EnemyBrain> neighbors, float radius, float strength, float dt)
    {
        if (neighbors == null || radius <= 0.01f || strength <= 0.01f) return;
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh || IsLunging) return;

        Vector3 push = Vector3.zero;
        float radiusSqr = radius * radius;
        Vector3 myPos = transform.position;

        for (int i = 0; i < neighbors.Count; i++)
        {
            EnemyBrain other = neighbors[i];
            if (other == null || other.gameObject == gameObject || other.CurrentState == EnemyBrainState.Dead)
                continue;

            Vector3 diff = myPos - other.transform.position;
            diff.y = 0f;
            float sqrDist = diff.sqrMagnitude;

            if (sqrDist < 0.0001f)
            {
                push += transform.right * 0.5f;
                continue;
            }

            if (sqrDist < radiusSqr)
            {
                float dist = Mathf.Sqrt(sqrDist);
                float weight = (radius - dist) / radius;
                push += (diff / dist) * weight;
            }
        }

        if (push.sqrMagnitude > 0.0001f)
        {
            Vector3 clampedPush = Vector3.ClampMagnitude(push, 1.25f) * (strength * dt);
            _agent.Move(clampedPush);
        }
    }

    public Vector3 GetRepositionPoint(Vector3 playerPos, float retreatDistance)
    {
        Vector3 away = (transform.position - playerPos);
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = -transform.forward;
        away.Normalize();

        float sideAngle = Random.Range(-42f, 42f);
        Vector3 candidate = transform.position + (Quaternion.Euler(0f, sideAngle, 0f) * away * retreatDistance);

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
            return hit.position;

        return transform.position;
    }

    public Vector3 GetFlankDodgePoint(Vector3 playerPos, float preferredDistance, float sideSign, float dashDistance)
    {
        Vector3 toPlayer = playerPos - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) toPlayer = transform.forward;
        toPlayer.Normalize();

        Vector3 lateral = Vector3.Cross(Vector3.up, toPlayer) * Mathf.Sign(sideSign);
        float currentDist = Vector3.Distance(transform.position, playerPos);
        float radialBias = currentDist > preferredDistance ? 0.35f : -0.25f;

        Vector3 dashDir = (lateral + toPlayer * radialBias).normalized;
        Vector3 candidate = transform.position + dashDir * dashDistance;

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.8f, NavMesh.AllAreas))
            return hit.position;

        Vector3 oppositeCandidate = transform.position - lateral * dashDistance;
        if (NavMesh.SamplePosition(oppositeCandidate, out NavMeshHit oppHit, 1.8f, NavMesh.AllAreas))
            return oppHit.position;

        return transform.position;
    }

    /// <summary>
    /// Mencari titik geser menyamping di NavMesh ketika garis tembak Ranger terhalang pilar/obstacle.
    /// </summary>
    public Vector3 GetLateralSightlinePoint(Vector3 playerPos, float sideSign, float stepDistance)
    {
        Vector3 toPlayer = playerPos - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) toPlayer = transform.forward;
        toPlayer.Normalize();

        Vector3 lateral = Vector3.Cross(Vector3.up, toPlayer) * Mathf.Sign(sideSign);
        Vector3 candidate = transform.position + lateral * stepDistance;

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2.2f, NavMesh.AllAreas))
            return hit.position;

        Vector3 opposite = transform.position - lateral * stepDistance;
        if (NavMesh.SamplePosition(opposite, out NavMeshHit oppHit, 2.2f, NavMesh.AllAreas))
            return oppHit.position;

        return transform.position;
    }
}
```

## `Assets/_Project/Scripts/Enemy/Combat/EnemyAttackController.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

public class EnemyAttackController : MonoBehaviour, IParryable
{
    [Header("Referensi Komponen (Assign di Inspector)")]
    [SerializeField] private GroundTelegraphView telegraphView;
    [SerializeField] private Transform attackOrigin;
    [SerializeField] private LayerMask playerLayerMask;

    private readonly Collider[] _hitBuffer = new Collider[8];
    private readonly HashSet<GameObject> _hitThisSwing = new HashSet<GameObject>();

    private EnemyAttackPatternSO _activePattern;
    private AttackSwingStep _activeStep;
    private ProjectilePool _projectilePool;
    private Transform _currentTarget;
    private Vector3 _lockedZonePosition;
    private bool _isExecutingHitbox;
    private bool _parriedThisSwing;
    private int _currentAttackId;

    public bool IsHitboxActive => _isExecutingHitbox;

    public event Action<float> OnAttackParried;

    private void Awake()
    {
        if (attackOrigin == null)
            attackOrigin = transform;
    }

    public void SetProjectilePool(ProjectilePool pool)
    {
        _projectilePool = pool;
    }

    public void BeginTelegraph(EnemyAttackPatternSO pattern, AttackSwingStep step, Transform target = null)
    {
        _activePattern = pattern;
        _activeStep = step;
        _currentTarget = target;
        _isExecutingHitbox = false;
        _parriedThisSwing = false;

        if (step.telegraphShape == TelegraphShape.TargetedZone)
        {
            if (step.deliveryType == AttackDeliveryType.SupportEmpower)
                _lockedZonePosition = transform.position;
            else
                _lockedZonePosition = target != null ? target.position : transform.position + transform.forward * 4f;

            if (telegraphView != null)
                telegraphView.Show(step, pattern.canBeParried, _lockedZonePosition);
        }
        else
        {
            if (telegraphView != null)
                telegraphView.Show(step, pattern.canBeParried);
        }
    }

    public void UpdateTelegraphProgress(float normalizedProgress)
    {
        if (_activeStep != null &&
            _activeStep.telegraphShape == TelegraphShape.TargetedZone &&
            _activeStep.deliveryType != AttackDeliveryType.SupportEmpower &&
            _activeStep.trackPlayerDuringTelegraph &&
            _currentTarget != null &&
            normalizedProgress < 0.8f) // Kunci posisi di 20% akhir agar player punya jendela dodge yang adil
        {
            _lockedZonePosition = _currentTarget.position;
            if (telegraphView != null)
                telegraphView.UpdateWorldPosition(_lockedZonePosition);
        }

        if (telegraphView != null)
            telegraphView.SetProgress(normalizedProgress);
    }

    public void BeginStartup()
    {
        if (telegraphView != null)
            telegraphView.TriggerStartupFlash();
    }

    public void BeginExecution()
    {
        _hitThisSwing.Clear();
        _parriedThisSwing = false;
        _currentAttackId = CombatSystem.Instance != null ? CombatSystem.Instance.NextAttackId() : 0;

        if (telegraphView != null)
            telegraphView.Hide();

        if (_activePattern == null || _activeStep == null) return;

        switch (_activeStep.deliveryType)
        {
            case AttackDeliveryType.Melee:
                _isExecutingHitbox = true;
                break;

            case AttackDeliveryType.Projectile:
                _isExecutingHitbox = false;
                FireProjectiles();
                break;

            case AttackDeliveryType.TargetedZone:
                _isExecutingHitbox = false;
                ExecuteTargetedZone();
                break;

            case AttackDeliveryType.SupportEmpower:
                _isExecutingHitbox = false;
                ExecuteSupportEmpower();
                break;
        }
    }

    public void EndExecution()
    {
        _isExecutingHitbox = false;
        _hitThisSwing.Clear();
    }

    public void AbortAttack()
    {
        _isExecutingHitbox = false;
        _hitThisSwing.Clear();
        _activePattern = null;
        _activeStep = null;

        if (telegraphView != null)
            telegraphView.Hide();
    }

    public void OnParried(Transform parrier)
    {
        NotifyParried();
    }

    public void NotifyParried()
    {
        if (_parriedThisSwing) return;
        _parriedThisSwing = true;

        float staggerBonus = _activePattern != null ? _activePattern.parryStaggerBonus : 35f;
        AbortAttack();
        OnAttackParried?.Invoke(staggerBonus);
    }

    private void FixedUpdate()
    {
        if (!_isExecutingHitbox || _activePattern == null || _activeStep == null)
            return;

        if (_activeStep.deliveryType == AttackDeliveryType.Melee)
            EvaluateMeleeHitbox();
    }

    private void FireProjectiles()
    {
        if (_projectilePool == null)
            _projectilePool = FindFirstObjectByType<ProjectilePool>();

        if (_projectilePool == null) return;

        Vector3 spawnPos = attackOrigin.position + Vector3.up * 0.9f;
        Vector3 baseDir = transform.forward;

        if (_currentTarget != null)
        {
            Vector3 toTarget = _currentTarget.position - attackOrigin.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
                baseDir = toTarget.normalized;
        }

        int count = Mathf.Max(1, _activeStep.projectileCount);
        float finalDamage = GetScaledDamage();

        if (count == 1)
        {
            _projectilePool.Spawn(spawnPos, baseDir, gameObject, false, finalDamage);
            return;
        }

        float totalSpread = _activeStep.projectileSpreadAngle;
        float startAngle = -totalSpread * 0.5f;
        float stepAngle = count > 1 ? totalSpread / (count - 1) : 0f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + stepAngle * i;
            Vector3 shotDir = Quaternion.Euler(0f, angle, 0f) * baseDir;
            _projectilePool.Spawn(spawnPos, shotDir, gameObject, false, finalDamage);
        }
    }

    private void ExecuteTargetedZone()
    {
        float finalDamage = GetScaledDamage();

        if (_activeStep.zonePersistDuration > 0.05f)
        {
            // Controller — Summon Hazard (area berbahaya bertahan beberapa detik)
            ArenaHazardZone.Create(
                _lockedZonePosition,
                _activeStep.zoneRadius,
                finalDamage,
                _activeStep.zonePersistDuration,
                _activeStep.zoneTickInterval,
                gameObject,
                playerLayerMask,
                _activeStep.customHazardPrefab
            );
            return;
        }

        // Ranger Ground Mark / Controller Projectile Rain (ledakan area instan)
        int count = Physics.OverlapSphereNonAlloc(_lockedZonePosition, _activeStep.zoneRadius, _hitBuffer, playerLayerMask);
        for (int i = 0; i < count; i++)
        {
            Collider col = _hitBuffer[i];
            if (col == null) continue;

            GameObject targetObj = col.attachedRigidbody != null ? col.attachedRigidbody.gameObject : col.gameObject;
            if (_hitThisSwing.Contains(targetObj)) continue;

            _hitThisSwing.Add(targetObj);
            DeliverDamage(col, finalDamage, false);
        }
    }

    private void ExecuteSupportEmpower()
    {
        if (CombatDirector.Instance == null) return;

        IReadOnlyList<EnemyBrain> enemies = CombatDirector.Instance.ActiveEnemies;
        float radiusSqr = _activeStep.empowerRadius * _activeStep.empowerRadius;

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyBrain ally = enemies[i];
            if (ally == null || ally.gameObject == gameObject || ally.CurrentState == EnemyBrainState.Dead)
                continue;

            float sqrDist = (ally.transform.position - transform.position).sqrMagnitude;
            if (sqrDist <= radiusSqr)
            {
                ally.ApplyEmpower(
                    _activeStep.empowerDuration,
                    _activeStep.empowerSpeedMultiplier,
                    _activeStep.empowerDamageMultiplier
                );
            }
        }
    }

    private float GetScaledDamage()
    {
        float mult = 1f;
        EnemyBrain brain = GetComponent<EnemyBrain>();
        if (brain != null)
            mult = brain.DamageMultiplier;

        return _activePattern.baseDamage * _activeStep.damageMultiplier * mult;
    }

    private void EvaluateMeleeHitbox()
    {
        Vector3 origin = attackOrigin.position;
        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        int count = Physics.OverlapSphereNonAlloc(origin, _activeStep.range, _hitBuffer, playerLayerMask);
        Debug.Log($"Jumlah collider terdeteksi di sekitar musuh: {count}");

        for (int i = 0; i < count; i++)
        {
            Collider col = _hitBuffer[i];
            if (col == null) continue;
            Debug.Log($"Collider kena: {col.gameObject.name}");
            GameObject targetObj = col.attachedRigidbody != null ? col.attachedRigidbody.gameObject : col.gameObject;
            if (_hitThisSwing.Contains(targetObj)) continue;

            if (!IsInsideShape(origin, forward, targetObj.transform.position, _activeStep))
                continue;

            _hitThisSwing.Add(targetObj);
            DeliverDamage(col, GetScaledDamage(), _activePattern.canBeParried);
        }
    }

    private bool IsInsideShape(Vector3 origin, Vector3 forward, Vector3 targetPos, AttackSwingStep step)
    {
        Vector3 toTarget = targetPos - origin;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;

        if (dist > step.range) return false;

        switch (step.telegraphShape)
        {
            case TelegraphShape.Circle:
            case TelegraphShape.TargetedZone:
                return true;

            case TelegraphShape.Cone:
                if (dist < 0.01f) return true;
                float angle = Vector3.Angle(forward, toTarget.normalized);
                return angle <= step.angle * 0.5f;

            case TelegraphShape.Line:
                float forwardDot = Vector3.Dot(forward, toTarget);
                if (forwardDot < 0f || forwardDot > step.range) return false;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                float lateralOffset = Mathf.Abs(Vector3.Dot(right, toTarget));
                return lateralOffset <= step.width * 0.5f;

            default:
                return true;
        }
    }

    private void DeliverDamage(Collider targetCol, float finalDamage, bool canBeParried)
    {
        DamageInfo info = new DamageInfo
        {
            Amount = finalDamage,
            Instigator = gameObject,
            HitPoint = attackOrigin,
            CanBeParried = canBeParried,
            Stagger = _activeStep.staggerDamage,
            AttackId = _currentAttackId
        };

        DamageResult result;
        if (CombatSystem.Instance != null)
        {
            result = CombatSystem.Instance.ApplyDamage(targetCol, info);
        }
        else
        {
            IDamageable damageable = targetCol.GetComponentInParent<IDamageable>();
            result = damageable != null ? damageable.TakeDamage(info) : DamageResult.Ignored;
        }

        if (result.Outcome == DamageOutcome.Parried)
        {
            NotifyParried();
        }
    }
}
```

## `Assets/_Project/Scripts/Enemy/Combat/StaggerComponent.cs`

```csharp
using UnityEngine;

public class StaggerComponent : MonoBehaviour
{
    public float MaxStagger = 100f;
    public float Current;

    [Header("Phase 3 — Stagger Resistance & Bulwark Guard")]
    [Range(0f, 0.85f)] public float StaggerResistance = 0f;
    [Range(0.05f, 1f)] public float GuardStaggerMultiplier = 0.25f;
    public bool IsGuardActive { get; set; }

    public System.Action OnStaggered;

    public void Add(float amount)
    {
        Add(amount, false);
    }

    public void Add(float amount, bool bypassResistance)
    {
        if (Current >= MaxStagger || amount <= 0f)
            return;

        float finalAmount = amount;
        if (!bypassResistance)
        {
            finalAmount *= (1f - Mathf.Clamp01(StaggerResistance));
            if (IsGuardActive)
                finalAmount *= Mathf.Clamp(GuardStaggerMultiplier, 0.05f, 1f);
        }

        Current += finalAmount;
        if (Current >= MaxStagger)
        {
            Current = MaxStagger;
            IsGuardActive = false;
            OnStaggered?.Invoke();
            EnemyBrain brain = GetComponent<EnemyBrain>();
            brain?.ResetBrain();
        }
    }

    public void ResetStagger()
    {
        Current = 0f;
    }
}
```

## `Assets/_Project/Scripts/Enemy/CombatDirector.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum EnemyTacticalRole
{
    Engage,
    Flank,
    Hold,
    Reposition
}

public enum CombatSector
{
    Front = 0,
    LeftFlank = 1,
    RightFlank = 2,
    Rear = 3,
    RangedOuter = 4
}

public class CombatDirector : MonoBehaviour
{
    public static CombatDirector Instance { get; private set; }

    [Header("Attack Budget (Phase 2-4)")]
    [SerializeField] private int maxConcurrentMeleeAttackers = 1;
    [SerializeField] private int maxConcurrentFlankers = 2;
    [SerializeField] private int maxConcurrentRangedAttackers = 1;

    [Header("Spatial Slot Tuning")]
    [SerializeField] private float slotReassignInterval = 0.25f;
    [SerializeField] private float wideFlankClearance = 2.4f;

    private readonly List<EnemyBrain> _registeredEnemies = new List<EnemyBrain>();
    private readonly HashSet<Component> _activeMeleeAttackers = new HashSet<Component>();
    private readonly HashSet<Component> _activeRangedAttackers = new HashSet<Component>();
    private readonly Dictionary<EnemyBrain, CombatSector> _assignedSectors = new Dictionary<EnemyBrain, CombatSector>();
    private readonly Dictionary<EnemyBrain, EnemyTacticalRole> _assignedRoles = new Dictionary<EnemyBrain, EnemyTacticalRole>();

    private Transform _cachedPlayer;
    private float _reassignTimer;

    public IReadOnlyList<EnemyBrain> ActiveEnemies => _registeredEnemies;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        _reassignTimer -= Time.deltaTime;
        if (_reassignTimer <= 0f)
        {
            _reassignTimer = slotReassignInterval;
            CleanupInvalidEntries();
            ReevaluateGroupCoordination();
        }
    }

    public void RegisterEnemy(EnemyBrain enemy)
    {
        if (enemy == null || _registeredEnemies.Contains(enemy)) return;
        _registeredEnemies.Add(enemy);
        ReevaluateGroupCoordination();
    }

    public void UnregisterEnemy(EnemyBrain enemy)
    {
        if (enemy == null) return;
        _registeredEnemies.Remove(enemy);
        _assignedSectors.Remove(enemy);
        _assignedRoles.Remove(enemy);
        ReleaseAttackSlot(enemy);
    }

    public bool TryRequestAttackSlot(Component requester)
    {
        if (requester == null) return false;

        CleanupInvalidEntries();

        // Elite dan Boss selalu mendapat prioritas serangan agar tidak tertahan oleh minion
        if (requester is EnemyBrain brain && brain.IsEliteOrBoss)
        {
            _assignedRoles[brain] = EnemyTacticalRole.Engage;
            return true;
        }

        bool isRanged = IsRangedRequester(requester);
        HashSet<Component> pool = isRanged ? _activeRangedAttackers : _activeMeleeAttackers;
        int limit = isRanged ? maxConcurrentRangedAttackers : maxConcurrentMeleeAttackers;

        if (pool.Contains(requester))
            return true;

        if (pool.Count >= limit)
            return false;

        pool.Add(requester);

        if (requester is EnemyBrain normalBrain)
            _assignedRoles[normalBrain] = EnemyTacticalRole.Engage;

        return true;
    }

    public void ReleaseAttackSlot(Component requester)
    {
        if (requester == null) return;
        _activeMeleeAttackers.Remove(requester);
        _activeRangedAttackers.Remove(requester);
    }

    // Legacy compatibility untuk EnemyController.cs
    public bool RequestAggro(Component requester) => TryRequestAttackSlot(requester);
    public void ReleaseAggro(Component requester) => ReleaseAttackSlot(requester);
    public void Unregister(Component enemy)
    {
        if (enemy is EnemyBrain brain)
            UnregisterEnemy(brain);
        else
            ReleaseAttackSlot(enemy);
    }

    public EnemyTacticalRole GetAssignedRole(EnemyBrain enemy)
    {
        if (enemy != null && _assignedRoles.TryGetValue(enemy, out EnemyTacticalRole role))
            return role;
        return EnemyTacticalRole.Hold;
    }

    public CombatSector GetAssignedSector(EnemyBrain enemy)
    {
        if (enemy != null && _assignedSectors.TryGetValue(enemy, out CombatSector sector))
            return sector;
        return CombatSector.Front;
    }

    public Vector3 GetTacticalMoveTarget(EnemyBrain enemy, Transform player, float desiredDistance)
    {
        if (enemy == null || player == null)
            return enemy != null ? enemy.transform.position : Vector3.zero;

        _cachedPlayer = player;
        CombatSector sector = GetAssignedSector(enemy);
        EnemyDefinitionSO def = enemy.Definition;

        Vector3 playerPos = player.position;
        Vector3 playerForward = player.forward;
        playerForward.y = 0f;
        if (playerForward.sqrMagnitude < 0.001f) playerForward = Vector3.forward;
        playerForward.Normalize();

        float angleOffset = GetSectorAngle(sector, def);
        Vector3 targetDir = Quaternion.Euler(0f, angleOffset, 0f) * playerForward;

        int sameSectorRank = GetSameSectorRank(enemy, sector);
        if (sameSectorRank > 0)
        {
            float spread = (sameSectorRank % 2 == 1 ? 1f : -1f) * 24f * Mathf.Ceil(sameSectorRank * 0.5f);
            targetDir = Quaternion.Euler(0f, spread, 0f) * targetDir;
        }

        Vector3 desiredPoint = playerPos + targetDir * desiredDistance;

        if (def != null && (def.PreferredZone == PreferredCombatZone.Flank || def.PreferredZone == PreferredCombatZone.Rear))
        {
            Vector3 toEnemy = enemy.transform.position - playerPos;
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude > 0.05f)
            {
                float signedCurrent = Vector3.SignedAngle(playerForward, toEnemy.normalized, Vector3.up);
                float signedTarget = Vector3.SignedAngle(playerForward, targetDir, Vector3.up);

                if (Mathf.Abs(signedCurrent) < def.PlayerFacingAvoidAngle && Mathf.Abs(signedTarget) > 75f)
                {
                    float sideSign = signedTarget >= 0f ? 1f : -1f;
                    Vector3 wideDir = Quaternion.Euler(0f, sideSign * 85f, 0f) * playerForward;
                    Vector3 arcWaypoint = playerPos + wideDir * Mathf.Max(desiredDistance, wideFlankClearance);

                    if (TrySampleWalkablePoint(arcWaypoint, 2.2f, out Vector3 validArc))
                        return validArc;
                }
            }
        }

        if (TrySampleWalkablePoint(desiredPoint, 2.2f, out Vector3 validPoint))
            return validPoint;

        for (int step = 1; step <= 4; step++)
        {
            float altAngle = step * 35f * (step % 2 == 0 ? -1f : 1f);
            Vector3 altDir = Quaternion.Euler(0f, altAngle, 0f) * targetDir;
            if (TrySampleWalkablePoint(playerPos + altDir * desiredDistance, 2.0f, out Vector3 fallbackPoint))
                return fallbackPoint;
        }

        return playerPos;
    }

    public bool TryPickAlternativeFlankSector(EnemyBrain enemy, Transform player)
    {
        if (enemy == null || player == null) return false;

        CombatSector current = GetAssignedSector(enemy);
        EnemyDefinitionSO def = enemy.Definition;

        CombatSector[] candidates = (def != null && def.AllowRearFlank)
            ? new[] { CombatSector.LeftFlank, CombatSector.RightFlank, CombatSector.Rear }
            : new[] { CombatSector.LeftFlank, CombatSector.RightFlank };

        CombatSector bestSector = current;
        float bestScore = float.MinValue;

        foreach (CombatSector candidate in candidates)
        {
            if (candidate == current) continue;

            float score = ScoreSectorForEnemy(enemy, candidate, player);
            if (score > bestScore)
            {
                bestScore = score;
                bestSector = candidate;
            }
        }

        if (bestSector != current)
        {
            _assignedSectors[enemy] = bestSector;
            _assignedRoles[enemy] = EnemyTacticalRole.Flank;
            return true;
        }

        return false;
    }

    private void ReevaluateGroupCoordination()
    {
        if (_registeredEnemies.Count == 0) return;

        if (_cachedPlayer == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) _cachedPlayer = playerObj.transform;
        }

        if (_cachedPlayer == null) return;

        int activeFlankers = 0;

        _registeredEnemies.Sort((a, b) =>
        {
            if (a == null) return 1;
            if (b == null) return -1;
            float da = (a.transform.position - _cachedPlayer.position).sqrMagnitude;
            float db = (b.transform.position - _cachedPlayer.position).sqrMagnitude;
            return da.CompareTo(db);
        });

        for (int i = 0; i < _registeredEnemies.Count; i++)
        {
            EnemyBrain enemy = _registeredEnemies[i];
            if (enemy == null || enemy.CurrentState == EnemyBrainState.Dead || enemy.Definition == null)
                continue;

            if (enemy.CurrentState == EnemyBrainState.Telegraph ||
                enemy.CurrentState == EnemyBrainState.Startup ||
                enemy.CurrentState == EnemyBrainState.Execution ||
                enemy.CurrentState == EnemyBrainState.Staggered)
            {
                _assignedRoles[enemy] = EnemyTacticalRole.Engage;
                continue;
            }

            if (enemy.CurrentState == EnemyBrainState.Reposition)
            {
                _assignedRoles[enemy] = EnemyTacticalRole.Reposition;
                continue;
            }

            EnemyDefinitionSO def = enemy.Definition;
            bool isRanged = def.PreferredZone == PreferredCombatZone.Ranged ||
                            def.Archetype == EnemyArchetype.Ranged ||
                            def.Archetype == EnemyArchetype.Ranger ||
                            def.Archetype == EnemyArchetype.Controller;

            if (isRanged)
            {
                _assignedSectors[enemy] = CombatSector.RangedOuter;
                _assignedRoles[enemy] = EnemyTacticalRole.Hold;
                continue;
            }

            bool wantsFlank = (def.PreferredZone == PreferredCombatZone.Flank || def.PreferredZone == PreferredCombatZone.Rear) &&
                              activeFlankers < maxConcurrentFlankers;

            if (wantsFlank)
            {
                CombatSector chosen = ChooseBestFlankSector(enemy, _cachedPlayer);
                _assignedSectors[enemy] = chosen;
                _assignedRoles[enemy] = EnemyTacticalRole.Flank;
                activeFlankers++;
            }
            else
            {
                int frontCount = CountEnemiesInSector(CombatSector.Front, enemy);
                if (frontCount >= 2 && activeFlankers < maxConcurrentFlankers)
                {
                    CombatSector side = ChooseBestFlankSector(enemy, _cachedPlayer);
                    _assignedSectors[enemy] = side;
                    _assignedRoles[enemy] = EnemyTacticalRole.Flank;
                    activeFlankers++;
                }
                else
                {
                    _assignedSectors[enemy] = CombatSector.Front;
                    _assignedRoles[enemy] = (_activeMeleeAttackers.Contains(enemy) || enemy.IsEliteOrBoss)
                        ? EnemyTacticalRole.Engage
                        : EnemyTacticalRole.Hold;
                }
            }
        }
    }

    private CombatSector ChooseBestFlankSector(EnemyBrain enemy, Transform player)
    {
        EnemyDefinitionSO def = enemy.Definition;
        CombatSector[] options = (def != null && def.AllowRearFlank)
            ? new[] { CombatSector.LeftFlank, CombatSector.RightFlank, CombatSector.Rear }
            : new[] { CombatSector.LeftFlank, CombatSector.RightFlank };

        CombatSector best = options[0];
        float bestScore = float.MinValue;

        for (int i = 0; i < options.Length; i++)
        {
            float score = ScoreSectorForEnemy(enemy, options[i], player);
            if (score > bestScore)
            {
                bestScore = score;
                best = options[i];
            }
        }

        return best;
    }

    private float ScoreSectorForEnemy(EnemyBrain enemy, CombatSector sector, Transform player)
    {
        EnemyDefinitionSO def = enemy.Definition;
        float dist = def != null ? def.IdealCombatDistance : 2.1f;

        Vector3 playerForward = player.forward;
        playerForward.y = 0f;
        if (playerForward.sqrMagnitude < 0.001f) playerForward = Vector3.forward;
        playerForward.Normalize();

        float angle = GetSectorAngle(sector, def);
        Vector3 slotPos = player.position + (Quaternion.Euler(0f, angle, 0f) * playerForward * dist);

        int occupants = CountEnemiesInSector(sector, enemy);
        float score = -occupants * 6.0f;

        float travelDist = Vector3.Distance(enemy.transform.position, slotPos);
        score -= travelDist * 0.8f;

        if (sector == CombatSector.Rear)
            score += 2.2f;
        else if (sector == CombatSector.LeftFlank || sector == CombatSector.RightFlank)
            score += 1.5f;

        if (!TrySampleWalkablePoint(slotPos, 1.8f, out _))
            score -= 20f;

        return score;
    }

    private float GetSectorAngle(CombatSector sector, EnemyDefinitionSO def)
    {
        float flank = def != null ? def.FlankAngle : 95f;
        switch (sector)
        {
            case CombatSector.LeftFlank:
                return -flank;
            case CombatSector.RightFlank:
                return flank;
            case CombatSector.Rear:
                return 165f;
            case CombatSector.RangedOuter:
            case CombatSector.Front:
            default:
                return 0f;
        }
    }

    private int CountEnemiesInSector(CombatSector sector, EnemyBrain ignore)
    {
        int count = 0;
        foreach (var kvp in _assignedSectors)
        {
            if (kvp.Key != null && kvp.Key != ignore && kvp.Key.CurrentState != EnemyBrainState.Dead && kvp.Value == sector)
                count++;
        }
        return count;
    }

    private int GetSameSectorRank(EnemyBrain enemy, CombatSector sector)
    {
        int rank = 0;
        for (int i = 0; i < _registeredEnemies.Count; i++)
        {
            EnemyBrain other = _registeredEnemies[i];
            if (other == null || other.CurrentState == EnemyBrainState.Dead) continue;
            if (other == enemy) break;

            if (_assignedSectors.TryGetValue(other, out CombatSector otherSector) && otherSector == sector)
                rank++;
        }
        return rank;
    }

    private bool TrySampleWalkablePoint(Vector3 candidate, float maxRadius, out Vector3 result)
    {
        result = candidate;
        if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, maxRadius, NavMesh.AllAreas))
            return false;

        result = hit.position;
        return true;
    }

    private bool IsRangedRequester(Component requester)
    {
        if (requester is EnemyBrain brain && brain.Definition != null)
        {
            EnemyArchetype arch = brain.Definition.Archetype;
            return brain.Definition.PreferredZone == PreferredCombatZone.Ranged ||
                   arch == EnemyArchetype.Ranged ||
                   arch == EnemyArchetype.Ranger ||
                   arch == EnemyArchetype.Controller;
        }
        return false;
    }

    private void CleanupInvalidEntries()
    {
        _registeredEnemies.RemoveAll(e => e == null || !e.gameObject.activeInHierarchy || e.CurrentState == EnemyBrainState.Dead);
        _activeMeleeAttackers.RemoveWhere(e => e == null || !e.gameObject.activeInHierarchy);
        _activeRangedAttackers.RemoveWhere(e => e == null || !e.gameObject.activeInHierarchy);
    }
}
```

## `Assets/_Project/Scripts/Enemy/CombatSpatialTypes.cs`

```csharp
using System;
using UnityEngine;

namespace TheLastSasak.Enemy
{
    public enum EnemyArchetype
    {
        Vanguard,
        Skirmisher,
        Ranger,
        Bulwark,
        Controller
    }

    public enum CombatRole
    {
        Hold,       // Menjaga jarak aman / menunggu giliran
        Flank,      // Mencari sisi kiri/kanan/belakang yang kosong
        Reposition, // Mundur atau bergeser setelah menyerang
        Attack      // Mendapat slot agresor untuk melakukan Commit
    }

    public enum TacticalSector
    {
        FrontPressure,  // 0° (di depan arah hadap player)
        SideFlankLeft,  // -90° (sisi kiri player)
        SideFlankRight, // +90° (sisi kanan player)
        RearApproach    // 180° (belakang player)
    }

    public enum TelegraphShape
    {
        Circular,
        Linear,
        Cone,
        Zone,
        Targeted
    }

    public enum EnemyBehaviorState
    {
        Idle,
        Observe,      // Mengamati posisi player & okupansi arena sebelum bergerak
        Positioning,  // Bergerak menuju sektor taktis atau jarak serang
        CommitAttack, // Mengeksekusi 6 fase serangan
        Recover,      // Jeda setelah menyerang (jendela punish bagi player)
        Staggered,    // Terkena stagger / parry stun
        Dead
    }

    [Serializable]
    public class EnemyAttackPattern
    {
        public string patternName = "Cross Slash";
        public TelegraphShape telegraphShape = TelegraphShape.Cone;

        [Header("1. Approach")]
        public float minTriggerRange = 0.5f;
        public float maxTriggerRange = 2.6f;

        [Header("2 - 5. Timing Phases (Seconds)")]
        public float telegraphDuration = 0.35f;
        public float startupDuration = 0.12f;
        public float executionDuration = 0.18f;
        public float recoveryDuration = 0.55f;

        [Header("Execution & Movement")]
        public float damage = 12f;
        public float hitRadius = 1.4f;
        public float hitForwardOffset = 1.1f;
        public float lungeSpeed = 7.5f; // Kecepatan maju/dash saat eksekusi
        public bool canBeParried = true;

        [Header("6. Post-Attack Reposition")]
        public bool retreatAfterAttack = true;
        public float retreatDistance = 3.2f;
        public float cooldown = 2.0f;
    }
}
```

## `Assets/_Project/Scripts/Enemy/EnemyController.cs`

```csharp

using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public class EnemyController : MonoBehaviour
{
    private enum BrainState
    {
        Idle,
        Flanking,
        Approaching,
        Telegraphing,
        Recovering,
        Stunned
    }

    private NavMeshAgent agent;
    private Transform player;
    private CombatDirector director;

    private BrainState state = BrainState.Idle;

    [Header("Detection")]
    public float chaseRange = 10f;
    public float attackRange = 2f;

    [Header("Flanking Movement")]
    public float flankRadiusMin = 3.5f;
    public float flankRadiusMax = 5f;
    public float orbitDegreesPerSecond = 35f;
    public float destinationRefreshInterval = 0.5f;

    [Header("Combat Timing")]
    public float telegraphDuration = 0.7f;
    public float recoveryDuration = 0.8f;
    public float restAfterAttack = 1.5f;

    [Header("Rotation")]
    public float turnSpeed = 8f;

    [Header("Combat Events")]
    public UnityEvent onTelegraphStarted;
    public UnityEvent onAttack;

    private float stateTimer;
    private float restTimer;
    private float nextDestinationTime;

    private float orbitAngle;
    private float orbitDirection;
    private float flankRadius;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (GetComponent<EnemyBrain>() != null)
            enabled = false;
    }

    private void Start()
    {
        if (agent == null)
        {
            Debug.LogError("Enemy membutuhkan NavMeshAgent!", this);
            enabled = false;
            return;
        }

        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        director = CombatDirector.Instance;

        if (director == null)
        {
            Debug.LogError(
                "CombatDirector belum tersedia di scene!"
            );
        }

        orbitAngle = Random.Range(0f, 360f);
        orbitDirection = Random.value > 0.5f ? 1f : -1f;

        flankRadius = Random.Range(
            flankRadiusMin,
            flankRadiusMax
        );

        // Variasi prioritas local avoidance.
        agent.avoidancePriority = Random.Range(20, 80);
    }

    private void Update()
    {
        if (player == null)
        {
            EnterIdle();
            return;
        }

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        if (state == BrainState.Stunned)
        {
            HandleStunned();
            return;
        }

        float distance = GetDistanceToPlayer();

        // Player berada di luar jangkauan deteksi.
        if (distance > chaseRange)
        {
            EnterIdle();
            return;
        }

        // Waktu istirahat setelah menyerang.
        if (restTimer > 0f)
        {
            restTimer -= Time.deltaTime;
            HandleFlanking();
            return;
        }

        // Mencoba mendapatkan slot agresor.
        bool hasSlot =
            director == null || director.RequestAggro(this);

        if (hasSlot)
        {
            HandleAggressor(distance);
        }
        else
        {
            HandleFlanking();
        }
    }

    // =========================================
    // AGGRESSOR BEHAVIOR
    // =========================================

    private void HandleAggressor(float distance)
    {
        // Sedang memberikan telegraph.
        if (state == BrainState.Telegraphing)
        {
            agent.isStopped = true;
            FacePlayer();

            if (distance > attackRange + 0.8f)
            {
                state = BrainState.Approaching;
                return;
            }

            stateTimer -= Time.deltaTime;

            if (stateTimer <= 0f)
            {
                onAttack?.Invoke();

                state = BrainState.Recovering;
                stateTimer = recoveryDuration;
            }

            return;
        }

        // Sedang melakukan recovery.
        if (state == BrainState.Recovering)
        {
            agent.isStopped = true;
            FacePlayer();

            stateTimer -= Time.deltaTime;

            if (stateTimer <= 0f)
            {
                // Selesaikan giliran menyerang.
                if (director != null)
                    director.ReleaseAggro(this);

                state = BrainState.Flanking;
                restTimer = restAfterAttack;
            }

            return;
        }

        // Mendekati player.
        state = BrainState.Approaching;

        agent.isStopped = false;
        agent.stoppingDistance = Mathf.Max(
            0.1f,
            attackRange * 0.75f
        );

        if (distance > attackRange)
        {
            Vector3 target = player.position;

            // Cari titik tujuan yang berada pada NavMesh.
            if (NavMesh.SamplePosition(
                player.position,
                out NavMeshHit hit,
                1.5f,
                agent.areaMask))
            {
                target = hit.position;
            }

            RefreshDestination(target);
            return;
        }

        // Player sudah berada dalam jangkauan.
        agent.isStopped = true;

        FacePlayer();

        state = BrainState.Telegraphing;
        stateTimer = telegraphDuration;

        onTelegraphStarted?.Invoke();
    }

    // =========================================
    // FLANKER / ORBIT BEHAVIOR
    // =========================================

    private void HandleFlanking()
    {
        state = BrainState.Flanking;

        agent.isStopped = false;
        agent.stoppingDistance = 0.25f;

        // Putar sudut orbit.
        orbitAngle +=
            orbitDirection *
            orbitDegreesPerSecond *
            Time.deltaTime;

        float radians = orbitAngle * Mathf.Deg2Rad;

        // Tentukan posisi mengitari player.
        Vector3 offset = new Vector3(
            Mathf.Cos(radians),
            0f,
            Mathf.Sin(radians)
        ) * flankRadius;

        Vector3 desiredPosition = player.position + offset;

        // Perbarui tujuan secara berkala.
        if (Time.time < nextDestinationTime)
            return;

        nextDestinationTime =
            Time.time + Mathf.Max(0.1f, destinationRefreshInterval);

        // Pastikan tujuan berada pada NavMesh.
        if (NavMesh.SamplePosition(
            desiredPosition,
            out NavMeshHit hit,
            2f,
            agent.areaMask))
        {
            agent.SetDestination(hit.position);
        }
    }

    // =========================================
    // STUN BEHAVIOR
    // =========================================

    public void ApplyStun(float duration)
    {
        if (agent == null)
            return;

        if (director != null)
            director.ReleaseAggro(this);

        state = BrainState.Stunned;
        stateTimer = Mathf.Max(0.1f, duration);

        agent.isStopped = true;

        if (agent.isOnNavMesh)
            agent.ResetPath();
    }

    private void HandleStunned()
    {
        agent.isStopped = true;

        FacePlayer();

        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            state = BrainState.Flanking;
            restTimer = 0.8f;
        }
    }

    // =========================================
    // GENERAL FUNCTIONS
    // =========================================

    private float GetDistanceToPlayer()
    {
        Vector3 difference = player.position - transform.position;

        difference.y = 0f;

        return difference.magnitude;
    }

    private void RefreshDestination(Vector3 destination)
    {
        if (Time.time < nextDestinationTime)
            return;

        nextDestinationTime =
            Time.time + Mathf.Max(0.1f, destinationRefreshInterval);

        agent.SetDestination(destination);
    }

    private void FacePlayer()
    {
        if (player == null)
            return;

        Vector3 direction = player.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime
            );
        }
    }

    private void EnterIdle()
    {
        if (state == BrainState.Idle)
            return;

        state = BrainState.Idle;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        if (director != null)
            director.ReleaseAggro(this);
    }

    private void OnDisable()
    {
        if (director != null)
            director.Unregister(this);
    }
}

```

## `Assets/_Project/Scripts/Enemy/EnemySpawner.cs`

```csharp
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemySpawner : MonoBehaviour
{
    [Header("Spawner Settings")]
    public GameObject enemyPrefab;
    public Transform playerTransform;
    public int maxEnemies = 5;
    public float spawnRadius = 8f;
    public float spawnInterval = 3f;
    public bool AutoSpawn;

    private readonly HashSet<Health> _trackedAlive = new HashSet<Health>();

    private void Start()
    {
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                playerTransform = player.transform;
        }

        if (AutoSpawn)
            StartCoroutine(SpawnRoutine());
    }

    private void OnEnable()
    {
        GameEvents.OnEntityDied += HandleEntityDied;
    }

    private void OnDisable()
    {
        GameEvents.OnEntityDied -= HandleEntityDied;
        _trackedAlive.Clear();
    }

    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);
            PruneInvalidEntries();
            if (_trackedAlive.Count < maxEnemies)
                SpawnEnemy();
        }
    }

    public void SpawnEnemy()
    {
        if (enemyPrefab == null || playerTransform == null)
            return;

        Vector2 randomDirection = Random.insideUnitCircle;
        if (randomDirection.sqrMagnitude < 0.001f)
            randomDirection = Vector2.right;
        randomDirection.Normalize();

        Vector3 desiredPosition = playerTransform.position +
            new Vector3(randomDirection.x, 0f, randomDirection.y) * Random.Range(4f, spawnRadius);

        if (!NavMesh.SamplePosition(desiredPosition, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            return;

        GameObject instance = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.Get(enemyPrefab, hit.position, Quaternion.identity)
            : Instantiate(enemyPrefab, hit.position, Quaternion.identity);

        Health health = instance.GetComponent<Health>();
        if (health != null)
            _trackedAlive.Add(health);
    }

    private void HandleEntityDied(Health health)
    {
        if (health != null)
            _trackedAlive.Remove(health);
    }

    private void PruneInvalidEntries()
    {
        _trackedAlive.RemoveWhere(h => h == null || h.IsDead || !h.gameObject.activeInHierarchy);
    }
}
```

## `Assets/_Project/Scripts/Enemy/EnemyVisualFeedback.cs`

```csharp
using System.Collections;
using UnityEngine;

public class EnemyVisualFeedback : MonoBehaviour
{
    [Header("Referensi Renderer (Assign di Inspector)")]
    [SerializeField] private Renderer[] targetRenderers;

    [Header("Warna State Combat")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color telegraphTint = new Color(1f, 0.72f, 0.65f, 1f);
    [SerializeField] private Color startupTint = new Color(1f, 0.35f, 0.25f, 1f);
    [SerializeField] private Color staggeredColorA = new Color(1f, 0.85f, 0.15f, 1f);
    [SerializeField] private Color staggeredColorB = new Color(1f, 0.55f, 0.05f, 1f);
    [SerializeField] private Color deadColor = new Color(0.35f, 0.35f, 0.35f, 1f);

    [Header("Hit Flash")]
    [SerializeField] private Color hitFlashColor = Color.white;
    [SerializeField] private float hitFlashDuration = 0.08f;

    private EnemyBrain _brain;
    private Health _health;
    private MaterialPropertyBlock _propBlock;
    private Coroutine _flashRoutine;
    private bool _isFlashing;
    private float _lastKnownHealth;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        _brain = GetComponent<EnemyBrain>();
        _health = GetComponent<Health>();
        _propBlock = new MaterialPropertyBlock();

        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            Renderer selfRenderer = GetComponent<Renderer>();
            if (selfRenderer != null)
                targetRenderers = new[] { selfRenderer };
        }
    }

    private void OnEnable()
    {
        if (_health != null)
        {
            _lastKnownHealth = _health.CurrentHealth;
            _health.OnHealthChanged += HandleHealthChanged;
        }
    }

    private void OnDisable()
    {
        if (_health != null)
            _health.OnHealthChanged -= HandleHealthChanged;
    }

    private void HandleHealthChanged(float current, float max)
    {
        if (current < _lastKnownHealth)
            PlayHitFlash();

        _lastKnownHealth = current;
    }

    private void Update()
    {
        if (_isFlashing || _brain == null)
            return;

        ApplyStateColor(_brain.CurrentState);
    }

    public void PlayHitFlash()
    {
        if (_flashRoutine != null)
            StopCoroutine(_flashRoutine);

        _flashRoutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        _isFlashing = true;
        SetColor(hitFlashColor);

        yield return new WaitForSeconds(hitFlashDuration);

        _isFlashing = false;
        _flashRoutine = null;
    }

    private void ApplyStateColor(EnemyBrainState state)
    {
        switch (state)
        {
            case EnemyBrainState.Telegraph:
                SetColor(telegraphTint);
                break;

            case EnemyBrainState.Startup:
                SetColor(startupTint);
                break;

            case EnemyBrainState.Staggered:
                float pulse = Mathf.PingPong(Time.time * 8f, 1f);
                SetColor(Color.Lerp(staggeredColorA, staggeredColorB, pulse));
                break;

            case EnemyBrainState.Dead:
                SetColor(deadColor);
                break;

            default:
                SetColor(normalColor);
                break;
        }
    }

    private void SetColor(Color color)
    {
        if (targetRenderers == null) return;

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            Renderer r = targetRenderers[i];
            if (r == null) continue;

            r.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(BaseColorId, color);
            _propBlock.SetColor(LegacyColorId, color);
            r.SetPropertyBlock(_propBlock);
        }
    }
}
```

## `Assets/_Project/Scripts/Enemy/States/EnemyState.cs`

```csharp
public enum EnemyState
{
    Idle,
    Chase,
    Attack
}

```

## `Assets/_Project/Scripts/Enviroment/MapGenerator.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;
// using UnityEngine.AI; // Aktifkan jika menggunakan NavMesh runtime

public class MapGenerator : MonoBehaviour
{
    [Header("Grid Settings")]
    public int GridSize = 10; // 1 Grid = 10x10 Unit (Bab 5)
    public int MaxY_Length = 100; // Panjang map ke atas (Menuju Boss)

[Header("Set Dressing System")]
public SetDressingGenerator SetDressingManager;

    [Header("Prefabs Library")]
    public RoomModule[] BeachRooms;
    public RoomModule[] ForestRooms;
    public RoomModule[] CastleRooms;
    public RoomModule BossRoomPrefab;

[Header("NavMesh System")]
public RuntimeNavMeshBuilder NavMeshManager;

[Header("Side Path Settings")]
[Range(0f, 1f)] public float SidePathChance = 0.4f; // 40% peluang cabang muncul di node Golden Path
public int MaxBranchLength = 2; // Maksimal panjang jalan buntu (1-2 room)
    private Dictionary<Vector2Int, MapNode> mapGraph = new Dictionary<Vector2Int, MapNode>();

    void Start()
    {
        if ((ForestRooms == null || ForestRooms.Length == 0) &&
            (BeachRooms == null || BeachRooms.Length == 0))
            return;
        GenerateMap();
    }

public void GenerateMap()
{
    // 1. LAYER 1: CONCEPTUAL GRAPH
    GenerateGoldenPath();
    GenerateSidePaths();

    // 2. LAYER 2: PHYSICAL GRID & SET DRESSING
    InstantiatePhysicalGrid();
    
    if (SetDressingManager != null)
    {
        SetDressingManager.GenerateSetDressing(mapGraph, GridSize, this.transform);
    }

    // 3. BAKE NAVMESH (Bab 5: Run-time Baking)
    // Dipanggil paling akhir agar AI mengenali seluruh lantai dan dinding yang baru saja di-spawn
    if (NavMeshManager != null)
    {
        NavMeshManager.BakeNavMeshRuntime();
    }
}
    private void GenerateGoldenPath()
    {
        Vector2Int currentPos = Vector2Int.zero; // Start di Y=0
        MapNode previousNode = null;

        for (int y = 0; y <= MaxY_Length; y++)
        {
            // Tentukan Bioma Berdasarkan Y (Bab 3: Macro Pattern)
            BiomeType currentBiome = BiomeType.Beach;
            if (y > 30 && y <= 60) currentBiome = BiomeType.Forest;
            else if (y > 60) currentBiome = BiomeType.Castle;

            RoomType currentType = (y == 0) ? RoomType.Start : (y == MaxY_Length) ? RoomType.Boss : RoomType.Normal;

            MapNode newNode = new MapNode(currentPos, currentType);
            newNode.Biome = currentBiome;

            // Sambungkan socket logika dengan node sebelumnya
            if (previousNode != null)
            {
                newNode.ConnectedNodes.Add(Direction.South, previousNode);
                previousNode.ConnectedNodes.Add(Direction.North, newNode);
            }

            mapGraph.Add(currentPos, newNode);
            previousNode = newNode;

            // Randomisasi X untuk Golden Path yang berbelok (Sedikit zigzag ke atas)
            if (y < MaxY_Length - 1)
            {
                int moveX = Random.Range(-1, 2); // -1 (Kiri), 0 (Lurus), 1 (Kanan)
                if (moveX != 0)
                {
                    currentPos.x += moveX;
                    MapNode sideStepNode = new MapNode(currentPos, RoomType.Combat);
                    sideStepNode.Biome = currentBiome;
                    
                    Direction dirFrom = moveX == 1 ? Direction.West : Direction.East;
                    Direction dirTo = moveX == 1 ? Direction.East : Direction.West;

                    sideStepNode.ConnectedNodes.Add(dirFrom, newNode);
                    newNode.ConnectedNodes.Add(dirTo, sideStepNode);
                    
                    mapGraph.Add(currentPos, sideStepNode);
                    previousNode = sideStepNode; // Lanjutkan ke atas dari titik X yang baru
                }
            }
            
            currentPos.y++;
        }
    }

private void GenerateSidePaths()
{
    // Simpan daftar node awal (Golden Path) agar tidak memodifikasi Collection saat iterasi
    List<MapNode> goldenPathNodes = new List<MapNode>(mapGraph.Values);

    foreach (MapNode sourceNode in goldenPathNodes)
    {
        // Abaikan titik Start dan Boss agar area tersebut tetap fokus
        if (sourceNode.Type == RoomType.Start || sourceNode.Type == RoomType.Boss) 
            continue;

        // Roll probabilitas apakah node ini akan memiliki cabang side path
        if (Random.value > SidePathChance) 
            continue;

        // Cari arah samping yang masih kosong (Utamanya East & West)
        List<Direction> availableDirections = new List<Direction>();
        
        Direction[] sideDirs = new Direction[] { Direction.East, Direction.West, Direction.North, Direction.South };
        foreach (Direction dir in sideDirs)
        {
            Vector2Int checkPos = sourceNode.GridPosition + GetDirectionOffset(dir);
            // Jika posisi tersebut belum ada ruangan di mapGraph
            if (!mapGraph.ContainsKey(checkPos))
            {
                availableDirections.Add(dir);
            }
        }

        // Jika tidak ada ruang kosong di sekitarnya, lewati
        if (availableDirections.Count == 0) 
            continue;

        // Pilih satu arah acak dari ruang kosong yang tersedia
        Direction branchDir = availableDirections[Random.Range(0, availableDirections.Count)];
        
        // Tentukan panjang cabang (1 sampai MaxBranchLength)
        int branchLength = Random.Range(1, MaxBranchLength + 1);
        
        MapNode currentParent = sourceNode;
        Vector2Int currentBranchPos = sourceNode.GridPosition;

        for (int step = 1; step <= branchLength; step++)
        {
            Vector2Int nextPos = currentBranchPos + GetDirectionOffset(branchDir);

            // Validasi ulang: pastikan slot benar-benar kosong di grid
            if (mapGraph.ContainsKey(nextPos)) 
                break; // Hentikan cabang jika menabrak ruangan lain

            // Tentukan tipe ruangan: Ujung cabang = Treasure, perantara = Combat/Normal
            bool isDeadEnd = (step == branchLength);
            RoomType branchRoomType = isDeadEnd ? RoomType.Treasure : RoomType.Combat;

            // Buat Node Baru
            MapNode sideNode = new MapNode(nextPos, branchRoomType);
            sideNode.Biome = GetBiomeByY(nextPos.y);

            // LOGIKA SOCKETING (Sambungkan dua arah)
            Direction dirFromParentToChild = branchDir;
            Direction dirFromChildToParent = GetOppositeDirection(branchDir);

            currentParent.ConnectedNodes.Add(dirFromParentToChild, sideNode);
            sideNode.ConnectedNodes.Add(dirFromChildToParent, currentParent);

            // Masukkan ke Graph
            mapGraph.Add(nextPos, sideNode);

            // Update pointer untuk iterasi cabang berikutnya (jika panjang > 1)
            currentParent = sideNode;
            currentBranchPos = nextPos;
        }
    }
}

    private void InstantiatePhysicalGrid()
    {
        foreach (KeyValuePair<Vector2Int, MapNode> item in mapGraph)
        {
            MapNode node = item.Value;
            
            // Konversi dari Grid Koordinat ke Koordinat Dunia (Unity Vector3)
            Vector3 worldPosition = new Vector3(node.GridPosition.x * GridSize, 0, node.GridPosition.y * GridSize);

            // Pilih Prefab berdasarkan Bioma dan Tipe
            RoomModule prefabToSpawn = GetRoomPrefab(node);

            // Spawn model 3D (Pastikan Pivot Center-Bottom sesuai Bab 5)
            RoomModule spawnedRoom = Instantiate(prefabToSpawn, worldPosition, Quaternion.identity, this.transform);

            // Sesuaikan Pintu dan Tembok berdasarkan Graph
            spawnedRoom.SetupSockets(node);
            spawnedRoom.gameObject.name = $"Room [{node.GridPosition.x}, {node.GridPosition.y}] - {node.Biome}";
        }
    }

    private RoomModule GetRoomPrefab(MapNode node)
    {
        if (node.Type == RoomType.Boss) return BossRoomPrefab;

        RoomModule[] biomeLibrary;
        switch (node.Biome)
        {
            case BiomeType.Forest: biomeLibrary = ForestRooms; break;
            case BiomeType.Castle: biomeLibrary = CastleRooms; break;
            default: biomeLibrary = BeachRooms; break;
        }

        // Ambil prefab acak dari array bioma yang sesuai
        return biomeLibrary[Random.Range(0, biomeLibrary.Length)];
    }

// Helper untuk mendapatkan offset koordinat berdasarkan Direction
private Vector2Int GetDirectionOffset(Direction dir)
{
    switch (dir)
    {
        case Direction.North: return new Vector2Int(0, 1);
        case Direction.South: return new Vector2Int(0, -1);
        case Direction.East:  return new Vector2Int(1, 0);
        case Direction.West:  return new Vector2Int(-1, 0);
        default: return Vector2Int.zero;
    }
}

// Helper untuk mendapatkan arah kebalikannya (contoh: East -> West)
private Direction GetOppositeDirection(Direction dir)
{
    switch (dir)
    {
        case Direction.North: return Direction.South;
        case Direction.South: return Direction.North;
        case Direction.East:  return Direction.West;
        case Direction.West:  return Direction.East;
        default: return Direction.North;
    }
}

// Helper untuk menentukan bioma berdasarkan koordinat Y (Sesuai Bab 3)
private BiomeType GetBiomeByY(int y)
{
    if (y > 60) return BiomeType.Castle;
    if (y > 30) return BiomeType.Forest;
    return BiomeType.Beach;
}


    
}
```

## `Assets/_Project/Scripts/Enviroment/ProceduralData.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

// Enum untuk tipe ruangan (Bab 1)
public enum RoomType { Start, Normal, Combat, Treasure, Boss, Transition }

// Enum untuk Bioma berdasarkan Ketinggian Y (Bab 3)
public enum BiomeType { Beach, Forest, Castle }

// Arah Socket (Bab 2)
public enum Direction { North, South, East, West }

// Class Node untuk Conceptual Graph (Layer 1)
public class MapNode
{
    public Vector2Int GridPosition;
    public RoomType Type;
    public BiomeType Biome;
    
    // Menyimpan koneksi ke Node lain (Socket Terbuka)
    public Dictionary<Direction, MapNode> ConnectedNodes = new Dictionary<Direction, MapNode>();

    public MapNode(Vector2Int pos, RoomType type)
    {
        GridPosition = pos;
        Type = type;
    }
}


```

## `Assets/_Project/Scripts/Enviroment/RoomEdgeData.cs`

```csharp
public class RoomEdgeData
{
    public int FromNodeId;
    public int ToNodeId;
    public bool IsMainPathEdge;

    // Diisi oleh RoomPlacementSolver saat connector berhasil disejajarkan
    public int FromConnectorIndex = -1;
    public int ToConnectorIndex = -1;

    public RoomEdgeData(int fromNodeId, int toNodeId, bool isMainPathEdge)
    {
        FromNodeId = fromNodeId;
        ToNodeId = toNodeId;
        IsMainPathEdge = isMainPathEdge;
    }

    public int GetOtherNodeId(int nodeId)
    {
        if (nodeId == FromNodeId)
            return ToNodeId;
        if (nodeId == ToNodeId)
            return FromNodeId;
        return -1;
    }
}
```

## `Assets/_Project/Scripts/Enviroment/RoomFootprint.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

public class RoomFootprint : MonoBehaviour
{
    public const float CellSize = 12f;

    [Header("Grid Dimensions (1 Cell = 12x12 Units)")]
    [Min(1)] public int WidthCells = 2;
    [Min(1)] public int DepthCells = 2;

    [Header("Gizmo Visualization")]
    public bool ShowGridGizmos = true;
    public Color FootprintColor = new Color(0.15f, 0.85f, 0.45f, 0.85f);

    public Vector2Int SizeInCells => new Vector2Int(Mathf.Max(1, WidthCells), Mathf.Max(1, DepthCells));
    public Vector2 WorldDimensions => new Vector2(WidthCells * CellSize, DepthCells * CellSize);

    /// <summary>
    /// Mengembalikan daftar koordinat grid (X, Z) dunia yang ditempati ruangan ini
    /// berdasarkan posisi root (kelipatan 12) dan rotasi kelipatan 90 derajat.
    /// </summary>
    public List<Vector2Int> GetOccupiedCells(Vector3 rootWorldPosition, Quaternion rootWorldRotation)
    {
        List<Vector2Int> cells = new List<Vector2Int>(WidthCells * DepthCells);

        for (int x = 0; x < WidthCells; x++)
        {
            for (int z = 0; z < DepthCells; z++)
            {
                Vector3 localCellCenter = new Vector3((x + 0.5f) * CellSize, 0f, (z + 0.5f) * CellSize);
                Vector3 worldCellCenter = rootWorldPosition + (rootWorldRotation * localCellCenter);
                cells.Add(WorldToGrid(worldCellCenter));
            }
        }

        return cells;
    }

    public List<Vector2Int> GetCurrentOccupiedCells()
    {
        return GetOccupiedCells(transform.position, transform.rotation);
    }

    public Bounds GetLocalBounds()
    {
        Vector3 size = new Vector3(WidthCells * CellSize, 6f, DepthCells * CellSize);
        Vector3 center = new Vector3(size.x * 0.5f, size.y * 0.5f, size.z * 0.5f);
        return new Bounds(center, size);
    }

    public bool IsLocalPointInside(Vector3 localPoint, float margin = 0.05f)
    {
        float maxX = WidthCells * CellSize;
        float maxZ = DepthCells * CellSize;
        return localPoint.x >= -margin && localPoint.x <= maxX + margin &&
               localPoint.z >= -margin && localPoint.z <= maxZ + margin;
    }

    public static Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        return new Vector2Int(
            Mathf.FloorToInt(worldPosition.x / CellSize),
            Mathf.FloorToInt(worldPosition.z / CellSize)
        );
    }

    public static Vector3 GridToWorldOrigin(Vector2Int gridCell)
    {
        return new Vector3(gridCell.x * CellSize, 0f, gridCell.y * CellSize);
    }

    private void OnDrawGizmos()
    {
        if (!ShowGridGizmos)
            return;

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;

        float totalW = WidthCells * CellSize;
        float totalD = DepthCells * CellSize;

        // Gambar garis pembatas setiap cell 12x12 pada Y = 0
        Gizmos.color = FootprintColor;
        for (int x = 0; x <= WidthCells; x++)
        {
            float posX = x * CellSize;
            Gizmos.DrawLine(new Vector3(posX, 0.02f, 0f), new Vector3(posX, 0.02f, totalD));
        }

        for (int z = 0; z <= DepthCells; z++)
        {
            float posZ = z * CellSize;
            Gizmos.DrawLine(new Vector3(0f, 0.02f, posZ), new Vector3(totalW, 0.02f, posZ));
        }

        // Gambar volume bounding box tipis
        Gizmos.color = new Color(FootprintColor.r, FootprintColor.g, FootprintColor.b, 0.25f);
        Bounds localBounds = GetLocalBounds();
        Gizmos.DrawWireCube(localBounds.center, localBounds.size);

        // Penanda pivot (0,0,0)
        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(Vector3.zero, 0.4f);

        Gizmos.matrix = previousMatrix;
    }
}
```

## `Assets/_Project/Scripts/Enviroment/RoomModule.cs`

```csharp
using UnityEngine;

public class RoomModule : MonoBehaviour
{
    [Header("Room Settings (10x10 Unit)")]
    public BiomeType RoomBiome;
    public RoomType RoomCategory;

    [Header("Sockets / Doors (Assign in Inspector)")]
    public GameObject DoorNorth;
    public GameObject DoorSouth;
    public GameObject DoorEast;
    public GameObject DoorWest;

    [Header("Walls (To block closed sockets)")]
    public GameObject WallNorth;
    public GameObject WallSouth;
    public GameObject WallEast;
    public GameObject WallWest;

    // Fungsi untuk menyesuaikan fisik ruangan dengan Data Graph (Layer 2)
    public void SetupSockets(MapNode nodeData)
    {
        // Jika Node terhubung ke Utara, buka pintu Utara, matikan tembok Utara
        bool hasNorth = nodeData.ConnectedNodes.ContainsKey(Direction.North);
        DoorNorth.SetActive(hasNorth);
        WallNorth.SetActive(!hasNorth);

        bool hasSouth = nodeData.ConnectedNodes.ContainsKey(Direction.South);
        DoorSouth.SetActive(hasSouth);
        WallSouth.SetActive(!hasSouth);

        bool hasEast = nodeData.ConnectedNodes.ContainsKey(Direction.East);
        DoorEast.SetActive(hasEast);
        WallEast.SetActive(!hasEast);

        bool hasWest = nodeData.ConnectedNodes.ContainsKey(Direction.West);
        DoorWest.SetActive(hasWest);
        WallWest.SetActive(!hasWest);
    }
}
```

## `Assets/_Project/Scripts/Enviroment/RoomNodeData.cs`

```csharp
using System.Collections.Generic;

public class RoomNodeData
{
    public int NodeId;
    public RoomRole Role;
    public int Depth;
    public bool IsMainPath;

    public RoomDefinitionSO AssignedRoomDef;
    public EncounterCompositionSO AssignedEncounter;

    public readonly List<RoomEdgeData> Edges = new List<RoomEdgeData>();

    public int Degree => Edges.Count;

    public RoomNodeData(int nodeId, RoomRole role, int depth, bool isMainPath)
    {
        NodeId = nodeId;
        Role = role;
        Depth = depth;
        IsMainPath = isMainPath;
    }

    public bool IsConnectedTo(int otherNodeId)
    {
        for (int i = 0; i < Edges.Count; i++)
        {
            if (Edges[i].GetOtherNodeId(NodeId) == otherNodeId)
                return true;
        }
        return false;
    }
}
```

## `Assets/_Project/Scripts/Enviroment/RuntimeNavMeshBuilder.cs`

```csharp
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

[RequireComponent(typeof(NavMeshSurface))]
public class RuntimeNavMeshBuilder : MonoBehaviour
{
    private NavMeshSurface navMeshSurface;

    [Tooltip("Biarkan true untuk scene statis (ForestRun), set false untuk scene prosedural (WorldGenerationTest).")]
    public bool BakeOnStart = true;

    public bool IsBaked { get; private set; }

    private void Awake()
    {
        navMeshSurface = GetComponent<NavMeshSurface>();
    }

    private void Start()
    {
        if (BakeOnStart)
            BakeNavMeshRuntime();
    }

    public bool BakeNavMeshRuntime()
    {
        if (navMeshSurface == null)
            navMeshSurface = GetComponent<NavMeshSurface>();

        if (navMeshSurface == null)
        {
            Debug.LogError("[RuntimeNavMeshBuilder] Komponen NavMeshSurface tidak ditemukan.");
            IsBaked = false;
            return false;
        }

        navMeshSurface.BuildNavMesh();
        IsBaked = navMeshSurface.navMeshData != null;
        return IsBaked;
    }

    public void ClearNavMesh()
    {
        if (navMeshSurface != null)
            navMeshSurface.RemoveData();

        IsBaked = false;
    }

    public bool TrySamplePosition(Vector3 rawPosition, float maxDistance, out Vector3 validPosition)
    {
        if (NavMesh.SamplePosition(rawPosition, out NavMeshHit hit, maxDistance, NavMesh.AllAreas))
        {
            validPosition = hit.position;
            return true;
        }

        validPosition = rawPosition;
        return false;
    }
}
```
