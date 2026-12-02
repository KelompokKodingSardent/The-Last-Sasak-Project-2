using TheLastSasak.Data;
using TheLastSasak.Progression;
using UnityEngine;
using UnityEngine.Events;

namespace TheLastSasak.World.Interactables
{
    /// <summary>
    /// Relic Altar / Relic Forge site (Re-make §26.3 / T-85).
    /// Zone II Relic Altar and Zone III Relic Forge offer Guaranteed Jampi Draft when
    /// the player has a Lv.7 weapon but lacks the required Jampi.
    /// Progression managers (T-94) consume the events; this controller owns the gate logic.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class RelicAltarController : Interactable
    {
        [Header("§26.3 Site")]
        [SerializeField] EvolutionAltarSite altarSite = EvolutionAltarSite.RelicAltarZoneII;
        [SerializeField] WeaponEvolutionDefinitionSO[] evolutionCatalog;
        [SerializeField] JampiDefinitionSO[] jampiCatalog;

        [Header("Runtime Query Hooks (T-94 may replace)")]
        [SerializeField] string equippedWeaponItemId = "WPN-Keris";
        [SerializeField] WeaponType equippedWeaponType = WeaponType.Keris;
        [SerializeField] int equippedWeaponLevel = 1;
        [SerializeField] bool ownsRequiredJampi;

        [Header("Events")]
        public UnityEvent<WeaponEvolutionDefinitionSO> OnGuaranteedJampiDraftRequested;
        public UnityEvent<WeaponEvolutionDefinitionSO> OnEvolutionAvailable;
        public UnityEvent OnAltarOpened;
        public UnityEvent<string> OnAltarMessage;

        public EvolutionAltarSite AltarSite => altarSite;
        public bool OfferedGuaranteedDraft { get; private set; }

        void Awake()
        {
            if (string.IsNullOrWhiteSpace(Prompt))
                Prompt = altarSite == EvolutionAltarSite.RelicForgeZoneIII
                    ? "Relic Forge"
                    : "Relic Altar";

            Collider col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;

            interactOnce = false;
        }

        public override string GetPrompt() => $"[E] {Prompt}";

        public void ConfigureRuntimeWeaponState(
            string weaponItemId,
            WeaponType weaponType,
            int weaponLevel,
            bool hasRequiredJampi)
        {
            equippedWeaponItemId = weaponItemId;
            equippedWeaponType = weaponType;
            equippedWeaponLevel = Mathf.Max(1, weaponLevel);
            ownsRequiredJampi = hasRequiredJampi;
        }

        public void SetAltarSite(EvolutionAltarSite site)
        {
            altarSite = site;
            Prompt = site == EvolutionAltarSite.RelicForgeZoneIII ? "Relic Forge" : "Relic Altar";
        }

        protected override void OnInteracted()
        {
            OnAltarOpened?.Invoke();

            WeaponEvolutionDefinitionSO matching = FindMatchingEvolution();
            if (matching == null)
            {
                OnAltarMessage?.Invoke("No compatible Weapon Evolution for current loadout.");
                return;
            }

            if (matching.ShouldOfferGuaranteedJampiDraft(
                    equippedWeaponItemId,
                    equippedWeaponType,
                    equippedWeaponLevel,
                    ownsRequiredJampi,
                    altarSite))
            {
                OfferedGuaranteedDraft = true;
                OnGuaranteedJampiDraftRequested?.Invoke(matching);
                OnAltarMessage?.Invoke(
                    $"Guaranteed Jampi Draft — missing Jampi for {matching.DisplayName} (§26.3).");
                return;
            }

            if (matching.CanEvolve(
                    equippedWeaponItemId,
                    equippedWeaponType,
                    equippedWeaponLevel,
                    ownsRequiredJampi))
            {
                OnEvolutionAvailable?.Invoke(matching);
                OnAltarMessage?.Invoke($"Evolution ready: {matching.DisplayName}");
                return;
            }

            OnAltarMessage?.Invoke(
                $"Requirements unmet for {matching.DisplayName} (need Lv.7 + Jampi).");
        }

        WeaponEvolutionDefinitionSO FindMatchingEvolution()
        {
            if (evolutionCatalog == null)
                return null;

            for (int i = 0; i < evolutionCatalog.Length; i++)
            {
                WeaponEvolutionDefinitionSO evo = evolutionCatalog[i];
                if (evo == null)
                    continue;
                if (evo.MatchesWeapon(equippedWeaponItemId, equippedWeaponType))
                    return evo;
            }

            return null;
        }

        /// <summary>Called when Guaranteed Jampi Draft grants the required Jampi (T-93).</summary>
        public void NotifyJampiAcquired()
        {
            ownsRequiredJampi = true;
            OfferedGuaranteedDraft = false;

            WeaponEvolutionDefinitionSO matching = FindMatchingEvolution();
            if (matching != null && matching.CanEvolve(
                    equippedWeaponItemId,
                    equippedWeaponType,
                    equippedWeaponLevel,
                    ownsRequiredJampi))
            {
                OnEvolutionAvailable?.Invoke(matching);
            }
        }
    }
}
