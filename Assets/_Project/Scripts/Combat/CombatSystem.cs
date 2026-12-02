using UnityEngine;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Player.Stats;

public class CombatSystem : MonoBehaviour
{
    public static CombatSystem Instance { get; private set; }

    CombatResolver resolver;
    int nextAttackId = 1;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        resolver = GetComponent<CombatResolver>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public int NextAttackId()
    {
        return nextAttackId++;
    }

    public DamageResult ApplyDamage(IDamageable target, DamageInfo info)
    {
        if (target == null)
            return DamageResult.Ignored;

        if (resolver != null)
            return resolver.Resolve(target, info);

        return target.TakeDamage(info);
    }

    public DamageResult ApplyDamage(Collider targetCollider, DamageInfo info)
    {
        if (targetCollider == null)
            return DamageResult.Ignored;

        IDamageable damageable = targetCollider.GetComponentInParent<IDamageable>();
        return ApplyDamage(damageable, info);
    }

    public DamageResult ApplyDamage(GameObject targetObject, DamageInfo info)
    {
        if (targetObject == null)
            return DamageResult.Ignored;

        IDamageable damageable = targetObject.GetComponentInParent<IDamageable>();
        return ApplyDamage(damageable, info);
    }
}
