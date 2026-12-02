using UnityEngine;

/// <summary>
/// Player locomotion + dash data contract (Re-make §4.2–4.4, §5.1 / T-13, consumed by T-50 Motor).
/// Legacy public field names are preserved for <c>PlayerMotor</c>, <c>DodgeController</c>,
/// and <c>PlayerFacingController</c> (dash cutover completes T-54/T-55).
/// Runtime mutable state must not be stored on this shared asset (§46.4).
/// <para>§4.1: <c>PlayerMotor</c> is the sole CharacterController positional authority.</para>
/// </summary>
[CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "The Last Sasak/Player/Movement Config")]
public class PlayerMovementConfig : ScriptableObject
{
    // -------------------------------------------------------------------------
    // Remake §4.4 / §5.1 design-sheet constants
    // -------------------------------------------------------------------------

    public const float RemakeTopSpeedMetersPerSecond = 7.5f;
    public const float RemakeAccelerationTimeSeconds = 0.05f;
    public const float RemakeDecelerationTimeSeconds = 0.06f;

    public const float RemakeGravityMetersPerSecondSquared = -9.81f;
    public const float RemakeMaxSlopeDegrees = 45f;
    public const bool RemakeJumpEnabled = false;

    public const float RemakeDashDistanceMeters = 4.5f;
    public const float RemakeDashDurationSeconds = 0.28f;
    public const float RemakeDashIFramesSeconds = 0.18f;
    public const float RemakeDashReuseLockoutSeconds = 0.25f;
    public const float RemakeDashInputBufferSeconds = 0.12f;

    /// <summary>§4.2 TUNING defaults for CharacterController adhesion / capsule.</summary>
    public const float DefaultGroundStickVelocity = -2f;
    public const float DefaultStepOffsetMeters = 0.3f;
    public const float DefaultSkinWidthMeters = 0.08f;
    public const float DefaultMinMoveDistanceMeters = 0.001f;

    public const float DefaultTurnSmoothTimeSeconds = 0.08f;
    public const float DefaultAimSnapTurnTimeSeconds = 0.03f;
    public const float DefaultAttackMoveSpeedMultiplier = 0.35f;
    public const float DefaultParryMoveSpeedMultiplier = 0.2f;

    // -------------------------------------------------------------------------
    // Base locomotion (§4.2 / §4.4)
    // -------------------------------------------------------------------------

    [Header("Base Locomotion (§4.4)")]
    [Tooltip("Top planar speed in m/s. Remake baseline 7.5.")]
    [Min(0f)]
    public float MoveSpeed = RemakeTopSpeedMetersPerSecond;

    [Tooltip("Seconds to reach Top Speed from standstill under full input.")]
    [Min(0.0001f)]
    public float AccelerationTime = RemakeAccelerationTimeSeconds;

    [Tooltip("Seconds to stop from Top Speed with zero input.")]
    [Min(0.0001f)]
    public float DecelerationTime = RemakeDecelerationTimeSeconds;

    [Tooltip("Yaw smoothing for facing (presentation / aim assist).")]
    [Min(0f)]
    public float TurnSmoothTime = DefaultTurnSmoothTimeSeconds;

    // -------------------------------------------------------------------------
    // Grounding & gravity (§4.2)
    // -------------------------------------------------------------------------

    [Header("Grounding & Gravity (§4.2)")]
    [Tooltip("Gravity acceleration (m/s²). Must be negative. Remake baseline -9.81.")]
    public float Gravity = RemakeGravityMetersPerSecondSquared;

    [Tooltip("Small downward velocity applied while grounded to maintain terrain contact.")]
    public float GroundStickVelocity = DefaultGroundStickVelocity;

    [Tooltip("Maximum walkable slope in degrees. Remake baseline 45°.")]
    [Range(0f, 89f)]
    public float SlopeLimit = RemakeMaxSlopeDegrees;

    [Tooltip("CharacterController step offset (meters). TUNING.")]
    [Min(0f)]
    public float StepOffset = DefaultStepOffsetMeters;

    [Tooltip("CharacterController skin width (meters). TUNING.")]
    [Min(0.0001f)]
    public float SkinWidth = DefaultSkinWidthMeters;

    [Tooltip("CharacterController minimum move distance (meters). TUNING.")]
    [Min(0f)]
    public float MinMoveDistance = DefaultMinMoveDistanceMeters;

    [Tooltip("Remake §4.2: Jump action is disabled. Must remain false for vertical slice.")]
    public bool JumpEnabled = RemakeJumpEnabled;

    [Tooltip("Legacy auto-step boost height. Remake baseline 0 (Jump disabled).")]
    [Min(0f)]
    public float AutoJumpHeight = 0f;

    // -------------------------------------------------------------------------
    // Combat locomotion multipliers (legacy consumers)
    // -------------------------------------------------------------------------

    [Header("Combat Locomotion")]
    [Range(0f, 1f)]
    public float AttackMoveSpeedMultiplier = DefaultAttackMoveSpeedMultiplier;

    [Range(0f, 1f)]
    public float ParryMoveSpeedMultiplier = DefaultParryMoveSpeedMultiplier;

    [Min(0f)]
    public float AimSnapTurnTime = DefaultAimSnapTurnTimeSeconds;

    // -------------------------------------------------------------------------
    // Dash / Dodge (§5.1) — legacy field names kept for DodgeController
    // -------------------------------------------------------------------------

    [Header("Dash / Dodge (§5.1)")]
    [Tooltip("Dash travel distance in meters. Remake baseline 4.5. Field name is legacy (Dodge*).")]
    [Min(0f)]
    public float DodgeDistance = RemakeDashDistanceMeters;

    [Tooltip("Dash duration in seconds. Remake baseline 0.28.")]
    [Min(0.0001f)]
    public float DodgeDuration = RemakeDashDurationSeconds;

    [Tooltip("Invulnerability window during dash. Remake baseline 0.18. Separate from Perfect Dodge (§5.2).")]
    [Min(0f)]
    public float DodgeIFrame = RemakeDashIFramesSeconds;

    [Tooltip("Reuse lockout after dash start. Remake baseline 0.25. Field name is legacy (DodgeCooldown).")]
    [Min(0f)]
    public float DodgeCooldown = RemakeDashReuseLockoutSeconds;

    [Tooltip("Input buffer window for dash press before the action becomes legal. Remake baseline 0.12.")]
    [Min(0f)]
    public float DashInputBuffer = RemakeDashInputBufferSeconds;

    // -------------------------------------------------------------------------
    // Remake-facing aliases (read-only)
    // -------------------------------------------------------------------------

    /// <summary>§4.4 Top Speed alias for <see cref="MoveSpeed"/>.</summary>
    public float TopSpeed => MoveSpeed;

    /// <summary>§5.1 Dash Distance alias for <see cref="DodgeDistance"/>.</summary>
    public float DashDistance => DodgeDistance;

    /// <summary>§5.1 Dash Duration alias for <see cref="DodgeDuration"/>.</summary>
    public float DashDuration => DodgeDuration;

    /// <summary>§5.1 Dash I-Frames alias for <see cref="DodgeIFrame"/>.</summary>
    public float DashIFrames => DodgeIFrame;

    /// <summary>§5.1 Reuse Lockout alias for <see cref="DodgeCooldown"/>.</summary>
    public float DashReuseLockout => DodgeCooldown;

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Linear acceleration rate (m/s²) to reach Top Speed in <see cref="AccelerationTime"/>.
    /// </summary>
    public float ComputeAccelerationRate()
    {
        float time = Mathf.Max(0.0001f, AccelerationTime);
        return MoveSpeed / time;
    }

    /// <summary>
    /// Linear deceleration rate (m/s²) to stop from Top Speed in <see cref="DecelerationTime"/>.
    /// </summary>
    public float ComputeDecelerationRate()
    {
        float time = Mathf.Max(0.0001f, DecelerationTime);
        return MoveSpeed / time;
    }

    /// <summary>
    /// Average dash speed (m/s) = Distance / Duration. Capsule shortening on block is PlayerMotor duty (§5.1).
    /// </summary>
    public float ComputeDashSpeed()
    {
        float duration = Mathf.Max(0.0001f, DodgeDuration);
        return DodgeDistance / duration;
    }

    /// <summary>
    /// §4.3: clamp planar input so magnitude never exceeds 1.0 (prevents diagonal overspeed).
    /// </summary>
    public static Vector2 NormalizeMovementInput(Vector2 movementVector)
    {
        float sqr = movementVector.sqrMagnitude;
        if (sqr > 1f)
            return movementVector / Mathf.Sqrt(sqr);
        return movementVector;
    }

    /// <summary>
    /// §4.3 XZ helper — Y is forced to 0, then magnitude clamped to &lt;= 1.
    /// </summary>
    public static Vector3 NormalizePlanarMovementInput(Vector3 movementVector)
    {
        movementVector.y = 0f;
        float sqr = movementVector.sqrMagnitude;
        if (sqr > 1f)
            return movementVector / Mathf.Sqrt(sqr);
        return movementVector;
    }

    /// <summary>
    /// Applies CharacterController capsule / slope settings from this config (§4.2 TUNING fields).
    /// </summary>
    public void ApplyToCharacterController(CharacterController controller)
    {
        if (controller == null)
            return;

        controller.slopeLimit = SlopeLimit;
        controller.stepOffset = StepOffset;
        controller.skinWidth = SkinWidth;
        controller.minMoveDistance = MinMoveDistance;
    }

    /// <summary>
    /// Grounded vertical velocity for terrain adhesion (§4.2).
    /// When falling into the ground, replaces velocity with <see cref="GroundStickVelocity"/>.
    /// </summary>
    public float ResolveGroundedVerticalVelocity(float currentVelocityY)
    {
        if (currentVelocityY < 0f)
            return GroundStickVelocity;
        return currentVelocityY;
    }

    /// <summary>True when remake forbids jump / auto-jump boosts.</summary>
    public bool IsJumpActionDisabled => !JumpEnabled;

    public static PlayerMovementConfig CreateRuntime()
    {
        PlayerMovementConfig config = CreateInstance<PlayerMovementConfig>();
        config.EditorApplyRemakeBaseline();
        return config;
    }

    /// <summary>
    /// Editor / generator write path. Not for runtime mutation of shared assets (§46.4).
    /// Writes every §4.2–4.4 / §5.1 baseline into serialized fields.
    /// </summary>
    public void EditorApplyRemakeBaseline()
    {
        MoveSpeed = RemakeTopSpeedMetersPerSecond;
        AccelerationTime = RemakeAccelerationTimeSeconds;
        DecelerationTime = RemakeDecelerationTimeSeconds;
        TurnSmoothTime = DefaultTurnSmoothTimeSeconds;

        Gravity = RemakeGravityMetersPerSecondSquared;
        GroundStickVelocity = DefaultGroundStickVelocity;
        SlopeLimit = RemakeMaxSlopeDegrees;
        StepOffset = DefaultStepOffsetMeters;
        SkinWidth = DefaultSkinWidthMeters;
        MinMoveDistance = DefaultMinMoveDistanceMeters;
        JumpEnabled = RemakeJumpEnabled;
        AutoJumpHeight = 0f;

        AttackMoveSpeedMultiplier = DefaultAttackMoveSpeedMultiplier;
        ParryMoveSpeedMultiplier = DefaultParryMoveSpeedMultiplier;
        AimSnapTurnTime = DefaultAimSnapTurnTimeSeconds;

        DodgeDistance = RemakeDashDistanceMeters;
        DodgeDuration = RemakeDashDurationSeconds;
        DodgeIFrame = RemakeDashIFramesSeconds;
        DodgeCooldown = RemakeDashReuseLockoutSeconds;
        DashInputBuffer = RemakeDashInputBufferSeconds;
    }

    private void OnValidate()
    {
        MoveSpeed = Mathf.Max(0f, MoveSpeed);
        AccelerationTime = Mathf.Max(0.0001f, AccelerationTime);
        DecelerationTime = Mathf.Max(0.0001f, DecelerationTime);
        TurnSmoothTime = Mathf.Max(0f, TurnSmoothTime);

        SlopeLimit = Mathf.Clamp(SlopeLimit, 0f, 89f);
        StepOffset = Mathf.Max(0f, StepOffset);
        SkinWidth = Mathf.Max(0.0001f, SkinWidth);
        MinMoveDistance = Mathf.Max(0f, MinMoveDistance);
        AutoJumpHeight = Mathf.Max(0f, AutoJumpHeight);

        AttackMoveSpeedMultiplier = Mathf.Clamp01(AttackMoveSpeedMultiplier);
        ParryMoveSpeedMultiplier = Mathf.Clamp01(ParryMoveSpeedMultiplier);
        AimSnapTurnTime = Mathf.Max(0f, AimSnapTurnTime);

        DodgeDistance = Mathf.Max(0f, DodgeDistance);
        DodgeDuration = Mathf.Max(0.0001f, DodgeDuration);
        DodgeIFrame = Mathf.Max(0f, DodgeIFrame);
        DodgeCooldown = Mathf.Max(0f, DodgeCooldown);
        DashInputBuffer = Mathf.Max(0f, DashInputBuffer);

        // §4.2: gravity is acceleration and must pull downward.
        if (Gravity >= 0f)
        {
            Debug.LogWarning(
                $"[{nameof(PlayerMovementConfig)}] '{name}' Gravity must be negative acceleration " +
                $"(§4.2). Got {Gravity}. Clamping to {RemakeGravityMetersPerSecondSquared}.",
                this);
            Gravity = RemakeGravityMetersPerSecondSquared;
        }

        if (GroundStickVelocity > 0f)
            GroundStickVelocity = DefaultGroundStickVelocity;

        // §4.2 LOCK: Jump action disabled for the vertical slice.
        if (JumpEnabled)
        {
            Debug.LogWarning(
                $"[{nameof(PlayerMovementConfig)}] '{name}' JumpEnabled=true violates Remake §4.2 (Jump Disabled). Forcing false.",
                this);
            JumpEnabled = false;
        }

        if (!JumpEnabled && AutoJumpHeight > 0f)
            AutoJumpHeight = 0f;

        if (DodgeIFrame > DodgeDuration)
            DodgeIFrame = DodgeDuration;
    }
}
