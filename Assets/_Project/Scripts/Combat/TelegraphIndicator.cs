using System.Collections;
using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// High-contrast red/orange ground telegraph for greybox & boss attacks.
    /// Prefer assigning M_Red_Hazard; falls back to unlit emissive color.
    /// </summary>
    public class TelegraphIndicator : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Renderer fillRenderer;
        [SerializeField] private Color dangerColor = new Color(1f, 0.2f, 0.05f, 0.55f);
        [SerializeField] private Color warningColor = new Color(1f, 0.55f, 0.08f, 0.45f);
        [SerializeField] private float yOffset = 0.05f;

        private Coroutine _routine;
        private MaterialPropertyBlock _block;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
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
        }

        public void ShowCircle(Vector3 worldPos, float radius, float duration, bool expanding = false)
        {
            Show(TelegraphShapeType.Circle, worldPos, Vector3.forward, radius, 360f, duration, expanding);
        }

        public void ShowCone(Vector3 worldPos, Vector3 forward, float range, float angleDegrees, float duration)
        {
            Show(TelegraphShapeType.Cone, worldPos, forward, range, angleDegrees, duration, false);
        }

        public void ShowLine(Vector3 worldPos, Vector3 forward, float length, float width, float duration)
        {
            // width encoded in angleDegrees unused slot as width meters * 10 for scale helper
            Show(TelegraphShapeType.Line, worldPos, forward, length, width, duration, false);
        }

        public void ShowExpandingRing(Vector3 worldPos, float maxRadius, float duration)
        {
            Show(TelegraphShapeType.ExpandingRing, worldPos, Vector3.forward, maxRadius, 360f, duration, true);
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
            if (visualRoot == null)
                return;

            if (_routine != null)
                StopCoroutine(_routine);

            visualRoot.gameObject.SetActive(true);
            visualRoot.position = new Vector3(worldPos.x, worldPos.y + yOffset, worldPos.z);
            if (forward.sqrMagnitude > 0.0001f)
                visualRoot.rotation = Quaternion.LookRotation(new Vector3(forward.x, 0f, forward.z).normalized, Vector3.up);
            else
                visualRoot.rotation = Quaternion.identity;

            ApplyShapeScale(shape, size, angleOrWidth, 0.05f);
            ApplyColor(warningColor);
            _routine = StartCoroutine(PlayRoutine(shape, size, angleOrWidth, duration, expanding));
        }

        private IEnumerator PlayRoutine(TelegraphShapeType shape, float size, float angleOrWidth, float duration, bool expanding)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
                float scaleT = expanding ? Mathf.Max(0.05f, u) : Mathf.Lerp(0.15f, 1f, u);
                ApplyShapeScale(shape, size, angleOrWidth, scaleT);
                ApplyColor(Color.Lerp(warningColor, dangerColor, u));
                yield return null;
            }

            ApplyColor(new Color(1f, 1f, 1f, 0.85f));
            yield return new WaitForSeconds(0.05f);
            Hide();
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
        }
    }
}
