using System.Collections;
using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.Enemy;
using TheLastSasak.Enemy.Boss;
using TheLastSasak.Enemy.Combat;
using UnityEngine;

/// <summary>
/// Patih Wanara phase gate + remake pattern driver (Re-make §11.4 / §21.1–21.6 / T-77).
/// Owns Phase 2 threshold clamp coordination with <see cref="DamageResolver"/> and schedules
/// Ground Slam / Triple Claw / Pillar Sweep executors. Does not duplicate HP or token ownership.
/// </summary>
[DisallowMultipleComponent]
public class BossPhaseController : MonoBehaviour
{
    public const float RemakePhaseTransitionDurationSeconds = 1.35f;

    [SerializeField] private EnemyBrain brain;
    [SerializeField] private Health health;
    [SerializeField] private EnemyHealthPoise healthPoise;
    [SerializeField] private EnemyDefinitionSO definitionOverride;
    [SerializeField] private WanaraGroundSlam groundSlam;
    [SerializeField] private WanaraTripleClaw tripleClaw;
    [SerializeField] private WanaraPillarSweep pillarSweep;
    [SerializeField] private float phaseTransitionDuration = RemakePhaseTransitionDurationSeconds;
    [SerializeField] private float patternCooldownSeconds = 0.85f;
    [SerializeField] private float approachHoldDistance = 3.2f;

    [Header("Runtime")]
    [SerializeField] private int currentPhase = 1;
    [SerializeField] private float enrageElapsed;
    [SerializeField] private bool enraged;

    readonly List<BossStageConfig> _stages = new List<BossStageConfig>(4);
    readonly List<BossPatternSO> _eligibleScratch = new List<BossPatternSO>(8);
    EnemyDefinitionSO _definition;
    float _enrageLimit;
    bool _initialized;
    bool _phaseTransitionRunning;
    bool _ownsRemakePatternPipeline;
    float _nextPatternAllowedTime;
    Coroutine _transitionRoutine;

    public int CurrentPhase => currentPhase;
    public bool IsEnraged => enraged;
    public bool IsPhaseTransitionRunning => _phaseTransitionRunning;

    /// <summary>§11.4 — while true, DamageResolver blocks HP application during phase transition.</summary>
    public bool IsDamageReceptionDisabled { get; private set; }

    /// <summary>
    /// When true, <see cref="EnemyBrain"/> must not run ordinary AttackPatternSO pipeline —
    /// remake BossPatternSO executors own the fight.
    /// </summary>
    public bool SuppressOrdinaryAttackPipeline =>
        _ownsRemakePatternPipeline && _initialized && !IsDead;

    public bool IsAnyBossPatternRunning =>
        (groundSlam != null && groundSlam.IsRunning) ||
        (tripleClaw != null && tripleClaw.IsRunning) ||
        (pillarSweep != null && pillarSweep.IsRunning);

    public event System.Action<int, BossStageConfig> OnPhaseChanged;

    bool IsDead =>
        (healthPoise != null && healthPoise.IsDead) ||
        (health != null && health.IsDead);

    float CurrentHealth =>
        healthPoise != null ? healthPoise.CurrentHealth :
        health != null ? health.CurrentHealth : 0f;

    float MaxHealth =>
        healthPoise != null ? healthPoise.MaxHealth :
        health != null ? health.MaxHealth : 1f;

    void Awake()
    {
        if (brain == null)
            brain = GetComponent<EnemyBrain>();
        if (health == null)
            health = GetComponent<Health>();
        if (healthPoise == null)
            healthPoise = GetComponent<EnemyHealthPoise>();
        if (groundSlam == null)
            groundSlam = GetComponent<WanaraGroundSlam>();
        if (tripleClaw == null)
            tripleClaw = GetComponent<WanaraTripleClaw>();
        if (pillarSweep == null)
            pillarSweep = GetComponent<WanaraPillarSweep>();
    }

    void OnEnable()
    {
        TryInitialize();
    }

    void OnDisable()
    {
        if (_transitionRoutine != null)
        {
            StopCoroutine(_transitionRoutine);
            _transitionRoutine = null;
        }

        IsDamageReceptionDisabled = false;
        _phaseTransitionRunning = false;
        AbortAllPatterns();
    }

    void Update()
    {
        if (!_initialized)
            TryInitialize();

        if (!_initialized || _definition == null || IsDead)
            return;

        TickEnrage(Time.deltaTime);

        if (_ownsRemakePatternPipeline)
            TickRemakePatternDriver();
        else
            EvaluatePhaseFromHpLegacy();
    }

    public void Bind(EnemyDefinitionSO definition)
    {
        _definition = definition != null ? definition : definitionOverride;
        RebuildStagesFromDefinition();
        _initialized = _definition != null;
        EnsureExecutors();
        EnsureBossHealthPoise();
        _ownsRemakePatternPipeline = _definition != null
                                     && _definition.RemakeBossPatterns != null
                                     && _definition.RemakeBossPatterns.Count > 0;
    }

    void TryInitialize()
    {
        if (_definition == null)
        {
            if (definitionOverride != null)
                _definition = definitionOverride;
            else if (brain != null)
                _definition = brain.Definition;
        }

        if (_definition == null)
            return;

        RebuildStagesFromDefinition();
        EnsureExecutors();
        EnsureBossHealthPoise();
        _ownsRemakePatternPipeline = _definition.RemakeBossPatterns != null
                                     && _definition.RemakeBossPatterns.Count > 0;
        _initialized = true;
    }

    void EnsureExecutors()
    {
        if (groundSlam == null)
            groundSlam = gameObject.GetComponent<WanaraGroundSlam>() ?? gameObject.AddComponent<WanaraGroundSlam>();
        if (tripleClaw == null)
            tripleClaw = gameObject.GetComponent<WanaraTripleClaw>() ?? gameObject.AddComponent<WanaraTripleClaw>();
        if (pillarSweep == null)
            pillarSweep = gameObject.GetComponent<WanaraPillarSweep>() ?? gameObject.AddComponent<WanaraPillarSweep>();
    }

    void EnsureBossHealthPoise()
    {
        if (_definition == null)
            return;

        if (healthPoise == null)
            healthPoise = GetComponent<EnemyHealthPoise>() ?? gameObject.AddComponent<EnemyHealthPoise>();

        healthPoise.ConfigureFromDefinition(_definition);

        // §21.1 / user batch — Wanara sheet HP must be absolute 1400 on the poise authority.
        if (_definition.RemakeRosterArchetype == EnemyRosterArchetype.Boss)
        {
            float hp = _definition.MaxHealth > 1f ? _definition.MaxHealth : CombatTaxonomy.PatihWanaraHp;
            healthPoise.Configure(hp);
            healthPoise.ConfigurePoise(
                EnemyPoisePresentation.EliteBossPoise,
                Mathf.Max(0f, _definition.MaxPoise),
                visibleBar: _definition.MaxPoise > 0f,
                resistHitstunWhilePoiseUp: false);

            ElitePoiseBarPresenter presenter = GetComponent<ElitePoiseBarPresenter>();
            if (presenter == null && _definition.MaxPoise > 0f)
                presenter = gameObject.AddComponent<ElitePoiseBarPresenter>();
            presenter?.ConfigureForRoster(EnemyRosterArchetype.Boss);
            presenter?.EnsurePresentation();
        }

        if (health != null)
            health.Configure(Mathf.Max(1f, _definition.MaxHealth));
    }

    void RebuildStagesFromDefinition()
    {
        _stages.Clear();
        currentPhase = 1;
        enraged = false;
        enrageElapsed = 0f;
        _enrageLimit = _definition != null ? Mathf.Max(0f, _definition.EnrageTimer) : 0f;
        IsDamageReceptionDisabled = false;
        _phaseTransitionRunning = false;

        if (_definition == null)
            return;

        if (_definition.BossStages != null && _definition.BossStages.Count > 0)
        {
            _stages.AddRange(_definition.BossStages);
            return;
        }

        int phaseCount = Mathf.Max(1, _definition.PhaseCount);
        if (phaseCount >= 2)
        {
            _stages.Add(new BossStageConfig
            {
                stageName = "Phase 2",
                hpThresholdNormalized = _definition.RemakePhase2HpThresholdNormalized > 0f
                    ? _definition.RemakePhase2HpThresholdNormalized
                    : CombatTaxonomy.PatihWanaraPhase2HpThresholdNormalized,
                moveSpeedMultiplier = 1.05f,
                cooldownMultiplier = 0.90f,
                decisionDelayMultiplier = 0.85f,
                damageMultiplier = 1.0f
            });
        }
    }

    void TickRemakePatternDriver()
    {
        if (_phaseTransitionRunning || IsDamageReceptionDisabled)
            return;

        if (healthPoise != null && (healthPoise.IsStunned || healthPoise.IsDead))
            return;

        if (IsAnyBossPatternRunning)
            return;

        Transform player = ResolvePlayer();
        if (player == null)
            return;

        HoldApproachBand(player);

        if (Time.time < _nextPatternAllowedTime)
            return;

        float hpNorm = MaxHealth > 0.01f ? CurrentHealth / MaxHealth : 0f;
        _definition.CollectEligibleBossPatterns(currentPhase, hpNorm, _eligibleScratch);
        if (_eligibleScratch.Count == 0)
            return;

        BossPatternSO selected = SelectWeightedPattern(_eligibleScratch, hpNorm);
        if (selected == null)
            return;

        if (!AttackTokenDirector.TryRequest(brain != null ? (Component)brain : this))
            return;

        bool started = false;
        switch (selected.PatternKind)
        {
            case BossPatternKind.ExpandingRingShockwave:
                started = groundSlam != null && groundSlam.TryBegin(selected, player);
                break;
            case BossPatternKind.MeleeCombo:
                started = tripleClaw != null && tripleClaw.TryBegin(selected, player);
                break;
            case BossPatternKind.ArcSweep:
                started = pillarSweep != null &&
                          pillarSweep.TryBegin(selected, player, alreadyHoldsAttackToken: true);
                break;
        }

        if (!started)
        {
            AttackTokenDirector.TryRelease(brain != null ? (Component)brain : this);
            return;
        }

        _nextPatternAllowedTime = Time.time + patternCooldownSeconds;

        // Ground Slam / Triple Claw release token when their pipelines finish via brain interrupt path;
        // Pillar Sweep releases at Active→Recovery (§21.5 punish does not consume another token).
        if (selected.PatternKind != BossPatternKind.ArcSweep)
            StartCoroutine(ReleaseTokenWhenPatternsIdle());
    }

    IEnumerator ReleaseTokenWhenPatternsIdle()
    {
        while (IsAnyBossPatternRunning)
            yield return null;

        AttackTokenDirector.TryRelease(brain != null ? (Component)brain : this);
    }

    BossPatternSO SelectWeightedPattern(List<BossPatternSO> candidates, float hpNorm)
    {
        // Prefer Pillar Sweep when newly eligible in Phase 2; otherwise alternate slam/claw.
        if (currentPhase >= 2 && hpNorm < CombatTaxonomy.PatihWanaraPhase2HpThresholdNormalized)
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i] != null && candidates[i].PatternKind == BossPatternKind.ArcSweep)
                {
                    // ~40% chance to pick Pillar Sweep when available.
                    if (Random.value < 0.40f)
                        return candidates[i];
                    break;
                }
            }
        }

        int index = Random.Range(0, candidates.Count);
        return candidates[index];
    }

    void HoldApproachBand(Transform player)
    {
        if (brain == null || brain.IsInAttackPipeline)
            return;

        EnemyMovement movement = GetComponent<EnemyMovement>();
        if (movement == null)
            return;

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist > approachHoldDistance + 0.6f)
            movement.MoveTo(player.position, (_definition != null ? _definition.MoveSpeed : 3.2f) * 0.9f);
        else if (dist < approachHoldDistance - 0.8f)
        {
            Vector3 away = (transform.position - player.position).normalized;
            movement.MoveTo(transform.position + away * 1.5f, (_definition != null ? _definition.MoveSpeed : 3.2f) * 0.7f);
        }
    }

    void EvaluatePhaseFromHpLegacy()
    {
        if (_stages.Count == 0 || _phaseTransitionRunning)
            return;

        float hpRatio = MaxHealth > 0.01f ? CurrentHealth / MaxHealth : 0f;
        int desiredPhase = 1;

        for (int i = 0; i < _stages.Count; i++)
        {
            BossStageConfig cfg = _stages[i];
            if (cfg == null)
                continue;

            if (hpRatio <= cfg.hpThresholdNormalized)
                desiredPhase = i + 2;
        }

        if (desiredPhase > currentPhase)
            BeginPhaseTransition(desiredPhase);
    }

    void TickEnrage(float dt)
    {
        if (_enrageLimit <= 0.01f || enraged || _phaseTransitionRunning)
            return;

        enrageElapsed += dt;
        if (enrageElapsed < _enrageLimit)
            return;

        enraged = true;
        var enrageCfg = new BossStageConfig
        {
            stageName = "Enrage",
            moveSpeedMultiplier = 1.4f,
            cooldownMultiplier = 0.55f,
            decisionDelayMultiplier = 0.5f,
            damageMultiplier = 1.35f
        };
        EnterPhase(Mathf.Max(currentPhase + 1, 99), enrageCfg);
    }

    void BeginPhaseTransition(int phase)
    {
        if (_phaseTransitionRunning || phase <= currentPhase)
            return;

        if (_transitionRoutine != null)
            StopCoroutine(_transitionRoutine);
        _transitionRoutine = StartCoroutine(PhaseTransitionRoutine(phase));
    }

    IEnumerator PhaseTransitionRoutine(int phase)
    {
        _phaseTransitionRunning = true;
        IsDamageReceptionDisabled = true;

        // §21.2 — interrupt in-flight attacks; disable damage for the transition.
        AbortAllPatterns();
        brain?.PerformInterruptCleanup(EnemyBrain.InterruptReason.External);

        float wait = Mathf.Max(0.25f, phaseTransitionDuration);
        float elapsed = 0f;
        while (elapsed < wait)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        BossStageConfig cfg = null;
        int index = phase - 2;
        if (index >= 0 && index < _stages.Count)
            cfg = _stages[index];
        if (cfg == null)
            cfg = new BossStageConfig { stageName = $"Phase {phase}" };

        EnterPhase(phase, cfg);

        // §21.2 — restore damage only after the new phase is active.
        IsDamageReceptionDisabled = false;
        _phaseTransitionRunning = false;
        _transitionRoutine = null;
        _nextPatternAllowedTime = Time.time + 0.35f;
    }

    void EnterPhase(int phase, BossStageConfig overrideCfg = null)
    {
        currentPhase = phase;
        BossStageConfig cfg = overrideCfg;
        if (cfg == null)
        {
            int index = phase - 2;
            if (index >= 0 && index < _stages.Count)
                cfg = _stages[index];
        }

        if (cfg == null)
            cfg = new BossStageConfig { stageName = $"Phase {phase}" };

        NotifyBrainStage(currentPhase, cfg);
        OnPhaseChanged?.Invoke(currentPhase, cfg);
        Debug.Log($"[BossPhaseController] {name} entered {cfg.stageName} (phase {currentPhase})", this);
    }

    void NotifyBrainStage(int phase, BossStageConfig cfg)
    {
        if (brain == null || cfg == null)
            return;

        // EnemyBrain.EnterBossStage is private — apply multipliers via public Definition stage path
        // by invoking the existing public CurrentStage consumers. Soft approach: set via serialized sync helper.
        brain.SyncBossPhaseFromController(phase, cfg);
    }

    void AbortAllPatterns()
    {
        groundSlam?.ForceAbort();
        tripleClaw?.ForceAbort();
        pillarSweep?.ForceAbort();
    }

    /// <summary>
    /// §11.4 Boss Health Threshold Gate — clamp damage so HP lands exactly on the next
    /// mandatory threshold instead of skipping/killing through it.
    /// </summary>
    public float ClampDamageForPhaseThreshold(Health targetHealth, float incomingDamage, out bool triggeredGate)
    {
        if (targetHealth == null)
        {
            triggeredGate = false;
            return incomingDamage;
        }

        return ClampDamageForPhaseThreshold(
            targetHealth.CurrentHealth,
            targetHealth.MaxHealth,
            incomingDamage,
            out triggeredGate);
    }

    public float ClampDamageForPhaseThreshold(
        float currentHealth,
        float maxHealth,
        float incomingDamage,
        out bool triggeredGate)
    {
        triggeredGate = false;
        if (incomingDamage <= 0f || _phaseTransitionRunning || IsDamageReceptionDisabled)
            return 0f;

        // Prefer remake definition gate when available (§11.4 Wanara 50%).
        if (_definition != null && currentPhase == 1)
        {
            float remakeClamp = _definition.ClampDamageToPhase2Threshold(currentHealth, incomingDamage);
            if (_definition.WouldCrossPhase2Threshold(currentHealth, incomingDamage))
            {
                triggeredGate = true;
                return remakeClamp;
            }
        }

        if (_stages.Count == 0)
            return incomingDamage;

        float maxHp = maxHealth;
        if (maxHp <= 0.01f)
            return incomingDamage;

        float current = currentHealth;
        float projected = current - incomingDamage;

        float nextThresholdHp = -1f;
        for (int i = 0; i < _stages.Count; i++)
        {
            BossStageConfig cfg = _stages[i];
            if (cfg == null)
                continue;

            float thresholdHp = maxHp * Mathf.Clamp01(cfg.hpThresholdNormalized);
            if (current > thresholdHp + 0.01f && thresholdHp > nextThresholdHp)
                nextThresholdHp = thresholdHp;
        }

        if (nextThresholdHp < 0f)
            return incomingDamage;

        if (projected < nextThresholdHp)
        {
            triggeredGate = true;
            return Mathf.Max(0f, current - nextThresholdHp);
        }

        return incomingDamage;
    }

    /// <summary>
    /// Called by <see cref="DamageResolver"/> after a phase-gated hit lands at the threshold.
    /// Starts the §21.2 transition with damage disabled until completion.
    /// </summary>
    public void NotifyPhaseGateTriggered()
    {
        if (_phaseTransitionRunning || currentPhase >= 2)
            return;

        BeginPhaseTransition(2);
    }

    public void SetDamageReceptionDisabled(bool disabled)
    {
        IsDamageReceptionDisabled = disabled;
    }

    Transform ResolvePlayer()
    {
        if (brain != null)
        {
            // EnemyBrain keeps private player ref — fall back to tag.
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null ? player.transform : null;
    }
}
