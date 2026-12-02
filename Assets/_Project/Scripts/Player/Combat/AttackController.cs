using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// LEGACY attack facade — T-52 AdapterWrap.
/// Timeline / hit resolution live on <see cref="PlayerCombatController"/>.
/// Keeps prefab-serialized Definition / AttackPoint / TargetMask (script GUID intact).
/// </summary>
[Obsolete("T-52: Use PlayerCombatController for attacks. AttackController only preserves prefab wiring.")]
[DefaultExecutionOrder(-40)]
public class AttackController : MonoBehaviour
{
    [FormerlySerializedAs("Definition")]
    public AttackDefinitionSO Definition;

    [FormerlySerializedAs("AttackPoint")]
    public Transform AttackPoint;

    [FormerlySerializedAs("TargetMask")]
    public LayerMask TargetMask;

    PlayerCombatController combat;

    public int CurrentComboStep => combat != null ? combat.CurrentComboStep : 0;
    public bool IsInComboWindow => combat != null && combat.IsInComboWindow;
    public bool CanChainNextAttack => combat != null && combat.CanChainNextAttack;
    public AttackDefinitionSO CurrentActiveDefinition =>
        combat != null ? combat.CurrentActiveDefinition : Definition;

    void Awake()
    {
        combat = GetComponent<PlayerCombatController>();
        if (combat == null)
            combat = gameObject.AddComponent<PlayerCombatController>();

        combat.BindLegacyAttackWiring(AttackPoint, TargetMask, Definition);
    }

    void OnValidate()
    {
        if (!Application.isPlaying)
            return;
        if (combat == null)
            combat = GetComponent<PlayerCombatController>();
        combat?.BindLegacyAttackWiring(AttackPoint, TargetMask, Definition);
    }

    public bool TryAttack()
    {
        return combat != null && combat.TryAttack();
    }

    public void CancelAttack()
    {
        combat?.CancelAttack();
    }
}
