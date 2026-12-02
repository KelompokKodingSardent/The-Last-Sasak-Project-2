using System;
using UnityEngine;

/// <summary>
/// LEGACY parallel movement authority — deprecated by T-50 / OWNERSHIP_MAP §7.
/// <see cref="PlayerMotor"/> is the sole CharacterController positional owner (§4.1 / §47 #7).
/// This component no longer calls <c>CharacterController.Move</c>. It only forwards
/// cutscene lock state to <see cref="PlayerMotor.SetMovementEnabled"/>.
/// Prefab/scene refs keep working via preserved script GUID; remove after grep-zero.
/// </summary>
[Obsolete("T-50: Use PlayerMotor as the sole positional authority. PlayerMovement is an AdapterWrap facade.")]
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Legacy (unused — Motor owns locomotion)")]
    public float moveSpeed = 8f;
    public float turnSmoothTime = 0.1f;
    public float gravity = -9.81f;

    [Header("State")]
    public bool canMove = true;

    PlayerMotor motor;

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        if (motor == null)
        {
            Debug.LogError(
                $"[{nameof(PlayerMovement)}] on '{name}' has no {nameof(PlayerMotor)}. " +
                "Add PlayerMotor — this legacy component no longer owns CharacterController.Move.",
                this);
        }
    }

    void Start()
    {
        SyncMotorLock();
    }

    /// <summary>
    /// Cutscene / sequence lock. Forwards to <see cref="PlayerMotor.SetMovementEnabled"/>.
    /// </summary>
    public void SetMovementState(bool state)
    {
        canMove = state;
        SyncMotorLock();
    }

    void OnValidate()
    {
        // Keep Inspector toggle in sync when Motor already exists on the same Root.
        if (!Application.isPlaying)
            return;

        if (motor == null)
            motor = GetComponent<PlayerMotor>();
        SyncMotorLock();
    }

    void LateUpdate()
    {
        // If something flips canMove at runtime without SetMovementState, stay consistent with Motor.
        if (motor == null)
            return;

        if (motor.CanMove != canMove)
            motor.SetMovementEnabled(canMove);
    }

    void SyncMotorLock()
    {
        if (motor != null)
            motor.SetMovementEnabled(canMove);
    }
}
