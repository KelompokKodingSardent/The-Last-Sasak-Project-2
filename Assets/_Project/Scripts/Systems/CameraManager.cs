using System.Collections;
using System.Collections.Generic;
using TheLastSasak.World.Spawning;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Virtual-camera switch + impulse shake host.
/// T-57: unscaled cinematic zoom for Localized Boss Parry (§9.1–9.2).
/// T-80: isometric baseline + aspect-guard coordination + SpawnFairness camera binding.
/// </summary>
[RequireComponent(typeof(CinemachineImpulseSource))]
public class CameraManager : MonoBehaviour
{
    public static CameraManager Instance { get; private set; }

    [System.Serializable]
    public struct VCamData
    {
        public string id;
        public CinemachineCamera vcam;
    }

    [Header("Virtual Cameras")]
    public List<VCamData> virtualCameras;

    [Header("§31.1 / §31.2 Baseline")]
    [SerializeField] bool applyBaselineOnAwake = true;
    [SerializeField] AspectRatioGuard aspectRatioGuard;
    [SerializeField] SimpleIsometricCameraFollow follow;
    [SerializeField] Camera gameplayCamera;

    [Header("Cinematic Zoom (§9.1)")]
    [SerializeField] float cinematicZoomPercent = 0.12f;
    [SerializeField] float cinematicZoomRealtimeSeconds = 0.18f;

    CinemachineImpulseSource impulseSource;
    Coroutine cinematicZoomRoutine;
    float cachedOrthoSize = -1f;
    float cachedFollowDistance = -1f;
    SimpleIsometricCameraFollow cachedFollow;
    bool cinematicZoomActive;

    public bool IsCinematicZoomActive => cinematicZoomActive;
    public Camera GameplayCamera => ResolveGameplayCamera();
    public float EffectiveOrthographicSize =>
        aspectRatioGuard != null
            ? aspectRatioGuard.EffectiveOrthographicSize
            : CinemachineRig.ComputeAspectGuardedOrthoSize(
                CinemachineRig.RemakeOrthographicSize,
                CinemachineRig.GetScreenAspect());

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        impulseSource = GetComponent<CinemachineImpulseSource>();
        ResolveWiring();

        if (applyBaselineOnAwake)
            ApplyIsometricBaseline();

        BindSpawnFairnessCamera();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void OnEnable()
    {
        CameraEventManager.OnSwitchCamera += SwitchCamera;
        CameraEventManager.OnCameraShake += ShakeCamera;
    }

    void OnDisable()
    {
        CameraEventManager.OnSwitchCamera -= SwitchCamera;
        CameraEventManager.OnCameraShake -= ShakeCamera;
        RestoreCinematicZoomImmediate();
    }

    void ResolveWiring()
    {
        if (gameplayCamera == null)
            gameplayCamera = Camera.main;

        if (follow == null)
            follow = FindFirstObjectByType<SimpleIsometricCameraFollow>();

        if (aspectRatioGuard == null)
        {
            aspectRatioGuard = AspectRatioGuard.Instance != null
                ? AspectRatioGuard.Instance
                : FindFirstObjectByType<AspectRatioGuard>();
        }

        if (aspectRatioGuard == null && gameplayCamera != null)
            aspectRatioGuard = gameplayCamera.GetComponent<AspectRatioGuard>();

        if (aspectRatioGuard != null)
            aspectRatioGuard.BindTargets(gameplayCamera, ResolveActiveVcam());
    }

    /// <summary>
    /// Applies §31.1 orthographic baseline and §31.2 aspect guard to scene-owned cameras.
    /// </summary>
    public void ApplyIsometricBaseline()
    {
        ResolveWiring();

        if (follow != null)
            follow.ApplyRemakeBaselineAngles();

        if (aspectRatioGuard != null)
        {
            aspectRatioGuard.SetReferenceOrthographicSize(CinemachineRig.RemakeOrthographicSize);
            aspectRatioGuard.BindTargets(ResolveGameplayCamera(), ResolveActiveVcam());
            aspectRatioGuard.RecalculateAndApply(force: true);
        }
        else
        {
            float size = CinemachineRig.ComputeAspectGuardedOrthoSize(
                CinemachineRig.RemakeOrthographicSize,
                CinemachineRig.GetScreenAspect());
            CinemachineRig.ApplyBaselineToCamera(ResolveGameplayCamera(), size, setRotation: true);
            CinemachineRig.ApplyBaselineLens(ResolveActiveVcam(), size);
        }
    }

    public void BindSpawnFairnessCamera()
    {
        Camera cam = ResolveGameplayCamera();
        if (cam == null)
            return;

        SpawnFairnessValidator validator = SpawnFairnessValidator.Instance != null
            ? SpawnFairnessValidator.Instance
            : FindFirstObjectByType<SpawnFairnessValidator>();
        validator?.SetGameplayCamera(cam);
    }

    void SwitchCamera(string targetID)
    {
        foreach (var data in virtualCameras)
        {
            if (data.vcam == null)
                continue;
            data.vcam.Priority = (data.id == targetID) ? 10 : 0;
        }
    }

    void ShakeCamera(float force)
    {
        if (impulseSource != null)
            impulseSource.GenerateImpulseWithForce(force);
    }

    /// <summary>
    /// §9.1 / §9.2 — Camera Zoom runs in unscaled time. 12% zoom-in by default.
    /// Never uses global Time.timeScale. Suppresses AspectRatioGuard while active.
    /// </summary>
    public void PlayCinematicZoom(float zoomPercent = -1f, float durationRealtime = -1f)
    {
        float zoom = zoomPercent >= 0f ? zoomPercent : cinematicZoomPercent;
        float duration = durationRealtime > 0f ? durationRealtime : cinematicZoomRealtimeSeconds;

        if (cinematicZoomRoutine != null)
            StopCoroutine(cinematicZoomRoutine);
        cinematicZoomRoutine = StartCoroutine(CinematicZoomRoutine(zoom, duration));
    }

    IEnumerator CinematicZoomRoutine(float zoomPercent, float durationRealtime)
    {
        float factor = Mathf.Clamp01(1f - zoomPercent);
        cinematicZoomActive = true;

        if (aspectRatioGuard != null)
            aspectRatioGuard.SetSuppressApplication(true);

        CinemachineCamera vcam = ResolveActiveVcam();
        Camera cam = ResolveGameplayCamera();
        cachedFollow = follow != null ? follow : FindFirstObjectByType<SimpleIsometricCameraFollow>();

        float baselineOrtho = EffectiveOrthographicSize;

        if (vcam != null)
        {
            var lens = vcam.Lens;
            cachedOrthoSize = lens.OrthographicSize > 0.1f ? lens.OrthographicSize : baselineOrtho;
            lens.OrthographicSize = Mathf.Max(0.1f, cachedOrthoSize * factor);
            vcam.Lens = lens;
        }
        else if (cam != null && cam.orthographic)
        {
            cachedOrthoSize = cam.orthographicSize > 0.1f ? cam.orthographicSize : baselineOrtho;
            cam.orthographicSize = Mathf.Max(0.1f, cachedOrthoSize * factor);
        }
        else
        {
            cachedOrthoSize = baselineOrtho;
        }

        if (cachedFollow != null)
        {
            cachedFollowDistance = cachedFollow.distance;
            cachedFollow.distance = Mathf.Max(0.1f, cachedFollowDistance * factor);
        }

        float elapsed = 0f;
        while (elapsed < durationRealtime)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        RestoreCinematicZoomImmediate();
        cinematicZoomRoutine = null;
    }

    void RestoreCinematicZoomImmediate()
    {
        cinematicZoomActive = false;

        CinemachineCamera vcam = ResolveActiveVcam();
        float restoreSize = cachedOrthoSize > 0f ? cachedOrthoSize : EffectiveOrthographicSize;

        if (vcam != null && restoreSize > 0f)
        {
            var lens = vcam.Lens;
            lens.OrthographicSize = restoreSize;
            vcam.Lens = lens;
        }

        Camera cam = ResolveGameplayCamera();
        if (cam != null && cam.orthographic && restoreSize > 0f && vcam == null)
            cam.orthographicSize = restoreSize;

        if (cachedFollow != null && cachedFollowDistance > 0f)
            cachedFollow.distance = cachedFollowDistance;

        cachedOrthoSize = -1f;
        cachedFollowDistance = -1f;
        cachedFollow = null;

        if (aspectRatioGuard != null)
        {
            aspectRatioGuard.SetSuppressApplication(false);
            aspectRatioGuard.RecalculateAndApply(force: true);
        }
    }

    Camera ResolveGameplayCamera()
    {
        if (gameplayCamera != null)
            return gameplayCamera;
        gameplayCamera = Camera.main;
        return gameplayCamera;
    }

    CinemachineCamera ResolveActiveVcam()
    {
        if (virtualCameras != null)
        {
            for (int i = 0; i < virtualCameras.Count; i++)
            {
                VCamData data = virtualCameras[i];
                if (data.vcam != null && data.vcam.Priority > 0)
                    return data.vcam;
            }
        }

        return CinemachineRig.FindFollow();
    }
}
