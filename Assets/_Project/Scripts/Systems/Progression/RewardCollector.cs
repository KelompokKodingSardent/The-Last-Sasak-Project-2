using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.Systems.Progression;
using UnityEngine;

/// <summary>
/// Death → XP gem / Dinar / Elite Stamp payout authority for non-loot-table enemies (T-90 / T-94).
/// Boss XP gems spawn only after Boss defeat (§28.2).
/// Elite Stamp acquisition routes through <see cref="LootEconomyManager"/> (§25.3).
/// </summary>
public class RewardCollector : MonoBehaviour
{
    private struct ClaimedDeathKey : System.IEquatable<ClaimedDeathKey>
    {
        public readonly int InstanceId;
        public readonly int LeaseId;

        public ClaimedDeathKey(int instanceId, int leaseId)
        {
            InstanceId = instanceId;
            LeaseId = leaseId;
        }

        public bool Equals(ClaimedDeathKey other) => InstanceId == other.InstanceId && LeaseId == other.LeaseId;
        public override bool Equals(object obj) => obj is ClaimedDeathKey other && Equals(other);
        public override int GetHashCode() => (InstanceId * 397) ^ LeaseId;
    }

    private readonly HashSet<ClaimedDeathKey> _claimedDeaths = new HashSet<ClaimedDeathKey>();

    private void OnEnable()
    {
        GameEvents.OnEntityDied += HandleEntityDied;
        GameEvents.OnRunStarted += HandleRunStarted;
    }

    private void OnDisable()
    {
        GameEvents.OnEntityDied -= HandleEntityDied;
        GameEvents.OnRunStarted -= HandleRunStarted;
        _claimedDeaths.Clear();
    }

    private void HandleRunStarted(RunId runId, string sceneName)
    {
        _claimedDeaths.Clear();
        ExperienceSystem.Instance?.LockBossXpAwardsForNewRun();
    }

    private void HandleEntityDied(Health health)
    {
        if (health == null || health.CompareTag("Player"))
            return;

        ClaimedDeathKey key = new ClaimedDeathKey(health.GetInstanceID(), health.CurrentLeaseId.Value);
        if (!_claimedDeaths.Add(key))
        {
            // Already processed for this instance + lease — prevent double payout.
            return;
        }

        // EndlessArena WaveDirector owns kill payouts when its death relay is present.
        if (health.GetComponent<WaveEnemyDeathRelay>() != null)
            return;

        // Domain loot RewardCollector owns drop tables when present.
        var itemLootReward = health.GetComponent<TheLastSasak.Items.Loot.RewardCollector>();
        if (itemLootReward != null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            itemLootReward.DistributeRewards(player);
            TryEliteStamp(health);
            return;
        }

        EnemyBrain brain = health.GetComponent<EnemyBrain>();
        EnemyDefinitionSO definition = brain != null ? brain.Definition : null;

        int exp = definition != null ? Mathf.Max(0, definition.ExpReward) : 10;
        int dinar = definition != null ? Mathf.Max(0, definition.DinarReward) : 1;
        bool isBoss = IsBossEnemy(brain, definition);

        Vector3 dropPos = health.transform.position;

        ExperienceSystem xp = ExperienceSystem.Instance;
        if (xp != null)
            xp.TryAwardEnemyXp(dropPos + Vector3.left * 0.4f, exp, isBoss);

        CurrencyWallet.Instance?.AddGuaranteed(dinar);

        TryEliteStamp(health, definition, dropPos);
    }

    static void TryEliteStamp(Health health)
    {
        if (health == null)
            return;

        EnemyBrain brain = health.GetComponent<EnemyBrain>();
        EnemyDefinitionSO definition = brain != null ? brain.Definition : null;
        TryEliteStamp(health, definition, health.transform.position);
    }

    static void TryEliteStamp(Health health, EnemyDefinitionSO definition, Vector3 dropPos)
    {
        LootEconomyManager loot = LootEconomyManager.Instance != null
            ? LootEconomyManager.Instance
            : Object.FindFirstObjectByType<LootEconomyManager>();
        loot?.TryProcessEliteDeathReward(health, definition, dropPos + Vector3.right * 0.35f);
    }

    static bool IsBossEnemy(EnemyBrain brain, EnemyDefinitionSO definition)
    {
        if (definition != null)
        {
            if (definition.Archetype == EnemyArchetype.Boss)
                return true;
            if (definition.RemakeRosterArchetype == EnemyRosterArchetype.Boss)
                return true;
            if (definition.IsEliteOrBoss && definition.Tier == EnemyTier.Boss)
                return true;
        }

        if (brain != null && brain.IsEliteOrBoss)
        {
            if (definition != null && definition.Archetype == EnemyArchetype.Boss)
                return true;
            if (definition != null && definition.RemakeRosterArchetype == EnemyRosterArchetype.Boss)
                return true;
        }

        return brain != null && brain.GetComponent<BossPhaseController>() != null;
    }
}
