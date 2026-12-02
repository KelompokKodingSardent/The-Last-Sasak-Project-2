using TheLastSasak.Data;
using TheLastSasak.Progression;
using UnityEngine;
using UnityEngine.Events;

namespace TheLastSasak.World.Interactables
{
    /// <summary>
    /// Authorized Weapon Evolution Altar (Re-make §26.1–26.3 / T-85).
    /// Requires Weapon Lv.7 + corresponding Jampi. When Jampi is missing at a guaranteed
    /// draft site, forwards to Relic/Forge Guaranteed Jampi Draft flow.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class EvolutionAltarController : Interactable
    {
        [Header("Authorization")]
        [SerializeField] EvolutionAltarSite altarSite = EvolutionAltarSite.RelicForgeZoneIII;
        [SerializeField] WeaponEvolutionDefinitionSO[] evolutionCatalog;
        [SerializeField] bool requireExplicitAuthorization = true;
        [SerializeField] bool isAuthorized = true;

        [Header("Runtime Query Hooks (T-94 may replace)")]
        [SerializeField] string equippedWeaponItemId = "WPN-Keris";
        [SerializeField] WeaponType equippedWeaponType = WeaponType.Keris;
        [SerializeField] int equippedWeaponLevel = 1;
        [SerializeField] bool ownsRequiredJampi;

        [Header("Events")]
        public UnityEvent<WeaponEvolutionDefinitionSO> OnEvolutionStarted;
        public UnityEvent<WeaponEvolutionDefinitionSO> OnEvolutionCompleted;
        public UnityEvent<WeaponEvolutionDefinitionSO> OnGuaranteedJampiDraftRequested;
        public UnityEvent<string> OnAltarMessage;

        public EvolutionAltarSite AltarSite => altarSite;
        public bool IsAuthorized => !requireExplicitAuthorization || isAuthorized;
        public bool HasCompletedEvolution { get; private set; }

        void Awake()
        {
            if (string.IsNullOrWhiteSpace(Prompt))
                Prompt = "Evolution Altar";

            Collider col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;

            interactOnce = false;
        }

        public override bool CanInteract => base.CanInteract && IsAuthorized && !HasCompletedEvolution;

        public override string GetPrompt()
        {
            if (HasCompletedEvolution)
                return "Evolution complete";
            if (!IsAuthorized)
                return "Evolution Altar (locked)";
            return $"[E] {Prompt}";
        }

        public void SetAuthorized(bool authorized) => isAuthorized = authorized;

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

        protected override void OnInteracted()
        {
            if (!IsAuthorized)
            {
                OnAltarMessage?.Invoke("This Evolution Altar is not authorized.");
                return;
            }

            WeaponEvolutionDefinitionSO matching = FindMatchingEvolution();
            if (matching == null)
            {
                OnAltarMessage?.Invoke("No evolution definition matches equipped weapon.");
                return;
            }

            if (matching.ShouldOfferGuaranteedJampiDraft(
                    equippedWeaponItemId,
                    equippedWeaponType,
                    equippedWeaponLevel,
                    ownsRequiredJampi,
                    altarSite))
            {
                OnGuaranteedJampiDraftRequested?.Invoke(matching);
                OnAltarMessage?.Invoke(
                    $"Guaranteed Jampi Draft required before evolving {matching.DisplayName}.");
                return;
            }

            if (!matching.CanEvolve(
                    equippedWeaponItemId,
                    equippedWeaponType,
                    equippedWeaponLevel,
                    ownsRequiredJampi))
            {
                OnAltarMessage?.Invoke(
                    $"Need Weapon Lv.{WeaponEvolutionDefinitionSO.RemakeRequiredWeaponLevel} + required Jampi.");
                return;
            }

            OnEvolutionStarted?.Invoke(matching);

            // T-93 — WeaponEvolutionResolver owns apply; altar marks completion when resolver accepts.
            var resolver = TheLastSasak.Systems.Progression.WeaponEvolutionResolver.Instance;
            bool applied = resolver != null && resolver.TryApplyEvolution(matching);
            if (resolver == null)
                applied = true; // Fail-open when resolver not yet wired in scene.

            if (!applied)
            {
                OnAltarMessage?.Invoke($"Evolution blocked for {matching.DisplayName}.");
                return;
            }

            HasCompletedEvolution = true;
            consumed = true;
            OnEvolutionCompleted?.Invoke(matching);
            OnAltarMessage?.Invoke($"Evolved into {matching.DisplayName}.");
        }

        public void NotifyJampiAcquired()
        {
            ownsRequiredJampi = true;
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
    }
}
