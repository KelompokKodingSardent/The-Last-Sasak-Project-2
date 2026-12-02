using System;
using System.Collections.Generic;
using TheLastSasak.Core;
using TheLastSasak.Data;
using TheLastSasak.Systems.Save;
using TheLastSasak.World.Events;
using UnityEngine;

namespace TheLastSasak.Systems.Progression
{
    /// <summary>
    /// Alat Tenun Sukarara / Loom meta-progression unlock kinds (§40.3 / T-96).
    /// </summary>
    public enum LoomUnlockKind : byte
    {
        None = 0,
        Weapon = 1,
        Armor = 2,
        MemoryFragment = 3,
        StatNode = 4
    }

    /// <summary>Authored Loom unlock-tree node (runtime catalog entry; not a shared mutable SO).</summary>
    [Serializable]
    public struct LoomNodeDefinition
    {
        public string nodeId;
        public string displayName;
        public int benangCost;
        public string[] prerequisiteNodeIds;
        public LoomUnlockKind unlockKind;
        public string unlockTargetId;
        public int loomXpReward;
        public int memoryFragmentAct;
    }

    /// <summary>
    /// Alat Tenun Sukarara (Loom) permanent meta-progression authority (Re-make §39.2 / §40.2–40.3 / §41.5 / T-96).
    /// Persists Benang Takdir, Loom level/XP/nodes, weapon/armor unlocks, Memory Fragments, and boss
    /// dialogue history exclusively through <see cref="SaveService"/> schema v2.
    /// Orchestrates §40.2 death reset of run level/XP/Dinar/Jampi/Stamps/temp evolution.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LoomMetaManager : MonoBehaviour, ISaveableSystem
    {
        public const int MemoryFragmentTotalCount = 17;
        public const int MemoryFragmentActCount = 5;
        public const int DefaultBenangPerCompletedRun = 10;
        public const int LoomXpPerLevel = 100;

        public static LoomMetaManager Instance { get; private set; }

        public static event Action<int> OnBenangChanged;
        public static event Action<int, int> OnLoomProgressChanged;
        public static event Action<string> OnLoomNodeUnlocked;
        public static event Action<string> OnMemoryFragmentUnlocked;
        public static event Action OnDeathPersistenceApplied;

        [Header("Unlock Tree (Vertical Slice)")]
        [SerializeField] private LoomNodeDefinition[] loomNodes = Array.Empty<LoomNodeDefinition>();
        [SerializeField] private bool seedDefaultVerticalSliceNodes = true;

        [Header("Run → Meta Handoff")]
        [SerializeField] private int benangPerCompletedRun = DefaultBenangPerCompletedRun;
        [SerializeField] private bool grantBenangOnRunVictory = true;
        [SerializeField] private bool autoSaveAfterMetaMutation = true;

        [Header("Runtime (read-only)")]
        [SerializeField] private int benangTakdir;
        [SerializeField] private int loomLevel;
        [SerializeField] private int loomExperience;
        [SerializeField] private List<string> unlockedNodeIds = new List<string>();
        [SerializeField] private List<string> unlockedWeaponIds = new List<string>();
        [SerializeField] private List<string> unlockedArmorIds = new List<string>();
        [SerializeField] private List<string> unlockedMemoryFragmentIds = new List<string>();
        [SerializeField] private List<string> bossDialogueHistoryIds = new List<string>();

        readonly HashSet<string> _nodeSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> _weaponSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> _armorSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> _fragmentSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> _dialogueSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public int BenangTakdir => benangTakdir;
        public int LoomLevel => loomLevel;
        public int LoomExperience => loomExperience;
        public IReadOnlyList<string> UnlockedNodeIds => unlockedNodeIds;
        public IReadOnlyList<string> UnlockedWeaponIds => unlockedWeaponIds;
        public IReadOnlyList<string> UnlockedArmorIds => unlockedArmorIds;
        public IReadOnlyList<string> UnlockedMemoryFragmentIds => unlockedMemoryFragmentIds;
        public IReadOnlyList<LoomNodeDefinition> LoomNodes => loomNodes;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            if (seedDefaultVerticalSliceNodes && (loomNodes == null || loomNodes.Length == 0))
                loomNodes = BuildDefaultVerticalSliceNodes();
            RebuildLookupSets();
            EnsureRootNodeUnlocked();
        }

        void OnEnable()
        {
            TryRegisterSaveable();
            // Death orchestration is invoked from PlayerDeathHandler (single call site).
            GameEvents.OnRunEnded += HandleRunEnded;
        }

        void Start() => TryRegisterSaveable();

        void OnDisable()
        {
            GameEvents.OnRunEnded -= HandleRunEnded;
            if (SaveService.Instance != null)
                SaveService.Instance.UnregisterSaveable(this);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void TryRegisterSaveable()
        {
            SaveService save = SaveService.Instance != null
                ? SaveService.Instance
                : FindFirstObjectByType<SaveService>();
            if (save != null)
                save.RegisterSaveable(this);
        }

        public void WriteToSave(TLS_SaveData data)
        {
            if (data == null)
                return;

            data.EnsureValidStructure();
            data.PermanentUnlockData.BenangTakdir = Mathf.Max(0, benangTakdir);
            CopyToList(unlockedWeaponIds, data.PermanentUnlockData.UnlockedWeaponIds);
            CopyToList(unlockedArmorIds, data.PermanentUnlockData.UnlockedArmorIds);
            CopyToList(unlockedMemoryFragmentIds, data.PermanentUnlockData.UnlockedMemoryFragmentIds);
            CopyToList(bossDialogueHistoryIds, data.PermanentUnlockData.BossDialogueHistoryIds);

            data.LoomProgressionData.LoomLevel = Mathf.Max(0, loomLevel);
            data.LoomProgressionData.LoomExperience = Mathf.Max(0, loomExperience);
            CopyToList(unlockedNodeIds, data.LoomProgressionData.UnlockedNodeIds);
        }

        public void ReadFromSave(TLS_SaveData data)
        {
            if (data == null)
                return;

            data.EnsureValidStructure();
            benangTakdir = Mathf.Max(0, data.PermanentUnlockData.BenangTakdir);
            CopyFromList(data.PermanentUnlockData.UnlockedWeaponIds, unlockedWeaponIds);
            CopyFromList(data.PermanentUnlockData.UnlockedArmorIds, unlockedArmorIds);
            CopyFromList(data.PermanentUnlockData.UnlockedMemoryFragmentIds, unlockedMemoryFragmentIds);
            CopyFromList(data.PermanentUnlockData.BossDialogueHistoryIds, bossDialogueHistoryIds);

            loomLevel = Mathf.Max(0, data.LoomProgressionData.LoomLevel);
            loomExperience = Mathf.Max(0, data.LoomProgressionData.LoomExperience);
            CopyFromList(data.LoomProgressionData.UnlockedNodeIds, unlockedNodeIds);

            RebuildLookupSets();
            EnsureRootNodeUnlocked();
            OnBenangChanged?.Invoke(benangTakdir);
            OnLoomProgressChanged?.Invoke(loomLevel, loomExperience);
        }

        void EnsureRootNodeUnlocked()
        {
            const string rootId = "loom.vs.root";
            if (_nodeSet.Contains(rootId))
                return;
            TryAddUnique(unlockedNodeIds, _nodeSet, rootId);
        }

        public void SetBenangTakdir(int amount)
        {
            benangTakdir = Mathf.Max(0, amount);
            SyncBenangToSaveService();
            OnBenangChanged?.Invoke(benangTakdir);
            PersistMeta();
        }

        public void AddBenangTakdir(int amount)
        {
            if (amount == 0)
                return;
            SetBenangTakdir(benangTakdir + amount);
        }

        public bool TrySpendBenang(int cost)
        {
            if (cost <= 0)
                return true;
            if (benangTakdir < cost)
                return false;
            SetBenangTakdir(benangTakdir - cost);
            return true;
        }

        public bool CanAffordBenang(int cost) => cost <= 0 || benangTakdir >= cost;

        public bool IsNodeUnlocked(string nodeId) =>
            !string.IsNullOrWhiteSpace(nodeId) && _nodeSet.Contains(NormalizeId(nodeId));

        public bool IsWeaponUnlocked(string weaponId) =>
            !string.IsNullOrWhiteSpace(weaponId) && _weaponSet.Contains(NormalizeId(weaponId));

        public bool IsArmorUnlocked(string armorId) =>
            !string.IsNullOrWhiteSpace(armorId) && _armorSet.Contains(NormalizeId(armorId));

        public bool IsMemoryFragmentUnlocked(string fragmentId) =>
            !string.IsNullOrWhiteSpace(fragmentId) && _fragmentSet.Contains(NormalizeId(fragmentId));

        public bool TryUnlockWeapon(string weaponId)
        {
            if (!TryAddUnique(unlockedWeaponIds, _weaponSet, weaponId))
                return false;
            SaveService.Instance?.TryUnlockWeapon(NormalizeId(weaponId));
            PersistMeta();
            return true;
        }

        public bool TryUnlockArmor(string armorId)
        {
            if (!TryAddUnique(unlockedArmorIds, _armorSet, armorId))
                return false;
            SaveService.Instance?.TryUnlockArmor(NormalizeId(armorId));
            PersistMeta();
            return true;
        }

        public bool TryUnlockMemoryFragment(string fragmentId)
        {
            if (!TryAddUnique(unlockedMemoryFragmentIds, _fragmentSet, fragmentId))
                return false;
            SaveService.Instance?.TryUnlockMemoryFragment(NormalizeId(fragmentId));
            OnMemoryFragmentUnlocked?.Invoke(NormalizeId(fragmentId));
            PersistMeta();
            return true;
        }

        public bool TryRecordBossDialogue(string dialogueId)
        {
            if (!TryAddUnique(bossDialogueHistoryIds, _dialogueSet, dialogueId))
                return false;
            SaveService.Instance?.TryRecordBossDialogue(NormalizeId(dialogueId));
            PersistMeta();
            return true;
        }

        /// <summary>
        /// Purchases a Loom tree node with Benang Takdir. Unlocks linked weapon/armor/fragment.
        /// </summary>
        public bool TryPurchaseLoomNode(string nodeId)
        {
            if (!TryFindNode(nodeId, out LoomNodeDefinition node))
                return false;

            string id = NormalizeId(node.nodeId);
            if (_nodeSet.Contains(id))
                return false;

            if (!PrerequisitesMet(node))
                return false;

            if (!TrySpendBenang(Mathf.Max(0, node.benangCost)))
                return false;

            if (!TryAddUnique(unlockedNodeIds, _nodeSet, id))
                return false;

            ApplyNodeUnlockEffects(node);
            AddLoomExperience(Mathf.Max(0, node.loomXpReward));
            OnLoomNodeUnlocked?.Invoke(id);
            PersistMeta();
            return true;
        }

        public bool CanPurchaseLoomNode(string nodeId, out string rejectReason)
        {
            rejectReason = null;
            if (!TryFindNode(nodeId, out LoomNodeDefinition node))
            {
                rejectReason = "Unknown Loom node.";
                return false;
            }

            if (_nodeSet.Contains(NormalizeId(node.nodeId)))
            {
                rejectReason = "Already unlocked.";
                return false;
            }

            if (!PrerequisitesMet(node))
            {
                rejectReason = "Prerequisites incomplete.";
                return false;
            }

            if (!CanAffordBenang(node.benangCost))
            {
                rejectReason = $"Need {node.benangCost} Benang Takdir.";
                return false;
            }

            return true;
        }

        public void AddLoomExperience(int amount)
        {
            if (amount <= 0)
                return;

            loomExperience += amount;
            while (loomExperience >= LoomXpPerLevel)
            {
                loomExperience -= LoomXpPerLevel;
                loomLevel++;
            }

            OnLoomProgressChanged?.Invoke(loomLevel, loomExperience);
            PersistMeta();
        }

        /// <summary>
        /// §40.2 death persistence: clear run level/XP/Dinar/Jampi/Stamps/temp evolution;
        /// permanent Benang / Loom / unlocks / fragments remain and are saved.
        /// </summary>
        public void ApplyDeathPersistenceRules()
        {
            // Run-scoped resets (§40.2).
            ExperienceSystem.Instance?.ResetRun();
            CurrencyWallet.Instance?.ResetRun();
            BuildDraftManager.Instance?.ResetRunBuild();
            LootEconomyManager.Instance?.ResetRun();
            WeaponEvolutionResolver.Instance?.ClearRunEvolutionState();

            GreedBellController[] bells = FindObjectsByType<GreedBellController>(FindObjectsSortMode.None);
            for (int i = 0; i < bells.Length; i++)
                bells[i]?.ResetEventForNewRun();

            // Permanent catalogs untouched — push to SaveService schema v2.
            SaveService save = SaveService.Instance != null
                ? SaveService.Instance
                : FindFirstObjectByType<SaveService>();

            if (save != null)
            {
                save.ApplyDeathPersistenceReset();
                WriteToSave(save.CurrentSaveData);
                save.SaveGame();
            }

            OnDeathPersistenceApplied?.Invoke();
        }

        /// <summary>Run → meta handoff after a completed run (victory). Death does not call this.</summary>
        public void ApplyRunCompletionMetaReward(RunEndReason reason)
        {
            if (!grantBenangOnRunVictory)
                return;

            if (reason != RunEndReason.Completed)
                return;

            AddBenangTakdir(Mathf.Max(0, benangPerCompletedRun));
        }

        public static int GetMemoryFragmentAct(int fragmentIndex1Based)
        {
            if (fragmentIndex1Based <= 3) return 1;
            if (fragmentIndex1Based <= 6) return 2;
            if (fragmentIndex1Based <= 10) return 3;
            if (fragmentIndex1Based <= 14) return 4;
            return 5;
        }

        public static string FormatMemoryFragmentId(int fragmentIndex1Based) =>
            $"mem.fragment.{fragmentIndex1Based:00}";

        void HandleRunEnded(RunId runId, RunEndReason reason)
        {
            ApplyRunCompletionMetaReward(reason);
        }

        void ApplyNodeUnlockEffects(LoomNodeDefinition node)
        {
            switch (node.unlockKind)
            {
                case LoomUnlockKind.Weapon:
                    TryUnlockWeapon(node.unlockTargetId);
                    break;
                case LoomUnlockKind.Armor:
                    TryUnlockArmor(node.unlockTargetId);
                    break;
                case LoomUnlockKind.MemoryFragment:
                    TryUnlockMemoryFragment(
                        string.IsNullOrWhiteSpace(node.unlockTargetId)
                            ? FormatMemoryFragmentId(Mathf.Clamp(node.memoryFragmentAct, 1, MemoryFragmentTotalCount))
                            : node.unlockTargetId);
                    break;
            }
        }

        bool PrerequisitesMet(LoomNodeDefinition node)
        {
            if (node.prerequisiteNodeIds == null || node.prerequisiteNodeIds.Length == 0)
                return true;

            for (int i = 0; i < node.prerequisiteNodeIds.Length; i++)
            {
                string prereq = node.prerequisiteNodeIds[i];
                if (string.IsNullOrWhiteSpace(prereq))
                    continue;
                if (!_nodeSet.Contains(NormalizeId(prereq)))
                    return false;
            }

            return true;
        }

        bool TryFindNode(string nodeId, out LoomNodeDefinition node)
        {
            node = default;
            if (string.IsNullOrWhiteSpace(nodeId) || loomNodes == null)
                return false;

            string normalized = NormalizeId(nodeId);
            for (int i = 0; i < loomNodes.Length; i++)
            {
                if (string.Equals(NormalizeId(loomNodes[i].nodeId), normalized, StringComparison.OrdinalIgnoreCase))
                {
                    node = loomNodes[i];
                    return true;
                }
            }

            return false;
        }

        void SyncBenangToSaveService()
        {
            SaveService.Instance?.SetBenangTakdir(benangTakdir);
        }

        void PersistMeta()
        {
            if (!autoSaveAfterMetaMutation)
                return;

            SaveService save = SaveService.Instance;
            if (save == null)
                return;

            WriteToSave(save.CurrentSaveData);
            save.SaveGame();
        }

        void RebuildLookupSets()
        {
            RebuildSet(unlockedNodeIds, _nodeSet);
            RebuildSet(unlockedWeaponIds, _weaponSet);
            RebuildSet(unlockedArmorIds, _armorSet);
            RebuildSet(unlockedMemoryFragmentIds, _fragmentSet);
            RebuildSet(bossDialogueHistoryIds, _dialogueSet);
        }

        static void RebuildSet(List<string> source, HashSet<string> set)
        {
            set.Clear();
            if (source == null)
                return;
            for (int i = 0; i < source.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(source[i]))
                    set.Add(NormalizeId(source[i]));
            }
        }

        static bool TryAddUnique(List<string> list, HashSet<string> set, string rawId)
        {
            if (list == null || set == null || string.IsNullOrWhiteSpace(rawId))
                return false;

            string id = NormalizeId(rawId);
            if (!set.Add(id))
                return false;

            list.Add(id);
            return true;
        }

        static void CopyToList(List<string> source, List<string> dest)
        {
            dest.Clear();
            if (source == null)
                return;
            for (int i = 0; i < source.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(source[i]))
                    dest.Add(NormalizeId(source[i]));
            }
        }

        static void CopyFromList(List<string> source, List<string> dest)
        {
            dest.Clear();
            if (source == null)
                return;
            for (int i = 0; i < source.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(source[i]))
                    dest.Add(NormalizeId(source[i]));
            }
        }

        static string NormalizeId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return string.Empty;
            return id.Trim().ToLowerInvariant().Replace(' ', '.');
        }

        static LoomNodeDefinition[] BuildDefaultVerticalSliceNodes()
        {
            return new[]
            {
                new LoomNodeDefinition
                {
                    nodeId = "loom.vs.root",
                    displayName = "Alat Tenun — Root",
                    benangCost = 0,
                    prerequisiteNodeIds = Array.Empty<string>(),
                    unlockKind = LoomUnlockKind.None,
                    unlockTargetId = string.Empty,
                    loomXpReward = 0
                },
                new LoomNodeDefinition
                {
                    nodeId = "loom.vs.weapon.keris",
                    displayName = "Unlock Keris",
                    benangCost = 15,
                    prerequisiteNodeIds = new[] { "loom.vs.root" },
                    unlockKind = LoomUnlockKind.Weapon,
                    unlockTargetId = "wpn-001",
                    loomXpReward = 25
                },
                new LoomNodeDefinition
                {
                    nodeId = "loom.vs.weapon.kujang",
                    displayName = "Unlock Kujang",
                    benangCost = 25,
                    prerequisiteNodeIds = new[] { "loom.vs.root" },
                    unlockKind = LoomUnlockKind.Weapon,
                    unlockTargetId = "wpn-015",
                    loomXpReward = 35
                },
                new LoomNodeDefinition
                {
                    nodeId = "loom.vs.memory.act1",
                    displayName = "Memory Fragment I — Encounter",
                    benangCost = 10,
                    prerequisiteNodeIds = new[] { "loom.vs.root" },
                    unlockKind = LoomUnlockKind.MemoryFragment,
                    unlockTargetId = FormatMemoryFragmentId(1),
                    loomXpReward = 15,
                    memoryFragmentAct = 1
                },
                new LoomNodeDefinition
                {
                    nodeId = "loom.vs.memory.act2",
                    displayName = "Memory Fragment IV — Promise",
                    benangCost = 15,
                    prerequisiteNodeIds = new[] { "loom.vs.memory.act1" },
                    unlockKind = LoomUnlockKind.MemoryFragment,
                    unlockTargetId = FormatMemoryFragmentId(4),
                    loomXpReward = 20,
                    memoryFragmentAct = 2
                }
            };
        }
    }
}
