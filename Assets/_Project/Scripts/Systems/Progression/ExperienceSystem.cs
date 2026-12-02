using System;
using System.Collections.Generic;
using TheLastSasak.Items.Loot;
using TheLastSasak.Progression;
using TheLastSasak.World.Budgets;
using TheLastSasak.World.Loot;
using TheLastSasak.World.Spatial;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Run XP / level authority (Re-make §28.1–28.4 / T-90).
/// Formula from <see cref="XpProgressionConfigSO"/>; gem hard-cap/merge via
/// <see cref="LootSpawnBudget"/> + <see cref="SpatialGrid2D"/>. PoolManager is acquisition only.
/// </summary>
public class ExperienceSystem : MonoBehaviour, IExperienceReceiver
{
    public const float DefaultXpGemMergeRadiusMeters = 8f;

    public static ExperienceSystem Instance { get; private set; }

    public static event Action<int> OnLevelUp;
    public static event Action<int, int, int> OnExperienceChangedDetailed;

    [Header("Remake Config (T-22)")]
    [SerializeField] private XpProgressionConfigSO progressionConfig;

    [Header("XP Gem Spawning")]
    [SerializeField] private GameObject xpGemPrefab;
    [SerializeField] private float xpGemMergeRadiusMeters = DefaultXpGemMergeRadiusMeters;
    [SerializeField] private bool preferPooledGems = true;

    [Header("Legacy Inspector")]
    [FormerlySerializedAs("ExpPerLevel")]
    [Min(1)]
    [Tooltip("Legacy fallback only when progressionConfig is null. Prefer CFG-VS_XpProgression.")]
    [SerializeField] private int expPerLevelFallback = XpProgressionConfigSO.RemakeXpBase;

    [Obsolete("Use ExperienceToNextLevel / XpProgressionConfigSO.GetXpToNextLevel.")]
    public int ExpPerLevel
    {
        get => GetXpToNextLevel(Level);
        set => expPerLevelFallback = Mathf.Max(1, value);
    }

    /// <summary>XP accumulated toward the next level (not cumulative).</summary>
    public int CurrentExp { get; private set; }

    /// <summary>Current run level (starts at 1).</summary>
    public int Level { get; private set; } = 1;

    /// <summary>Total XP earned this run (gems + direct awards).</summary>
    public int CumulativeXp { get; private set; }

    public int ExperienceToNextLevel => GetXpToNextLevel(Level);
    public int XpIntoCurrentLevel => CurrentExp;
    public int ActiveXpGemCount => _gemsById.Count;
    public XpProgressionConfigSO ProgressionConfig => progressionConfig;
    public SpatialGrid2D GemSpatialGrid => _gemGrid;

    readonly Dictionary<int, XpGem> _gemsById = new Dictionary<int, XpGem>(128);
    SpatialGrid2D _gemGrid;
    bool _bossXpUnlocked;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        expPerLevelFallback = Mathf.Max(1, expPerLevelFallback);
        _gemGrid = SpatialGrid2D.CreateForXpGemMerge();
        xpGemMergeRadiusMeters = Mathf.Max(0.1f, xpGemMergeRadiusMeters);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        _gemsById.Clear();
        _gemGrid?.Clear();
    }

    public void BindProgressionConfig(XpProgressionConfigSO config)
    {
        progressionConfig = config;
    }

    public void BindXpGemPrefab(GameObject prefab)
    {
        xpGemPrefab = prefab;
    }

    /// <summary>
    /// §28.2 Boss XP is awarded only after Boss defeat.
    /// Call when the vertical-slice Boss is defeated (or on arena clear that includes Boss).
    /// </summary>
    public void UnlockBossXpAwards()
    {
        _bossXpUnlocked = true;
    }

    public void LockBossXpAwardsForNewRun()
    {
        _bossXpUnlocked = false;
    }

    public bool CanAwardBossXp()
    {
        if (progressionConfig != null && !progressionConfig.BossXpAwardedOnlyAfterDefeat)
            return true;
        return _bossXpUnlocked;
    }

    public int GetXpToNextLevel(int currentLevel)
    {
        if (progressionConfig != null)
            return progressionConfig.GetXpToNextLevel(currentLevel);

        int level = Mathf.Max(1, currentLevel);
        return Mathf.Max(1, XpProgressionConfigSO.RemakeXpBase + (level * XpProgressionConfigSO.RemakeXpPerLevel));
    }

    public int GetCumulativeXpForLevel(int targetLevel)
    {
        if (progressionConfig != null)
            return progressionConfig.GetCumulativeXpForLevel(targetLevel);

        int level = Mathf.Max(1, targetLevel);
        if (level <= 1)
            return 0;

        int cumulative = 0;
        for (int l = 1; l < level; l++)
            cumulative += GetXpToNextLevel(l);
        return cumulative;
    }

    public void AddExperience(int amount) => Add(amount);

    public void Add(int amount)
    {
        if (amount <= 0)
            return;

        CumulativeXp += amount;
        CurrentExp += amount;

        int leveled = 0;
        while (true)
        {
            int threshold = GetXpToNextLevel(Level);
            if (CurrentExp < threshold)
                break;

            CurrentExp -= threshold;
            Level++;
            leveled++;
            OnLevelUp?.Invoke(Level);
            GameEvents.RaiseLevelUp(Level);
        }

        RaiseChanged();
        if (leveled > 0)
            OnExperienceChangedDetailed?.Invoke(CurrentExp, Level, ExperienceToNextLevel);
    }

    /// <summary>
    /// Award XP from a defeated enemy. Boss XP is gated until <see cref="UnlockBossXpAwards"/>.
    /// Spawns a dynamic XP gem (with §28.4 overflow merge) instead of direct add when possible.
    /// </summary>
    public bool TryAwardEnemyXp(Vector3 worldPosition, int xpValue, bool isBoss)
    {
        int value = Mathf.Max(0, xpValue);
        if (value <= 0)
            return false;

        if (isBoss)
        {
            // §28.2 — Boss XP is awarded only after Boss defeat (death == defeat).
            UnlockBossXpAwards();
        }

        return TrySpawnXpGem(worldPosition, value) != XpGemSpawnResult.Failed;
    }

    public enum XpGemSpawnResult
    {
        Failed = 0,
        Spawned = 1,
        Merged = 2,
        BankedDirect = 3
    }

    /// <summary>
    /// §28.3 / §28.4 — spawn an exact-integer XP gem, overflow-merge at ≥120 active, never lose XP.
    /// </summary>
    public XpGemSpawnResult TrySpawnXpGem(Vector3 worldPosition, int xpValue)
    {
        int value = Mathf.Max(0, xpValue);
        if (value <= 0)
            return XpGemSpawnResult.Failed;

        int active = ResolveActiveGemCount();
        int mergeThreshold = progressionConfig != null
            ? progressionConfig.XpGemMergeThreshold
            : XpProgressionConfigSO.RemakeXpGemMergeThreshold;
        int hardCap = progressionConfig != null
            ? progressionConfig.XpGemHardCap
            : XpProgressionConfigSO.RemakeXpGemHardCap;

        bool mustMerge = active >= mergeThreshold;
        bool atHardCap = active >= hardCap
                         || !LootSpawnBudget.TryAuthorizeStatic(LootSpawnBudget.LootCategory.XpGem, out _);

        if (mustMerge || atHardCap)
        {
            if (TryMergeIntoExisting(worldPosition, value, allowAnyDistance: atHardCap))
                return XpGemSpawnResult.Merged;

            if (atHardCap)
            {
                // Hard cap with no merge target — bank exact integer XP so none is lost.
                Add(value);
                return XpGemSpawnResult.BankedDirect;
            }
            // Below hard cap but merge preferred and no nearby target — fall through to spawn.
        }

        if (!TryCreateAndRegisterGem(worldPosition, value, out _))
        {
            if (TryMergeIntoExisting(worldPosition, value, allowAnyDistance: true))
                return XpGemSpawnResult.Merged;

            Add(value);
            return XpGemSpawnResult.BankedDirect;
        }

        return XpGemSpawnResult.Spawned;
    }

    public bool TryRegisterActiveGem(XpGem gem)
    {
        if (gem == null)
            return false;

        int id = gem.SpatialId;
        if (!_gemsById.ContainsKey(id))
        {
            if (!LootSpawnBudget.TryRegisterStatic(gem.gameObject, LootSpawnBudget.LootCategory.XpGem))
                return false;
        }

        _gemsById[id] = gem;
        if (_gemGrid == null)
            _gemGrid = SpatialGrid2D.CreateForXpGemMerge();
        _gemGrid.Insert(id, gem.transform.position);
        gem.MarkRegistered();
        return true;
    }

    public void UnregisterActiveGem(XpGem gem)
    {
        if (gem == null)
            return;

        int id = gem.SpatialId;
        _gemsById.Remove(id);
        _gemGrid?.Remove(id);
        LootSpawnBudget.ReleaseStatic(gem.gameObject);
    }

    public void NotifyGemMoved(XpGem gem)
    {
        if (gem == null || _gemGrid == null)
            return;
        if (!_gemsById.ContainsKey(gem.SpatialId))
            return;
        _gemGrid.Update(gem.SpatialId, gem.transform.position);
    }

    public bool TryGetGem(int spatialId, out XpGem gem) => _gemsById.TryGetValue(spatialId, out gem);

    public void CollectGem(XpGem gem)
    {
        if (gem == null || gem.XpValue <= 0)
            return;

        int value = gem.XpValue;
        gem.ConsumeForCollection();
        UnregisterActiveGem(gem);
        Add(value);
        gem.DespawnAfterCollect();
    }

    public void ResetRun()
    {
        CurrentExp = 0;
        Level = 1;
        CumulativeXp = 0;
        _bossXpUnlocked = false;
        ClearAllGems();
        RaiseChanged();
    }

    public void ClearAllGems()
    {
        if (_gemsById.Count == 0)
        {
            _gemGrid?.Clear();
            return;
        }

        List<XpGem> snapshot = new List<XpGem>(_gemsById.Values);
        _gemsById.Clear();
        _gemGrid?.Clear();

        for (int i = 0; i < snapshot.Count; i++)
        {
            XpGem gem = snapshot[i];
            if (gem == null)
                continue;
            LootSpawnBudget.ReleaseStatic(gem.gameObject);
            gem.ForceDespawn();
        }
    }

    int ResolveActiveGemCount()
    {
        if (LootSpawnBudget.Instance != null)
            return Mathf.Max(LootSpawnBudget.Instance.ActiveXpGemCount, _gemsById.Count);
        return _gemsById.Count;
    }

    bool TryMergeIntoExisting(Vector3 worldPosition, int xpValue, bool allowAnyDistance)
    {
        if (_gemGrid == null || _gemGrid.Count == 0 || _gemsById.Count == 0)
            return false;

        SpatialQueryHit hit;
        bool found = allowAnyDistance
            ? _gemGrid.TryFindNearest(worldPosition, float.MaxValue, out hit)
            : _gemGrid.TryFindXpGemMergeTarget(worldPosition, xpGemMergeRadiusMeters, out hit);

        if (!found)
            return false;

        if (!_gemsById.TryGetValue(hit.Id, out XpGem target) || target == null)
            return false;

        target.AddXpValue(xpValue);
        return true;
    }

    bool TryCreateAndRegisterGem(Vector3 worldPosition, int xpValue, out XpGem gem)
    {
        gem = null;

        if (!LootSpawnBudget.TryAuthorizeStatic(LootSpawnBudget.LootCategory.XpGem, out _))
            return false;

        GameObject instance = null;
        bool pooled = false;

        if (preferPooledGems && xpGemPrefab != null && PoolManager.Instance != null)
        {
            instance = PoolManager.Instance.Get(xpGemPrefab, worldPosition, Quaternion.identity);
            pooled = instance != null;
        }

        if (instance == null && xpGemPrefab != null)
        {
            instance = Instantiate(xpGemPrefab, worldPosition, Quaternion.identity);
        }

        if (instance == null)
        {
            instance = XpGem.CreateRuntimeGreybox(worldPosition, xpValue);
        }

        if (instance == null)
            return false;

        gem = instance.GetComponent<XpGem>();
        if (gem == null)
            gem = instance.AddComponent<XpGem>();

        gem.Initialize(xpValue, pooled);
        if (!TryRegisterActiveGem(gem))
        {
            gem.ForceDespawn();
            gem = null;
            return false;
        }

        gem.RefreshVisualTier();
        return true;
    }

    void RaiseChanged()
    {
        GameEvents.RaiseExperienceChanged(CurrentExp, Level);
        OnExperienceChangedDetailed?.Invoke(CurrentExp, Level, ExperienceToNextLevel);
    }
}
