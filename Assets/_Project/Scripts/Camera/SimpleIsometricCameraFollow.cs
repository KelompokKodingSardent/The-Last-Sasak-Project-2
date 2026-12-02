using UnityEngine;

/// <summary>
/// Isometric camera follow with §31.1 baseline framing and §31.3 look-ahead (T-80).
/// Scene-owned Main Camera only — never spawns or replaces the camera.
/// Look-ahead: 1.0 m blended 60% Aim/Facing + 40% Movement, smoothed to avoid whip on rapid aim changes.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-20)]
public class SimpleIsometricCameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("§31.1 Baseline")]
    public float pitch = CinemachineRig.RemakePitchDegrees;
    public float yaw = CinemachineRig.RemakeYawDegrees;
    public float distance = 16f;
    public float smooth = 8f;
    public Vector3 lookAtOffset = new Vector3(0f, 1.1f, 0f);

    [Header("§31.3 Look-Ahead")]
    [SerializeField] bool enableLookAhead = true;
    [SerializeField] float lookAheadDistance = CinemachineRig.RemakeLookAheadMeters;
    [SerializeField, Range(0f, 1f)] float aimWeight = CinemachineRig.RemakeLookAheadAimWeight;
    [SerializeField, Range(0f, 1f)] float moveWeight = CinemachineRig.RemakeLookAheadMoveWeight;
    [SerializeField] float lookAheadSmoothTime = CinemachineRig.RemakeLookAheadSmoothTime;
    [SerializeField] bool applyOrthographicBaseline = true;
    [SerializeField] bool applyRemakeAnglesOnAwake = true;

    [Header("Optional Wiring")]
    [SerializeField] PlayerFacingController facingOverride;
    [SerializeField] AspectRatioGuard aspectGuard;
    [SerializeField] Camera followCamera;

    Vector3 _lookAheadCurrent;
    Vector3 _lookAheadVelocity;
    PlayerFacingController _facing;

    public float LookAheadDistance => Mathf.Max(0f, lookAheadDistance);
    public Vector3 CurrentLookAheadOffset => _lookAheadCurrent;
    public Camera FollowCamera => followCamera != null ? followCamera : Camera.main;

    void Awake()
    {
        if (applyRemakeAnglesOnAwake)
            ApplyRemakeBaselineAngles();

        if (followCamera == null)
            followCamera = Camera.main;

        if (aspectGuard == null)
            aspectGuard = AspectRatioGuard.Instance != null
                ? AspectRatioGuard.Instance
                : FindFirstObjectByType<AspectRatioGuard>();

        ResolveFacing();
        ApplyOrthographicSizeIfNeeded();
    }

    void OnValidate()
    {
        distance = Mathf.Max(0.1f, distance);
        smooth = Mathf.Max(0.01f, smooth);
        lookAheadDistance = Mathf.Max(0f, lookAheadDistance);
        lookAheadSmoothTime = Mathf.Max(0.01f, lookAheadSmoothTime);

        float aim = Mathf.Clamp01(aimWeight);
        float move = Mathf.Clamp01(moveWeight);
        float sum = aim + move;
        if (sum > 0.0001f && Mathf.Abs(sum - 1f) > 0.001f)
        {
            // Keep authored ratio but normalize toward 60/40 intent when both set.
            aimWeight = aim;
            moveWeight = move;
        }
    }

    /// <summary>§31.1 pitch/yaw lock values.</summary>
    public void ApplyRemakeBaselineAngles()
    {
        pitch = CinemachineRig.RemakePitchDegrees;
        yaw = CinemachineRig.RemakeYawDegrees;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        _facing = null;
        ResolveFacing();
    }

    public void SetFacing(PlayerFacingController facing)
    {
        facingOverride = facing;
        _facing = facing;
    }

    void LateUpdate()
    {
        ResolveTarget();
        Camera cam = FollowCamera;
        if (target == null || cam == null)
            return;

        ApplyOrthographicSizeIfNeeded();

        Vector3 lookAhead = enableLookAhead ? ComputeSmoothedLookAhead() : Vector3.zero;
        Vector3 focus = target.position + lookAtOffset + lookAhead;

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desired = focus + rotation * new Vector3(0f, 0f, -distance);
        float t = 1f - Mathf.Exp(-smooth * Time.deltaTime);
        cam.transform.position = Vector3.Lerp(cam.transform.position, desired, t);
        cam.transform.rotation = rotation;
    }

    void ResolveTarget()
    {
        if (target != null)
        {
            ResolveFacing();
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            target = player.transform;

        ResolveFacing();
    }

    void ResolveFacing()
    {
        if (facingOverride != null)
        {
            _facing = facingOverride;
            return;
        }

        if (_facing != null || target == null)
            return;

        _facing = target.GetComponent<PlayerFacingController>();
        if (_facing == null)
            _facing = target.GetComponentInChildren<PlayerFacingController>();
        if (_facing == null)
            _facing = target.GetComponentInParent<PlayerFacingController>();
    }

    Vector3 ComputeSmoothedLookAhead()
    {
        Vector3 aim = Vector3.zero;
        Vector3 move = Vector3.zero;

        if (_facing != null)
        {
            aim = _facing.AimDirection;
            if (aim.sqrMagnitude < 0.0001f)
                aim = _facing.FacingDirection;
            move = _facing.MovementDirection;
        }
        else if (target != null)
        {
            aim = target.forward;
            aim.y = 0f;
        }

        Vector3 desired = CinemachineRig.ComputeLookAheadOffset(
            aim,
            move,
            LookAheadDistance,
            aimWeight,
            moveWeight);

        _lookAheadCurrent = Vector3.SmoothDamp(
            _lookAheadCurrent,
            desired,
            ref _lookAheadVelocity,
            lookAheadSmoothTime,
            Mathf.Infinity,
            Time.deltaTime);

        return _lookAheadCurrent;
    }

    void ApplyOrthographicSizeIfNeeded()
    {
        if (!applyOrthographicBaseline)
            return;

        // CameraManager cinematic zoom temporarily owns ortho size via AspectRatioGuard.suppress.
        if (aspectGuard != null && aspectGuard.IsApplicationSuppressed)
            return;

        Camera cam = FollowCamera;
        if (cam == null)
            return;

        float size = aspectGuard != null
            ? aspectGuard.EffectiveOrthographicSize
            : CinemachineRig.ComputeAspectGuardedOrthoSize(
                CinemachineRig.RemakeOrthographicSize,
                CinemachineRig.GetScreenAspect());

        cam.orthographic = true;
        cam.orthographicSize = size;
    }
}
