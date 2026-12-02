using System.Collections;
using TheLastSasak.Data;
using TheLastSasak.Presentation;
using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// High-contrast ground telegraph with Remake §8.4 / §33.1 classification runtime (T-72).
    /// Multi-channel readability: color + shape + audio (§2.5 — color never sole cue).
    /// </summary>
    public class TelegraphIndicator : MonoBehaviour
    {
        [Header("Visual Root")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform classificationOverlay;
        [SerializeField] private Renderer fillRenderer;
        [SerializeField] private Renderer overlayRenderer;
        [SerializeField] private float yOffset = 0.05f;

        [Header("Classification Materials (§8.4)")]
        [SerializeField] private Material parryableMaterial;
        [SerializeField] private Material cinematicMaterial;
        [SerializeField] private Material unparryableMaterial;
        [SerializeField] private Material unparryableHazardFallback;

        [Header("Style Config (T-24)")]
        [SerializeField] private TelegraphStyleConfigSO styleConfig;

        [Header("Colors (§33.1)")]
        [SerializeField] private Color parryableColor = TelegraphStyleConfigSO.RemakeParryableColor;   // #FF9900
        [SerializeField] private Color cinematicColor = TelegraphStyleConfigSO.RemakeCinematicBossColor; // #FFD700
        [SerializeField] private Color unparryableColor = TelegraphStyleConfigSO.RemakeUnparryableColor; // #FF2222
        [SerializeField] private Color warningColor = new Color(1f, 0.55f, 0.08f, 0.45f);
        [SerializeField] private Color dangerColor = new Color(1f, 0.2f, 0.05f, 0.55f);

        [Header("Audio Cue Slots (§8.4 / §2.5)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip parryableCue;
        [SerializeField] private AudioClip cinematicCue;
        [SerializeField] private AudioClip unparryableCue;

        private Coroutine _routine;
        private MaterialPropertyBlock _block;
        private TelegraphClass _activeClass = TelegraphClass.Parryable;
        private TelegraphShapeType _activeShape = TelegraphShapeType.Circle;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public TelegraphClass ActiveTelegraphClass => _activeClass;
        public TelegraphShapeType ActiveShapeType => _activeShape;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            if (visualRoot == null || visualRoot == transform)
            {
                GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = "ChargeTelegraph";
                Collider markerCollider = marker.GetComponent<Collider>();
                if (markerCollider != null)
                    Destroy(markerCollider);
                marker.transform.SetParent(transform, false);
                visualRoot = marker.transform;
                fillRenderer = marker.GetComponent<Renderer>();
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                    shader = Shader.Find("Unlit/Color");
                if (shader != null && fillRenderer != null)
                    fillRenderer.sharedMaterial = new Material(shader);
            }

            if (classificationOverlay == null)
            {
                GameObject overlay = GameObject.CreatePrimitive(PrimitiveType.Cube);
                overlay.name = "ClassificationOverlay";
                Collider col = overlay.GetComponent<Collider>();
                if (col != null)
                    Destroy(col);
                overlay.transform.SetParent(transform, false);
                classificationOverlay = overlay.transform;
                overlayRenderer = overlay.GetComponent<Renderer>();
                if (fillRenderer != null && overlayRenderer != null)
                    overlayRenderer.sharedMaterial = fillRenderer.sharedMaterial;
                classificationOverlay.gameObject.SetActive(false);
            }

            Hide();
        }

        public void Hide()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            if (visualRoot != null)
                visualRoot.gameObject.SetActive(false);
            if (classificationOverlay != null)
                classificationOverlay.gameObject.SetActive(false);
        }

        /// <summary>
        /// §19.1 interrupt cleanup — stop telegraph coroutine and hide immediately.
        /// Safe to call during Telegraph / Windup / ActiveHitbox abort and pool return (§45.7).
        /// </summary>
        public void CancelImmediate()
        {
            Hide();
            if (visualRoot != null)
                visualRoot.localScale = Vector3.one;
            if (classificationOverlay != null)
                classificationOverlay.localScale = Vector3.one;
        }

        /// <summary>§19.1 / §45.7 alias for interrupt and pool-safety callers.</summary>
        public void ForceHideForInterrupt() => CancelImmediate();

        void OnDisable()
        {
            CancelImmediate();
        }

        public void ShowCircle(Vector3 worldPos, float radius, float duration, bool expanding = false)
        {
            Show(TelegraphShapeType.Circle, worldPos, Vector3.forward, radius, 360f, duration, expanding, TelegraphClass.Unparryable);
        }

        public void ShowCone(Vector3 worldPos, Vector3 forward, float range, float angleDegrees, float duration)
        {
            Show(TelegraphShapeType.Cone, worldPos, forward, range, angleDegrees, duration, false, TelegraphClass.Parryable);
        }

        public void ShowLine(Vector3 worldPos, Vector3 forward, float length, float width, float duration)
        {
            Show(TelegraphShapeType.Line, worldPos, forward, length, width, duration, false, TelegraphClass.Parryable);
        }

        public void ShowExpandingRing(Vector3 worldPos, float maxRadius, float duration)
        {
            Show(TelegraphShapeType.ExpandingRing, worldPos, Vector3.forward, maxRadius, 360f, duration, true, TelegraphClass.CinematicBossOpportunity);
        }

        public void ShowClassified(
            TelegraphClass telegraphClass,
            Vector3 worldPos,
            Vector3 forward,
            float size,
            float angleOrWidth,
            float duration)
        {
            TelegraphShapeType shape = ResolveShape(telegraphClass);
            ShowClassified(telegraphClass, shape, worldPos, forward, size, angleOrWidth, duration);
        }

        /// <summary>T-77 boss patterns — classify with an explicit geometric shape (§21.3–21.5).</summary>
        public void ShowClassified(
            TelegraphClass telegraphClass,
            TelegraphShapeType shape,
            Vector3 worldPos,
            Vector3 forward,
            float size,
            float angleOrWidth,
            float duration)
        {
            bool expanding = telegraphClass == TelegraphClass.CinematicBossOpportunity
                             || shape == TelegraphShapeType.ExpandingRing;
            Show(shape, worldPos, forward, size, angleOrWidth, duration, expanding, telegraphClass);
        }

        public void Show(
            TelegraphShapeType shape,
            Vector3 worldPos,
            Vector3 forward,
            float size,
            float angleOrWidth,
            float duration,
            bool expanding)
        {
            TelegraphClass inferred = shape == TelegraphShapeType.ExpandingRing
                ? TelegraphClass.CinematicBossOpportunity
                : TelegraphClass.Parryable;
            Show(shape, worldPos, forward, size, angleOrWidth, duration, expanding, inferred);
        }

        public void Show(
            TelegraphShapeType shape,
            Vector3 worldPos,
            Vector3 forward,
            float size,
            float angleOrWidth,
            float duration,
            bool expanding,
            TelegraphClass telegraphClass)
        {
            if (visualRoot == null)
                return;

            if (_routine != null)
                StopCoroutine(_routine);

            _activeClass = telegraphClass;
            _activeShape = shape;

            visualRoot.gameObject.SetActive(true);
            visualRoot.position = new Vector3(worldPos.x, worldPos.y + yOffset, worldPos.z);
            if (forward.sqrMagnitude > 0.0001f)
                visualRoot.rotation = Quaternion.LookRotation(new Vector3(forward.x, 0f, forward.z).normalized, Vector3.up);
            else
                visualRoot.rotation = Quaternion.identity;

            ApplyClassificationMaterial(telegraphClass);
            ApplyShapeScale(shape, size, angleOrWidth, telegraphClass == TelegraphClass.Unparryable ? 1f : 0.05f);
            ApplyClassificationOverlay(telegraphClass, shape, size);
            ApplyColor(ResolveStartColor(telegraphClass));
            PlayClassificationAudio(telegraphClass);

            _routine = StartCoroutine(PlayRoutine(shape, size, angleOrWidth, duration, expanding, telegraphClass));
        }

        private IEnumerator PlayRoutine(
            TelegraphShapeType shape,
            float size,
            float angleOrWidth,
            float duration,
            bool expanding,
            TelegraphClass telegraphClass)
        {
            float t = 0f;
            Color start = ResolveStartColor(telegraphClass);
            Color end = ResolveEndColor(telegraphClass);

            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));

                // Unparryable fully visible before impact (§8.4 / §33.1).
                float scaleT;
                if (telegraphClass == TelegraphClass.Unparryable)
                    scaleT = 1f;
                else if (expanding || telegraphClass == TelegraphClass.CinematicBossOpportunity)
                    scaleT = Mathf.Max(0.05f, u);
                else
                    scaleT = Mathf.Lerp(0.15f, 1f, u);

                ApplyShapeScale(shape, size, angleOrWidth, scaleT);
                ApplyColor(Color.Lerp(start, end, u));

                if (telegraphClass == TelegraphClass.CinematicBossOpportunity && classificationOverlay != null)
                {
                    float pulse = 1f + Mathf.Sin(u * Mathf.PI * 4f) * 0.08f;
                    classificationOverlay.localScale = visualRoot.localScale * pulse;
                }

                yield return null;
            }

            ApplyColor(new Color(1f, 1f, 1f, 0.85f));
            yield return new WaitForSeconds(0.05f);
            Hide();
        }

        private TelegraphShapeType ResolveShape(TelegraphClass telegraphClass)
        {
            if (styleConfig != null)
                return styleConfig.GetShape(telegraphClass);

            switch (telegraphClass)
            {
                case TelegraphClass.CinematicBossOpportunity:
                    return TelegraphShapeType.ExpandingRing;
                case TelegraphClass.Unparryable:
                    return TelegraphShapeType.Circle;
                case TelegraphClass.Parryable:
                default:
                    return TelegraphShapeType.Cone;
            }
        }

        private Color ResolveStartColor(TelegraphClass telegraphClass)
        {
            if (styleConfig != null)
            {
                Color c = styleConfig.GetPrimaryColor(telegraphClass);
                c.a = 0.45f;
                return c;
            }

            switch (telegraphClass)
            {
                case TelegraphClass.CinematicBossOpportunity:
                    return WithAlpha(cinematicColor, 0.45f);
                case TelegraphClass.Unparryable:
                    return WithAlpha(unparryableColor, 0.50f);
                default:
                    return WithAlpha(parryableColor, 0.40f);
            }
        }

        private Color ResolveEndColor(TelegraphClass telegraphClass)
        {
            Color c = ResolveStartColor(telegraphClass);
            c.a = Mathf.Min(0.75f, c.a + 0.25f);
            if (telegraphClass == TelegraphClass.Unparryable)
                return WithAlpha(unparryableColor, 0.65f);
            if (telegraphClass == TelegraphClass.CinematicBossOpportunity)
                return WithAlpha(cinematicColor, 0.70f);
            return Color.Lerp(c, dangerColor, 0.35f);
        }

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        private void ApplyClassificationOverlay(TelegraphClass telegraphClass, TelegraphShapeType shape, float size)
        {
            if (classificationOverlay == null)
                return;

            bool show = telegraphClass == TelegraphClass.Parryable
                        || telegraphClass == TelegraphClass.CinematicBossOpportunity;
            classificationOverlay.gameObject.SetActive(show);
            if (!show)
                return;

            classificationOverlay.position = visualRoot.position + Vector3.up * 0.02f;
            classificationOverlay.rotation = visualRoot.rotation;

            if (telegraphClass == TelegraphClass.Parryable)
            {
                // Four-point star (diamond) overlay.
                classificationOverlay.rotation = visualRoot.rotation * Quaternion.Euler(0f, 45f, 0f);
                float star = Mathf.Max(0.4f, size * 0.35f);
                classificationOverlay.localScale = new Vector3(star, 0.04f, star);
            }
            else
            {
                float ring = Mathf.Max(0.5f, size * 0.7f);
                classificationOverlay.localScale = new Vector3(ring * 2f, 0.04f, ring * 2f);
            }
        }

        private void ApplyClassificationMaterial(TelegraphClass telegraphClass)
        {
            Material mat = null;
            switch (telegraphClass)
            {
                case TelegraphClass.CinematicBossOpportunity:
                    mat = cinematicMaterial != null ? cinematicMaterial : parryableMaterial;
                    break;
                case TelegraphClass.Unparryable:
                    mat = unparryableMaterial != null
                        ? unparryableMaterial
                        : (unparryableHazardFallback != null ? unparryableHazardFallback : parryableMaterial);
                    break;
                default:
                    mat = parryableMaterial;
                    break;
            }

            if (mat == null)
                return;

            if (fillRenderer != null)
                fillRenderer.sharedMaterial = mat;
            if (overlayRenderer != null)
                overlayRenderer.sharedMaterial = mat;
        }

        private void PlayClassificationAudio(TelegraphClass telegraphClass)
        {
            AudioClip clip;
            switch (telegraphClass)
            {
                case TelegraphClass.CinematicBossOpportunity:
                    clip = cinematicCue;
                    break;
                case TelegraphClass.Unparryable:
                    clip = unparryableCue;
                    break;
                default:
                    clip = parryableCue;
                    break;
            }

            if (clip == null)
                return;

            // §35 / T-102 — concurrency + telegraph priority owned by AudioDirector when present.
            if (TheLastSasak.Presentation.AudioDirector.Instance != null)
            {
                TheLastSasak.Presentation.AudioDirector.Instance.PlayTelegraph(
                    telegraphClass, clip, transform.position);
                return;
            }

            if (audioSource == null)
                return;

            audioSource.PlayOneShot(clip, telegraphClass == TelegraphClass.CinematicBossOpportunity ? 1f : 0.85f);
        }

        private void ApplyShapeScale(TelegraphShapeType shape, float size, float angleOrWidth, float progress)
        {
            float p = Mathf.Clamp01(progress);
            switch (shape)
            {
                case TelegraphShapeType.Cone:
                {
                    float angle = Mathf.Clamp(angleOrWidth, 10f, 180f);
                    float width = Mathf.Tan(angle * 0.5f * Mathf.Deg2Rad) * size * 2f;
                    visualRoot.localScale = new Vector3(Mathf.Max(0.4f, width) * p, 0.05f, size * p);
                    break;
                }
                case TelegraphShapeType.Line:
                {
                    float width = Mathf.Max(0.3f, angleOrWidth);
                    visualRoot.localScale = new Vector3(width * p, 0.05f, size * p);
                    break;
                }
                case TelegraphShapeType.ExpandingRing:
                case TelegraphShapeType.Arc:
                default:
                    visualRoot.localScale = new Vector3(size * 2f * p, 0.05f, size * 2f * p);
                    break;
            }
        }

        private void ApplyColor(Color color)
        {
            if (fillRenderer == null)
                return;

            fillRenderer.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _block.SetColor(ColorId, color);
            fillRenderer.SetPropertyBlock(_block);

            if (overlayRenderer != null && classificationOverlay != null &&
                classificationOverlay.gameObject.activeSelf)
            {
                Color overlay = color;
                overlay.a = Mathf.Min(0.9f, color.a + 0.2f);
                overlayRenderer.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, overlay);
                _block.SetColor(ColorId, overlay);
                overlayRenderer.SetPropertyBlock(_block);
            }
        }
    }
}
