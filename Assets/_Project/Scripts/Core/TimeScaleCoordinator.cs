using System.Collections.Generic;
using UnityEngine;

namespace TheLastSasak.Core
{
    /// <summary>
    /// Sole owner of global <see cref="Time.timeScale"/> (Re-make §9.3 / §32.2 / §46.3).
    /// Authorized sources: Pause Menu, Level-Up Draft, and explicitly approved transitions.
    /// Combat hitstop must never write global time scale — use HitstopScheduler (T-31).
    /// </summary>
    public enum TimeScalePauseSource
    {
        PauseMenu = 0,
        LevelUpDraft = 1,
        ExplicitAuthorized = 2
    }

    public sealed class TimeScaleCoordinator : MonoBehaviour
    {
        public static TimeScaleCoordinator Instance { get; private set; }

        [SerializeField] private float gameplayTimeScale = 1f;
        [SerializeField] private float pausedTimeScale = 0f;

        private readonly HashSet<TimeScalePauseSource> _activeSources = new HashSet<TimeScalePauseSource>();
        private bool _subscribed;

        public bool IsGloballyPaused => _activeSources.Count > 0;
        public float GameplayTimeScale => Mathf.Max(0.01f, gameplayTimeScale);
        public IReadOnlyCollection<TimeScalePauseSource> ActiveSources => _activeSources;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            ApplyScale();
        }

        private void OnEnable()
        {
            SubscribeGameEvents(true);
            SyncPauseMenuFromGameState();
            ApplyScale();
        }

        private void OnDisable()
        {
            SubscribeGameEvents(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            if (!IsGloballyPaused && !Mathf.Approximately(Time.timeScale, GameplayTimeScale))
                Time.timeScale = GameplayTimeScale;
        }

        /// <summary>Activate an authorized pause source. Idempotent per source.</summary>
        public void RequestPause(TimeScalePauseSource source)
        {
            if (_activeSources.Add(source))
                ApplyScale();
        }

        /// <summary>Release a previously requested pause source. Idempotent per source.</summary>
        public void ReleasePause(TimeScalePauseSource source)
        {
            if (_activeSources.Remove(source))
                ApplyScale();
        }

        /// <summary>
        /// §27 Level-Up Draft pause — sole authorized global pause path for drafts (T-92).
        /// UI must use unscaled time while this source is active.
        /// </summary>
        public void EnterLevelUpDraft()
        {
            RequestPause(TimeScalePauseSource.LevelUpDraft);
        }

        /// <summary>§27 Level-Up Draft resume.</summary>
        public void ExitLevelUpDraft()
        {
            ReleasePause(TimeScalePauseSource.LevelUpDraft);
        }

        public static void TryEnterLevelUpDraft()
        {
            if (Instance != null)
                Instance.EnterLevelUpDraft();
            else
                TryRequestPause(TimeScalePauseSource.LevelUpDraft);
        }

        public static void TryExitLevelUpDraft()
        {
            if (Instance != null)
                Instance.ExitLevelUpDraft();
            else
                TryReleasePause(TimeScalePauseSource.LevelUpDraft);
        }

        /// <summary>Clear every pause source and restore gameplay scale (scene transitions / run reset).</summary>
        public void ReleaseAllPauses()
        {
            if (_activeSources.Count == 0)
            {
                ApplyScale();
                return;
            }

            _activeSources.Clear();
            ApplyScale();
        }

        public bool IsSourceActive(TimeScalePauseSource source) => _activeSources.Contains(source);

        /// <summary>
        /// Ensures gameplay scale is applied with no pause sources held.
        /// Preferred entry point for run begin / hub / menu transitions.
        /// </summary>
        public void EnsureGameplayRunning()
        {
            ReleaseAllPauses();
        }

        /// <summary>
        /// Explicitly authorized non-pause scale transition (must remain rare).
        /// Cleared automatically on next pause/release/ensure-gameplay call.
        /// </summary>
        public void SetAuthorizedGameplayScale(float scale)
        {
            gameplayTimeScale = Mathf.Clamp(scale, 0.01f, 3f);
            if (!IsGloballyPaused)
                ApplyScale();
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (newState == GameState.Paused)
                RequestPause(TimeScalePauseSource.PauseMenu);
            else
                ReleasePause(TimeScalePauseSource.PauseMenu);
        }

        private void SyncPauseMenuFromGameState()
        {
            if (GameStateController.Instance != null && GameStateController.Instance.CurrentState == GameState.Paused)
                _activeSources.Add(TimeScalePauseSource.PauseMenu);
            else
                _activeSources.Remove(TimeScalePauseSource.PauseMenu);
        }

        private void ApplyScale()
        {
            Time.timeScale = IsGloballyPaused ? pausedTimeScale : GameplayTimeScale;
        }

        private void SubscribeGameEvents(bool subscribe)
        {
            if (subscribe == _subscribed)
                return;

            if (subscribe)
                GameEvents.OnGameStateChanged += HandleGameStateChanged;
            else
                GameEvents.OnGameStateChanged -= HandleGameStateChanged;

            _subscribed = subscribe;
        }

        /// <summary>Safe static helper when Instance may be missing during early boot.</summary>
        public static void TryEnsureGameplayRunning()
        {
            if (Instance != null)
                Instance.EnsureGameplayRunning();
            else
                Time.timeScale = 1f;
        }

        public static void TryRequestPause(TimeScalePauseSource source)
        {
            if (Instance != null)
                Instance.RequestPause(source);
            else if (source == TimeScalePauseSource.PauseMenu || source == TimeScalePauseSource.LevelUpDraft)
                Time.timeScale = 0f;
        }

        public static void TryReleasePause(TimeScalePauseSource source)
        {
            if (Instance != null)
                Instance.ReleasePause(source);
        }
    }
}
