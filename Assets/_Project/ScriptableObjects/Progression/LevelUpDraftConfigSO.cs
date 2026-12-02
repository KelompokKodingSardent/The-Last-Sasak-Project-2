using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Progression
{
    /// <summary>
    /// Level-Up Draft system configuration (Re-make §27 / T-22).
    /// Draft generation must use the deterministic seed stream; global pause via TimeScaleCoordinator.
    /// </summary>
    [CreateAssetMenu(fileName = "CFG-Draft_", menuName = "The Last Sasak/Progression/Level-Up Draft Config")]
    public class LevelUpDraftConfigSO : ScriptableObject
    {
        public const int RemakeDefaultOfferCount = 3;
        public const int RemakeDefaultRerollCharges = 1;
        public const int RemakeDefaultEliminateCharges = 1;

        [Header("Draft Capabilities (§27)")]
        [SerializeField] private bool supportsUpgradeSelection = true;
        [SerializeField] private bool supportsReroll = true;
        [SerializeField] private bool supportsEliminate = true;
        [SerializeField] private bool supportsWeaponProgression = true;
        [SerializeField] private bool supportsJampiProgression = true;
        [SerializeField] private bool supportsValidityChecks = true;
        [SerializeField] private bool supportsGuaranteedEvolutionRequirements = true;

        [Header("Offer Counts")]
        [Min(1)]
        [SerializeField] private int offerCount = RemakeDefaultOfferCount;
        [Min(0)]
        [SerializeField] private int rerollChargesPerDraft = RemakeDefaultRerollCharges;
        [Min(0)]
        [SerializeField] private int eliminateChargesPerDraft = RemakeDefaultEliminateCharges;

        [Header("Time / Seed (§27)")]
        [Tooltip("§27 Level-Up Draft pauses global gameplay through TimeScaleCoordinator.")]
        [SerializeField] private bool pausesGameplayViaTimeScaleCoordinator = true;

        [Tooltip("§27 UI must remain responsive while gameplay is paused.")]
        [SerializeField] private bool uiRemainsResponsiveWhilePaused = true;

        [Tooltip("Draft generation must use the appropriate deterministic seed stream (§22 / §27).")]
        [SerializeField] private bool usesDeterministicSeedStream = true;

        [SerializeField] private bool isVerticalSliceBaseline = true;

        public bool SupportsUpgradeSelection => supportsUpgradeSelection;
        public bool SupportsReroll => supportsReroll;
        public bool SupportsEliminate => supportsEliminate;
        public bool SupportsWeaponProgression => supportsWeaponProgression;
        public bool SupportsJampiProgression => supportsJampiProgression;
        public bool SupportsValidityChecks => supportsValidityChecks;
        public bool SupportsGuaranteedEvolutionRequirements => supportsGuaranteedEvolutionRequirements;
        public int OfferCount => offerCount;
        public int RerollChargesPerDraft => rerollChargesPerDraft;
        public int EliminateChargesPerDraft => eliminateChargesPerDraft;
        public bool PausesGameplayViaTimeScaleCoordinator => pausesGameplayViaTimeScaleCoordinator;
        public bool UiRemainsResponsiveWhilePaused => uiRemainsResponsiveWhilePaused;
        public bool UsesDeterministicSeedStream => usesDeterministicSeedStream;
        public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;

        public bool IsActionSupported(LevelUpDraftActionKind action)
        {
            switch (action)
            {
                case LevelUpDraftActionKind.SelectUpgrade:
                    return supportsUpgradeSelection;
                case LevelUpDraftActionKind.Reroll:
                    return supportsReroll;
                case LevelUpDraftActionKind.Eliminate:
                    return supportsEliminate;
                case LevelUpDraftActionKind.WeaponProgression:
                    return supportsWeaponProgression;
                case LevelUpDraftActionKind.JampiProgression:
                    return supportsJampiProgression;
                default:
                    return false;
            }
        }

        public void EditorApplyRemakeBaseline()
        {
            supportsUpgradeSelection = true;
            supportsReroll = true;
            supportsEliminate = true;
            supportsWeaponProgression = true;
            supportsJampiProgression = true;
            supportsValidityChecks = true;
            supportsGuaranteedEvolutionRequirements = true;
            offerCount = RemakeDefaultOfferCount;
            rerollChargesPerDraft = RemakeDefaultRerollCharges;
            eliminateChargesPerDraft = RemakeDefaultEliminateCharges;
            pausesGameplayViaTimeScaleCoordinator = true;
            uiRemainsResponsiveWhilePaused = true;
            usesDeterministicSeedStream = true;
            isVerticalSliceBaseline = true;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            offerCount = Mathf.Max(1, offerCount);
            rerollChargesPerDraft = Mathf.Max(0, rerollChargesPerDraft);
            eliminateChargesPerDraft = Mathf.Max(0, eliminateChargesPerDraft);
            if (pausesGameplayViaTimeScaleCoordinator)
                uiRemainsResponsiveWhilePaused = true;
        }
#endif
    }
}
