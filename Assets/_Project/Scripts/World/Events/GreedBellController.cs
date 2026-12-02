using System;
using TheLastSasak.World.Budgets;
using TheLastSasak.World.Spawning;
using UnityEngine;
using UnityEngine.Events;

namespace TheLastSasak.World.Events
{
    /// <summary>
    /// Greed Bell optional risk-versus-reward event (Re-make §30 / T-95).
    /// Duration 30s · 2× spawn pressure · cap 50 · XP 120 · Dinar 25 (Optional).
    /// Rewards only on successful completion. Failure (player death) grants nothing.
    /// Coordinates <see cref="WaveDirector"/> + <see cref="EncounterDirector"/> pressure;
    /// spawning still gated by <see cref="EnemySpawnBudget"/>.
    /// Timer advances in the authored <see cref="GreedBellTimerDomain"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class GreedBellController : Interactable
    {
        public enum GreedBellState : byte
        {
            Idle = 0,
            Active = 1,
            Succeeded = 2,
            Failed = 3
        }

        public static GreedBellController ActiveInstance { get; private set; }

        public static event Action<GreedBellController> OnGreedBellStarted;
        public static event Action<GreedBellController, int, int> OnGreedBellSucceeded;
        public static event Action<GreedBellController> OnGreedBellFailed;

        [Header("Config (T-22)")]
        [SerializeField] private GreedBellConfigSO config;

        [Header("Directors")]
        [SerializeField] private WaveDirector waveDirector;
        [SerializeField] private EncounterDirector encounterDirector;
        [SerializeField] private bool autoFindDirectors = true;
        [SerializeField] private bool forceWavePulseOnStart = true;

        [Header("Runtime")]
        [SerializeField] private GreedBellState state = GreedBellState.Idle;
        [SerializeField] private float remainingSeconds;
        [SerializeField] private bool rewardsGranted;

        [Header("Events")]
        public UnityEvent OnStarted;
        public UnityEvent OnSucceeded;
        public UnityEvent OnFailed;
        public UnityEvent<float> OnTimerTick;

        public GreedBellConfigSO Config => config;
        public GreedBellState State => state;
        public float RemainingSeconds => remainingSeconds;
        public bool IsActive => state == GreedBellState.Active;
        public bool RewardsGranted => rewardsGranted;
        public GreedBellTimerDomain TimerDomain =>
            config != null ? config.TimerDomain : GreedBellConfigSO.RemakeTimerDomain;

        void Awake()
        {
            if (string.IsNullOrWhiteSpace(Prompt))
                Prompt = "Ring Greed Bell";

            Collider col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;

            interactOnce = true;
            ResolveDirectors();
        }

        void OnEnable()
        {
            GameEvents.OnPlayerDied += HandlePlayerDied;
            GameEvents.OnRunStarted += HandleRunStarted;
        }

        void OnDisable()
        {
            GameEvents.OnPlayerDied -= HandlePlayerDied;
            GameEvents.OnRunStarted -= HandleRunStarted;

            if (state == GreedBellState.Active)
                EndDirectorsPressure();

            if (ActiveInstance == this)
                ActiveInstance = null;
        }

        void Update()
        {
            if (state != GreedBellState.Active)
                return;

            float dt = config != null ? config.GetTimerDeltaSeconds() : Time.unscaledDeltaTime;
            if (dt <= 0f)
                return;

            remainingSeconds -= dt;
            OnTimerTick?.Invoke(Mathf.Max(0f, remainingSeconds));

            if (remainingSeconds <= 0f)
                CompleteSuccess();
        }

        public void BindConfig(GreedBellConfigSO greedConfig) => config = greedConfig;

        public override string GetPrompt()
        {
            switch (state)
            {
                case GreedBellState.Active:
                    return $"Greed Bell — {Mathf.CeilToInt(remainingSeconds)}s";
                case GreedBellState.Succeeded:
                    return "Greed Bell (cleared)";
                case GreedBellState.Failed:
                    return "Greed Bell (failed)";
                default:
                    return config != null
                        ? $"[E] Ring Greed Bell ({config.DurationSeconds:0}s · ×{config.SpawnPressureMultiplier:0})"
                        : "[E] Ring Greed Bell";
            }
        }

        public override bool CanInteract
        {
            get
            {
                if (consumed || state != GreedBellState.Idle)
                    return false;
                return true;
            }
        }

        protected override void OnInteracted()
        {
            TryBeginEvent();
        }

        /// <summary>Starts the Greed Bell event. Idempotent while already active/completed.</summary>
        public bool TryBeginEvent()
        {
            if (state != GreedBellState.Idle)
                return false;

            if (ActiveInstance != null && ActiveInstance != this && ActiveInstance.IsActive)
                return false;

            ResolveDirectors();

            float duration = config != null
                ? config.DurationSeconds
                : GreedBellConfigSO.RemakeDurationSeconds;
            float pressure = config != null
                ? config.SpawnPressureMultiplier
                : GreedBellConfigSO.RemakeSpawnPressureMultiplier;
            int cap = config != null
                ? config.ActiveEnemyCap
                : GreedBellConfigSO.RemakeActiveEnemyCap;

            // Hard cap remains owned by EnemySpawnBudget — never exceed remake 50 / config.
            if (config == null || config.RespectsHardEnemyCap)
                cap = Mathf.Min(cap, EnemySpawnBudget.RemakeEnemyHardCap);

            remainingSeconds = duration;
            rewardsGranted = false;
            state = GreedBellState.Active;
            ActiveInstance = this;
            consumed = true;

            ApplyDirectorsPressure(pressure);
            EnsureBudgetRespectsCap(cap);

            if (forceWavePulseOnStart && waveDirector != null)
                waveDirector.RequestGreedBellPulse();

            OnStarted?.Invoke();
            OnGreedBellStarted?.Invoke(this);
            return true;
        }

        void CompleteSuccess()
        {
            if (state != GreedBellState.Active)
                return;

            state = GreedBellState.Succeeded;
            remainingSeconds = 0f;
            EndDirectorsPressure();

            if (ActiveInstance == this)
                ActiveInstance = null;

            int xp;
            int dinar;
            if (config != null)
                config.ResolveCompletionReward(true, out xp, out dinar);
            else
            {
                xp = GreedBellConfigSO.RemakeXpReward;
                dinar = GreedBellConfigSO.RemakeDinarReward;
            }

            GrantRewards(xp, dinar);
            OnSucceeded?.Invoke();
            OnGreedBellSucceeded?.Invoke(this, xp, dinar);
        }

        void CompleteFailure()
        {
            if (state != GreedBellState.Active)
                return;

            state = GreedBellState.Failed;
            remainingSeconds = 0f;
            EndDirectorsPressure();

            if (ActiveInstance == this)
                ActiveInstance = null;

            // §30: Failure does not grant completion rewards.
            if (config != null)
                config.ResolveCompletionReward(false, out _, out _);

            OnFailed?.Invoke();
            OnGreedBellFailed?.Invoke(this);
        }

        void GrantRewards(int xp, int dinar)
        {
            if (rewardsGranted)
                return;

            bool allowReward = config == null || config.RewardOnlyOnSuccessfulCompletion;
            if (!allowReward && state != GreedBellState.Succeeded)
                return;

            if (state != GreedBellState.Succeeded && (config == null || config.FailureGrantsNoCompletionRewards))
                return;

            if (xp > 0)
                ExperienceSystem.Instance?.Add(xp);

            if (dinar > 0)
            {
                // §29.3 / T-91: Optional income — never guaranteed baseline.
                CurrencyWallet.Instance?.AddOptional(dinar);
            }

            rewardsGranted = xp > 0 || dinar > 0;
        }

        void ApplyDirectorsPressure(float pressure)
        {
            if (config != null && config.RequiresDirectorCoordination)
            {
                if (waveDirector == null && encounterDirector == null)
                    ResolveDirectors();
            }

            waveDirector?.SetGreedBellPressure(pressure);
            encounterDirector?.SetGreedBellPressure(pressure);
        }

        void EndDirectorsPressure()
        {
            waveDirector?.ClearGreedBellPressure();
            encounterDirector?.ClearGreedBellPressure();
        }

        static void EnsureBudgetRespectsCap(int cap)
        {
            EnemySpawnBudget budget = EnemySpawnBudget.Instance;
            if (budget == null)
                return;

            // Soft note only — budget asset hardCap is scene-authored; never raise above remake 50.
            if (budget.HardCap > cap)
            {
                Debug.LogWarning(
                    $"[GreedBellController] EnemySpawnBudget.HardCap ({budget.HardCap}) exceeds Greed Bell cap {cap}. " +
                    "Spawns still obey budget; align Inspector hardCap ≤ 50.");
            }
        }

        void ResolveDirectors()
        {
            if (!autoFindDirectors)
                return;

            if (waveDirector == null)
                waveDirector = WaveDirector.Instance != null
                    ? WaveDirector.Instance
                    : FindFirstObjectByType<WaveDirector>();

            if (encounterDirector == null)
                encounterDirector = EncounterDirector.Instance != null
                    ? EncounterDirector.Instance
                    : FindFirstObjectByType<EncounterDirector>();
        }

        void HandlePlayerDied()
        {
            if (state == GreedBellState.Active)
                CompleteFailure();
        }

        void HandleRunStarted(RunId runId, string sceneName)
        {
            ResetEventForNewRun();
        }

        /// <summary>Resets interactable for a new run (chunk reuse / hub return).</summary>
        public void ResetEventForNewRun()
        {
            if (state == GreedBellState.Active)
                EndDirectorsPressure();

            if (ActiveInstance == this)
                ActiveInstance = null;

            state = GreedBellState.Idle;
            remainingSeconds = 0f;
            rewardsGranted = false;
            ResetInteractable();
        }
    }
}
