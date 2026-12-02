using UnityEngine;

namespace TheLastSasak.World.Spawning
{
    /// <summary>Encounter population bands (Re-make §19.3).</summary>
    public enum EncounterPopulationKind
    {
        Normal = 0,
        LargeHorde = 1
    }

    /// <summary>
    /// Locked §19.3 expected populations. Absolute active cap is owned by
    /// <see cref="Budgets.EnemySpawnBudget"/> (hard cap 50) — directors consume, never duplicate.
    /// </summary>
    public static class EncounterPopulationProfiles
    {
        public const int NormalMin = 15;
        public const int NormalMax = 25;
        public const int LargeHordeMin = 25;
        public const int LargeHordeMax = 35;
        public const int AbsoluteActiveCap = 50;

        public static (int min, int max) GetExpectedRange(EncounterPopulationKind kind)
        {
            switch (kind)
            {
                case EncounterPopulationKind.LargeHorde:
                    return (LargeHordeMin, LargeHordeMax);
                default:
                    return (NormalMin, NormalMax);
            }
        }

        public static int ClampToProfile(int requested, EncounterPopulationKind kind)
        {
            (int min, int max) = GetExpectedRange(kind);
            int capped = Mathf.Clamp(requested, 0, max);
            // Soft floor only when requesting a full encounter fill — zero stays zero (budget deny).
            if (requested > 0 && capped < min && requested >= min)
                return min;
            return capped;
        }

        /// <summary>
        /// Final spawn count after profile clamp and remaining EnemySpawnBudget slots.
        /// Never exceeds <see cref="AbsoluteActiveCap"/>.
        /// </summary>
        public static int ClampSpawnRequest(int requested, int remainingBudgetSlots)
        {
            int soft = Mathf.Clamp(requested, 0, AbsoluteActiveCap);
            return Mathf.Clamp(soft, 0, Mathf.Max(0, remainingBudgetSlots));
        }

        public static bool IsWithinExpectedBand(int activeCount, EncounterPopulationKind kind)
        {
            (int min, int max) = GetExpectedRange(kind);
            return activeCount >= min && activeCount <= max;
        }
    }
}
