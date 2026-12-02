using UnityEngine;

/// <summary>
/// Facing / Aim authority (Re-make §4.5–4.6 / T-51).
/// Facing Direction and Movement Direction are independent — this component owns facing/aim only.
/// <see cref="PlayerMotor"/> owns planar locomotion; blend trees read Motor velocity in local facing space.
/// </summary>
public class PlayerFacingController : MonoBehaviour
{
    public const float RemakeGamepadAimDeadzone = 0.15f;
    public const float RemakeSoftAimAssistConeDegrees = 15f;
    public const float RemakeAimPlaneWaistHeightMeters = 0.8f;
    public const float RemakeAimAssistScanRadiusMeters = 12f;
    public const float RemakeSoftAssistBlend = 0.35f;

    static readonly Collider[] AimAssistOverlapBuffer = new Collider[32];

    public PlayerMovementConfig Config;

    [Header("Aim (§4.6)")]
    [SerializeField] float aimPlaneWaistHeight = RemakeAimPlaneWaistHeightMeters;
    [SerializeField] float softAimAssistConeDegrees = RemakeSoftAimAssistConeDegrees;
    [SerializeField] float aimAssistScanRadius = RemakeAimAssistScanRadiusMeters;
    [SerializeField] [Range(0f, 1f)] float softAssistBlend = RemakeSoftAssistBlend;
    [SerializeField] bool enableSoftAimAssist = true;

    PlayerInputReader input;
    PlayerCombatController combat;
    Camera mainCam;
    float turnVelocity;
    bool rotationLocked;
    Vector3 lastValidAimDir;

    public Vector3 LastValidAimDirection =>
        lastValidAimDir.sqrMagnitude > 0.01f ? lastValidAimDir : transform.forward;

    /// <summary>Current facing forward on XZ (presentation + attack orientation).</summary>
    public Vector3 FacingDirection
    {
        get
        {
            Vector3 f = transform.forward;
            f.y = 0f;
            return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
        }
    }

    /// <summary>Resolved aim used for attacks (§4.5: Attack direction follows Aim Direction).</summary>
    public Vector3 AimDirection => GetAimDirection();

    /// <summary>Camera-relative locomotion intent (independent of facing).</summary>
    public Vector3 MovementDirection
    {
        get
        {
            if (input == null || input.Move.sqrMagnitude < 0.01f)
                return Vector3.zero;
            return GetCameraRelativeMove(input.Move);
        }
    }

    void Awake()
    {
        input = GetComponent<PlayerInputReader>();
        combat = GetComponent<PlayerCombatController>();
        lastValidAimDir = transform.forward;
        CacheCamera();
    }

    void OnValidate()
    {
        aimPlaneWaistHeight = Mathf.Max(0f, aimPlaneWaistHeight);
        softAimAssistConeDegrees = Mathf.Clamp(softAimAssistConeDegrees, 0f, 89f);
        aimAssistScanRadius = Mathf.Max(0.5f, aimAssistScanRadius);
        softAssistBlend = Mathf.Clamp01(softAssistBlend);
    }

    void CacheCamera()
    {
        if (mainCam == null)
            mainCam = Camera.main;
    }

    public void SetRotationLocked(bool locked)
    {
        rotationLocked = locked;
    }

    /// <summary>
    /// Converts a planar input stick/WASD vector into camera-relative XZ movement (§4.3 / §4.5).
    /// Does not rotate the player — movement and facing stay separated.
    /// </summary>
    public Vector3 GetCameraRelativeMove(Vector2 inputMove)
    {
        CacheCamera();
        Transform camTransform = mainCam != null ? mainCam.transform : null;
        Vector3 camForward = camTransform != null ? camTransform.forward : Vector3.forward;
        Vector3 camRight = camTransform != null ? camTransform.right : Vector3.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector2 clamped = PlayerMovementConfig.NormalizeMovementInput(inputMove);
        Vector3 dir = camForward * clamped.y + camRight * clamped.x;
        return PlayerMovementConfig.NormalizePlanarMovementInput(dir);
    }

    public Vector3 GetAimDirection()
    {
        if (input == null)
            return LastValidAimDirection;

        Vector3 rawAim = ResolveRawAimDirection();
        if (rawAim.sqrMagnitude < 0.01f)
            return LastValidAimDirection;

        Vector3 assisted = ApplySoftAimAssist(rawAim);
        if (assisted.sqrMagnitude > 0.01f)
        {
            lastValidAimDir = assisted.normalized;
            return lastValidAimDir;
        }

        lastValidAimDir = rawAim.normalized;
        return lastValidAimDir;
    }

    Vector3 ResolveRawAimDirection()
    {
        if (input.UsingGamepadAim && input.HasGamepadAimInput)
        {
            Vector3 stickDir = GetCameraRelativeMove(input.AimStick);
            if (stickDir.sqrMagnitude > 0.01f)
                return stickDir.normalized;
        }

        if (!input.UsingGamepadAim)
        {
            CacheCamera();
            if (mainCam != null)
            {
                Ray ray = mainCam.ScreenPointToRay(input.AimScreenPosition);
                Vector3 planePoint = transform.position + Vector3.up * aimPlaneWaistHeight;
                Plane aimPlane = new Plane(Vector3.up, planePoint);
                if (aimPlane.Raycast(ray, out float enter))
                {
                    Vector3 hitPoint = ray.GetPoint(enter);
                    Vector3 toCursor = hitPoint - transform.position;
                    toCursor.y = 0f;
                    if (toCursor.sqrMagnitude > 0.04f)
                        return toCursor.normalized;
                }
            }
        }

        // Fallback: when idle-aiming with no stick/mouse ray, keep last aim (do NOT steal facing from move).
        return LastValidAimDirection;
    }

    /// <summary>
    /// Soft aim assist within a 15° cone. Never pulls toward enemies behind the raw aim forward hemisphere (§4.6).
    /// </summary>
    Vector3 ApplySoftAimAssist(Vector3 rawAim)
    {
        if (!enableSoftAimAssist || softAssistBlend <= 0f || softAimAssistConeDegrees <= 0f)
            return rawAim;

        // Mouse aim is precise; soft assist is for gamepad stick only.
        if (input == null || !input.UsingGamepadAim || !input.HasGamepadAimInput)
            return rawAim;

        int enemyMask = GameplayLayers.EnemyMask;
        if (enemyMask == 0)
            return rawAim;

        Vector3 origin = transform.position + Vector3.up * aimPlaneWaistHeight;
        int count = Physics.OverlapSphereNonAlloc(
            origin,
            aimAssistScanRadius,
            AimAssistOverlapBuffer,
            enemyMask,
            QueryTriggerInteraction.Ignore);

        if (count <= 0)
            return rawAim;

        float cosCone = Mathf.Cos(softAimAssistConeDegrees * Mathf.Deg2Rad);
        Vector3 bestDir = rawAim;
        float bestScore = float.MaxValue;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            Collider col = AimAssistOverlapBuffer[i];
            AimAssistOverlapBuffer[i] = null;
            if (col == null)
                continue;

            Transform target = col.transform;
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float distSqr = toTarget.sqrMagnitude;
            if (distSqr < 0.01f)
                continue;

            Vector3 dir = toTarget / Mathf.Sqrt(distSqr);

            // Never reverse toward enemies behind the raw aim forward hemisphere.
            float forwardDot = Vector3.Dot(rawAim, dir);
            if (forwardDot <= 0f)
                continue;

            if (forwardDot < cosCone)
                continue;

            // Prefer closer targets inside the cone.
            float score = distSqr * (1.05f - forwardDot);
            if (score < bestScore)
            {
                bestScore = score;
                bestDir = dir;
                found = true;
            }
        }

        if (!found)
            return rawAim;

        return Vector3.Slerp(rawAim, bestDir, softAssistBlend).normalized;
    }

    public void SnapToAimDirection()
    {
        Vector3 aimDir = GetAimDirection();
        if (aimDir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(aimDir, Vector3.up);
    }

    public void FaceDirection(Vector3 worldDir, bool instant = false)
    {
        worldDir.y = 0f;
        if (worldDir.sqrMagnitude < 0.01f)
            return;

        worldDir.Normalize();
        lastValidAimDir = worldDir;

        if (instant)
        {
            transform.rotation = Quaternion.LookRotation(worldDir, Vector3.up);
            turnVelocity = 0f;
            return;
        }

        float target = Mathf.Atan2(worldDir.x, worldDir.z) * Mathf.Rad2Deg;
        float smooth = ResolveTurnSmoothTime();
        float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, target, ref turnVelocity, smooth);
        transform.rotation = Quaternion.Euler(0f, angle, 0f);
    }

    float ResolveTurnSmoothTime()
    {
        if (Config == null)
            return PlayerMovementConfig.DefaultTurnSmoothTimeSeconds;

        // Snap faster while attacking so hitboxes track aim (§4.5 Attack follows Aim).
        if (combat != null && combat.State == PlayerActionState.Attacking)
            return Mathf.Max(0.01f, Config.AimSnapTurnTime);

        return Mathf.Max(0.01f, Config.TurnSmoothTime);
    }

    void Update()
    {
        if (rotationLocked || input == null)
            return;

        if (combat != null && combat.State == PlayerActionState.Dead)
            return;

        // §4.5 LOCK: face Aim Direction, NOT Movement Direction (allows strafe / backpedal).
        Vector3 aim = GetAimDirection();
        if (aim.sqrMagnitude < 0.01f)
            return;

        // While purely locomoting with no fresh aim delta, still hold aim facing.
        // Motor may be dashing — keep facing on aim unless dash systems lock rotation later (T-55).
        bool instant = combat != null && combat.State == PlayerActionState.Attacking;
        FaceDirection(aim, instant);
    }
}
