using TheLastSasak.World.Budgets;
using TheLastSasak.World.Loot;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Legacy endless-arena pickup. Experience path bridges to <see cref="XpGem"/> / ExperienceSystem (T-90).
/// Souls kind is the legacy name for Dinar pickups (T-91).
/// </summary>
public class EndlessPickup : MonoBehaviour
{
    public enum Kind
    {
        /// <summary>Legacy enum name — awards Dinar (guaranteed encounter income).</summary>
        Souls,
        Experience,
        /// <summary>Explicit Dinar alias (same payload path as <see cref="Souls"/>).</summary>
        Dinar = Souls
    }

    public Kind kind = Kind.Souls;

    [FormerlySerializedAs("amount")]
    [SerializeField] private int payloadAmount = 1;

    /// <summary>Exact integer payload (Souls/Dinar or xpValue). Public for legacy directors.</summary>
    public int amount
    {
        get => payloadAmount;
        set => payloadAmount = Mathf.Max(0, value);
    }

    /// <summary>§28.3 exact XP gem value when <see cref="kind"/> is Experience.</summary>
    public int XpValue
    {
        get => payloadAmount;
        set => payloadAmount = Mathf.Max(0, value);
    }

    XpGem _xpGemBridge;

    void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    void Awake()
    {
        EnsureExperienceBridge();
    }

    void OnEnable()
    {
        EnsureExperienceBridge();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null || !other.CompareTag("Player"))
            return;

        // Experience collection is owned exclusively by XpGem to avoid double XP.
        if (kind == Kind.Experience)
            return;

        WaveDirector director = WaveDirector.Instance;
        if (director != null)
            director.Collect(kind, payloadAmount);

        CurrencyWallet.Instance?.AddGuaranteed(payloadAmount);

        LootSpawnBudget.ReleaseStatic(gameObject);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        LootSpawnBudget.ReleaseStatic(gameObject);
    }

    void EnsureExperienceBridge()
    {
        if (kind != Kind.Experience)
            return;

        _xpGemBridge = GetComponent<XpGem>();
        if (_xpGemBridge == null)
            _xpGemBridge = gameObject.AddComponent<XpGem>();

        _xpGemBridge.Initialize(payloadAmount, fromPool: false);
        ExperienceSystem.Instance?.TryRegisterActiveGem(_xpGemBridge);
    }

    /// <summary>Configure after runtime creation (WaveDirector greybox path).</summary>
    public void Configure(Kind pickupKind, int exactAmount)
    {
        kind = pickupKind;
        payloadAmount = Mathf.Max(0, exactAmount);
        if (kind == Kind.Experience)
            EnsureExperienceBridge();
    }
}
