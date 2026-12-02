using TheLastSasak.Combat;
using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Presentation
{
    /// <summary>
    /// Event-based camera trauma owner (Re-make §31.5 / §41.6 / T-81).
    /// Trauma range 0–1, decay 0.15s, multi-target log bonus capped +0.08.
    /// <see cref="IsometricCameraShake"/> is a consumer/adapter — this controller owns trauma math.
    /// Never writes <see cref="Time.timeScale"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]
    public sealed class CameraFeedbackController : MonoBehaviour
    {
        public static CameraFeedbackController Instance { get; private set; }

        public enum TraumaEventKind
        {
            LightAttack = 0,
            HeavyFinisher = 1,
            StandardPerfectParry = 2,
            CinematicBossParry = 3,
            GuardBreak = 4,
            Raw = 5
        }

        [Header("Config (§31.5 / T-24)")]
        [SerializeField] CameraTraumaConfigSO traumaConfig;

        [Header("Consumers")]
        [SerializeField] IsometricCameraShake shakeConsumer;
        [SerializeField] CameraManager cameraManager;

        [Header("Shake Mapping")]
        [SerializeField] float maxShakeAmplitude = 0.35f;
        [SerializeField] float shakeFrequency = 28f;
        [SerializeField] bool ownCameraEventSubscription = true;

        [Header("Accessibility (T-113)")]
        [SerializeField, Range(0f, 1f)] float shakeIntensityMultiplier = 1f;

        float _trauma;
        Vector3 _directionalKick;
        Vector3 _directionalKickVelocity;
        Transform _shakeTarget;
        Vector3 _shakeOriginLocal;
        bool _originCached;

        public float CurrentTrauma => _trauma;
        public CameraTraumaConfigSO TraumaConfig => traumaConfig;
        public float ShakeIntensityMultiplier => Mathf.Clamp01(shakeIntensityMultiplier);

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            ResolveWiring();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void OnEnable()
        {
            if (ownCameraEventSubscription)
                CameraEventManager.OnCameraShake += HandleLegacyShakeEvent;
            CameraEventManager.OnTraumaEvent += HandleTraumaEvent;
        }

        void OnDisable()
        {
            if (ownCameraEventSubscription)
                CameraEventManager.OnCameraShake -= HandleLegacyShakeEvent;
            CameraEventManager.OnTraumaEvent -= HandleTraumaEvent;
            RestoreShakeTarget();
        }

        void LateUpdate()
        {
            TickTraumaDecay();
            TickDirectionalKick();
            ApplyTraumaPresentation();
        }

        public void SetTraumaConfig(CameraTraumaConfigSO config) => traumaConfig = config;

        public void SetShakeIntensityMultiplier(float multiplier) =>
            shakeIntensityMultiplier = Mathf.Clamp01(multiplier);

        /// <summary>Adds a typed combat trauma event once (§31.5).</summary>
        public void AddEventTrauma(TraumaEventKind kind, int hitCount = 1, Vector3 directionalKickWorld = default)
        {
            float amount = ResolveEventAmount(kind);
            AddTrauma(amount, hitCount);

            if (kind == TraumaEventKind.HeavyFinisher)
            {
                float kick = traumaConfig != null
                    ? traumaConfig.HeavyFinisherDirectionalKickUnits
                    : CameraTraumaConfigSO.RemakeHeavyFinisherDirectionalKickUnits;
                ApplyDirectionalKick(directionalKickWorld, kick);
            }
        }

        /// <summary>
        /// §31.5 cinematic zoom-in (12%). Prefer calling from <see cref="CinematicActionController"/>
        /// so zoom is not double-applied with T-57.
        /// </summary>
        public void PlayCinematicBossParryZoom()
        {
            float zoom = traumaConfig != null
                ? traumaConfig.CinematicBossParryZoomInPercent
                : CameraTraumaConfigSO.RemakeCinematicBossParryZoomInPercent;
            if (cameraManager == null)
            {
                cameraManager = CameraManager.Instance != null
                    ? CameraManager.Instance
                    : FindFirstObjectByType<CameraManager>();
            }

            cameraManager?.PlayCinematicZoom(zoom);
        }

        /// <summary>Maps <see cref="AttackCategory"/> onto the §31.5 table.</summary>
        public void AddAttackCategoryTrauma(AttackCategory category, int hitCount = 1, Vector3 directionalKickWorld = default)
        {
            switch (category)
            {
                case AttackCategory.Heavy:
                    AddEventTrauma(TraumaEventKind.HeavyFinisher, hitCount, directionalKickWorld);
                    break;
                case AttackCategory.CinematicCounter:
                    AddEventTrauma(TraumaEventKind.CinematicBossParry, hitCount, directionalKickWorld);
                    break;
                case AttackCategory.ParryCounter:
                case AttackCategory.DodgeCounter:
                    AddEventTrauma(TraumaEventKind.StandardPerfectParry, hitCount, directionalKickWorld);
                    break;
                case AttackCategory.Light:
                default:
                    AddEventTrauma(TraumaEventKind.LightAttack, hitCount, directionalKickWorld);
                    break;
            }
        }

        /// <summary>Adds raw trauma once, then clamps to [0,1] with multi-target bonus.</summary>
        public void AddTrauma(float eventTrauma, int hitCount = 1)
        {
            if (eventTrauma <= 0f && hitCount <= 1)
                return;

            if (traumaConfig != null)
            {
                _trauma = traumaConfig.ApplyEventTrauma(_trauma, eventTrauma, hitCount);
            }
            else
            {
                float bonus = ComputeFallbackMultiTargetBonus(hitCount);
                _trauma = Mathf.Clamp01(_trauma + Mathf.Max(0f, eventTrauma) + bonus);
            }
        }

        public void AddGuardBreakTrauma(int hitCount = 1) =>
            AddEventTrauma(TraumaEventKind.GuardBreak, hitCount);

        public void ResetTrauma()
        {
            _trauma = 0f;
            _directionalKick = Vector3.zero;
            _directionalKickVelocity = Vector3.zero;
            RestoreShakeTarget();
        }

        void HandleTraumaEvent(CameraEventManager.TraumaEventPayload payload)
        {
            AddEventTrauma(payload.Kind, payload.HitCount, payload.DirectionalKickWorld);
        }

        void HandleLegacyShakeEvent(float force)
        {
            // Legacy callers pass loosely-scaled forces; map into [0,1] trauma without unbounded growth.
            float mapped = Mathf.Clamp01(force);
            if (force > 1f)
                mapped = Mathf.Clamp01(force * 0.35f);
            AddTrauma(mapped, hitCount: 1);
        }

        void TickTraumaDecay()
        {
            if (_trauma <= 0f)
            {
                _trauma = 0f;
                return;
            }

            float decayDuration = traumaConfig != null
                ? Mathf.Max(0.01f, traumaConfig.DecayDurationSeconds)
                : CameraTraumaConfigSO.RemakeDecayDurationSeconds;

            // Linear decay to 0 across the baseline window (restart-friendly on new events).
            float decayPerSecond = 1f / decayDuration;
            _trauma = Mathf.Max(0f, _trauma - decayPerSecond * Time.unscaledDeltaTime);
        }

        void TickDirectionalKick()
        {
            _directionalKick = Vector3.SmoothDamp(
                _directionalKick,
                Vector3.zero,
                ref _directionalKickVelocity,
                0.08f,
                Mathf.Infinity,
                Time.unscaledDeltaTime);
        }

        void ApplyTraumaPresentation()
        {
            ResolveWiring();
            if (_shakeTarget == null)
                return;

            if (!_originCached)
            {
                _shakeOriginLocal = _shakeTarget.localPosition;
                _originCached = true;
            }

            float trauma = Mathf.Clamp01(_trauma) * ShakeIntensityMultiplier;
            float amplitude = trauma * maxShakeAmplitude;
            float t = Time.unscaledTime;
            Vector3 shake = new Vector3(
                Mathf.Sin(t * shakeFrequency) * amplitude,
                Mathf.Cos(t * shakeFrequency * 0.85f) * amplitude * 0.55f,
                0f);

            Vector3 localKick = _shakeTarget.parent != null
                ? _shakeTarget.parent.InverseTransformDirection(_directionalKick)
                : _directionalKick;

            _shakeTarget.localPosition = _shakeOriginLocal + shake + localKick;

            // Keep adapter API warm for systems that still call Play* directly.
            shakeConsumer?.NotifyTraumaDriven(trauma);
        }

        void ApplyDirectionalKick(Vector3 worldDirection, float distance)
        {
            Vector3 dir = worldDirection;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f)
            {
                Camera cam = cameraManager != null ? cameraManager.GameplayCamera : Camera.main;
                dir = cam != null ? cam.transform.forward : Vector3.forward;
                dir.y = 0f;
            }

            if (dir.sqrMagnitude < 0.0001f)
                return;

            _directionalKick = dir.normalized * Mathf.Max(0f, distance);
        }

        float ResolveEventAmount(TraumaEventKind kind)
        {
            if (traumaConfig != null)
            {
                switch (kind)
                {
                    case TraumaEventKind.HeavyFinisher:
                        return traumaConfig.HeavyFinisherTrauma;
                    case TraumaEventKind.StandardPerfectParry:
                        return traumaConfig.StandardPerfectParryTrauma;
                    case TraumaEventKind.CinematicBossParry:
                        return traumaConfig.CinematicBossParryTrauma;
                    case TraumaEventKind.GuardBreak:
                        return traumaConfig.GuardBreakTrauma;
                    case TraumaEventKind.LightAttack:
                    default:
                        return traumaConfig.LightAttackTrauma;
                }
            }

            switch (kind)
            {
                case TraumaEventKind.HeavyFinisher:
                    return CameraTraumaConfigSO.RemakeHeavyFinisherTrauma;
                case TraumaEventKind.StandardPerfectParry:
                    return CameraTraumaConfigSO.RemakeStandardPerfectParryTrauma;
                case TraumaEventKind.CinematicBossParry:
                    return CameraTraumaConfigSO.RemakeCinematicBossParryTrauma;
                case TraumaEventKind.GuardBreak:
                    return CameraTraumaConfigSO.RemakeGuardBreakTrauma;
                case TraumaEventKind.LightAttack:
                default:
                    return CameraTraumaConfigSO.RemakeLightAttackTrauma;
            }
        }

        static float ComputeFallbackMultiTargetBonus(int hitCount)
        {
            if (hitCount <= 1)
                return 0f;
            float t = Mathf.Log(hitCount, 2f) / Mathf.Log(8f, 2f);
            return Mathf.Clamp01(t) * CameraTraumaConfigSO.RemakeMultiTargetBonusCap;
        }

        void ResolveWiring()
        {
            if (shakeConsumer == null)
            {
                shakeConsumer = IsometricCameraShake.Instance != null
                    ? IsometricCameraShake.Instance
                    : FindFirstObjectByType<IsometricCameraShake>();
            }

            if (cameraManager == null)
            {
                cameraManager = CameraManager.Instance != null
                    ? CameraManager.Instance
                    : FindFirstObjectByType<CameraManager>();
            }

            if (_shakeTarget == null)
            {
                if (shakeConsumer != null)
                    _shakeTarget = shakeConsumer.ShakeTarget;
                if (_shakeTarget == null && cameraManager != null && cameraManager.GameplayCamera != null)
                    _shakeTarget = cameraManager.GameplayCamera.transform;
                if (_shakeTarget == null && Camera.main != null)
                    _shakeTarget = Camera.main.transform;
                _originCached = false;
            }
        }

        void RestoreShakeTarget()
        {
            if (_shakeTarget != null && _originCached)
                _shakeTarget.localPosition = _shakeOriginLocal;
            _originCached = false;
        }
    }
}
