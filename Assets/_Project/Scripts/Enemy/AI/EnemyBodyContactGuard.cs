using TheLastSasak.Player.Health;
using UnityEngine;

/// <summary>
/// §2.3 / T-63 soft-separation companion — documents and hard-fails any attempt to deal
/// body-contact damage from enemy Root colliders. Attach on enemy Root (logic) next to
/// <see cref="EnemyMovement"/>. Collision callbacks never write HP.
/// </summary>
[DisallowMultipleComponent]
public sealed class EnemyBodyContactGuard : MonoBehaviour
{
    [SerializeField] bool logForbiddenContactAttempts;

    void OnCollisionEnter(Collision collision) => RejectBodyContact(collision != null ? collision.collider : null);
    void OnCollisionStay(Collision collision) => RejectBodyContact(collision != null ? collision.collider : null);
    void OnTriggerEnter(Collider other) => RejectBodyContact(other);
    void OnTriggerStay(Collider other) => RejectBodyContact(other);

    void RejectBodyContact(Collider other)
    {
        if (other == null)
            return;

        // Body / trigger overlap with the player must never author damage (§2.3).
        // Soft separation is owned by EnemyMovement; attacks use Active Hitboxes only.
        if (!logForbiddenContactAttempts)
            return;

        if (other.GetComponentInParent<PlayerHealthComponent>() == null)
            return;

        Debug.LogWarning(
            $"[EnemyBodyContactGuard] '{name}' overlapped Player via body collider — " +
            "no damage applied (§2.3 Zero Body-Contact Damage).",
            this);
    }
}
