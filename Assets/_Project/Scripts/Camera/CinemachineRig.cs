using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Scene-owned Cinemachine helpers + §31.1 isometric baseline constants (T-80).
/// Does not create or destroy cameras — finds and configures existing scene ownership.
/// </summary>
public static class CinemachineRig
{
    public const float RemakeOrthographicSize = 8.5f;
    public const float RemakePitchDegrees = 45f;
    public const float RemakeYawDegrees = 45f;
    public const int RemakeReferenceWidth = 1920;
    public const int RemakeReferenceHeight = 1080;
    public const float RemakeReferenceAspect = 16f / 9f;
    public const float RemakeAspect16x9 = 16f / 9f;
    public const float RemakeAspect16x10 = 16f / 10f;
    public const float RemakeAspect21x9 = 21f / 9f;
    public const float RemakeLookAheadMeters = 1.0f;
    public const float RemakeLookAheadAimWeight = 0.60f;
    public const float RemakeLookAheadMoveWeight = 0.40f;
    public const float RemakeLookAheadSmoothTime = 0.18f;
    public const float RemakeAspectSafetyPadding = 1.02f;

    public static CinemachineCamera FindFollow()
    {
        return Object.FindFirstObjectByType<CinemachineCamera>();
    }

    public static Quaternion RemakeIsometricRotation =>
        Quaternion.Euler(RemakePitchDegrees, RemakeYawDegrees, 0f);

    /// <summary>
    /// §31.2 — When the screen is narrower than 16:9, grow orthographic size so horizontal
    /// world coverage never shrinks below the reference framing (telegraph visibility).
    /// Wider aspects (21:9) keep the reference vertical size.
    /// </summary>
    public static float ComputeAspectGuardedOrthoSize(
        float referenceOrthoSize,
        float currentAspect,
        float referenceAspect = RemakeReferenceAspect,
        float safetyPadding = RemakeAspectSafetyPadding)
    {
        float ortho = Mathf.Max(0.1f, referenceOrthoSize);
        float refAspect = Mathf.Max(0.01f, referenceAspect);
        float aspect = Mathf.Max(0.01f, currentAspect);
        float pad = Mathf.Max(1f, safetyPadding);

        if (aspect < refAspect)
            ortho *= refAspect / aspect;

        return ortho * pad;
    }

    public static float GetScreenAspect()
    {
        int h = Mathf.Max(1, Screen.height);
        return (float)Screen.width / h;
    }

    /// <summary>Nearest supported test aspect among 16:9 / 16:10 / 21:9.</summary>
    public static float SnapToSupportedAspect(float aspect)
    {
        float a = Mathf.Max(0.01f, aspect);
        float d169 = Mathf.Abs(a - RemakeAspect16x9);
        float d1610 = Mathf.Abs(a - RemakeAspect16x10);
        float d219 = Mathf.Abs(a - RemakeAspect21x9);

        if (d1610 <= d169 && d1610 <= d219)
            return RemakeAspect16x10;
        if (d219 <= d169)
            return RemakeAspect21x9;
        return RemakeAspect16x9;
    }

    public static void ApplyBaselineLens(CinemachineCamera vcam, float orthographicSize)
    {
        if (vcam == null)
            return;

        var lens = vcam.Lens;
        lens.OrthographicSize = Mathf.Max(0.1f, orthographicSize);
        vcam.Lens = lens;
    }

    public static void ApplyBaselineToCamera(Camera camera, float orthographicSize, bool setRotation = true)
    {
        if (camera == null)
            return;

        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(0.1f, orthographicSize);
        if (setRotation)
            camera.transform.rotation = RemakeIsometricRotation;
    }

    /// <summary>
    /// §31.3 look-ahead blend: 60% aim / facing + 40% movement, normalized when non-zero.
    /// </summary>
    public static Vector3 ComputeLookAheadOffset(
        Vector3 aimOrFacingPlanar,
        Vector3 movementPlanar,
        float distanceMeters = RemakeLookAheadMeters,
        float aimWeight = RemakeLookAheadAimWeight,
        float moveWeight = RemakeLookAheadMoveWeight)
    {
        Vector3 aim = aimOrFacingPlanar;
        aim.y = 0f;
        Vector3 move = movementPlanar;
        move.y = 0f;

        if (aim.sqrMagnitude > 0.0001f)
            aim.Normalize();
        else
            aim = Vector3.zero;

        if (move.sqrMagnitude > 0.0001f)
            move.Normalize();
        else
            move = Vector3.zero;

        Vector3 blended = aim * aimWeight + move * moveWeight;
        if (blended.sqrMagnitude < 0.0001f)
            return Vector3.zero;

        return blended.normalized * Mathf.Max(0f, distanceMeters);
    }
}
