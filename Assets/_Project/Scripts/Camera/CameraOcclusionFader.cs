using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// §31.4 Camera occlusion fader (T-81).
/// SphereCast (radius 0.6 m) from camera toward the follow target; blocking environment
/// renderers dither-fade to 35% opacity. Release dwell prevents environmental flicker.
/// Never creates / destroys the scene camera.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-15)]
public sealed class CameraOcclusionFader : MonoBehaviour
{
    public const float RemakeSphereCastRadiusMeters = 0.6f;
    public const float RemakeFadedOpacity = 0.35f;
    public const float RemakeReleaseDwellSeconds = 0.12f;
    public const float RemakeFadeBlendSeconds = 0.08f;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int SurfaceId = Shader.PropertyToID("_Surface");
    static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
    static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
    static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
    static readonly int AlphaClipId = Shader.PropertyToID("_AlphaClip");
    static readonly int CutoffId = Shader.PropertyToID("_Cutoff");

    [Header("§31.4 Baseline")]
    [SerializeField] float sphereCastRadius = RemakeSphereCastRadiusMeters;
    [SerializeField, Range(0.05f, 1f)] float fadedOpacity = RemakeFadedOpacity;
    [SerializeField] float releaseDwellSeconds = RemakeReleaseDwellSeconds;
    [SerializeField] float fadeBlendSeconds = RemakeFadeBlendSeconds;

    [Header("Wiring")]
    [SerializeField] Camera sourceCamera;
    [SerializeField] Transform followTarget;
    [SerializeField] LayerMask occlusionMask = ~0;
    [SerializeField] string[] ignoreTags = { "Player", "Enemy", "Boss" };

    [Header("Dither / Transparency")]
    [Tooltip("When true, enables a light dither-style alpha clip threshold while faded.")]
    [SerializeField] bool enableDitherAlphaClip = true;
    [SerializeField, Range(0f, 1f)] float ditherCutoff = 0.15f;

    readonly RaycastHit[] _hits = new RaycastHit[24];
    readonly Dictionary<int, OccluderState> _states = new Dictionary<int, OccluderState>(16);
    readonly List<int> _scratchKeys = new List<int>(16);
    readonly HashSet<int> _hitThisFrame = new HashSet<int>();
    MaterialPropertyBlock _mpb;

    sealed class OccluderState
    {
        public Renderer Renderer;
        public Material[] Materials;
        public Color[] OriginalBaseColors;
        public Color[] OriginalColors;
        public float[] OriginalCutoffs;
        public float[] OriginalSurfaces;
        public float[] OriginalZWrites;
        public int[] OriginalSrcBlends;
        public int[] OriginalDstBlends;
        public float CurrentOpacity = 1f;
        public float TargetOpacity = 1f;
        public float ClearTimer;
        public bool TransparentModeApplied;
    }

    public float SphereCastRadius => Mathf.Max(0.05f, sphereCastRadius);
    public float FadedOpacity => Mathf.Clamp(fadedOpacity, 0.05f, 1f);

    void Awake()
    {
        _mpb = new MaterialPropertyBlock();
        if (sourceCamera == null)
            sourceCamera = Camera.main;
    }

    void OnDisable()
    {
        RestoreAllImmediate();
    }

    void LateUpdate()
    {
        ResolveWiring();
        if (sourceCamera == null || followTarget == null)
            return;

        Vector3 origin = sourceCamera.transform.position;
        Vector3 toTarget = followTarget.position + Vector3.up * 1.0f - origin;
        float distance = toTarget.magnitude;
        if (distance < 0.05f)
        {
            MarkNoneHit();
            TickStates();
            return;
        }

        Vector3 direction = toTarget / distance;
        int count = Physics.SphereCastNonAlloc(
            origin,
            SphereCastRadius,
            direction,
            _hits,
            distance,
            occlusionMask,
            QueryTriggerInteraction.Ignore);

        _hitThisFrame.Clear();
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            if (hit.collider == null)
                continue;
            if (ShouldIgnore(hit.collider.transform))
                continue;

            Renderer renderer = hit.collider.GetComponent<Renderer>();
            if (renderer == null)
                renderer = hit.collider.GetComponentInChildren<Renderer>();
            if (renderer == null || !renderer.enabled)
                continue;

            int key = renderer.GetInstanceID();
            _hitThisFrame.Add(key);
            EnsureState(renderer, key).TargetOpacity = FadedOpacity;
            _states[key].ClearTimer = 0f;
        }

        MarkNoneHit();
        TickStates();
    }

    public void SetFollowTarget(Transform target) => followTarget = target;

    public void SetSourceCamera(Camera camera) => sourceCamera = camera;

    void ResolveWiring()
    {
        if (sourceCamera == null)
            sourceCamera = Camera.main;

        if (followTarget != null)
            return;

        SimpleIsometricCameraFollow follow = FindFirstObjectByType<SimpleIsometricCameraFollow>();
        if (follow != null && follow.target != null)
        {
            followTarget = follow.target;
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            followTarget = player.transform;
    }

    bool ShouldIgnore(Transform t)
    {
        if (t == null)
            return true;

        if (followTarget != null && (t == followTarget || t.IsChildOf(followTarget) || followTarget.IsChildOf(t)))
            return true;

        if (ignoreTags == null)
            return false;

        for (int i = 0; i < ignoreTags.Length; i++)
        {
            string tag = ignoreTags[i];
            if (string.IsNullOrEmpty(tag))
                continue;
            if (t.CompareTag(tag))
                return true;
        }

        return false;
    }

    OccluderState EnsureState(Renderer renderer, int key)
    {
        if (_states.TryGetValue(key, out OccluderState existing) && existing.Renderer != null)
            return existing;

        Material[] mats = renderer.materials; // instance materials so we can safely tweak blend
        var state = new OccluderState
        {
            Renderer = renderer,
            Materials = mats,
            OriginalBaseColors = new Color[mats.Length],
            OriginalColors = new Color[mats.Length],
            OriginalCutoffs = new float[mats.Length],
            OriginalSurfaces = new float[mats.Length],
            OriginalZWrites = new float[mats.Length],
            OriginalSrcBlends = new int[mats.Length],
            OriginalDstBlends = new int[mats.Length],
            CurrentOpacity = 1f,
            TargetOpacity = FadedOpacity,
            ClearTimer = 0f
        };

        for (int i = 0; i < mats.Length; i++)
        {
            Material mat = mats[i];
            if (mat == null)
                continue;

            state.OriginalBaseColors[i] = mat.HasProperty(BaseColorId) ? mat.GetColor(BaseColorId) : Color.white;
            state.OriginalColors[i] = mat.HasProperty(ColorId) ? mat.GetColor(ColorId) : state.OriginalBaseColors[i];
            state.OriginalCutoffs[i] = mat.HasProperty(CutoffId) ? mat.GetFloat(CutoffId) : 0.5f;
            state.OriginalSurfaces[i] = mat.HasProperty(SurfaceId) ? mat.GetFloat(SurfaceId) : 0f;
            state.OriginalZWrites[i] = mat.HasProperty(ZWriteId) ? mat.GetFloat(ZWriteId) : 1f;
            state.OriginalSrcBlends[i] = mat.HasProperty(SrcBlendId) ? mat.GetInt(SrcBlendId) : (int)UnityEngine.Rendering.BlendMode.One;
            state.OriginalDstBlends[i] = mat.HasProperty(DstBlendId) ? mat.GetInt(DstBlendId) : (int)UnityEngine.Rendering.BlendMode.Zero;
        }

        _states[key] = state;
        return state;
    }

    void MarkNoneHit()
    {
        _scratchKeys.Clear();
        foreach (var pair in _states)
        {
            if (!_hitThisFrame.Contains(pair.Key))
                _scratchKeys.Add(pair.Key);
        }

        for (int i = 0; i < _scratchKeys.Count; i++)
        {
            OccluderState state = _states[_scratchKeys[i]];
            state.ClearTimer += Time.deltaTime;
            if (state.ClearTimer >= Mathf.Max(0.01f, releaseDwellSeconds))
                state.TargetOpacity = 1f;
        }
    }

    void TickStates()
    {
        float blend = Mathf.Max(0.01f, fadeBlendSeconds);
        float step = Time.deltaTime / blend;

        _scratchKeys.Clear();
        foreach (var pair in _states)
            _scratchKeys.Add(pair.Key);

        for (int i = 0; i < _scratchKeys.Count; i++)
        {
            int key = _scratchKeys[i];
            OccluderState state = _states[key];
            if (state.Renderer == null)
            {
                _states.Remove(key);
                continue;
            }

            state.CurrentOpacity = Mathf.MoveTowards(state.CurrentOpacity, state.TargetOpacity, step);
            ApplyOpacity(state);

            if (state.TargetOpacity >= 0.999f && state.CurrentOpacity >= 0.999f)
            {
                RestoreState(state);
                _states.Remove(key);
            }
        }
    }

    void ApplyOpacity(OccluderState state)
    {
        if (state.Materials == null)
            return;

        float opacity = Mathf.Clamp01(state.CurrentOpacity);
        bool transparent = opacity < 0.999f;
        // opacity 1 = fully opaque; opacity 0 = fully at faded baseline (35%).
        float alphaScale = Mathf.Lerp(FadedOpacity, 1f, opacity);

        for (int i = 0; i < state.Materials.Length; i++)
        {
            Material mat = state.Materials[i];
            if (mat == null)
                continue;

            if (transparent && !state.TransparentModeApplied)
                ApplyTransparentMode(mat);

            Color c = state.OriginalBaseColors[i];
            c.a = state.OriginalBaseColors[i].a * alphaScale;

            if (mat.HasProperty(BaseColorId))
                mat.SetColor(BaseColorId, c);
            if (mat.HasProperty(ColorId))
            {
                Color legacy = state.OriginalColors[i];
                legacy.a = state.OriginalColors[i].a * alphaScale;
                mat.SetColor(ColorId, legacy);
            }

            if (enableDitherAlphaClip && mat.HasProperty(AlphaClipId))
            {
                mat.SetFloat(AlphaClipId, transparent ? 1f : 0f);
                if (mat.HasProperty(CutoffId))
                    mat.SetFloat(CutoffId, transparent ? ditherCutoff : state.OriginalCutoffs[i]);
            }

            if (_mpb == null)
                _mpb = new MaterialPropertyBlock();
            state.Renderer.GetPropertyBlock(_mpb, i);
            _mpb.SetColor(BaseColorId, c);
            _mpb.SetColor(ColorId, c);
            state.Renderer.SetPropertyBlock(_mpb, i);
        }

        if (transparent)
            state.TransparentModeApplied = true;
    }

    static void ApplyTransparentMode(Material mat)
    {
        if (mat.HasProperty(SurfaceId))
            mat.SetFloat(SurfaceId, 1f); // Transparent
        if (mat.HasProperty(ZWriteId))
            mat.SetFloat(ZWriteId, 0f);
        if (mat.HasProperty(SrcBlendId))
            mat.SetInt(SrcBlendId, (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty(DstBlendId))
            mat.SetInt(DstBlendId, (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_SURFACE_TYPE_OPAQUE");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }

    void RestoreState(OccluderState state)
    {
        if (state.Materials == null)
            return;

        for (int i = 0; i < state.Materials.Length; i++)
        {
            Material mat = state.Materials[i];
            if (mat == null)
                continue;

            if (mat.HasProperty(BaseColorId))
                mat.SetColor(BaseColorId, state.OriginalBaseColors[i]);
            if (mat.HasProperty(ColorId))
                mat.SetColor(ColorId, state.OriginalColors[i]);
            if (mat.HasProperty(CutoffId))
                mat.SetFloat(CutoffId, state.OriginalCutoffs[i]);
            if (mat.HasProperty(SurfaceId))
                mat.SetFloat(SurfaceId, state.OriginalSurfaces[i]);
            if (mat.HasProperty(ZWriteId))
                mat.SetFloat(ZWriteId, state.OriginalZWrites[i]);
            if (mat.HasProperty(SrcBlendId))
                mat.SetInt(SrcBlendId, state.OriginalSrcBlends[i]);
            if (mat.HasProperty(DstBlendId))
                mat.SetInt(DstBlendId, state.OriginalDstBlends[i]);
            if (mat.HasProperty(AlphaClipId))
                mat.SetFloat(AlphaClipId, 0f);

            bool wasTransparent = state.OriginalSurfaces[i] >= 0.5f;
            if (!wasTransparent)
            {
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.EnableKeyword("_SURFACE_TYPE_OPAQUE");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            }

            state.Renderer.SetPropertyBlock(null, i);
        }

        state.TransparentModeApplied = false;
    }

    void RestoreAllImmediate()
    {
        _scratchKeys.Clear();
        foreach (var pair in _states)
            _scratchKeys.Add(pair.Key);

        for (int i = 0; i < _scratchKeys.Count; i++)
        {
            if (_states.TryGetValue(_scratchKeys[i], out OccluderState state) && state.Renderer != null)
                RestoreState(state);
        }

        _states.Clear();
        _hitThisFrame.Clear();
    }

    void OnValidate()
    {
        sphereCastRadius = Mathf.Max(0.05f, sphereCastRadius);
        fadedOpacity = Mathf.Clamp(fadedOpacity, 0.05f, 1f);
        releaseDwellSeconds = Mathf.Max(0.01f, releaseDwellSeconds);
        fadeBlendSeconds = Mathf.Max(0.01f, fadeBlendSeconds);
        ditherCutoff = Mathf.Clamp01(ditherCutoff);
    }
}
