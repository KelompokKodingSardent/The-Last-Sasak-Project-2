using System;
using UnityEngine;

/// <summary>
/// LEGACY stub — T-52. Attack input and timeline are owned by <see cref="PlayerCombatController"/>.
/// Prefab script GUID preserved; component may be removed after T-120 prefab pass.
/// </summary>
[Obsolete("T-52: PlayerAttack is retired. Use PlayerCombatController.")]
public class PlayerAttack : MonoBehaviour
{
    void Awake()
    {
        if (GetComponent<PlayerCombatController>() == null && GetComponent<AttackController>() == null)
        {
            Debug.LogWarning(
                $"[{nameof(PlayerAttack)}] on '{name}' has no PlayerCombatController. Add it on Player Root.",
                this);
        }

        enabled = false;
    }
}
