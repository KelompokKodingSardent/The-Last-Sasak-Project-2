using System.Collections;
using TheLastSasak.Combat;
using TheLastSasak.Core;
using TheLastSasak.Enemy.Combat;
using TheLastSasak.Presentation;
using TheLastSasak.UI.Options;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Per-enemy combat tint + §33.2 hit-flash language (T-100).
/// Presentation only — clears flash/tint state on pool rent/return.
/// </summary>
public class EnemyVisualFeedback : MonoBehaviour, IPoolable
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

    [Header("Hit Flash (§33.2)")]
    [FormerlySerializedAs("hitFlashColor")]
    [SerializeField] private Color hpFlashColor = Color.white;
    [SerializeField] private Color poiseFlashColor = TelegraphStyleConfigSO.RemakePoiseDamageFlashColor;
    [SerializeField] private Color criticalFlashColor = TelegraphStyleConfigSO.RemakeCriticalHitFlashColor;
    [SerializeField] private Color guardBreakFlashColor =
        new Color(1f, 0.85f, 1f, 1f);

    [FormerlySerializedAs("hitFlashDuration")]
    [SerializeField] private float hpFlashDuration = TelegraphStyleConfigSO.RemakeHpHitFlashDurationSeconds;

    [SerializeField] private TelegraphStyleConfigSO telegraphStyleConfig;

    private EnemyBrain _brain;
    private Health _health;
    private EnemyHealthPoise _healthPoise;
    private MaterialPropertyBlock _propBlock;
    private Coroutine _flashRoutine;
    private bool _isFlashing;
    private float _lastKnownHealth;
    private float _lastKnownPoise;
    private HitFlashKind _activeFlashKind = HitFlashKind.HpDamage;
    private PoolLeaseId _leaseId;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int LegacyColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    public PoolLeaseId CurrentLeaseId => _leaseId;

    private void Awake()
    {
        _brain = GetComponent<EnemyBrain>();
        _health = GetComponent<Health>();
        _healthPoise = GetComponent<EnemyHealthPoise>();
        _propBlock = new MaterialPropertyBlock();

        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            Renderer selfRenderer = GetComponent<Renderer>();
            if (selfRenderer != null)
            {
                targetRenderers = new[] { selfRenderer };
            }
            else
            {
                // Prefer Visual child renderers (architecture rule: meshes under Visual).
                Transform visual = transform.Find("Visual");
                if (visual != null)
                    targetRenderers = visual.GetComponentsInChildren<Renderer>(true);
                else
                    targetRenderers = GetComponentsInChildren<Renderer>(true);
            }
        }

        PullColorsFromConfig();
    }

    private void OnEnable()
    {
        BindHealthEvents(true);
        CacheVitalSnapshots();
    }

    private void OnDisable()
    {
        BindHealthEvents(false);
        StopFlashImmediate(restoreStateColor: false);
    }

    public void OnRentFromPool(PoolLeaseId leaseId)
    {
        _leaseId = leaseId;
        StopFlashImmediate(restoreStateColor: false);
        CacheVitalSnapshots();
        ApplyStateColor(_brain != null ? _brain.CurrentState : EnemyBrainState.Idle);
    }

    public void OnReturnToPool()
    {
        StopFlashImmediate(restoreStateColor: false);
        SetColor(normalColor);
        _leaseId = default;
    }

    private void HandleHealthChanged(float current, float max)
    {
        // When VFXController is live, CombatFeedbackRouter owns flash selection (crit/poise/HP).
        if (current < _lastKnownHealth - 0.0001f && VFXController.Instance == null)
            PlayHitFlash(HitFlashKind.HpDamage);

        _lastKnownHealth = current;
    }

    private void HandlePoiseChanged(float current, float max)
    {
        if (current < _lastKnownPoise - 0.0001f && !_isFlashing && VFXController.Instance == null)
            PlayHitFlash(HitFlashKind.PoiseDamage);

        _lastKnownPoise = current;
    }

    private void HandlePoiseBroken()
    {
        // Mesh flash only — world Guard Break burst is owned by VFXController.NotifyCombatHit.
        PlayHitFlash(HitFlashKind.GuardBreak);
    }

    private void Update()
    {
        if (_isFlashing || _brain == null)
            return;

        ApplyStateColor(_brain.CurrentState);
    }

    /// <summary>Legacy entry — HP white flash at remake 0.07s baseline.</summary>
    public void PlayHitFlash()
    {
        PlayHitFlash(HitFlashKind.HpDamage);
    }

    public void PlayHitFlash(HitFlashKind kind)
    {
        if (!isActiveAndEnabled)
            return;

        float intensity = ResolveAccessibilityFlashIntensity();
        if (intensity <= 0.001f)
            return;

        // Stronger kinds preempt weaker in-flight flashes.
        if (_isFlashing && FlashPriority(kind) < FlashPriority(_activeFlashKind))
            return;

        if (_flashRoutine != null)
            StopCoroutine(_flashRoutine);

        _activeFlashKind = kind;
        _flashRoutine = StartCoroutine(HitFlashRoutine(kind, intensity));
    }

    private IEnumerator HitFlashRoutine(HitFlashKind kind, float intensity)
    {
        _isFlashing = true;
        Color flashColor = ResolveFlashColor(kind);
        // Reduced flash: blend toward normal / mute emissive (§38).
        flashColor = Color.Lerp(normalColor, flashColor, Mathf.Clamp01(intensity));
        float duration = ResolveFlashDuration(kind) * Mathf.Lerp(0.65f, 1f, intensity);
        bool emissive = (kind == HitFlashKind.GuardBreak || kind == HitFlashKind.CriticalHit) && intensity > 0.75f;

        SetColor(flashColor, emissive ? flashColor * 1.8f : flashColor);

        float remaining = Mathf.Max(0.01f, duration);
        while (remaining > 0f)
        {
            if (!IsGloballyPaused())
                remaining -= Time.unscaledDeltaTime;
            yield return null;
        }

        _isFlashing = false;
        _flashRoutine = null;

        if (_brain != null)
            ApplyStateColor(_brain.CurrentState);
        else
            SetColor(normalColor);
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
                float pulse = Mathf.PingPong(Time.unscaledTime * 8f, 1f);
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
        SetColor(color, color);
    }

    private void SetColor(Color color, Color emission)
    {
        if (targetRenderers == null)
            return;

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            Renderer r = targetRenderers[i];
            if (r == null)
                continue;

            r.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(BaseColorId, color);
            _propBlock.SetColor(LegacyColorId, color);
            _propBlock.SetColor(EmissionColorId, emission);
            r.SetPropertyBlock(_propBlock);
        }
    }

    private Color ResolveFlashColor(HitFlashKind kind)
    {
        VFXController vfx = VFXController.Instance;
        if (vfx != null)
            return vfx.GetHitFlashColor(kind);

        if (telegraphStyleConfig != null)
        {
            switch (kind)
            {
                case HitFlashKind.PoiseDamage:
                    return telegraphStyleConfig.GetHitFlashColorForPoiseDamage();
                case HitFlashKind.CriticalHit:
                    return telegraphStyleConfig.GetHitFlashColorForCritical();
                case HitFlashKind.GuardBreak:
                    return Color.Lerp(
                        telegraphStyleConfig.GetHitFlashColorForCritical(),
                        telegraphStyleConfig.GetHitFlashColorForPoiseDamage(),
                        0.35f);
                default:
                    return telegraphStyleConfig.GetHitFlashColorForHpDamage();
            }
        }

        switch (kind)
        {
            case HitFlashKind.PoiseDamage:
                return poiseFlashColor;
            case HitFlashKind.CriticalHit:
                return criticalFlashColor;
            case HitFlashKind.GuardBreak:
                return guardBreakFlashColor;
            default:
                return hpFlashColor;
        }
    }

    private float ResolveFlashDuration(HitFlashKind kind)
    {
        VFXController vfx = VFXController.Instance;
        if (vfx != null)
            return vfx.GetHitFlashDurationSeconds(kind);

        float hp = telegraphStyleConfig != null
            ? telegraphStyleConfig.HpHitFlashDurationSeconds
            : hpFlashDuration;

        switch (kind)
        {
            case HitFlashKind.GuardBreak:
                return hp * 2.0f;
            case HitFlashKind.CriticalHit:
                return hp * 1.35f;
            case HitFlashKind.PoiseDamage:
                return hp * 1.15f;
            default:
                return hp;
        }
    }

    private static int FlashPriority(HitFlashKind kind)
    {
        switch (kind)
        {
            case HitFlashKind.GuardBreak:
                return 3;
            case HitFlashKind.CriticalHit:
                return 2;
            case HitFlashKind.PoiseDamage:
                return 1;
            default:
                return 0;
        }
    }

    private void BindHealthEvents(bool bind)
    {
        if (_healthPoise != null)
        {
            if (bind)
            {
                _healthPoise.OnHealthChanged += HandleHealthChanged;
                _healthPoise.OnPoiseChanged += HandlePoiseChanged;
                _healthPoise.OnPoiseBroken += HandlePoiseBroken;
            }
            else
            {
                _healthPoise.OnHealthChanged -= HandleHealthChanged;
                _healthPoise.OnPoiseChanged -= HandlePoiseChanged;
                _healthPoise.OnPoiseBroken -= HandlePoiseBroken;
            }

            return;
        }

        if (_health == null)
            return;

        if (bind)
            _health.OnHealthChanged += HandleHealthChanged;
        else
            _health.OnHealthChanged -= HandleHealthChanged;
    }

    private void CacheVitalSnapshots()
    {
        if (_healthPoise != null)
        {
            _lastKnownHealth = _healthPoise.CurrentHealth;
            _lastKnownPoise = _healthPoise.CurrentPoise;
        }
        else if (_health != null)
        {
            _lastKnownHealth = _health.CurrentHealth;
            _lastKnownPoise = 0f;
        }
    }

    private void StopFlashImmediate(bool restoreStateColor)
    {
        if (_flashRoutine != null)
        {
            StopCoroutine(_flashRoutine);
            _flashRoutine = null;
        }

        _isFlashing = false;
        if (restoreStateColor)
        {
            if (_brain != null)
                ApplyStateColor(_brain.CurrentState);
            else
                SetColor(normalColor);
        }
    }

    private void PullColorsFromConfig()
    {
        if (telegraphStyleConfig == null && VFXController.Instance != null)
            telegraphStyleConfig = VFXController.Instance.TelegraphStyleConfig;

        if (telegraphStyleConfig == null)
            return;

        hpFlashColor = telegraphStyleConfig.GetHitFlashColorForHpDamage();
        poiseFlashColor = telegraphStyleConfig.GetHitFlashColorForPoiseDamage();
        criticalFlashColor = telegraphStyleConfig.GetHitFlashColorForCritical();
        hpFlashDuration = telegraphStyleConfig.HpHitFlashDurationSeconds;
        guardBreakFlashColor = Color.Lerp(criticalFlashColor, poiseFlashColor, 0.35f);
    }

    private static float ResolveAccessibilityFlashIntensity()
    {
        AccessibilitySettings settings = AccessibilitySettings.Instance;
        return settings != null ? settings.EffectiveHitFlashIntensity : 1f;
    }

    private static bool IsGloballyPaused()
    {
        return TimeScaleCoordinator.Instance != null && TimeScaleCoordinator.Instance.IsGloballyPaused;
    }
}
