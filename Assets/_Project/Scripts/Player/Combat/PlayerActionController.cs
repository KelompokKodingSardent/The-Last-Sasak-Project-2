using System;
using UnityEngine;

/// <summary>
/// Player action state enum shared by Motor / Facing / Dodge / Parry / Combat (T-52).
/// </summary>
public enum PlayerActionState
{
    Idle,
    Attacking,
    Parrying,
    Dodging,
    Dead
}

/// <summary>
/// LEGACY facade — T-52 / OWNERSHIP_MAP §7 SplitExtract.
/// Sole action-timeline authority is <see cref="PlayerCombatController"/>.
/// Prefab script GUID preserved; methods forward so Dodge/Parry/Equipment keep compiling.
/// </summary>
[Obsolete("T-52: Use PlayerCombatController as the sole action timeline authority.")]
[DefaultExecutionOrder(-50)]
public class PlayerActionController : MonoBehaviour, TheLastSasak.Items.Equipment.IWeaponSwitchGate
{
    PlayerCombatController combat;

    public PlayerActionState State =>
        combat != null ? combat.State : PlayerActionState.Idle;

    void Awake()
    {
        combat = GetComponent<PlayerCombatController>();
        if (combat == null)
            combat = gameObject.AddComponent<PlayerCombatController>();
    }

    public bool CanEnter(PlayerActionState next)
    {
        return combat != null && combat.CanEnter(next);
    }

    public bool CanSwitchWeapon()
    {
        return combat != null && combat.CanSwitchWeapon();
    }

    public bool CanChangeEquipment() => CanSwitchWeapon();

    public void SetState(PlayerActionState state)
    {
        combat?.SetState(state);
    }
}
