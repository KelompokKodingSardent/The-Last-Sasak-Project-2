using System;
using System.Collections.Generic;
using TheLastSasak.Core;
using TheLastSasak.Data;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Progression;
using TheLastSasak.World.Generation;
using UnityEngine;

namespace TheLastSasak.Systems.Progression
{
    /// <summary>
    /// Level-Up Draft offer kinds (§27 / §25.1–25.2).
    /// </summary>
    public enum DraftOfferKind : byte
    {
        None = 0,
        WeaponUpgrade = 1,
        JampiAcquire = 2,
        JampiUpgrade = 3,
        GuaranteedJampi = 4
    }

    /// <summary>Single draft card presented to the player.</summary>
    [Serializable]
    public struct DraftOffer
    {
        public DraftOfferKind Kind;
        public WeaponDefinitionSO Weapon;
        public JampiDefinitionSO Jampi;
        public int CurrentLevel;
        public int NextLevel;
        public string Title;
        public string Description;
        public bool Eliminated;
        public bool IsGuaranteed;

        public bool IsValid => Kind != DraftOfferKind.None && !Eliminated;
    }

    /// <summary>
    /// Level-Up Draft authority (Re-make §27 / T-92).
    /// Pauses via <see cref="TimeScaleCoordinator.EnterLevelUpDraft"/> only.
    /// Rolls offers through <see cref="SeedHierarchy"/> / <see cref="RunDirector"/> deterministic streams.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildDraftManager : MonoBehaviour
    {
        public const int DraftDomainSalt = unchecked((int)0xDFA27E11);

        public static BuildDraftManager Instance { get; private set; }

        public static event Action<BuildDraftManager> OnDraftOpened;
        public static event Action<DraftOffer> OnDraftOfferSelected;
        public static event Action OnDraftClosed;
        public static event Action OnDraftOffersChanged;

        [Header("Config (T-22)")]
        [SerializeField] private LevelUpDraftConfigSO draftConfig;

        [Header("Catalogs (T-18)")]
        [SerializeField] private WeaponDefinitionSO[] weaponCatalog;
        [SerializeField] private JampiDefinitionSO[] jampiCatalog;

        [Header("Run Build State")]
        [SerializeField] private WeaponDefinitionSO primaryWeapon;
        [SerializeField] private int primaryWeaponLevel = 1;
        [SerializeField] private List<JampiRuntimeEntry> ownedJampi = new List<JampiRuntimeEntry>();

        [Header("Behaviour")]
        [SerializeField] private bool openDraftOnLevelUp = true;
        [SerializeField] private bool autoBindLevelUpEvents = true;

        readonly List<DraftOffer> _offers = new List<DraftOffer>(4);
        readonly HashSet<string> _eliminatedKeysThisDraft = new HashSet<string>();
        int _draftSessionIndex;
        int _rerollsRemaining;
        int _eliminatesRemaining;
        bool _isDraftOpen;
        bool _guaranteedMode;
        JampiDefinitionSO _guaranteedJampi;
        DeterministicRng _sessionRng;

        [Serializable]
        public struct JampiRuntimeEntry
        {
            public JampiDefinitionSO Definition;
            public int Level;
        }

        public bool IsDraftOpen => _isDraftOpen;
        public IReadOnlyList<DraftOffer> CurrentOffers => _offers;
        public int RerollsRemaining => _rerollsRemaining;
        public int EliminatesRemaining => _eliminatesRemaining;
        public LevelUpDraftConfigSO DraftConfig => draftConfig;
        public WeaponDefinitionSO PrimaryWeapon => primaryWeapon;
        public int PrimaryWeaponLevel => primaryWeaponLevel;
        public IReadOnlyList<JampiRuntimeEntry> OwnedJampi => ownedJampi;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            primaryWeaponLevel = Mathf.Max(1, primaryWeaponLevel);
        }

        void OnEnable()
        {
            if (!autoBindLevelUpEvents)
                return;
            // Prefer GameEvents bus (ExperienceSystem also raises it) — single subscription.
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnRunStarted += HandleRunStarted;
        }

        void OnDisable()
        {
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnRunStarted -= HandleRunStarted;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void HandleRunStarted(RunId runId, string sceneName)
        {
            ResetRunBuild();
        }

        void HandleLevelUp(int newLevel)
        {
            if (!openDraftOnLevelUp || _isDraftOpen)
                return;
            OpenLevelUpDraft();
        }

        public void BindDraftConfig(LevelUpDraftConfigSO config) => draftConfig = config;

        public void BindCatalogs(WeaponDefinitionSO[] weapons, JampiDefinitionSO[] jampi)
        {
            weaponCatalog = weapons;
            jampiCatalog = jampi;
        }

        public void SetPrimaryWeapon(WeaponDefinitionSO weapon, int level)
        {
            primaryWeapon = weapon;
            primaryWeaponLevel = Mathf.Clamp(
                level,
                1,
                weapon != null ? weapon.MaxUpgradeLevel : WeaponDefinitionSO.RemakeMaxWeaponLevel);
        }

        public void ResetRunBuild()
        {
            if (_isDraftOpen)
                CloseDraft(applySelection: false);

            primaryWeaponLevel = 1;
            ownedJampi.Clear();
            _draftSessionIndex = 0;
            _eliminatedKeysThisDraft.Clear();
            _offers.Clear();
        }

        public int GetOwnedJampiLevel(JampiDefinitionSO jampi)
        {
            if (jampi == null)
                return 0;
            for (int i = 0; i < ownedJampi.Count; i++)
            {
                if (ownedJampi[i].Definition == jampi)
                    return ownedJampi[i].Level;
            }

            return 0;
        }

        public bool OwnsJampi(JampiDefinitionSO jampi) => GetOwnedJampiLevel(jampi) > 0;

        public bool TryGrantJampi(JampiDefinitionSO jampi, int level = 1)
        {
            if (jampi == null)
                return false;

            int clamped = jampi.ClampLevel(level);
            for (int i = 0; i < ownedJampi.Count; i++)
            {
                if (ownedJampi[i].Definition != jampi)
                    continue;

                var entry = ownedJampi[i];
                entry.Level = Mathf.Max(entry.Level, clamped);
                ownedJampi[i] = entry;
                return true;
            }

            ownedJampi.Add(new JampiRuntimeEntry { Definition = jampi, Level = clamped });
            return true;
        }

        public bool TryUpgradeJampi(JampiDefinitionSO jampi)
        {
            if (jampi == null)
                return false;

            for (int i = 0; i < ownedJampi.Count; i++)
            {
                if (ownedJampi[i].Definition != jampi)
                    continue;

                var entry = ownedJampi[i];
                if (entry.Level >= jampi.MaximumLevel)
                    return false;
                entry.Level = jampi.ClampLevel(entry.Level + 1);
                ownedJampi[i] = entry;
                return true;
            }

            return TryGrantJampi(jampi, 1);
        }

        public bool TryUpgradePrimaryWeapon()
        {
            if (primaryWeapon == null)
                return false;

            int max = Mathf.Min(primaryWeapon.MaxUpgradeLevel, WeaponDefinitionSO.RemakeMaxWeaponLevel);
            if (primaryWeaponLevel >= max)
                return false;

            primaryWeaponLevel++;
            return true;
        }

        /// <summary>Open a standard Level-Up Draft (§27).</summary>
        public bool OpenLevelUpDraft()
        {
            return OpenDraftInternal(guaranteedJampi: null);
        }

        /// <summary>
        /// §26.3 Guaranteed Jampi Draft — forces the missing evolution Jampi into the offer set (T-93).
        /// </summary>
        public bool OpenGuaranteedJampiDraft(JampiDefinitionSO requiredJampi)
        {
            if (requiredJampi == null)
                return false;
            return OpenDraftInternal(requiredJampi);
        }

        public bool TrySelectOffer(int offerIndex)
        {
            if (!_isDraftOpen || offerIndex < 0 || offerIndex >= _offers.Count)
                return false;

            DraftOffer offer = _offers[offerIndex];
            if (!offer.IsValid)
                return false;

            if (!ApplyOffer(offer))
                return false;

            OnDraftOfferSelected?.Invoke(offer);
            CloseDraft(applySelection: true);
            return true;
        }

        public bool TryReroll()
        {
            if (!_isDraftOpen || draftConfig == null || !draftConfig.SupportsReroll)
                return false;
            if (_rerollsRemaining <= 0)
                return false;

            _rerollsRemaining--;
            GenerateOffers(_sessionRng);
            OnDraftOffersChanged?.Invoke();
            return true;
        }

        public bool TryEliminate(int offerIndex)
        {
            if (!_isDraftOpen || draftConfig == null || !draftConfig.SupportsEliminate)
                return false;
            if (_eliminatesRemaining <= 0)
                return false;
            if (offerIndex < 0 || offerIndex >= _offers.Count)
                return false;

            DraftOffer offer = _offers[offerIndex];
            if (!offer.IsValid || offer.IsGuaranteed)
                return false;

            offer.Eliminated = true;
            _offers[offerIndex] = offer;
            _eliminatedKeysThisDraft.Add(BuildOfferKey(offer));
            _eliminatesRemaining--;

            // Keep offer count filled when possible (except guaranteed slot).
            FillMissingOffers(_sessionRng);
            OnDraftOffersChanged?.Invoke();
            return true;
        }

        public void CloseDraft(bool applySelection)
        {
            if (!_isDraftOpen)
                return;

            _isDraftOpen = false;
            _guaranteedMode = false;
            _guaranteedJampi = null;
            _offers.Clear();

            if (GameStateController.Instance != null)
                GameStateController.Instance.ExitLevelUpDraft();
            else
                TimeScaleCoordinator.TryExitLevelUpDraft();

            OnDraftClosed?.Invoke();
        }

        bool OpenDraftInternal(JampiDefinitionSO guaranteedJampi)
        {
            if (_isDraftOpen)
                return false;

            _guaranteedMode = guaranteedJampi != null;
            _guaranteedJampi = guaranteedJampi;
            _draftSessionIndex++;
            _eliminatedKeysThisDraft.Clear();
            _offers.Clear();

            int offerCount = draftConfig != null
                ? draftConfig.OfferCount
                : LevelUpDraftConfigSO.RemakeDefaultOfferCount;
            _rerollsRemaining = draftConfig != null && draftConfig.SupportsReroll
                ? draftConfig.RerollChargesPerDraft
                : 0;
            _eliminatesRemaining = draftConfig != null && draftConfig.SupportsEliminate
                ? draftConfig.EliminateChargesPerDraft
                : 0;

            int seed = DeriveDraftSeed(_draftSessionIndex);
            _sessionRng = new DeterministicRng(seed);
            GenerateOffers(_sessionRng);

            if (_offers.Count == 0 && !_guaranteedMode)
                return false;

            _isDraftOpen = true;

            if (GameStateController.Instance != null)
                GameStateController.Instance.EnterLevelUpDraft();
            else
                TimeScaleCoordinator.TryEnterLevelUpDraft();

            OnDraftOpened?.Invoke(this);
            OnDraftOffersChanged?.Invoke();
            return true;
        }

        int DeriveDraftSeed(int draftIndex)
        {
            int runSeed = 1;
            if (RunDirector.Instance != null)
                runSeed = RunDirector.Instance.RunSeed;
            return SeedHierarchy.HashCombine(
                SeedHierarchy.HashCombine(runSeed, DraftDomainSalt),
                draftIndex);
        }

        void GenerateOffers(DeterministicRng rng)
        {
            _offers.Clear();
            int wanted = draftConfig != null
                ? Mathf.Max(1, draftConfig.OfferCount)
                : LevelUpDraftConfigSO.RemakeDefaultOfferCount;

            if (_guaranteedMode && _guaranteedJampi != null)
            {
                DraftOffer guaranteed = BuildJampiOffer(_guaranteedJampi, guaranteed: true);
                if (guaranteed.IsValid && !_eliminatedKeysThisDraft.Contains(BuildOfferKey(guaranteed)))
                    _offers.Add(guaranteed);
            }

            FillMissingOffers(rng);

            while (_offers.Count > wanted)
                _offers.RemoveAt(_offers.Count - 1);
        }

        void FillMissingOffers(DeterministicRng rng)
        {
            int wanted = draftConfig != null
                ? Mathf.Max(1, draftConfig.OfferCount)
                : LevelUpDraftConfigSO.RemakeDefaultOfferCount;

            int guard = 32;
            while (_offers.Count < wanted && guard-- > 0)
            {
                if (!TryRollOffer(rng, out DraftOffer offer))
                    break;
                if (_eliminatedKeysThisDraft.Contains(BuildOfferKey(offer)))
                    continue;
                if (ContainsEquivalentOffer(offer))
                    continue;
                _offers.Add(offer);
            }
        }

        bool TryRollOffer(DeterministicRng rng, out DraftOffer offer)
        {
            offer = default;
            bool wantWeapon = draftConfig == null || draftConfig.SupportsWeaponProgression;
            bool wantJampi = draftConfig == null || draftConfig.SupportsJampiProgression;

            List<DraftOffer> candidates = new List<DraftOffer>(16);
            List<float> weights = new List<float>(16);

            if (wantWeapon && primaryWeapon != null)
            {
                int max = Mathf.Min(primaryWeapon.MaxUpgradeLevel, WeaponDefinitionSO.RemakeMaxWeaponLevel);
                if (primaryWeaponLevel < max)
                {
                    DraftOffer weaponOffer = BuildWeaponOffer(primaryWeapon, primaryWeaponLevel);
                    if (weaponOffer.IsValid && !_eliminatedKeysThisDraft.Contains(BuildOfferKey(weaponOffer)))
                    {
                        candidates.Add(weaponOffer);
                        weights.Add(1.25f);
                    }
                }
            }

            if (wantJampi && jampiCatalog != null)
            {
                for (int i = 0; i < jampiCatalog.Length; i++)
                {
                    JampiDefinitionSO jampi = jampiCatalog[i];
                    if (jampi == null)
                        continue;

                    DraftOffer jampiOffer = BuildJampiOffer(jampi, guaranteed: false);
                    if (!jampiOffer.IsValid)
                        continue;
                    if (_eliminatedKeysThisDraft.Contains(BuildOfferKey(jampiOffer)))
                        continue;
                    if (_guaranteedMode && _guaranteedJampi == jampi)
                        continue;

                    float weight = Mathf.Max(0.01f, jampi.DraftAppearanceWeight);
                    candidates.Add(jampiOffer);
                    weights.Add(weight);
                }
            }

            // Also allow other weapons in catalog as acquire/upgrade stubs when no primary set.
            if (wantWeapon && primaryWeapon == null && weaponCatalog != null)
            {
                for (int i = 0; i < weaponCatalog.Length; i++)
                {
                    WeaponDefinitionSO weapon = weaponCatalog[i];
                    if (weapon == null || !weapon.IsVerticalSliceWeapon)
                        continue;
                    DraftOffer weaponOffer = BuildWeaponOffer(weapon, 1);
                    if (!weaponOffer.IsValid)
                        continue;
                    candidates.Add(weaponOffer);
                    weights.Add(1f);
                }
            }

            if (candidates.Count == 0)
                return false;

            int index = WeightedPick(rng, weights);
            offer = candidates[index];
            return true;
        }

        DraftOffer BuildWeaponOffer(WeaponDefinitionSO weapon, int currentLevel)
        {
            int max = Mathf.Min(weapon.MaxUpgradeLevel, WeaponDefinitionSO.RemakeMaxWeaponLevel);
            int next = Mathf.Min(max, currentLevel + 1);
            return new DraftOffer
            {
                Kind = DraftOfferKind.WeaponUpgrade,
                Weapon = weapon,
                CurrentLevel = currentLevel,
                NextLevel = next,
                Title = $"{ResolveWeaponName(weapon)} Lv.{next}",
                Description = $"Weapon progression (§25.1). {currentLevel} → {next}/{max}.",
                Eliminated = false,
                IsGuaranteed = false
            };
        }

        DraftOffer BuildJampiOffer(JampiDefinitionSO jampi, bool guaranteed)
        {
            int owned = GetOwnedJampiLevel(jampi);
            if (owned >= jampi.MaximumLevel && !guaranteed)
                return default;

            if (owned <= 0)
            {
                return new DraftOffer
                {
                    Kind = guaranteed ? DraftOfferKind.GuaranteedJampi : DraftOfferKind.JampiAcquire,
                    Jampi = jampi,
                    CurrentLevel = 0,
                    NextLevel = 1,
                    Title = guaranteed
                        ? $"[Guaranteed] {jampi.DisplayName}"
                        : jampi.DisplayName,
                    Description = string.IsNullOrWhiteSpace(jampi.Description)
                        ? $"Acquire Jampi (§25.2). Weight {jampi.DraftAppearanceWeight:0.##}."
                        : jampi.Description,
                    Eliminated = false,
                    IsGuaranteed = guaranteed
                };
            }

            int next = jampi.ClampLevel(owned + 1);
            return new DraftOffer
            {
                Kind = DraftOfferKind.JampiUpgrade,
                Jampi = jampi,
                CurrentLevel = owned,
                NextLevel = next,
                Title = $"{jampi.DisplayName} Lv.{next}",
                Description = $"Jampi progression (§25.2). {owned} → {next}/{jampi.MaximumLevel}.",
                Eliminated = false,
                IsGuaranteed = guaranteed
            };
        }

        bool ApplyOffer(DraftOffer offer)
        {
            switch (offer.Kind)
            {
                case DraftOfferKind.WeaponUpgrade:
                    if (offer.Weapon == null)
                        return false;
                    if (primaryWeapon == null)
                        primaryWeapon = offer.Weapon;
                    if (primaryWeapon != offer.Weapon)
                        primaryWeapon = offer.Weapon;
                    return TryUpgradePrimaryWeapon() || primaryWeaponLevel >= offer.NextLevel;

                case DraftOfferKind.JampiAcquire:
                case DraftOfferKind.GuaranteedJampi:
                    return TryGrantJampi(offer.Jampi, 1);

                case DraftOfferKind.JampiUpgrade:
                    return TryUpgradeJampi(offer.Jampi);

                default:
                    return false;
            }
        }

        bool ContainsEquivalentOffer(DraftOffer offer)
        {
            string key = BuildOfferKey(offer);
            for (int i = 0; i < _offers.Count; i++)
            {
                if (BuildOfferKey(_offers[i]) == key)
                    return true;
            }

            return false;
        }

        static string BuildOfferKey(DraftOffer offer)
        {
            switch (offer.Kind)
            {
                case DraftOfferKind.WeaponUpgrade:
                    return $"W:{offer.Weapon?.ItemId}:{offer.NextLevel}";
                case DraftOfferKind.JampiAcquire:
                case DraftOfferKind.JampiUpgrade:
                case DraftOfferKind.GuaranteedJampi:
                    return $"J:{offer.Jampi?.JampiId}:{offer.NextLevel}";
                default:
                    return "none";
            }
        }

        static int WeightedPick(DeterministicRng rng, List<float> weights)
        {
            float total = 0f;
            for (int i = 0; i < weights.Count; i++)
                total += Mathf.Max(0f, weights[i]);

            if (total <= 0f)
                return rng.Next(weights.Count);

            // DeterministicRng inherits Random — use NextDouble for [0,1).
            double roll = rng.NextDouble() * total;
            double acc = 0d;
            for (int i = 0; i < weights.Count; i++)
            {
                acc += Mathf.Max(0f, weights[i]);
                if (roll <= acc)
                    return i;
            }

            return weights.Count - 1;
        }

        static string ResolveWeaponName(WeaponDefinitionSO weapon)
        {
            if (weapon == null)
                return "Weapon";
            if (!string.IsNullOrWhiteSpace(weapon.DisplayName))
                return weapon.DisplayName;
            if (!string.IsNullOrWhiteSpace(weapon.EnglishName))
                return weapon.EnglishName;
            return string.IsNullOrWhiteSpace(weapon.name) ? weapon.ItemId : weapon.name;
        }
    }
}
