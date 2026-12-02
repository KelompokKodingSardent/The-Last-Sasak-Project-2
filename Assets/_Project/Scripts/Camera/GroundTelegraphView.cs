using TheLastSasak.Data;
using TheLastSasak.Presentation;
using UnityEngine;

/// <summary>
/// Enemy ground telegraph view with Remake §8.4 / §33.1 classification runtime (T-72).
/// Multi-channel cues: color + shape + audio (color is never the sole indicator — §2.5).
/// </summary>
public class GroundTelegraphView : MonoBehaviour
{
    public static readonly Color RemakeParryableColor = TelegraphStyleConfigSO.RemakeParryableColor;       // #FF9900
    public static readonly Color RemakeCinematicColor = TelegraphStyleConfigSO.RemakeCinematicBossColor; // #FFD700
    public static readonly Color RemakeUnparryableColor = TelegraphStyleConfigSO.RemakeUnparryableColor; // #FF2222

    [Header("Referensi Child di Scene/Prefab (Wajib Di-assign)")]
    [SerializeField] private GameObject visualRoot;
    [SerializeField] private Transform outerBoundTransform;
    [SerializeField] private Transform fillProgressTransform;
    [SerializeField] private Transform classificationOverlayTransform;
    [SerializeField] private Renderer fillRenderer;
    [SerializeField] private Renderer overlayRenderer;

    [Header("Classification Materials (§8.4 / T-72)")]
    [SerializeField] private Material parryableMaterial;
    [SerializeField] private Material cinematicMaterial;
    [SerializeField] private Material unparryableMaterial;
    [Tooltip("Fallback Unparryable / hazard mat — typically M_Red_Hazard.")]
    [SerializeField] private Material unparryableHazardFallback;

    [Header("Style Config (T-24)")]
    [SerializeField] private TelegraphStyleConfigSO styleConfig;

    [Header("Warna Keterbacaan Isometrik (fallbacks)")]
    [SerializeField] private Color parryableColor = RemakeParryableColor;
    [SerializeField] private Color cinematicColor = RemakeCinematicColor;
    [SerializeField] private Color unparryableColor = RemakeUnparryableColor;
    [SerializeField] private Color supportColor = new Color(0.25f, 0.85f, 1f, 0.35f);
    [SerializeField] private Color flashReadyColor = new Color(1f, 1f, 1f, 0.75f);

    [Header("Audio Cue Slots (§8.4 / §2.5)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip parryableCue;
    [SerializeField] private AudioClip cinematicCue;
    [SerializeField] private AudioClip unparryableCue;

    [Header("Debug")]
    [SerializeField] private TelegraphClass activeClassDebug = TelegraphClass.Parryable;

    private MaterialPropertyBlock _propBlock;
    private TelegraphClass _activeClass = TelegraphClass.Parryable;
    private TelegraphShapeType _activeShapeType = TelegraphShapeType.Cone;
    private float _resonancePulse;

    private static readonly int ColorPropId = Shader.PropertyToID("_BaseColor");
    private static readonly int LegacyColorPropId = Shader.PropertyToID("_Color");

    public TelegraphClass ActiveTelegraphClass => _activeClass;
    public TelegraphShapeType ActiveShapeType => _activeShapeType;

    private void Awake()
    {
        _propBlock = new MaterialPropertyBlock();
        EnsureRuntimeVisual();
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        Hide();
    }

    private void Update()
    {
        if (visualRoot == null || !visualRoot.activeSelf)
            return;

        // Cinematic resonance ring pulse — shape channel distinct from color (§8.4 / §33.1).
        if (_activeClass == TelegraphClass.CinematicBossOpportunity && classificationOverlayTransform != null)
        {
            _resonancePulse += Time.deltaTime * 3.2f;
            float pulse = 1f + Mathf.Sin(_resonancePulse) * 0.08f;
            Vector3 baseScale = outerBoundTransform != null ? outerBoundTransform.localScale : Vector3.one;
            classificationOverlayTransform.localScale = new Vector3(baseScale.x * pulse, baseScale.y, baseScale.z * pulse);
        }
    }

    public void EnsureRuntimeVisual()
    {
        if (visualRoot != null && outerBoundTransform != null && fillProgressTransform != null && fillRenderer != null)
            return;

        visualRoot = new GameObject("TelegraphVisual");
        visualRoot.transform.SetParent(transform, false);

        GameObject outer = GameObject.CreatePrimitive(PrimitiveType.Quad);
        outer.name = "Outer";
        Object.Destroy(outer.GetComponent<Collider>());
        outer.transform.SetParent(visualRoot.transform, false);
        outer.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        outerBoundTransform = outer.transform;

        GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Quad);
        fill.name = "Fill";
        Object.Destroy(fill.GetComponent<Collider>());
        fill.transform.SetParent(visualRoot.transform, false);
        fill.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        fillProgressTransform = fill.transform;
        fillRenderer = fill.GetComponent<Renderer>();

        GameObject overlay = GameObject.CreatePrimitive(PrimitiveType.Quad);
        overlay.name = "ClassificationOverlay";
        Object.Destroy(overlay.GetComponent<Collider>());
        overlay.transform.SetParent(visualRoot.transform, false);
        overlay.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        overlay.transform.localPosition = new Vector3(0f, 0.01f, 0f);
        classificationOverlayTransform = overlay.transform;
        overlayRenderer = overlay.GetComponent<Renderer>();

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        if (shader != null)
        {
            if (fillRenderer != null)
                fillRenderer.sharedMaterial = new Material(shader);
            if (overlayRenderer != null)
                overlayRenderer.sharedMaterial = new Material(shader);
        }
    }

    public void Show(AttackSwingStep step, bool canBeParried)
    {
        Show(step, canBeParried ? TelegraphClass.Parryable : TelegraphClass.Unparryable, null);
    }

    public void Show(AttackSwingStep step, bool canBeParried, Vector3? worldOverridePos)
    {
        Show(step, canBeParried ? TelegraphClass.Parryable : TelegraphClass.Unparryable, worldOverridePos);
    }

    public void Show(AttackSwingStep step, EnemyAttackPatternSO pattern, Vector3? worldOverridePos = null)
    {
        TelegraphClass telegraphClass = ResolveTelegraphClass(pattern);
        Show(step, telegraphClass, worldOverridePos, pattern != null ? pattern.RemakeTelegraphShapeType : TelegraphShapeType.Cone);
    }

    public void Show(AttackSwingStep step, TelegraphClass telegraphClass, Vector3? worldOverridePos = null)
    {
        Show(step, telegraphClass, worldOverridePos, GetDefaultShapeForClass(telegraphClass));
    }

    public void Show(
        AttackSwingStep step,
        TelegraphClass telegraphClass,
        Vector3? worldOverridePos,
        TelegraphShapeType classificationShape)
    {
        if (visualRoot == null || step == null)
            return;

        EnsureRuntimeVisual();
        visualRoot.SetActive(true);
        _activeClass = telegraphClass;
        activeClassDebug = telegraphClass;
        _activeShapeType = classificationShape;
        _resonancePulse = 0f;

        if (step.telegraphShape == TelegraphShape.TargetedZone && worldOverridePos.HasValue)
        {
            Vector3 pos = worldOverridePos.Value;
            visualRoot.transform.position = new Vector3(pos.x, pos.y + 0.03f, pos.z);
            visualRoot.transform.rotation = Quaternion.identity;
        }
        else
        {
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.identity;
        }

        ApplyShapeScale(step);
        ApplyClassificationOverlay(classificationShape, step);
        ApplyClassificationMaterial(telegraphClass);

        if (outerBoundTransform != null && fillProgressTransform != null)
            fillProgressTransform.localPosition = outerBoundTransform.localPosition + new Vector3(0f, 0.005f, 0f);

        SetProgress(telegraphClass == TelegraphClass.Unparryable ? 1f : 0f);

        Color baseCol = ResolveColor(telegraphClass, step);
        ApplyColor(baseCol);
        PlayClassificationAudio(telegraphClass);
    }

    public static TelegraphClass ResolveTelegraphClass(EnemyAttackPatternSO pattern)
    {
        if (pattern == null)
            return TelegraphClass.Unparryable;

        if (pattern.RemakeTelegraphClass == TelegraphClass.CinematicBossOpportunity ||
            pattern.RemakeThreatClass == AttackThreatClass.CinematicBossAttack)
            return TelegraphClass.CinematicBossOpportunity;

        if (!pattern.canBeParried ||
            pattern.RemakeThreatClass == AttackThreatClass.UnparryableAttack ||
            pattern.RemakeThreatClass == AttackThreatClass.EnvironmentalHazard ||
            pattern.RemakeTelegraphClass == TelegraphClass.Unparryable)
            return TelegraphClass.Unparryable;

        return CombatTaxonomy.GetDefaultTelegraphClass(pattern.RemakeThreatClass);
    }

    public void UpdateWorldPosition(Vector3 worldPos)
    {
        if (visualRoot == null || !visualRoot.activeSelf) return;
        visualRoot.transform.position = new Vector3(worldPos.x, worldPos.y + 0.03f, worldPos.z);
    }

    public void SetProgress(float normalizedProgress)
    {
        if (fillProgressTransform == null) return;

        float t = Mathf.Clamp01(normalizedProgress);
        // Unparryable must be fully visible before impact (§8.4 / §33.1).
        if (_activeClass == TelegraphClass.Unparryable)
            t = 1f;

        Vector3 targetScale = outerBoundTransform != null ? outerBoundTransform.localScale : Vector3.one;

        fillProgressTransform.localScale = new Vector3(
            targetScale.x * Mathf.Max(0.05f, t),
            targetScale.y,
            targetScale.z * Mathf.Max(0.05f, t)
        );

        if (_activeClass == TelegraphClass.CinematicBossOpportunity && classificationOverlayTransform != null)
        {
            float ring = Mathf.Lerp(0.35f, 1.15f, t);
            Vector3 outer = outerBoundTransform != null ? outerBoundTransform.localScale : Vector3.one;
            classificationOverlayTransform.localScale = new Vector3(outer.x * ring, outer.y, outer.z * ring);
        }
    }

    public void TriggerStartupFlash()
    {
        ApplyColor(flashReadyColor);
    }

    public void Hide()
    {
        if (visualRoot != null)
        {
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.identity;
            visualRoot.SetActive(false);
        }

        if (classificationOverlayTransform != null)
            classificationOverlayTransform.gameObject.SetActive(false);
    }

    /// <summary>§21.3 Wanara Ground Slam — expanding ring telegraph at world origin.</summary>
    public void ShowExpandingRing(Vector3 worldOrigin, float maxRadius, float durationSeconds)
    {
        EnsureRuntimeVisual();
        if (visualRoot == null)
            return;

        _activeClass = TelegraphClass.Unparryable;
        activeClassDebug = TelegraphClass.Unparryable;
        _activeShapeType = TelegraphShapeType.ExpandingRing;
        visualRoot.SetActive(true);
        visualRoot.transform.position = new Vector3(worldOrigin.x, worldOrigin.y + 0.03f, worldOrigin.z);
        visualRoot.transform.rotation = Quaternion.identity;

        float diameter = Mathf.Max(0.5f, maxRadius * 2f);
        if (outerBoundTransform != null)
            outerBoundTransform.localScale = new Vector3(diameter, outerBoundTransform.localScale.y, diameter);
        if (fillProgressTransform != null)
            fillProgressTransform.localScale = new Vector3(0.05f, 1f, 0.05f);

        ApplyClassificationMaterial(TelegraphClass.Unparryable);
        ApplyColor(ResolveColor(TelegraphClass.Unparryable, null));
        PlayClassificationAudio(TelegraphClass.Unparryable);
        _ = durationSeconds;
    }

    /// <summary>§21.3 — keep visual ring radius synchronized with collision band outer radius.</summary>
    public void UpdateExpandingRingRadius(float currentOuterRadius)
    {
        if (visualRoot == null || !visualRoot.activeSelf)
            return;

        float diameter = Mathf.Max(0.5f, currentOuterRadius * 2f);
        if (outerBoundTransform != null)
            outerBoundTransform.localScale = new Vector3(diameter, outerBoundTransform.localScale.y, diameter);
        if (fillProgressTransform != null)
        {
            float fill = Mathf.Max(0.05f, diameter);
            fillProgressTransform.localScale = new Vector3(fill, fillProgressTransform.localScale.y, fill);
        }
    }

    private Color ResolveColor(TelegraphClass telegraphClass, AttackSwingStep step)
    {
        if (step != null && step.deliveryType == AttackDeliveryType.SupportEmpower)
            return supportColor;

        if (styleConfig != null)
        {
            Color c = styleConfig.GetPrimaryColor(telegraphClass);
            c.a = Mathf.Clamp01(c.a > 0.01f ? Mathf.Min(c.a, 0.55f) : 0.45f);
            return c;
        }

        switch (telegraphClass)
        {
            case TelegraphClass.CinematicBossOpportunity:
                return WithAlpha(cinematicColor, 0.50f);
            case TelegraphClass.Unparryable:
                return WithAlpha(unparryableColor, 0.55f);
            case TelegraphClass.Parryable:
            default:
                return WithAlpha(parryableColor, 0.45f);
        }
    }

    private static Color WithAlpha(Color c, float a)
    {
        c.a = a;
        return c;
    }

    private TelegraphShapeType GetDefaultShapeForClass(TelegraphClass telegraphClass)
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
                return TelegraphShapeType.Cone; // four-point star presentation overlay
        }
    }

    private void ApplyClassificationOverlay(TelegraphShapeType shapeType, AttackSwingStep step)
    {
        if (classificationOverlayTransform == null)
            return;

        bool showOverlay = _activeClass == TelegraphClass.Parryable
                           || _activeClass == TelegraphClass.CinematicBossOpportunity;
        classificationOverlayTransform.gameObject.SetActive(showOverlay);
        if (!showOverlay)
            return;

        float size = step != null ? Mathf.Max(0.6f, step.range) : 1.5f;

        switch (shapeType)
        {
            case TelegraphShapeType.ExpandingRing:
                classificationOverlayTransform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                classificationOverlayTransform.localScale = new Vector3(size * 0.7f, 1f, size * 0.7f);
                classificationOverlayTransform.localPosition = new Vector3(0f, 0.02f, 0f);
                break;

            case TelegraphShapeType.Cone:
            default:
                // Four-point star approximation: diamond rotated 45° (§8.4 / §33.1).
                classificationOverlayTransform.localRotation = Quaternion.Euler(90f, 45f, 0f);
                float star = Mathf.Max(0.55f, size * 0.35f);
                classificationOverlayTransform.localScale = new Vector3(star, 1f, star);
                classificationOverlayTransform.localPosition = new Vector3(0f, 0.02f, size * 0.35f);
                break;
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
            case TelegraphClass.Parryable:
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
        AudioClip clip = null;
        switch (telegraphClass)
        {
            case TelegraphClass.CinematicBossOpportunity:
                clip = cinematicCue;
                break;
            case TelegraphClass.Unparryable:
                clip = unparryableCue;
                break;
            case TelegraphClass.Parryable:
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

        // Fallback one-shot when AudioDirector is not wired yet.
        audioSource.PlayOneShot(clip, telegraphClass == TelegraphClass.CinematicBossOpportunity ? 1f : 0.85f);
    }

    private void ApplyShapeScale(AttackSwingStep step)
    {
        if (outerBoundTransform == null) return;

        switch (step.telegraphShape)
        {
            case TelegraphShape.TargetedZone:
            {
                float radius = step.deliveryType == AttackDeliveryType.SupportEmpower
                    ? step.empowerRadius
                    : step.zoneRadius;
                float diameter = radius * 2f;
                outerBoundTransform.localScale = new Vector3(diameter, 1f, diameter);
                outerBoundTransform.localPosition = Vector3.zero;
                break;
            }

            case TelegraphShape.Circle:
            {
                float diameter = step.range * 2f;
                outerBoundTransform.localScale = new Vector3(diameter, 1f, diameter);
                outerBoundTransform.localPosition = new Vector3(0f, 0.03f, 0f);
                break;
            }

            case TelegraphShape.Line:
            {
                outerBoundTransform.localScale = new Vector3(step.width, 1f, step.range);
                outerBoundTransform.localPosition = new Vector3(0f, 0.03f, step.range * 0.5f);
                break;
            }

            case TelegraphShape.Cone:
            default:
            {
                float arcWidth = 2f * step.range * Mathf.Sin(step.angle * 0.5f * Mathf.Deg2Rad);
                outerBoundTransform.localScale = new Vector3(Mathf.Max(0.8f, arcWidth), 1f, step.range);
                outerBoundTransform.localPosition = new Vector3(0f, 0.03f, step.range * 0.5f);
                break;
            }
        }
    }

    private void ApplyColor(Color color)
    {
        if (fillRenderer == null) return;

        fillRenderer.GetPropertyBlock(_propBlock);
        _propBlock.SetColor(ColorPropId, color);
        _propBlock.SetColor(LegacyColorPropId, color);
        fillRenderer.SetPropertyBlock(_propBlock);

        if (overlayRenderer != null && classificationOverlayTransform != null &&
            classificationOverlayTransform.gameObject.activeSelf)
        {
            Color overlay = color;
            overlay.a = Mathf.Min(0.85f, color.a + 0.25f);
            overlayRenderer.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(ColorPropId, overlay);
            _propBlock.SetColor(LegacyColorPropId, overlay);
            overlayRenderer.SetPropertyBlock(_propBlock);
        }
    }
}
