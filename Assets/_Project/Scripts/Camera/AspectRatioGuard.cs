using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// §31.2 Aspect Ratio Guard (T-80).
/// Keeps fair telegraph visibility across 16:9 / 16:10 / 21:9 by growing orthographic size
/// when the screen is narrower than the 16:9 reference framing.
/// Does not create cameras — configures scene-owned Camera / CinemachineCamera only.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-40)]
public sealed class AspectRatioGuard : MonoBehaviour
{
    public static AspectRatioGuard Instance { get; private set; }

    [Header("§31.1 Reference")]
    [SerializeField] float referenceOrthographicSize = CinemachineRig.RemakeOrthographicSize;
    [SerializeField] float referenceAspect = CinemachineRig.RemakeReferenceAspect;
    [SerializeField] float safetyPadding = CinemachineRig.RemakeAspectSafetyPadding;

    [Header("Targets (optional — auto-resolve)")]
    [SerializeField] Camera targetCamera;
    [SerializeField] CinemachineCamera targetVcam;
    [SerializeField] bool applyToCamera = true;
    [SerializeField] bool applyToVcam = true;
    [SerializeField] bool applyEveryFrame = true;

    [Header("Coordination")]
    [Tooltip("When true, LateUpdate will not write orthographic size (e.g. during cinematic zoom).")]
    [SerializeField] bool suppressApplication;

    int _lastWidth = -1;
    int _lastHeight = -1;
    float _effectiveOrtho = CinemachineRig.RemakeOrthographicSize;

    public float ReferenceOrthographicSize => Mathf.Max(0.1f, referenceOrthographicSize);
    public float ReferenceAspect => Mathf.Max(0.01f, referenceAspect);
    public float SafetyPadding => Mathf.Max(1f, safetyPadding);
    public float EffectiveOrthographicSize => _effectiveOrtho;
    public bool IsApplicationSuppressed => suppressApplication;
    public Camera TargetCamera => targetCamera != null ? targetCamera : Camera.main;

    public static float SupportedAspect16x9 => CinemachineRig.RemakeAspect16x9;
    public static float SupportedAspect16x10 => CinemachineRig.RemakeAspect16x10;
    public static float SupportedAspect21x9 => CinemachineRig.RemakeAspect21x9;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        ResolveTargets();
        RecalculateAndApply(force: true);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void OnEnable()
    {
        RecalculateAndApply(force: true);
    }

    void LateUpdate()
    {
        if (!applyEveryFrame)
            return;

        if (Screen.width != _lastWidth || Screen.height != _lastHeight)
            RecalculateAndApply(force: true);
        else if (!suppressApplication)
            ApplyEffectiveSize();
    }

    public void SetSuppressApplication(bool suppress)
    {
        suppressApplication = suppress;
        if (!suppress)
            RecalculateAndApply(force: true);
    }

    public void SetReferenceOrthographicSize(float size)
    {
        referenceOrthographicSize = Mathf.Max(0.1f, size);
        RecalculateAndApply(force: true);
    }

    public void BindTargets(Camera camera, CinemachineCamera vcam = null)
    {
        if (camera != null)
            targetCamera = camera;
        if (vcam != null)
            targetVcam = vcam;
        RecalculateAndApply(force: true);
    }

    /// <summary>Computes guarded ortho for the live screen aspect without writing.</summary>
    public float ComputeEffectiveOrthographicSize()
    {
        return CinemachineRig.ComputeAspectGuardedOrthoSize(
            ReferenceOrthographicSize,
            CinemachineRig.GetScreenAspect(),
            ReferenceAspect,
            SafetyPadding);
    }

    /// <summary>Computes guarded ortho for an explicit aspect (unit/tests / Editor preview).</summary>
    public float ComputeEffectiveOrthographicSizeForAspect(float aspect)
    {
        return CinemachineRig.ComputeAspectGuardedOrthoSize(
            ReferenceOrthographicSize,
            aspect,
            ReferenceAspect,
            SafetyPadding);
    }

    /// <summary>
    /// Validates that a world-space point near the framing edge remains inside the viewport
    /// with a small margin at the three supported aspects (telegraph fairness smoke check).
    /// </summary>
    public bool WouldPreserveEdgeVisibility(
        Vector3 worldPoint,
        Camera camera,
        float viewportMargin = 0.02f)
    {
        if (camera == null)
            return false;

        float cachedSize = camera.orthographicSize;
        bool cachedOrtho = camera.orthographic;
        camera.orthographic = true;

        try
        {
            float[] aspects =
            {
                CinemachineRig.RemakeAspect16x9,
                CinemachineRig.RemakeAspect16x10,
                CinemachineRig.RemakeAspect21x9
            };

            for (int i = 0; i < aspects.Length; i++)
            {
                float size = ComputeEffectiveOrthographicSizeForAspect(aspects[i]);
                camera.orthographicSize = size;

                // Approximate non-native aspect by checking vertical coverage only;
                // horizontal coverage scales with aspect * orthoSize.
                Vector3 vp = camera.WorldToViewportPoint(worldPoint);
                if (vp.z < 0f)
                    return false;

                float m = Mathf.Max(0f, viewportMargin);
                if (vp.x < -m || vp.x > 1f + m || vp.y < -m || vp.y > 1f + m)
                    return false;
            }

            return true;
        }
        finally
        {
            camera.orthographic = cachedOrtho;
            camera.orthographicSize = cachedSize;
        }
    }

    public void RecalculateAndApply(bool force = false)
    {
        ResolveTargets();
        _effectiveOrtho = ComputeEffectiveOrthographicSize();
        _lastWidth = Screen.width;
        _lastHeight = Screen.height;

        if (!suppressApplication)
            ApplyEffectiveSize();
        else if (force)
        {
            // Still refresh the cached effective value; writers (CameraManager) read it for restore.
        }
    }

    void ApplyEffectiveSize()
    {
        if (suppressApplication)
            return;

        float size = _effectiveOrtho;

        if (applyToVcam)
        {
            if (targetVcam == null)
                targetVcam = CinemachineRig.FindFollow();
            CinemachineRig.ApplyBaselineLens(targetVcam, size);
        }

        if (applyToCamera)
        {
            Camera cam = TargetCamera;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = size;
            }
        }
    }

    void ResolveTargets()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;
        if (targetVcam == null)
            targetVcam = CinemachineRig.FindFollow();
    }

    void OnValidate()
    {
        referenceOrthographicSize = Mathf.Max(0.1f, referenceOrthographicSize);
        referenceAspect = Mathf.Max(0.01f, referenceAspect);
        safetyPadding = Mathf.Max(1f, safetyPadding);
    }
}
