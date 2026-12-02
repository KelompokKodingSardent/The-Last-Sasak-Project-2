using TheLastSasak.Core;
using UnityEngine;

/// <summary>
/// Legacy AdapterWrap (T-30/T-31). Pause ownership forwards to <see cref="TimeScaleCoordinator"/>.
/// Global hitstop via Time.timeScale is stripped — Play* forwards through
/// <see cref="HitstopBridge"/> to per-actor <c>TheLastSasak.Combat.HitstopScheduler</c>.
/// </summary>
public struct HitstopRequest
{
    public float Duration;
    public float TimeScale;
    public int Priority;

    public HitstopRequest(float duration, float timeScale = 0.04f, int priority = 0)
    {
        Duration = Mathf.Max(0f, duration);
        TimeScale = Mathf.Clamp(timeScale, 0.01f, 1f);
        Priority = priority;
    }
}

public class TimeEffectController : MonoBehaviour
{
    public static TimeEffectController Instance { get; private set; }

    [Header("Hitstop Limits (legacy API surface; global scale unused)")]
    [SerializeField] private float minHitstopDuration = 0.01f;
    [SerializeField] private float maxHitstopDuration = 0.25f;
    [SerializeField] private float defaultHitstopScale = 0.04f;

    private bool _isHitstopActive;
    private HitstopRequest _lastRequest;

    public bool IsHitstopActive => _isHitstopActive;
    public float DefaultHitstopScale => defaultHitstopScale;
    public HitstopRequest LastRequest => _lastRequest;

    /// <summary>
    /// Optional bridge set by HitstopScheduler (T-31). When null, Play* records the request only.
    /// </summary>
    public static System.Action<HitstopRequest> HitstopBridge { get; set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        GameEvents.OnGameStateChanged += HandleGameStateChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        CancelAllHitstops(restoreScale: false);
    }

    public static void Play(float duration)
    {
        Instance?.Run(duration);
    }

    public static void Play(float duration, float timeScale)
    {
        PlayRequest(new HitstopRequest(duration, timeScale, priority: 1));
    }

    public static void PlayMeleeHit() => Play(0.04f, 0.02f);
    public static void PlayCritHit() => Play(0.05f, 0.02f);
    public static void PlayParryHit() => Play(0.06f, 0.02f);

    public static void PlayRequest(HitstopRequest request)
    {
        Instance?.EnqueueHitstop(request);
    }

    public void Run(float duration)
    {
        if (duration <= 0f)
            return;

        EnqueueHitstop(new HitstopRequest(duration, defaultHitstopScale, 0));
    }

    public void EnqueueHitstop(HitstopRequest request)
    {
        if (request.Duration <= 0f)
            return;

        if (IsGamePaused())
            return;

        float clampedDuration = Mathf.Clamp(request.Duration, minHitstopDuration, maxHitstopDuration);
        request.Duration = clampedDuration;
        _lastRequest = request;

        // Global Time.timeScale hitstop removed (sole owner = TimeScaleCoordinator).
        // Per-actor HitstopScheduler registers HitstopBridge on enable.
        if (HitstopBridge != null)
        {
            _isHitstopActive = true;
            HitstopBridge.Invoke(request);
            _isHitstopActive = false;
            return;
        }

        _isHitstopActive = false;
    }

    /// <summary>Explicit cancel path used when HitstopScheduler clears all actors.</summary>
    public void NotifyHitstopEnded()
    {
        _isHitstopActive = false;
    }

    public void CancelAllHitstops(bool restoreScale = true)
    {
        _isHitstopActive = false;
        // restoreScale ignored: this adapter never owns Time.timeScale.
        _ = restoreScale;
    }

    private void HandleGameStateChanged(GameState newState)
    {
        if (newState == GameState.Paused)
        {
            CancelAllHitstops(restoreScale: false);
            TimeScaleCoordinator.TryRequestPause(TimeScalePauseSource.PauseMenu);
        }
        else
        {
            TimeScaleCoordinator.TryReleasePause(TimeScalePauseSource.PauseMenu);
        }
    }

    private static bool IsGamePaused()
    {
        if (TimeScaleCoordinator.Instance != null)
            return TimeScaleCoordinator.Instance.IsGloballyPaused;

        return GameStateController.Instance != null && GameStateController.Instance.CurrentState == GameState.Paused;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
