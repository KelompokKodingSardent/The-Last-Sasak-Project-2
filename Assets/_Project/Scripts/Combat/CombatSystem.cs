using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Thin facade over <see cref="DamageResolver"/> (T-33 AdapterWrap).
/// Never applies HP directly — all paths forward to the resolver.
/// </summary>
public class CombatSystem : MonoBehaviour
{
    public static CombatSystem Instance { get; private set; }

    [FormerlySerializedAs("resolver")]
    [SerializeField] private DamageResolver damageResolver;

    int nextAttackId = 1;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        if (damageResolver == null)
            damageResolver = GetComponent<DamageResolver>();

        if (damageResolver == null)
            damageResolver = DamageResolver.Instance;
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
        DamageResolver resolver = GetResolver();
        if (resolver == null)
        {
            Debug.LogError("[CombatSystem] DamageResolver missing — HP write blocked (§11.1).");
            return DamageResult.Ignored;
        }

        return resolver.Resolve(target, info);
    }

    public DamageResult ApplyDamage(Collider targetCollider, DamageInfo info)
    {
        if (targetCollider == null)
            return DamageResult.Ignored;

        DamageResolver resolver = GetResolver();
        if (resolver == null)
        {
            Debug.LogError("[CombatSystem] DamageResolver missing — HP write blocked (§11.1).");
            return DamageResult.Ignored;
        }

        return resolver.Resolve(targetCollider, info);
    }

    public DamageResult ApplyDamage(GameObject targetObject, DamageInfo info)
    {
        if (targetObject == null)
            return DamageResult.Ignored;

        DamageResolver resolver = GetResolver();
        if (resolver == null)
        {
            Debug.LogError("[CombatSystem] DamageResolver missing — HP write blocked (§11.1).");
            return DamageResult.Ignored;
        }

        return resolver.Resolve(targetObject, info);
    }

    private DamageResolver GetResolver()
    {
        if (damageResolver != null)
            return damageResolver;

        damageResolver = GetComponent<DamageResolver>();
        if (damageResolver == null)
            damageResolver = DamageResolver.Instance;

        return damageResolver;
    }
}
