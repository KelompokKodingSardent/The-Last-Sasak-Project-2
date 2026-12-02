using System.Collections.Generic;
using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Enemy
{
    /// <summary>
    /// Sole Attack Token budget authority (Re-make §18.3 / §19.1 / §45.4 / OWNERSHIP_MAP T-38).
    /// SplitExtract from legacy <c>CombatDirector</c> — spatial slots stay on CombatDirector as AdapterWrap.
    /// Tokens release immediately when an attack ends, is interrupted, becomes invalid, or the actor pools.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AttackTokenDirector : MonoBehaviour
    {
        public static AttackTokenDirector Instance { get; private set; }

        [Header("Ordinary Combat (§18.3)")]
        [SerializeField] private int maxOrdinaryAttackers = CombatTaxonomy.AttackTokenMaxOrdinaryAttackers;
        [SerializeField] private float minGrantIntervalSeconds = CombatTaxonomy.AttackTokenMinGrantIntervalSeconds;

        [Header("Elite / Boss Combat (§18.3)")]
        [SerializeField] private int maxEliteBossAttackers = CombatTaxonomy.AttackTokenMaxEliteBossAttackers;
        [SerializeField] private int maxMinionDuringEliteCombat = CombatTaxonomy.AttackTokenMaxMinionDuringEliteCombat;

        readonly HashSet<int> _ordinaryHolders = new HashSet<int>();
        readonly HashSet<int> _eliteHolders = new HashSet<int>();
        readonly Dictionary<int, Component> _holderComponents = new Dictionary<int, Component>();

        float _nextGrantAllowedUnscaledTime;

        public int MaxOrdinaryAttackers => Mathf.Max(0, maxOrdinaryAttackers);
        public int MaxEliteBossAttackers => Mathf.Max(0, maxEliteBossAttackers);
        public int MaxMinionDuringEliteCombat => Mathf.Max(0, maxMinionDuringEliteCombat);
        public float MinGrantIntervalSeconds => Mathf.Max(0f, minGrantIntervalSeconds);

        public int OrdinaryHolderCount => _ordinaryHolders.Count;
        public int EliteHolderCount => _eliteHolders.Count;
        public int TotalHolderCount => OrdinaryHolderCount + EliteHolderCount;
        public bool IsEliteCombatActive => EliteHolderCount > 0;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            ApplySerializedDefaults();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void OnValidate()
        {
            ApplySerializedDefaults();
        }

        void ApplySerializedDefaults()
        {
            maxOrdinaryAttackers = Mathf.Max(0, maxOrdinaryAttackers);
            maxEliteBossAttackers = Mathf.Max(0, maxEliteBossAttackers);
            maxMinionDuringEliteCombat = Mathf.Max(0, maxMinionDuringEliteCombat);
            minGrantIntervalSeconds = Mathf.Max(0f, minGrantIntervalSeconds);
        }

        /// <summary>
        /// Request an Attack Token. Idempotent if the requester already holds one.
        /// Fail-open callers may treat a null Instance as granted (pre-wiring scenes).
        /// </summary>
        public bool TryRequestToken(Component requester)
        {
            if (requester == null)
                return false;

            // §24.2 Spawn Grace — enemy cannot request an Attack Token.
            if (TheLastSasak.World.Spawning.SpawnFairnessValidator.IsEnemyInSpawnGrace(requester))
                return false;

            CleanupInvalidHolders();

            int id = requester.GetInstanceID();
            if (_ordinaryHolders.Contains(id) || _eliteHolders.Contains(id))
            {
                _holderComponents[id] = requester;
                return true;
            }

            bool elite = IsEliteOrBossRequester(requester);
            if (!CanGrantNewToken(elite, out _))
                return false;

            if (elite)
                _eliteHolders.Add(id);
            else
                _ordinaryHolders.Add(id);

            _holderComponents[id] = requester;
            _nextGrantAllowedUnscaledTime = Time.unscaledTime + MinGrantIntervalSeconds;
            return true;
        }

        /// <summary>Release immediately on attack end / interrupt / death / pool return (§19.1).</summary>
        public void ReleaseToken(Component requester)
        {
            if (requester == null)
                return;

            ReleaseToken(requester.GetInstanceID());
        }

        public void ReleaseToken(int instanceId)
        {
            if (instanceId == 0)
                return;

            _ordinaryHolders.Remove(instanceId);
            _eliteHolders.Remove(instanceId);
            _holderComponents.Remove(instanceId);
        }

        public bool HasToken(Component requester)
        {
            if (requester == null)
                return false;

            int id = requester.GetInstanceID();
            return _ordinaryHolders.Contains(id) || _eliteHolders.Contains(id);
        }

        public bool CanGrantNewToken(bool forEliteOrBoss, out string rejectReason)
        {
            CleanupInvalidHolders();

            if (Time.unscaledTime < _nextGrantAllowedUnscaledTime)
            {
                rejectReason =
                    $"AttackTokenDirector grant interval {MinGrantIntervalSeconds:0.###}s not elapsed.";
                return false;
            }

            if (forEliteOrBoss)
            {
                if (EliteHolderCount >= MaxEliteBossAttackers)
                {
                    rejectReason =
                        $"AttackTokenDirector elite/boss cap {MaxEliteBossAttackers} reached.";
                    return false;
                }

                rejectReason = null;
                return true;
            }

            int ordinaryCap = IsEliteCombatActive
                ? MaxMinionDuringEliteCombat
                : MaxOrdinaryAttackers;

            // Absolute fairness: ordinary never exceeds the ordinary hard cap (§45.4).
            ordinaryCap = Mathf.Min(ordinaryCap, MaxOrdinaryAttackers);

            if (OrdinaryHolderCount >= ordinaryCap)
            {
                rejectReason =
                    $"AttackTokenDirector ordinary cap {ordinaryCap} reached (eliteCombat={IsEliteCombatActive}).";
                return false;
            }

            rejectReason = null;
            return true;
        }

        public void ReleaseAll()
        {
            _ordinaryHolders.Clear();
            _eliteHolders.Clear();
            _holderComponents.Clear();
            _nextGrantAllowedUnscaledTime = 0f;
        }

        public static bool TryRequest(Component requester)
        {
            if (Instance == null)
                return true; // fail-open until scene wiring

            return Instance.TryRequestToken(requester);
        }

        public static void TryRelease(Component requester)
        {
            Instance?.ReleaseToken(requester);
        }

        public static bool TryHasToken(Component requester)
        {
            return Instance != null && Instance.HasToken(requester);
        }

        static bool IsEliteOrBossRequester(Component requester)
        {
            if (requester is EnemyBrain brain)
                return brain.IsEliteOrBoss;

            if (requester == null)
                return false;

            EnemyBrain nested = requester.GetComponent<EnemyBrain>();
            if (nested != null)
                return nested.IsEliteOrBoss;

            EnemyBrain parentBrain = requester.GetComponentInParent<EnemyBrain>();
            return parentBrain != null && parentBrain.IsEliteOrBoss;
        }

        void CleanupInvalidHolders()
        {
            CleanupSet(_ordinaryHolders);
            CleanupSet(_eliteHolders);
        }

        void CleanupSet(HashSet<int> set)
        {
            if (set.Count == 0)
                return;

            List<int> remove = null;
            foreach (int id in set)
            {
                if (!_holderComponents.TryGetValue(id, out Component component) ||
                    component == null ||
                    !component.gameObject.activeInHierarchy)
                {
                    remove ??= new List<int>();
                    remove.Add(id);
                    continue;
                }

                if (component is EnemyBrain brain && brain.CurrentState == EnemyBrainState.Dead)
                {
                    remove ??= new List<int>();
                    remove.Add(id);
                }
            }

            if (remove == null)
                return;

            for (int i = 0; i < remove.Count; i++)
            {
                int id = remove[i];
                set.Remove(id);
                _holderComponents.Remove(id);
            }
        }
    }
}
