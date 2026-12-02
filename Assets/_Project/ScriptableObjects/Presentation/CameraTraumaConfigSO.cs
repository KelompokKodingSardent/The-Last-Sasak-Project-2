using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Presentation
{
    /// <summary>
    /// Event-based camera trauma table (Re-make §31.5 / T-24).
    /// Trauma range 0–1; baseline decay 0.15s; multi-target bonus is logarithmic, capped +0.08.
    /// </summary>
    [CreateAssetMenu(fileName = "CFG-CameraTrauma_", menuName = "The Last Sasak/Presentation/Camera Trauma Config")]
    public class CameraTraumaConfigSO : ScriptableObject
    {
        public const float RemakeTraumaMin = 0f;
        public const float RemakeTraumaMax = 1f;
        public const float RemakeDecayDurationSeconds = 0.15f;

        public const float RemakeLightAttackTrauma = 0.08f;
        public const float RemakeHeavyFinisherTrauma = 0.25f;
        public const float RemakeStandardPerfectParryTrauma = 0.30f;
        public const float RemakeCinematicBossParryTrauma = 0.60f;
        public const float RemakeGuardBreakTrauma = 0.60f;

        public const float RemakeHeavyFinisherDirectionalKickUnits = 0.18f;
        public const float RemakeCinematicBossParryZoomInPercent = 0.12f;
        public const float RemakeMultiTargetBonusCap = 0.08f;

        [Header("Range / Decay (§31.5)")]
        [SerializeField] private Vector2 traumaRange = new Vector2(RemakeTraumaMin, RemakeTraumaMax);
        [SerializeField] private float decayDurationSeconds = RemakeDecayDurationSeconds;

        [Header("Event Trauma Adds (§31.5)")]
        [SerializeField] private float lightAttackTrauma = RemakeLightAttackTrauma;
        [SerializeField] private float heavyFinisherTrauma = RemakeHeavyFinisherTrauma;
        [SerializeField] private float standardPerfectParryTrauma = RemakeStandardPerfectParryTrauma;
        [SerializeField] private float cinematicBossParryTrauma = RemakeCinematicBossParryTrauma;
        [SerializeField] private float guardBreakTrauma = RemakeGuardBreakTrauma;

        [Header("Heavy / Cinematic Extras")]
        [SerializeField] private float heavyFinisherDirectionalKickUnits = RemakeHeavyFinisherDirectionalKickUnits;
        [SerializeField] private float cinematicBossParryZoomInPercent = RemakeCinematicBossParryZoomInPercent;

        [Header("Multi-Target Bonus (§31.5)")]
        [Tooltip("Maximum additional multi-target bonus (+0.08). Must not grow linearly without bound.")]
        [SerializeField] private float multiTargetBonusCap = RemakeMultiTargetBonusCap;

        [SerializeField] private bool isVerticalSliceBaseline = true;

        public Vector2 TraumaRange => traumaRange;
        public float DecayDurationSeconds => decayDurationSeconds;
        public float LightAttackTrauma => lightAttackTrauma;
        public float HeavyFinisherTrauma => heavyFinisherTrauma;
        public float StandardPerfectParryTrauma => standardPerfectParryTrauma;
        public float CinematicBossParryTrauma => cinematicBossParryTrauma;
        public float GuardBreakTrauma => guardBreakTrauma;
        public float HeavyFinisherDirectionalKickUnits => heavyFinisherDirectionalKickUnits;
        public float CinematicBossParryZoomInPercent => cinematicBossParryZoomInPercent;
        public float MultiTargetBonusCap => multiTargetBonusCap;
        public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;

        public float ClampTrauma(float trauma) =>
            Mathf.Clamp(trauma, traumaRange.x, traumaRange.y);

        public float GetEventTrauma(AttackCategory category)
        {
            switch (category)
            {
                case AttackCategory.Heavy:
                    return heavyFinisherTrauma;
                case AttackCategory.CinematicCounter:
                    return cinematicBossParryTrauma;
                case AttackCategory.ParryCounter:
                case AttackCategory.DodgeCounter:
                    return standardPerfectParryTrauma;
                case AttackCategory.Light:
                default:
                    return lightAttackTrauma;
            }
        }

        /// <summary>
        /// Logarithmic multi-target bonus capped at <see cref="multiTargetBonusCap"/>.
        /// hitCount ≤ 1 → 0. Never unbounded linear growth (§31.5).
        /// </summary>
        public float ComputeMultiTargetBonus(int hitCount)
        {
            if (hitCount <= 1 || multiTargetBonusCap <= 0f)
                return 0f;

            // log2(hitCount) grows slowly; normalize so many hits approach but do not exceed the cap.
            float t = Mathf.Log(hitCount, 2f) / Mathf.Log(8f, 2f); // ~full at 8 hits
            return Mathf.Clamp01(t) * multiTargetBonusCap;
        }

        /// <summary>Adds a single event trauma (+ optional multi-target bonus), then clamps to [0,1].</summary>
        public float ApplyEventTrauma(float currentTrauma, float eventTrauma, int hitCount = 1)
        {
            float next = currentTrauma + Mathf.Max(0f, eventTrauma) + ComputeMultiTargetBonus(hitCount);
            return ClampTrauma(next);
        }

        public void EditorApplyRemakeBaseline()
        {
            traumaRange = new Vector2(RemakeTraumaMin, RemakeTraumaMax);
            decayDurationSeconds = RemakeDecayDurationSeconds;
            lightAttackTrauma = RemakeLightAttackTrauma;
            heavyFinisherTrauma = RemakeHeavyFinisherTrauma;
            standardPerfectParryTrauma = RemakeStandardPerfectParryTrauma;
            cinematicBossParryTrauma = RemakeCinematicBossParryTrauma;
            guardBreakTrauma = RemakeGuardBreakTrauma;
            heavyFinisherDirectionalKickUnits = RemakeHeavyFinisherDirectionalKickUnits;
            cinematicBossParryZoomInPercent = RemakeCinematicBossParryZoomInPercent;
            multiTargetBonusCap = RemakeMultiTargetBonusCap;
            isVerticalSliceBaseline = true;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            traumaRange.x = Mathf.Min(traumaRange.x, traumaRange.y);
            traumaRange.x = Mathf.Max(0f, traumaRange.x);
            traumaRange.y = Mathf.Clamp(traumaRange.y, traumaRange.x, 1f);
            decayDurationSeconds = Mathf.Max(0.01f, decayDurationSeconds);
            multiTargetBonusCap = Mathf.Clamp(multiTargetBonusCap, 0f, 1f);
            cinematicBossParryZoomInPercent = Mathf.Clamp01(cinematicBossParryZoomInPercent);
        }
#endif
    }
}
