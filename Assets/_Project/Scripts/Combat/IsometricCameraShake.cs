using System.Collections;
using TheLastSasak.Presentation;
using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Isometric camera shake consumer/adapter (T-81).
    /// When <see cref="CameraFeedbackController"/> is present it owns trauma math and transform
    /// writes; this component exposes <see cref="ShakeTarget"/> and keeps Play* helpers as
    /// adapters that forward into trauma events.
    /// </summary>
    public class IsometricCameraShake : MonoBehaviour
    {
        public static IsometricCameraShake Instance { get; private set; }

        [SerializeField] private Transform shakeTarget;
        [SerializeField] private float defaultAmplitude = 0.15f;
        [SerializeField] private float defaultDuration = 0.18f;
        [SerializeField] private float frequency = 28f;

        private Vector3 _originLocal;
        private Coroutine _routine;
        private bool _originCached;
        private bool _traumaDriven;

        public Transform ShakeTarget
        {
            get
            {
                if (shakeTarget == null)
                    shakeTarget = transform;
                return shakeTarget;
            }
        }

        public bool IsTraumaDriven => _traumaDriven;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            if (shakeTarget == null)
                shakeTarget = transform;
            CacheOrigin();
        }

        private void OnEnable()
        {
            // Always subscribe; no-ops when CameraFeedbackController owns trauma presentation.
            CameraEventManager.OnCameraShake += HandleCameraEvent;
        }

        private void OnDisable()
        {
            CameraEventManager.OnCameraShake -= HandleCameraEvent;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void HandleCameraEvent(float force)
        {
            if (CameraFeedbackController.Instance != null)
                return;

            Play(force * 0.12f, Mathf.Lerp(0.12f, 0.28f, Mathf.Clamp01(force)));
        }

        public static void PlayLight() => Instance?.Play(0.06f, 0.1f);
        public static void PlayHeavy() => Instance?.Play(0.22f, 0.22f);
        public static void PlayExplosion() => Instance?.Play(0.35f, 0.3f);
        public static void PlaySlam() => Instance?.Play(0.28f, 0.25f);

        /// <summary>Localized cinematic boss parry kick (T-57 / §9.1) — already unscaled.</summary>
        public static void PlayCinematicParryStatic() => Instance?.PlayCinematicParry();

        public void PlayCinematicParry()
        {
            if (CameraFeedbackController.Instance != null)
            {
                CameraFeedbackController.Instance.AddEventTrauma(
                    CameraFeedbackController.TraumaEventKind.CinematicBossParry);
                return;
            }

            Play(0.18f, 0.18f);
        }

        /// <summary>Called by <see cref="CameraFeedbackController"/> while it owns the transform.</summary>
        public void NotifyTraumaDriven(float trauma01)
        {
            _traumaDriven = trauma01 > 0.0001f;
            if (_routine != null && _traumaDriven)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
        }

        public void Play(float amplitude = -1f, float duration = -1f)
        {
            float amp = amplitude > 0f ? amplitude : defaultAmplitude;
            float dur = duration > 0f ? duration : defaultDuration;

            if (CameraFeedbackController.Instance != null)
            {
                // Adapter: convert one-shot play requests into bounded trauma adds.
                float trauma = Mathf.Clamp01(amp / Mathf.Max(0.01f, 0.35f));
                CameraFeedbackController.Instance.AddTrauma(trauma, hitCount: 1);
                return;
            }

            if (_routine != null)
                StopCoroutine(_routine);
            _routine = StartCoroutine(OffsetShake(amp, dur));
        }

        private IEnumerator OffsetShake(float amplitude, float duration)
        {
            CacheOrigin();
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float falloff = 1f - Mathf.Clamp01(t / duration);
                float ox = Mathf.Sin(t * frequency) * amplitude * falloff;
                float oy = Mathf.Cos(t * frequency * 0.85f) * amplitude * 0.55f * falloff;
                shakeTarget.localPosition = _originLocal + new Vector3(ox, oy, 0f);
                yield return null;
            }

            shakeTarget.localPosition = _originLocal;
            _routine = null;
        }

        void CacheOrigin()
        {
            if (shakeTarget == null)
                shakeTarget = transform;
            if (!_originCached)
            {
                _originLocal = shakeTarget.localPosition;
                _originCached = true;
            }
        }
    }
}
