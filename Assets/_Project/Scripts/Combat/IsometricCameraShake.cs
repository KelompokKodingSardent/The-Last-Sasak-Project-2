using System.Collections;
using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Isometric camera shake via Cinemachine impulse event or local offset fallback.
    /// Heavy hits / slams / explosions should call PlayHeavy / PlayExplosion.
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
            _originLocal = shakeTarget.localPosition;
        }

        private void OnEnable()
        {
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
            Play(force * 0.12f, Mathf.Lerp(0.12f, 0.28f, Mathf.Clamp01(force)));
        }

        public static void PlayLight() => Instance?.Play(0.06f, 0.1f);
        public static void PlayHeavy() => Instance?.Play(0.22f, 0.22f);
        public static void PlayExplosion() => Instance?.Play(0.35f, 0.3f);
        public static void PlaySlam() => Instance?.Play(0.28f, 0.25f);

        public void Play(float amplitude = -1f, float duration = -1f)
        {
            float amp = amplitude > 0f ? amplitude : defaultAmplitude;
            float dur = duration > 0f ? duration : defaultDuration;

            if (_routine != null)
                StopCoroutine(_routine);
            _routine = StartCoroutine(OffsetShake(amp, dur));
        }

        private IEnumerator OffsetShake(float amplitude, float duration)
        {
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
    }
}
