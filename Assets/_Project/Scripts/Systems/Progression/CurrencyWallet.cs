using System;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Loot;
using TheLastSasak.Progression;
using TheLastSasak.Systems.Save;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// In-run Dinar wallet (Re-make §29 / T-91). Primary currency is Dinar.
/// Distinguishes Guaranteed vs Optional income (§29.3); Greed Bell is Optional.
/// Legacy <see cref="SoulsCoin"/> aliases remain for prefab / caller cutover.
/// </summary>
public class CurrencyWallet : MonoBehaviour, ICurrencyReceiver, ISaveableSystem
{
    public enum DinarIncomeKind : byte
    {
        /// <summary>Normal expected encounter path (§29.3 Guaranteed).</summary>
        Guaranteed = 0,
        /// <summary>Optional activities (Greed Bell, etc.) — excluded from guaranteed budget.</summary>
        Optional = 1
    }

    public static CurrencyWallet Instance { get; private set; }

    public static event Action<int> OnDinarChanged;
    public static event Action<int, DinarIncomeKind> OnDinarAdded;

    [Header("Remake Config (T-22)")]
    [SerializeField] private DinarEconomyConfigSO economyConfig;
    [SerializeField] private CurrencyDefinitionSO currencyDefinition;

    [Header("Runtime (read-only in play)")]
    [FormerlySerializedAs("SoulsCoin")]
    [SerializeField] private int dinar;

    [SerializeField] private int guaranteedEarnedThisRun;
    [SerializeField] private int optionalEarnedThisRun;
    [SerializeField] private int spentThisRun;

    /// <summary>Current run Dinar balance.</summary>
    public int Dinar => dinar;

    /// <summary>Legacy alias for <see cref="Dinar"/> (diagnostics / prefab cutover).</summary>
    public int SoulsCoin => dinar;

    public int GuaranteedEarnedThisRun => guaranteedEarnedThisRun;
    public int OptionalEarnedThisRun => optionalEarnedThisRun;
    public int SpentThisRun => spentThisRun;
    public int TotalEarnedThisRun => guaranteedEarnedThisRun + optionalEarnedThisRun;
    public DinarEconomyConfigSO EconomyConfig => economyConfig;
    public CurrencyDefinitionSO CurrencyDefinition => currencyDefinition;

    /// <summary>HUD / UI label — always "Dinar" for remake.</summary>
    public string CurrencyDisplayName =>
        currencyDefinition != null ? currencyDefinition.RemakeDisplayName : CurrencyDefinitionSO.RemakeDinarDisplayName;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        dinar = Mathf.Max(0, dinar);
    }

    private void OnEnable()
    {
        TryRegisterSaveable();
    }

    private void Start()
    {
        TryRegisterSaveable();
    }

    private void OnDisable()
    {
        if (SaveService.Instance != null)
            SaveService.Instance.UnregisterSaveable(this);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void TryRegisterSaveable()
    {
        SaveService save = SaveService.Instance != null
            ? SaveService.Instance
            : FindFirstObjectByType<SaveService>();

        if (save != null)
            save.RegisterSaveable(this);
    }

    public void BindEconomyConfig(DinarEconomyConfigSO config) => economyConfig = config;

    public void BindCurrencyDefinition(CurrencyDefinitionSO definition) => currencyDefinition = definition;

    public void WriteToSave(TLS_SaveData data)
    {
        if (data == null)
            return;

        data.EnsureValidStructure();
        // Run Dinar is transient (§40.3). Persist 0 so death / hub load does not restore run wallet.
        data.CurrencyData.Souls = 0;
        data.CurrencyData.Dinar = 0;
    }

    public void ReadFromSave(TLS_SaveData data)
    {
        if (data == null)
            return;

        data.EnsureValidStructure();
        // Run wallet starts empty each load; permanent meta currency is Loom / Benang (T-96).
        Set(0);
        guaranteedEarnedThisRun = 0;
        optionalEarnedThisRun = 0;
        spentThisRun = 0;
    }

    public void Set(int amount)
    {
        dinar = Mathf.Max(0, amount);
        RaiseChanged();
    }

    public void AddCurrency(int amount) => Add(amount, DinarIncomeKind.Guaranteed);

    public void Add(int amount) => Add(amount, DinarIncomeKind.Guaranteed);

    /// <summary>Add Dinar with Guaranteed vs Optional accounting (§29.3).</summary>
    public void Add(int amount, DinarIncomeKind kind)
    {
        if (amount <= 0)
            return;

        dinar += amount;
        if (kind == DinarIncomeKind.Optional)
            optionalEarnedThisRun += amount;
        else
            guaranteedEarnedThisRun += amount;

        OnDinarAdded?.Invoke(amount, kind);
        RaiseChanged();
    }

    /// <summary>Greed Bell / optional event reward — never counted as guaranteed baseline.</summary>
    public void AddOptional(int amount) => Add(amount, DinarIncomeKind.Optional);

    /// <summary>Normal encounter / vendor-path income.</summary>
    public void AddGuaranteed(int amount) => Add(amount, DinarIncomeKind.Guaranteed);

    public bool CanAfford(int amount) => amount >= 0 && dinar >= amount;

    public bool Spend(int amount)
    {
        if (amount <= 0 || dinar < amount)
            return false;

        dinar -= amount;
        spentThisRun += amount;
        RaiseChanged();
        return true;
    }

    public bool TrySpend(int amount) => Spend(amount);

    /// <summary>§29.3 — true when balance can cover Stamp + Heal combined cost.</summary>
    public bool CanAffordStampAndHeal()
    {
        int combined = economyConfig != null
            ? economyConfig.VendorCombinedStampAndHealCost
            : DinarEconomyConfigSO.RemakeVendorCombinedStampAndHealCost;
        return dinar >= combined;
    }

    /// <summary>
    /// Guaranteed earnings only (excludes Optional / Greed Bell).
    /// Used for budget validation against zone expected ranges.
    /// </summary>
    public int GetGuaranteedIncomeForBudgetCheck() => guaranteedEarnedThisRun;

    public bool IsGuaranteedIncomeWithinZoneRange(Vector2Int range)
    {
        int min = Mathf.Min(range.x, range.y);
        int max = Mathf.Max(range.x, range.y);
        return guaranteedEarnedThisRun >= min && guaranteedEarnedThisRun <= max;
    }

    public void ResetRun()
    {
        dinar = 0;
        guaranteedEarnedThisRun = 0;
        optionalEarnedThisRun = 0;
        spentThisRun = 0;
        RaiseChanged();
    }

    void RaiseChanged()
    {
        GameEvents.RaiseCurrencyChanged(dinar);
        OnDinarChanged?.Invoke(dinar);
    }
}
