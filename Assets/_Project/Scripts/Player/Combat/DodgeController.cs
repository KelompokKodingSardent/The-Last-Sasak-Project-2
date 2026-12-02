using System;
using UnityEngine;

/// <summary>
/// LEGACY Dodge facade — T-54 AdapterWrap (dash host merged into <see cref="ParryDodgeController"/>).
/// Perfect Dodge validation lands in T-55. Prefab script GUID preserved.
/// </summary>
[Obsolete("T-54: Use ParryDodgeController.TryDodge for dash. DodgeController only preserves prefab wiring.")]
[DefaultExecutionOrder(-19)]
public class DodgeController : MonoBehaviour
{
    ParryDodgeController authority;
    PlayerMotor motor;

    void Awake()
    {
        authority = GetComponent<ParryDodgeController>();
        if (authority == null)
            authority = gameObject.AddComponent<ParryDodgeController>();

        motor = GetComponent<PlayerMotor>();
        if (motor != null && motor.Config != null)
            authority.BindMovementConfig(motor.Config);
    }

    public void BindConfig(PlayerMovementConfig movementConfig)
    {
        authority?.BindMovementConfig(movementConfig);
    }

    public bool TryDodge()
    {
        return authority != null && authority.TryDodge();
    }
}
