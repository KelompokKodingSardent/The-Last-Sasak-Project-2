using System;
using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Progression;
using TheLastSasak.World.Interactables;
using UnityEngine;

namespace TheLastSasak.Systems.Progression
{
    /// <summary>
    /// Weapon Evolution + Anti-Bad-RNG Guaranteed Jampi Draft authority (Re-make §26 / T-93).
    /// Eligible Lv.7 weapons at Relic Altar / Relic Forge must receive the missing required Jampi
    /// via <see cref="BuildDraftManager.OpenGuaranteedJampiDraft"/> — never miss solely due to RNG.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WeaponEvolutionResolver : MonoBehaviour
    {
        public static WeaponEvolutionResolver Instance { get; private set; }

        public static event Action<WeaponEvolutionDefinitionSO> OnEvolutionApplied;
        public static event Action<WeaponEvolutionDefinitionSO, JampiDefinitionSO> OnGuaranteedDraftStarted;
        public static event Action<WeaponEvolutionDefinitionSO> OnEvolutionReady;

        [Header("Catalogs (T-18)")]
        [SerializeField] private WeaponEvolutionDefinitionSO[] evolutionCatalog;

        [Header("Runtime Wiring")]
        [SerializeField] private BuildDraftManager draftManager;
        [SerializeField] private RelicAltarController[] relicAltars;
        [SerializeField] private EvolutionAltarController[] evolutionAltars;
        [SerializeField] private bool autoBindAltarEvents = true;
        [SerializeField] private bool syncFromDraftManager = true;

        [Header("Active Evolution State")]
        [SerializeField] private WeaponEvolutionDefinitionSO activeEvolution;
        [SerializeField] private bool evolutionAppliedThisRun;

        WeaponEvolutionDefinitionSO _pendingGuaranteedEvolution;
        RelicAltarController _pendingRelicAltar;
        EvolutionAltarController _pendingEvolutionAltar;

        public WeaponEvolutionDefinitionSO ActiveEvolution => activeEvolution;
        public bool EvolutionAppliedThisRun => evolutionAppliedThisRun;
        public IReadOnlyList<WeaponEvolutionDefinitionSO> EvolutionCatalog => evolutionCatalog;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            if (draftManager == null)
                draftManager = BuildDraftManager.Instance != null
                    ? BuildDraftManager.Instance
                    : FindFirstObjectByType<BuildDraftManager>();
        }

        void OnEnable()
        {
            if (autoBindAltarEvents)
                BindAltars(true);

            BuildDraftManager.OnDraftOfferSelected += HandleDraftOfferSelected;
            BuildDraftManager.OnDraftClosed += HandleDraftClosed;
            GameEvents.OnRunStarted += HandleRunStarted;
        }

        void OnDisable()
        {
            BindAltars(false);
            BuildDraftManager.OnDraftOfferSelected -= HandleDraftOfferSelected;
            BuildDraftManager.OnDraftClosed -= HandleDraftClosed;
            GameEvents.OnRunStarted -= HandleRunStarted;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void HandleRunStarted(RunId runId, string sceneName)
        {
            ClearRunEvolutionState();
        }

        /// <summary>§40.2 — clear temporary Weapon Evolution state on death / new run (T-96).</summary>
        public void ClearRunEvolutionState()
        {
            activeEvolution = null;
            evolutionAppliedThisRun = false;
            ClearPendingGuaranteed();
        }

        public void BindCatalog(WeaponEvolutionDefinitionSO[] catalog) => evolutionCatalog = catalog;

        public void BindDraftManager(BuildDraftManager manager) => draftManager = manager;

        public void RegisterRelicAltar(RelicAltarController altar)
        {
            if (altar == null)
                return;
            relicAltars = AppendUnique(relicAltars, altar);
            if (autoBindAltarEvents && isActiveAndEnabled)
                BindRelicAltar(altar, true);
        }

        public void RegisterEvolutionAltar(EvolutionAltarController altar)
        {
            if (altar == null)
                return;
            evolutionAltars = AppendUnique(evolutionAltars, altar);
            if (autoBindAltarEvents && isActiveAndEnabled)
                BindEvolutionAltar(altar, true);
        }

        /// <summary>
        /// Sync altar runtime hooks from <see cref="BuildDraftManager"/> loadout.
        /// </summary>
        public void SyncAltarWeaponStateFromBuild()
        {
            if (!syncFromDraftManager || draftManager == null)
                return;

            WeaponDefinitionSO weapon = draftManager.PrimaryWeapon;
            string weaponId = weapon != null ? weapon.ItemId : string.Empty;
            WeaponType weaponType = weapon != null ? weapon.WeaponType : WeaponType.Other;
            int weaponLevel = draftManager.PrimaryWeaponLevel;

            if (relicAltars != null)
            {
                for (int i = 0; i < relicAltars.Length; i++)
                {
                    RelicAltarController altar = relicAltars[i];
                    if (altar == null)
                        continue;
                    WeaponEvolutionDefinitionSO matching = FindMatchingEvolution(weaponId, weaponType);
                    bool ownsJampi = matching != null && OwnsRequiredJampi(matching);
                    altar.ConfigureRuntimeWeaponState(weaponId, weaponType, weaponLevel, ownsJampi);
                }
            }

            if (evolutionAltars != null)
            {
                for (int i = 0; i < evolutionAltars.Length; i++)
                {
                    EvolutionAltarController altar = evolutionAltars[i];
                    if (altar == null)
                        continue;
                    WeaponEvolutionDefinitionSO matching = FindMatchingEvolution(weaponId, weaponType);
                    bool ownsJampi = matching != null && OwnsRequiredJampi(matching);
                    altar.ConfigureRuntimeWeaponState(weaponId, weaponType, weaponLevel, ownsJampi);
                }
            }
        }

        public WeaponEvolutionDefinitionSO FindMatchingEvolution(string weaponItemId, WeaponType weaponType)
        {
            if (evolutionCatalog == null)
                return null;

            for (int i = 0; i < evolutionCatalog.Length; i++)
            {
                WeaponEvolutionDefinitionSO evo = evolutionCatalog[i];
                if (evo != null && evo.MatchesWeapon(weaponItemId, weaponType))
                    return evo;
            }

            return null;
        }

        public bool OwnsRequiredJampi(WeaponEvolutionDefinitionSO evolution)
        {
            if (evolution == null || draftManager == null)
                return false;

            JampiDefinitionSO required = evolution.RequiredJampi;
            if (required != null)
                return draftManager.OwnsJampi(required);

            string requiredId = evolution.RequiredJampiId;
            if (string.IsNullOrWhiteSpace(requiredId))
                return false;

            IReadOnlyList<BuildDraftManager.JampiRuntimeEntry> owned = draftManager.OwnedJampi;
            for (int i = 0; i < owned.Count; i++)
            {
                JampiDefinitionSO def = owned[i].Definition;
                if (def != null
                    && string.Equals(def.JampiId, requiredId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// §26.3 — open Guaranteed Jampi Draft for the missing evolution component.
        /// </summary>
        public bool TryBeginGuaranteedJampiDraft(
            WeaponEvolutionDefinitionSO evolution,
            RelicAltarController relicAltar = null,
            EvolutionAltarController evolutionAltar = null)
        {
            if (evolution == null || draftManager == null)
                return false;

            JampiDefinitionSO required = evolution.RequiredJampi;
            if (required == null)
                return false;

            if (OwnsRequiredJampi(evolution))
            {
                NotifyJampiReady(evolution, relicAltar, evolutionAltar);
                return false;
            }

            SyncAltarWeaponStateFromBuild();

            _pendingGuaranteedEvolution = evolution;
            _pendingRelicAltar = relicAltar;
            _pendingEvolutionAltar = evolutionAltar;

            bool opened = draftManager.OpenGuaranteedJampiDraft(required);
            if (!opened)
            {
                // Fail-safe: grant required Jampi directly so eligible players never miss evolution.
                draftManager.TryGrantJampi(required, 1);
                CompleteGuaranteedAcquisition(required);
                return true;
            }

            OnGuaranteedDraftStarted?.Invoke(evolution, required);
            return true;
        }

        /// <summary>§26.1 — apply evolution when Lv.7 + Jampi + authorized altar.</summary>
        public bool TryApplyEvolution(WeaponEvolutionDefinitionSO evolution)
        {
            if (evolution == null || evolutionAppliedThisRun)
                return false;

            SyncAltarWeaponStateFromBuild();

            string weaponId = draftManager != null && draftManager.PrimaryWeapon != null
                ? draftManager.PrimaryWeapon.ItemId
                : string.Empty;
            WeaponType weaponType = draftManager != null && draftManager.PrimaryWeapon != null
                ? draftManager.PrimaryWeapon.WeaponType
                : WeaponType.Other;
            int weaponLevel = draftManager != null ? draftManager.PrimaryWeaponLevel : 0;
            bool ownsJampi = OwnsRequiredJampi(evolution);

            if (!evolution.CanEvolve(weaponId, weaponType, weaponLevel, ownsJampi))
                return false;

            activeEvolution = evolution;
            evolutionAppliedThisRun = true;
            OnEvolutionApplied?.Invoke(evolution);
            return true;
        }

        /// <summary>
        /// Evaluate whether the current loadout should force a Guaranteed Jampi Draft at <paramref name="site"/>.
        /// </summary>
        public bool ShouldOfferGuaranteedDraft(EvolutionAltarSite site, out WeaponEvolutionDefinitionSO evolution)
        {
            evolution = null;
            if (draftManager == null)
                return false;

            WeaponDefinitionSO weapon = draftManager.PrimaryWeapon;
            if (weapon == null)
                return false;

            evolution = FindMatchingEvolution(weapon.ItemId, weapon.WeaponType);
            if (evolution == null)
                return false;

            return evolution.ShouldOfferGuaranteedJampiDraft(
                weapon.ItemId,
                weapon.WeaponType,
                draftManager.PrimaryWeaponLevel,
                OwnsRequiredJampi(evolution),
                site);
        }

        void HandleRelicGuaranteedRequested(WeaponEvolutionDefinitionSO evolution)
        {
            RelicAltarController source = FindRelicSource(evolution);
            TryBeginGuaranteedJampiDraft(evolution, source, null);
        }

        void HandleEvolutionGuaranteedRequested(WeaponEvolutionDefinitionSO evolution)
        {
            EvolutionAltarController source = FindEvolutionSource(evolution);
            TryBeginGuaranteedJampiDraft(evolution, null, source);
        }

        void HandleEvolutionCompleted(WeaponEvolutionDefinitionSO evolution)
        {
            TryApplyEvolution(evolution);
        }

        void HandleDraftOfferSelected(DraftOffer offer)
        {
            if (_pendingGuaranteedEvolution == null)
                return;

            if (offer.Jampi == null)
                return;

            JampiDefinitionSO required = _pendingGuaranteedEvolution.RequiredJampi;
            if (required == null)
                return;

            bool matches = offer.Jampi == required
                           || string.Equals(offer.Jampi.JampiId, required.JampiId, StringComparison.OrdinalIgnoreCase);
            if (!matches)
                return;

            CompleteGuaranteedAcquisition(offer.Jampi);
        }

        void HandleDraftClosed()
        {
            // If guaranteed draft closed without acquiring required Jampi, fail-safe grant.
            if (_pendingGuaranteedEvolution == null || draftManager == null)
                return;

            if (OwnsRequiredJampi(_pendingGuaranteedEvolution))
            {
                CompleteGuaranteedAcquisition(_pendingGuaranteedEvolution.RequiredJampi);
                return;
            }

            JampiDefinitionSO required = _pendingGuaranteedEvolution.RequiredJampi;
            if (required == null)
            {
                ClearPendingGuaranteed();
                return;
            }

            // §26.3 hard guarantee — eligible player must not miss solely because of draft RNG / dismiss.
            draftManager.TryGrantJampi(required, 1);
            CompleteGuaranteedAcquisition(required);
        }

        void CompleteGuaranteedAcquisition(JampiDefinitionSO jampi)
        {
            WeaponEvolutionDefinitionSO evolution = _pendingGuaranteedEvolution;
            RelicAltarController relic = _pendingRelicAltar;
            EvolutionAltarController evoAltar = _pendingEvolutionAltar;
            ClearPendingGuaranteed();

            if (jampi != null && draftManager != null && !draftManager.OwnsJampi(jampi))
                draftManager.TryGrantJampi(jampi, 1);

            NotifyJampiReady(evolution, relic, evoAltar);

            if (evolution != null)
                OnEvolutionReady?.Invoke(evolution);
        }

        void NotifyJampiReady(
            WeaponEvolutionDefinitionSO evolution,
            RelicAltarController relic,
            EvolutionAltarController evoAltar)
        {
            SyncAltarWeaponStateFromBuild();
            relic?.NotifyJampiAcquired();
            evoAltar?.NotifyJampiAcquired();

            if (relicAltars != null)
            {
                for (int i = 0; i < relicAltars.Length; i++)
                    relicAltars[i]?.NotifyJampiAcquired();
            }

            if (evolutionAltars != null)
            {
                for (int i = 0; i < evolutionAltars.Length; i++)
                    evolutionAltars[i]?.NotifyJampiAcquired();
            }
        }

        void ClearPendingGuaranteed()
        {
            _pendingGuaranteedEvolution = null;
            _pendingRelicAltar = null;
            _pendingEvolutionAltar = null;
        }

        void BindAltars(bool bind)
        {
            if (relicAltars == null || relicAltars.Length == 0)
                relicAltars = FindObjectsByType<RelicAltarController>(FindObjectsSortMode.None);
            if (evolutionAltars == null || evolutionAltars.Length == 0)
                evolutionAltars = FindObjectsByType<EvolutionAltarController>(FindObjectsSortMode.None);

            if (relicAltars != null)
            {
                for (int i = 0; i < relicAltars.Length; i++)
                    BindRelicAltar(relicAltars[i], bind);
            }

            if (evolutionAltars != null)
            {
                for (int i = 0; i < evolutionAltars.Length; i++)
                    BindEvolutionAltar(evolutionAltars[i], bind);
            }

            if (bind)
                SyncAltarWeaponStateFromBuild();
        }

        void BindRelicAltar(RelicAltarController altar, bool bind)
        {
            if (altar == null)
                return;
            if (bind)
                altar.OnGuaranteedJampiDraftRequested.AddListener(HandleRelicGuaranteedRequested);
            else
                altar.OnGuaranteedJampiDraftRequested.RemoveListener(HandleRelicGuaranteedRequested);
        }

        void BindEvolutionAltar(EvolutionAltarController altar, bool bind)
        {
            if (altar == null)
                return;
            if (bind)
            {
                altar.OnGuaranteedJampiDraftRequested.AddListener(HandleEvolutionGuaranteedRequested);
                altar.OnEvolutionCompleted.AddListener(HandleEvolutionCompleted);
            }
            else
            {
                altar.OnGuaranteedJampiDraftRequested.RemoveListener(HandleEvolutionGuaranteedRequested);
                altar.OnEvolutionCompleted.RemoveListener(HandleEvolutionCompleted);
            }
        }

        RelicAltarController FindRelicSource(WeaponEvolutionDefinitionSO evolution)
        {
            if (relicAltars == null)
                return null;
            for (int i = 0; i < relicAltars.Length; i++)
            {
                RelicAltarController altar = relicAltars[i];
                if (altar != null)
                    return altar;
            }

            return null;
        }

        EvolutionAltarController FindEvolutionSource(WeaponEvolutionDefinitionSO evolution)
        {
            if (evolutionAltars == null)
                return null;
            for (int i = 0; i < evolutionAltars.Length; i++)
            {
                EvolutionAltarController altar = evolutionAltars[i];
                if (altar != null)
                    return altar;
            }

            return null;
        }

        static T[] AppendUnique<T>(T[] source, T item) where T : class
        {
            if (item == null)
                return source ?? Array.Empty<T>();
            if (source == null || source.Length == 0)
                return new[] { item };

            for (int i = 0; i < source.Length; i++)
            {
                if (ReferenceEquals(source[i], item))
                    return source;
            }

            T[] next = new T[source.Length + 1];
            Array.Copy(source, next, source.Length);
            next[source.Length] = item;
            return next;
        }
    }
}
