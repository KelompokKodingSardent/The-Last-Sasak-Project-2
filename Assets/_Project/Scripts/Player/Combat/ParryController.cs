using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// LEGACY Parry facade — T-54 AdapterWrap.
/// Timeline / resolve authority lives on <see cref="ParryDodgeController"/>.
/// Keeps prefab script GUID and FormerlySerializedAs fields intact.
/// </summary>
[Obsolete("T-54: Use ParryDodgeController for Parry. ParryController only preserves prefab wiring.")]
[DefaultExecutionOrder(-19)]
public class ParryController : MonoBehaviour
{
    [FormerlySerializedAs("ActiveDuration")]
    public float ActiveDuration = 0.2f;

    [FormerlySerializedAs("Recovery")]
    public float Recovery = 0.15f;

    [FormerlySerializedAs("BaseParryStagger")]
    public float BaseParryStagger = 15f;

    ParryDodgeController authority;

    void Awake()
    {
        authority = GetComponent<ParryDodgeController>();
        if (authority == null)
            authority = gameObject.AddComponent<ParryDodgeController>();
    }

    public bool TryParry()
    {
        return authority != null && authority.TryParry();
    }

    /// <summary>
    /// Legacy Perfect-Parry success hook used by older DamageResolver paths.
    /// </summary>
    public void OnParrySuccess(GameObject instigator)
    {
        authority?.NotifyLegacyParrySuccess(instigator);
    }
}
