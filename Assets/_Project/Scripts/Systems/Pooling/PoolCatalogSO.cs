using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pool retention catalog (Unity ObjectPool maxSize = inactive retention, NOT gameplay spawn authority).
/// Hard caps for active population are owned by spawn budget systems (Re-make §18.2–18.5 / §28.4 / §42.1–42.2 / T-23).
/// </summary>
[CreateAssetMenu(fileName = "PoolCatalog", menuName = "The Last Sasak/Systems/Pool Catalog")]
public class PoolCatalogSO : ScriptableObject
{
    public const int RemakeEnemyActiveCap = 50;
    public const int RemakeEnemyProjectileActiveCap = 60;
    public const int RemakePlayerProjectileActiveCap = 40;
    public const int RemakeProjectileTotalActiveCap = 100;
    public const int RemakeXpGemActiveCap = 150;
    public const int RemakeEnvironmentalHazardActiveCap = 1;

    /// <summary>§42.2 Prewarm targets for peak stress (inactive retention priming).</summary>
    public const int RemakeEnemyPrewarm = 50;
    public const int RemakeEnemyProjectilePrewarm = 60;
    public const int RemakePlayerProjectilePrewarm = 40;
    public const int RemakeXpGemPrewarm = 120;
    public const int RemakeHazardPrewarm = 1;

    public enum PoolCategory
    {
        Unspecified = 0,
        Enemy = 1,
        EnemyProjectile = 2,
        PlayerProjectile = 3,
        XpGem = 4,
        EnvironmentalHazard = 5,
        Vfx = 6,
        Other = 7
    }

    [Serializable]
    public struct PoolEntry
    {
        public GameObject Prefab;
        public PoolCategory Category;
        [Min(0)] public int PrewarmCount;
        [Min(1)] public int DefaultCapacity;
        [Min(1)] public int MaxSize;

        [Tooltip("Documented gameplay active hard cap for this category (§42.1). PoolManager is NOT the spawn authority.")]
        [Min(0)] public int GameplayActiveHardCap;
    }

    [Header("Remake Active Hard Caps (§18 / §28.4 / §42.1)")]
    [Tooltip("Gameplay spawn budgets own these caps — ObjectPool.MaxSize only retains inactive instances.")]
    [SerializeField] private int enemyActiveCap = RemakeEnemyActiveCap;
    [SerializeField] private int enemyProjectileActiveCap = RemakeEnemyProjectileActiveCap;
    [SerializeField] private int playerProjectileActiveCap = RemakePlayerProjectileActiveCap;
    [SerializeField] private int projectileTotalActiveCap = RemakeProjectileTotalActiveCap;
    [SerializeField] private int xpGemActiveCap = RemakeXpGemActiveCap;
    [SerializeField] private int environmentalHazardActiveCap = RemakeEnvironmentalHazardActiveCap;

    [Tooltip("§42.1 PoolManager must not be treated as authority for whether gameplay may spawn.")]
    [SerializeField] private bool poolManagerIsNotSpawnAuthority = true;

    [SerializeField] private bool isVerticalSliceBaseline = true;

    [SerializeField] private List<PoolEntry> entries = new List<PoolEntry>();

    public int EnemyActiveCap => enemyActiveCap;
    public int EnemyProjectileActiveCap => enemyProjectileActiveCap;
    public int PlayerProjectileActiveCap => playerProjectileActiveCap;
    public int ProjectileTotalActiveCap => projectileTotalActiveCap;
    public int XpGemActiveCap => xpGemActiveCap;
    public int EnvironmentalHazardActiveCap => environmentalHazardActiveCap;
    public bool PoolManagerIsNotSpawnAuthority => poolManagerIsNotSpawnAuthority;
    public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;
    public IReadOnlyList<PoolEntry> Entries => entries;

    public int GetGameplayActiveHardCap(PoolCategory category)
    {
        switch (category)
        {
            case PoolCategory.Enemy:
                return enemyActiveCap;
            case PoolCategory.EnemyProjectile:
                return enemyProjectileActiveCap;
            case PoolCategory.PlayerProjectile:
                return playerProjectileActiveCap;
            case PoolCategory.XpGem:
                return xpGemActiveCap;
            case PoolCategory.EnvironmentalHazard:
                return environmentalHazardActiveCap;
            default:
                return 0;
        }
    }

    public static int GetRemakePrewarmForCategory(PoolCategory category)
    {
        switch (category)
        {
            case PoolCategory.Enemy:
                return RemakeEnemyPrewarm;
            case PoolCategory.EnemyProjectile:
                return RemakeEnemyProjectilePrewarm;
            case PoolCategory.PlayerProjectile:
                return RemakePlayerProjectilePrewarm;
            case PoolCategory.XpGem:
                return RemakeXpGemPrewarm;
            case PoolCategory.EnvironmentalHazard:
                return RemakeHazardPrewarm;
            default:
                return 8;
        }
    }

    public bool TryGetEntry(GameObject prefab, out PoolEntry entry)
    {
        entry = default;
        if (prefab == null || entries == null)
            return false;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Prefab == prefab)
            {
                entry = entries[i];
                return true;
            }
        }
        return false;
    }

    public int SumPrewarmForCategory(PoolCategory category)
    {
        if (entries == null)
            return 0;
        int sum = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Category == category)
                sum += entries[i].PrewarmCount;
        }
        return sum;
    }

    /// <summary>
    /// Editor / generator: ensure a category catalog slot exists (prefab may be null until prefab pass).
    /// Preserves existing prefab references when updating matching category slots.
    /// </summary>
    public void EditorUpsertCategoryEntry(
        PoolCategory category,
        int prewarm,
        int defaultCapacity,
        int maxSize,
        int gameplayActiveHardCap,
        GameObject prefab = null)
    {
        if (entries == null)
            entries = new List<PoolEntry>();

        for (int i = 0; i < entries.Count; i++)
        {
            PoolEntry existing = entries[i];
            if (existing.Category != category)
                continue;
            if (prefab != null && existing.Prefab != null && existing.Prefab != prefab)
                continue;

            existing.PrewarmCount = Mathf.Max(0, prewarm);
            existing.DefaultCapacity = Mathf.Max(1, defaultCapacity);
            existing.MaxSize = Mathf.Max(existing.DefaultCapacity, maxSize);
            existing.GameplayActiveHardCap = Mathf.Max(0, gameplayActiveHardCap);
            if (prefab != null)
                existing.Prefab = prefab;
            entries[i] = existing;
            return;
        }

        entries.Add(new PoolEntry
        {
            Prefab = prefab,
            Category = category,
            PrewarmCount = Mathf.Max(0, prewarm),
            DefaultCapacity = Mathf.Max(1, defaultCapacity),
            MaxSize = Mathf.Max(1, maxSize),
            GameplayActiveHardCap = Mathf.Max(0, gameplayActiveHardCap)
        });
    }

    public void EditorApplyRemakeCaps()
    {
        enemyActiveCap = RemakeEnemyActiveCap;
        enemyProjectileActiveCap = RemakeEnemyProjectileActiveCap;
        playerProjectileActiveCap = RemakePlayerProjectileActiveCap;
        projectileTotalActiveCap = RemakeProjectileTotalActiveCap;
        xpGemActiveCap = RemakeXpGemActiveCap;
        environmentalHazardActiveCap = RemakeEnvironmentalHazardActiveCap;
        poolManagerIsNotSpawnAuthority = true;
        isVerticalSliceBaseline = true;

        // Retention MaxSize ≥ hard cap so peak stress can retain a full inactive set after release.
        EditorUpsertCategoryEntry(
            PoolCategory.Enemy,
            RemakeEnemyPrewarm,
            RemakeEnemyActiveCap,
            RemakeEnemyActiveCap,
            RemakeEnemyActiveCap);

        EditorUpsertCategoryEntry(
            PoolCategory.EnemyProjectile,
            RemakeEnemyProjectilePrewarm,
            RemakeEnemyProjectileActiveCap,
            RemakeEnemyProjectileActiveCap,
            RemakeEnemyProjectileActiveCap);

        EditorUpsertCategoryEntry(
            PoolCategory.PlayerProjectile,
            RemakePlayerProjectilePrewarm,
            RemakePlayerProjectileActiveCap,
            RemakePlayerProjectileActiveCap,
            RemakePlayerProjectileActiveCap);

        EditorUpsertCategoryEntry(
            PoolCategory.XpGem,
            RemakeXpGemPrewarm,
            RemakeXpGemActiveCap,
            RemakeXpGemActiveCap,
            RemakeXpGemActiveCap);

        EditorUpsertCategoryEntry(
            PoolCategory.EnvironmentalHazard,
            RemakeHazardPrewarm,
            RemakeEnvironmentalHazardActiveCap,
            Mathf.Max(4, RemakeEnvironmentalHazardActiveCap),
            RemakeEnvironmentalHazardActiveCap);
    }

    private void OnValidate()
    {
        enemyActiveCap = Mathf.Max(1, enemyActiveCap);
        enemyProjectileActiveCap = Mathf.Max(0, enemyProjectileActiveCap);
        playerProjectileActiveCap = Mathf.Max(0, playerProjectileActiveCap);
        projectileTotalActiveCap = Mathf.Max(
            enemyProjectileActiveCap + playerProjectileActiveCap,
            projectileTotalActiveCap);
        xpGemActiveCap = Mathf.Max(1, xpGemActiveCap);
        environmentalHazardActiveCap = Mathf.Max(0, environmentalHazardActiveCap);

        if (entries == null)
            return;

        for (int i = 0; i < entries.Count; i++)
        {
            PoolEntry entry = entries[i];
            if (entry.DefaultCapacity < 1) entry.DefaultCapacity = 8;
            if (entry.MaxSize < entry.DefaultCapacity)
                entry.MaxSize = Mathf.Max(64, entry.DefaultCapacity);
            if (entry.PrewarmCount < 0) entry.PrewarmCount = 0;
            if (entry.GameplayActiveHardCap <= 0 && entry.Category != PoolCategory.Unspecified)
                entry.GameplayActiveHardCap = GetGameplayActiveHardCap(entry.Category);
            entries[i] = entry;
        }
    }
}
