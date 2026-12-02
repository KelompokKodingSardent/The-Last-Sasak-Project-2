using UnityEngine;
using TheLastSasak.Player.Stats;

/// <summary>
/// Sole player positional authority (Re-make §4.1–4.4 / §47 #7 / T-50).
/// All player world displacement must go through <see cref="CharacterController.Move"/>.
/// Other systems may request dash/impulse via public APIs — never write <c>transform.position</c>.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    const float MoveInputDeadzoneSqr = 0.01f;

    /// <summary>Badik / authorized attack micro-lunge max target angle (Re-make §4.7).</summary>
    public const float MicroLungeMaxTargetAngleDegrees = 45f;

    /// <summary>Badik / authorized attack micro-lunge max target distance (Re-make §4.7).</summary>
    public const float MicroLungeMaxTargetDistanceMeters = 2.2f;

    public PlayerMovementConfig Config;
    public bool CanMove = true;

    CharacterController controller;
    PlayerInputReader input;
    PlayerFacingController facing;
    PlayerCombatController combat;
    PlayerStatController stats;

    float velocityY;
    Vector3 planarVelocity;
    Vector3 dashVelocity;
    float dashTimeRemaining;
    Vector3 impulseVelocity;
    float impulseTimeRemaining;
    CollisionFlags lastCollisionFlags;

    public bool IsGrounded => controller != null && controller.isGrounded;
    public Vector3 PlanarVelocity => planarVelocity;
    public float VerticalVelocity => velocityY;
    public bool IsDashing => dashTimeRemaining > 0f;
    public CollisionFlags LastCollisionFlags => lastCollisionFlags;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        input = GetComponent<PlayerInputReader>();
        facing = GetComponent<PlayerFacingController>();
        combat = GetComponent<PlayerCombatController>();
        stats = GetComponent<PlayerStatController>();

        if (Config == null)
            Config = PlayerMovementConfig.CreateRuntime();

        ApplyControllerSettings();
    }

    void OnValidate()
    {
        if (controller == null)
            controller = GetComponent<CharacterController>();
        if (Config != null && controller != null)
            ApplyControllerSettings();
    }

    /// <summary>
    /// Applies slope / step / skin / min-move from <see cref="PlayerMovementConfig"/> (§4.2 TUNING).
    /// </summary>
    public void ApplyControllerSettings()
    {
        if (controller == null || Config == null)
            return;

        Config.ApplyToCharacterController(controller);
    }

    /// <summary>
    /// Requests a dash displacement handled exclusively by this motor (§5.1 / T-55).
    /// <paramref name="worldDelta"/> is the intended travel vector (meters); duration drives average speed.
    /// Capsule shortening against walls is inherent to <see cref="CharacterController.Move"/>;
    /// side collisions cancel remaining dash time so travel stops against blockers.
    /// </summary>
    public void AddDash(Vector3 worldDelta, float duration)
    {
        duration = Mathf.Max(0.05f, duration);
        worldDelta.y = 0f;
        dashVelocity = worldDelta / duration;
        dashTimeRemaining = duration;
    }

    /// <summary>
    /// Applies a short planar/world impulse (attack lunge, knock feedback). Routed through Move only.
    /// </summary>
    public void ApplyImpulse(Vector3 worldVelocity, float duration)
    {
        duration = Mathf.Max(0.02f, duration);
        worldVelocity.y = 0f;
        impulseVelocity = worldVelocity;
        impulseTimeRemaining = duration;
    }

    /// <summary>
    /// Authorized attack micro-lunge displacement (§4.7 / §6.2 <c>lungeDistance</c>).
    /// Sole movement authority — callers supply planar direction + distance; this motor owns Move.
    /// Distance is clamped to <see cref="MicroLungeMaxTargetDistanceMeters"/> for safety.
    /// </summary>
    public void ApplyAuthorizedLunge(Vector3 planarDirection, float distanceMeters, float durationSeconds)
    {
        planarDirection.y = 0f;
        if (planarDirection.sqrMagnitude < 0.0001f)
            return;

        float distance = Mathf.Clamp(distanceMeters, 0f, MicroLungeMaxTargetDistanceMeters);
        if (distance <= 0.001f)
            return;

        float duration = Mathf.Clamp(durationSeconds, 0.02f, 0.18f);
        Vector3 velocity = planarDirection.normalized * (distance / duration);
        ApplyImpulse(velocity, duration);
    }

    /// <summary>
    /// True when <paramref name="worldDirectionFromPlayer"/> is inside the §4.7 front cone
    /// (angle ≤ 45°, never behind). Distance is not checked here.
    /// </summary>
    public static bool IsValidMicroLungeAimDirection(Vector3 facingPlanar, Vector3 worldDirectionFromPlayer)
    {
        facingPlanar.y = 0f;
        worldDirectionFromPlayer.y = 0f;
        if (facingPlanar.sqrMagnitude < 0.0001f || worldDirectionFromPlayer.sqrMagnitude < 0.0001f)
            return false;

        float angle = Vector3.Angle(facingPlanar, worldDirectionFromPlayer);
        if (angle > MicroLungeMaxTargetAngleDegrees)
            return false;

        // Behind check — reject any aim with negative forward dot.
        return Vector3.Dot(facingPlanar.normalized, worldDirectionFromPlayer.normalized) > 0f;
    }

    /// <summary>Cancels an in-progress dash without clearing normal locomotion state.</summary>
    public void CancelDash()
    {
        dashTimeRemaining = 0f;
        dashVelocity = Vector3.zero;
    }

    /// <summary>Cancels residual impulse velocity.</summary>
    public void CancelImpulse()
    {
        impulseTimeRemaining = 0f;
        impulseVelocity = Vector3.zero;
    }

    /// <summary>
    /// Locks/unlocks locomotion input. Dash/impulse/gravity still simulate.
    /// Prefer this over writing <see cref="CanMove"/> from parallel movement scripts.
    /// </summary>
    public void SetMovementEnabled(bool enabled)
    {
        CanMove = enabled;
    }

    void Update()
    {
        if (controller == null)
            return;

        if (!controller.enabled)
            return;

        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        Vector3 motion = Vector3.zero;

        if (IsDashing)
        {
            motion += dashVelocity * dt;
            dashTimeRemaining -= dt;
            if (dashTimeRemaining <= 0f)
            {
                dashTimeRemaining = 0f;
                dashVelocity = Vector3.zero;
            }

            // Preserve planar read for animators during dash.
            planarVelocity = new Vector3(dashVelocity.x, 0f, dashVelocity.z);
        }
        else
        {
            if (impulseTimeRemaining > 0f)
            {
                motion += impulseVelocity * dt;
                impulseTimeRemaining -= dt;
                if (impulseTimeRemaining <= 0f)
                {
                    impulseTimeRemaining = 0f;
                    impulseVelocity = Vector3.zero;
                }
            }

            UpdatePlanarLocomotion(dt);
            motion += planarVelocity * dt;
        }

        IntegrateGravity(dt);
        motion += Vector3.up * (velocityY * dt);

        bool wasDashing = IsDashing;
        lastCollisionFlags = controller.Move(motion);

        // §5.1 — capsule collision shortens/stops dash against walls/pillars.
        if (wasDashing && (lastCollisionFlags & CollisionFlags.Sides) != 0)
            CancelDash();

        // After Move, re-sync grounded stick so next frame starts clean if we landed.
        if ((lastCollisionFlags & CollisionFlags.Below) != 0 && velocityY < 0f && Config != null)
            velocityY = Config.ResolveGroundedVerticalVelocity(velocityY);
    }

    void UpdatePlanarLocomotion(float dt)
    {
        float topSpeed = ResolveTopSpeed();
        float speedMultiplier = GetActionSpeedMultiplier();
        float targetSpeed = topSpeed * speedMultiplier;

        Vector3 desiredVelocity = Vector3.zero;

        if (CanMove && input != null)
        {
            Vector2 moveInput = PlayerMovementConfig.NormalizeMovementInput(input.Move);
            if (moveInput.sqrMagnitude > MoveInputDeadzoneSqr)
            {
                Vector3 moveDir = facing != null
                    ? facing.GetCameraRelativeMove(moveInput)
                    : new Vector3(moveInput.x, 0f, moveInput.y);

                moveDir = PlayerMovementConfig.NormalizePlanarMovementInput(moveDir);
                desiredVelocity = moveDir * targetSpeed;
            }
        }

        bool hasDesired = desiredVelocity.sqrMagnitude > 0.0001f;
        float rate = hasDesired
            ? (Config != null ? Config.ComputeAccelerationRate() : targetSpeed / 0.05f)
            : (Config != null ? Config.ComputeDecelerationRate() : topSpeed / 0.06f);

        // Scale accel/decel with combat move-speed multipliers so Attack/Parry still feel snappy.
        if (hasDesired && speedMultiplier > 0.0001f && speedMultiplier < 0.999f)
            rate *= speedMultiplier;

        planarVelocity = Vector3.MoveTowards(planarVelocity, desiredVelocity, rate * dt);

        // Kill residual micro-velocity when fully decelerated.
        if (!hasDesired && planarVelocity.sqrMagnitude < 0.0001f)
            planarVelocity = Vector3.zero;
    }

    void IntegrateGravity(float dt)
    {
        float gravity = Config != null ? Config.Gravity : PlayerMovementConfig.RemakeGravityMetersPerSecondSquared;

        if (controller.isGrounded)
        {
            if (Config != null)
                velocityY = Config.ResolveGroundedVerticalVelocity(velocityY);
            else if (velocityY < 0f)
                velocityY = PlayerMovementConfig.DefaultGroundStickVelocity;
        }

        // Gravity is acceleration (§4.2). Jump / auto-jump boosts are forbidden when JumpEnabled=false.
        velocityY += gravity * dt;

        // Remake §4.2 LOCK — no jump action. Legacy AutoJumpHeight path removed from Update.
        // (TryAutoJump deleted; JumpEnabled is forced false on the SO.)
    }

    float ResolveTopSpeed()
    {
        if (stats != null && stats.FinalMoveSpeed > 0.01f)
            return stats.FinalMoveSpeed;

        if (Config != null)
            return Config.TopSpeed;

        return PlayerMovementConfig.RemakeTopSpeedMetersPerSecond;
    }

    float GetActionSpeedMultiplier()
    {
        if (combat == null || Config == null)
            return 1f;

        switch (combat.State)
        {
            case PlayerActionState.Attacking:
                return Config.AttackMoveSpeedMultiplier;
            case PlayerActionState.Parrying:
                return Config.ParryMoveSpeedMultiplier;
            default:
                return 1f;
        }
    }
}
