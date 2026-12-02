using System;
using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Presentation
{
    /// <summary>
    /// Per-class telegraph presentation style (color / shape / audio cue notes)
    /// plus enemy hit-flash durations (Re-make §8.4 / §33.1–33.2 / T-24).
    /// Color is never the sole threat cue (§2.5).
    /// </summary>
    [Serializable]
    public struct TelegraphClassStyle
    {
        public TelegraphClass telegraphClass;
        public Color primaryColor;
        public TelegraphShapeType shapeType;
        [TextArea(1, 2)] public string shapeDescription;
        [TextArea(1, 2)] public string audioCueDescription;
        public bool requiresUnlitOrEmissiveWarning;
        public bool mustBeFullyVisibleBeforeImpact;
    }

    [CreateAssetMenu(fileName = "CFG-Telegraph_", menuName = "The Last Sasak/Presentation/Telegraph Style Config")]
    public class TelegraphStyleConfigSO : ScriptableObject
    {
        // §33.1 authored colors
        public static readonly Color RemakeParryableColor = new Color(1f, 0.6f, 0f, 1f);          // #FF9900
        public static readonly Color RemakeCinematicBossColor = new Color(1f, 0.8431373f, 0f, 1f); // #FFD700
        public static readonly Color RemakeUnparryableColor = new Color(1f, 0.1333333f, 0.1333333f, 1f); // #FF2222

        // §33.2 hit flash
        public static readonly Color RemakeHpDamageFlashColor = Color.white;
        public static readonly Color RemakePoiseDamageFlashColor = new Color(0.55f, 0.35f, 0.95f, 1f); // blue-purple
        public static readonly Color RemakeCriticalHitFlashColor = new Color(1f, 0.75f, 0.2f, 1f); // yellow-orange
        public const float RemakeHpHitFlashDurationSeconds = 0.07f;

        [Header("Telegraph Styles (§8.4 / §33.1)")]
        [SerializeField] private TelegraphClassStyle parryableStyle;
        [SerializeField] private TelegraphClassStyle cinematicBossStyle;
        [SerializeField] private TelegraphClassStyle unparryableStyle;

        [Header("Enemy Hit Flash (§33.2)")]
        [SerializeField] private Color hpDamageFlashColor = RemakeHpDamageFlashColor;
        [SerializeField] private Color poiseDamageFlashColor = RemakePoiseDamageFlashColor;
        [SerializeField] private Color criticalHitFlashColor = RemakeCriticalHitFlashColor;
        [SerializeField] private float hpHitFlashDurationSeconds = RemakeHpHitFlashDurationSeconds;

        [Tooltip("§33.2 Guard Break uses a dedicated stronger break effect (presentation hook).")]
        [SerializeField] private bool guardBreakUsesDedicatedStrongerEffect = true;

        [Tooltip("§2.5 Color is never the sole threat cue.")]
        [SerializeField] private bool colorNeverSoleThreatCue = true;

        [SerializeField] private bool isVerticalSliceBaseline = true;

        public TelegraphClassStyle ParryableStyle => parryableStyle;
        public TelegraphClassStyle CinematicBossStyle => cinematicBossStyle;
        public TelegraphClassStyle UnparryableStyle => unparryableStyle;
        public Color HpDamageFlashColor => hpDamageFlashColor;
        public Color PoiseDamageFlashColor => poiseDamageFlashColor;
        public Color CriticalHitFlashColor => criticalHitFlashColor;
        public float HpHitFlashDurationSeconds => hpHitFlashDurationSeconds;
        public bool GuardBreakUsesDedicatedStrongerEffect => guardBreakUsesDedicatedStrongerEffect;
        public bool ColorNeverSoleThreatCue => colorNeverSoleThreatCue;
        public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;

        public TelegraphClassStyle GetStyle(TelegraphClass telegraphClass)
        {
            switch (telegraphClass)
            {
                case TelegraphClass.CinematicBossOpportunity:
                    return cinematicBossStyle;
                case TelegraphClass.Unparryable:
                    return unparryableStyle;
                case TelegraphClass.Parryable:
                default:
                    return parryableStyle;
            }
        }

        public Color GetPrimaryColor(TelegraphClass telegraphClass) =>
            GetStyle(telegraphClass).primaryColor;

        public TelegraphShapeType GetShape(TelegraphClass telegraphClass) =>
            GetStyle(telegraphClass).shapeType;

        public Color GetHitFlashColorForHpDamage() => hpDamageFlashColor;
        public Color GetHitFlashColorForPoiseDamage() => poiseDamageFlashColor;
        public Color GetHitFlashColorForCritical() => criticalHitFlashColor;

        public void EditorApplyRemakeBaseline()
        {
            parryableStyle = new TelegraphClassStyle
            {
                telegraphClass = TelegraphClass.Parryable,
                primaryColor = RemakeParryableColor,
                shapeType = TelegraphShapeType.Cone, // four-point star indicator (presentation mesh)
                shapeDescription = "Four-point star indicator (§33.1 / §8.4).",
                audioCueDescription = "High-pitched audio cue.",
                requiresUnlitOrEmissiveWarning = false,
                mustBeFullyVisibleBeforeImpact = true
            };

            cinematicBossStyle = new TelegraphClassStyle
            {
                telegraphClass = TelegraphClass.CinematicBossOpportunity,
                primaryColor = RemakeCinematicBossColor,
                shapeType = TelegraphShapeType.ExpandingRing,
                shapeDescription = "Expanding resonance ring (§33.1 / §8.4).",
                audioCueDescription = "Distinct high-pitched audio cue.",
                requiresUnlitOrEmissiveWarning = false,
                mustBeFullyVisibleBeforeImpact = true
            };

            unparryableStyle = new TelegraphClassStyle
            {
                telegraphClass = TelegraphClass.Unparryable,
                primaryColor = RemakeUnparryableColor,
                shapeType = TelegraphShapeType.Circle,
                shapeDescription = "Strong geometric floor indicator (§33.1 / §8.4).",
                audioCueDescription = "Unparryable warning stinger (multi-channel with shape).",
                requiresUnlitOrEmissiveWarning = true,
                mustBeFullyVisibleBeforeImpact = true
            };

            hpDamageFlashColor = RemakeHpDamageFlashColor;
            poiseDamageFlashColor = RemakePoiseDamageFlashColor;
            criticalHitFlashColor = RemakeCriticalHitFlashColor;
            hpHitFlashDurationSeconds = RemakeHpHitFlashDurationSeconds;
            guardBreakUsesDedicatedStrongerEffect = true;
            colorNeverSoleThreatCue = true;
            isVerticalSliceBaseline = true;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            hpHitFlashDurationSeconds = Mathf.Max(0f, hpHitFlashDurationSeconds);
            colorNeverSoleThreatCue = true;
            if (parryableStyle.mustBeFullyVisibleBeforeImpact == false &&
                parryableStyle.telegraphClass == TelegraphClass.Parryable)
            {
                // leave authorable; unparryable forced below
            }

            unparryableStyle.mustBeFullyVisibleBeforeImpact = true;
            unparryableStyle.requiresUnlitOrEmissiveWarning = true;
        }
#endif
    }
}
