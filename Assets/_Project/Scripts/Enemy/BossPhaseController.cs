using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Multi-phase boss transitions driven by EnemyDefinitionSO design/boss fields.
/// Works alongside EnemyBrain; does not replace core AI decision loops.
/// </summary>
[DisallowMultipleComponent]
public class BossPhaseController : MonoBehaviour
{
    [SerializeField] private EnemyBrain brain;
    [SerializeField] private Health health;
    [SerializeField] private EnemyDefinitionSO definitionOverride;

    [Header("Runtime")]
    [SerializeField] private int currentPhase = 1;
    [SerializeField] private float enrageElapsed;
    [SerializeField] private bool enraged;

    private readonly List<BossStageConfig> _stages = new List<BossStageConfig>(4);
    private EnemyDefinitionSO _definition;
    private float _enrageLimit;
    private bool _initialized;

    public int CurrentPhase => currentPhase;
    public bool IsEnraged => enraged;
    public event System.Action<int, BossStageConfig> OnPhaseChanged;

    private void Awake()
    {
        if (brain == null)
            brain = GetComponent<EnemyBrain>();
        if (health == null)
            health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        TryInitialize();
    }

    private void Update()
    {
        if (!_initialized)
            TryInitialize();

        if (!_initialized || _definition == null || health == null || health.IsDead)
            return;

        TickEnrage(Time.deltaTime);
        EvaluatePhaseFromHp();
    }

    public void Bind(EnemyDefinitionSO definition)
    {
        _definition = definition != null ? definition : definitionOverride;
        RebuildStagesFromDefinition();
        _initialized = _definition != null;
    }

    private void TryInitialize()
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
        _initialized = true;
    }

    private void RebuildStagesFromDefinition()
    {
        _stages.Clear();
        currentPhase = 1;
        enraged = false;
        enrageElapsed = 0f;
        _enrageLimit = _definition != null ? Mathf.Max(0f, _definition.EnrageTimer) : 0f;

        if (_definition == null)
            return;

        if (_definition.BossStages != null && _definition.BossStages.Count > 0)
        {
            _stages.AddRange(_definition.BossStages);
            return;
        }

        // Synthesize stages from design-sheet phase descriptions when BossStages list is empty.
        int phaseCount = Mathf.Max(1, _definition.PhaseCount);
        if (phaseCount >= 2)
        {
            _stages.Add(new BossStageConfig
            {
                stageName = string.IsNullOrWhiteSpace(_definition.Phase2Desc) ? "Phase 2" : "Phase 2",
                hpThresholdNormalized = 0.5f,
                moveSpeedMultiplier = 1.2f,
                cooldownMultiplier = 0.75f,
                decisionDelayMultiplier = 0.7f,
                damageMultiplier = 1.15f
            });
        }

        if (phaseCount >= 3)
        {
            _stages.Add(new BossStageConfig
            {
                stageName = "Phase 3 — Climax",
                hpThresholdNormalized = 0.05f,
                moveSpeedMultiplier = 1.35f,
                cooldownMultiplier = 0.6f,
                decisionDelayMultiplier = 0.55f,
                damageMultiplier = 1.3f
            });
        }
    }

    private void EvaluatePhaseFromHp()
    {
        if (_stages.Count == 0)
            return;

        float hpRatio = health.MaxHealth > 0.01f ? health.CurrentHealth / health.MaxHealth : 0f;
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
            EnterPhase(desiredPhase);
    }

    private void TickEnrage(float dt)
    {
        if (_enrageLimit <= 0.01f || enraged)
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

    private void EnterPhase(int phase, BossStageConfig overrideCfg = null)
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

        OnPhaseChanged?.Invoke(currentPhase, cfg);
        Debug.Log($"[BossPhaseController] {name} entered {cfg.stageName} (phase {currentPhase})", this);
    }
}
