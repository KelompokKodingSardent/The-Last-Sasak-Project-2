using TheLastSasak.Player.Health;
using TheLastSasak.Systems.Progression;
using UnityEngine;

/// <summary>
/// Player death → GameEvents + §40.2 run wipe via <see cref="LoomMetaManager"/> (T-96).
/// Permanent Benang Takdir / Loom / unlocks / Memory Fragments persist through SaveService.
/// </summary>
public class PlayerDeathHandler : MonoBehaviour
{
    Health health;
    PlayerHealthComponent playerHealth;
    bool raised;

    void Awake()
    {
        health = GetComponent<Health>();
        playerHealth = GetComponent<PlayerHealthComponent>();
    }

    void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.OnDied += Handle;
        else if (health != null)
            health.OnDied += Handle;
    }

    void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnDied -= Handle;
        if (health != null)
            health.OnDied -= Handle;
    }

    void Handle()
    {
        if (raised)
            return;
        raised = true;
        GameEvents.RaisePlayerDied();

        LoomMetaManager loom = LoomMetaManager.Instance != null
            ? LoomMetaManager.Instance
            : FindFirstObjectByType<LoomMetaManager>();
        loom?.ApplyDeathPersistenceRules();
    }
}
