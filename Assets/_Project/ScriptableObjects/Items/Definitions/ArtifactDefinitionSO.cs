using System;
using UnityEngine;
using TheLastSasak.Data;

namespace TheLastSasak.Items.Definitions
{
    /// <summary>
    /// Artifact data contract (legacy design-sheet fields preserved + remake §15 / §11.7 / T-16 authority).
    /// Vertical Slice Active Artifacts: <see cref="ActiveArtifactKind.GendangBeleq"/> and
    /// <see cref="ActiveArtifactKind.PerisaiSasak"/>. Player has exactly two Active Artifact slots (§15.1).
    /// Cooldown starts immediately on successful activation. Runtime activation / interruption
    /// belongs to the central input-priority system (T-61) — this SO is the immutable data authority.
    /// Runtime mutable state must not be stored on this shared asset (§46.4).
    /// </summary>
    [CreateAssetMenu(fileName = "Artifact_", menuName = "The Last Sasak/Items/Artifact Definition")]
    public class ArtifactDefinitionSO : EquipmentDefinitionSO
    {
        // -------------------------------------------------------------------------
        // Remake §15 / §11.7 design-sheet constants
        // -------------------------------------------------------------------------

        /// <summary>§15.1 Player Active Artifact slot count.</summary>
        public const int RemakeActiveArtifactSlotCount = 2;

        /// <summary>§15.4 Artifact 1 keyboard binding.</summary>
        public const KeyCode RemakeArtifactSlot1Keyboard = KeyCode.Alpha1;

        /// <summary>§15.4 Artifact 2 keyboard binding.</summary>
        public const KeyCode RemakeArtifactSlot2Keyboard = KeyCode.Alpha2;

        /// <summary>§15.4 Artifact 1 gamepad binding label (LB).</summary>
        public const string RemakeArtifactSlot1GamepadLabel = "LB";

        /// <summary>§15.4 Artifact 2 gamepad binding label (RB).</summary>
        public const string RemakeArtifactSlot2GamepadLabel = "RB";

        /// <summary>§15.2 Gendang Beleq cooldown (seconds).</summary>
        public const float RemakeGendangBeleqCooldownSeconds = 14f;

        /// <summary>§15.2 Gendang Beleq sound-wave radius (meters).</summary>
        public const float RemakeGendangBeleqRadiusMeters = 5.5f;

        /// <summary>§15.2 Gendang Beleq HP damage.</summary>
        public const float RemakeGendangBeleqHpDamage = 45f;

        /// <summary>§15.2 Gendang Beleq ordinary-enemy stop duration (seconds).</summary>
        public const float RemakeGendangBeleqOrdinaryEnemyStopSeconds = 2.5f;

        /// <summary>§15.2 Gendang Beleq Elite/Boss Poise damage. Must not auto-grant free Boss Stun.</summary>
        public const float RemakeGendangBeleqEliteBossPoiseDamage = 90f;

        /// <summary>§15.2 Gendang Beleq never automatically grants a free Boss Stun.</summary>
        public const bool RemakeGendangBeleqGrantsFreeBossStun = false;

        /// <summary>§15.3 / §11.7 Perisai Sasak cooldown (seconds).</summary>
        public const float RemakePerisaiSasakCooldownSeconds = 18f;

        /// <summary>§15.3 / §11.7 Perisai Sasak Shield HP.</summary>
        public const float RemakePerisaiSasakShieldHp = 35f;

        /// <summary>§15.3 / §11.7 Perisai Sasak Shield duration (seconds).</summary>
        public const float RemakePerisaiSasakDurationSeconds = 4f;

        /// <summary>§11.7 Shield does not grant invulnerability / hit immunity.</summary>
        public const bool RemakeShieldGrantsInvulnerability = false;

        /// <summary>§11.7 Shield does not automatically remove status effects.</summary>
        public const bool RemakeShieldRemovesStatusEffects = false;

        /// <summary>§11.7 Fully absorbed damage may still produce impact feedback.</summary>
        public const bool RemakeShieldAbsorbedDamageProducesImpactFeedback = true;

        /// <summary>§11.7 Unused Shield HP expires when duration ends.</summary>
        public const bool RemakeShieldUnusedHpExpiresWithDuration = true;

        // -------------------------------------------------------------------------
        // Legacy design-sheet fields (serialized names preserved)
        // -------------------------------------------------------------------------

        [Header("Design Data (balance sheet)")]
        [SerializeField] private string culturalOrigin;
        [SerializeField] private ItemRarity rarity;
        [SerializeField] private string trigger;
        [TextArea(2, 5)]
        [SerializeField] private string effectDescription;
        [SerializeField] private float effectValue;
        [SerializeField] private float duration;
        [SerializeField] private float cooldown;
        [SerializeField] private int stackCap;
        [TextArea(1, 3)]
        [SerializeField] private string bossRule;
        [SerializeField] private string[] synergyIds;
        [SerializeField] private string[] antiSynergyIds;
        [SerializeField] private string source;
        [TextArea(1, 3)]
        [SerializeField] private string visualDesign;
        [SerializeField] private string loreId;
        [TextArea(2, 3)]
        [SerializeField] private string flavorText;

        [Header("Artifact Passive & Visual")]
        [TextArea(2, 4)]
        [SerializeField] private string passiveDescription;
        [Tooltip("Visual khusus artefak di UI/HUD (jika berbeda dari Icon utama).")]
        [SerializeField] private Sprite artifactVisual;

        // -------------------------------------------------------------------------
        // Remake §15 Active Artifact payload
        // -------------------------------------------------------------------------

        [Header("Remake Active Artifact (§15)")]
        [Tooltip("Vertical Slice active effect kind. None = legacy catalog / passive-only entry.")]
        [SerializeField] private ActiveArtifactKind activeKind = ActiveArtifactKind.None;

        [Tooltip("Gendang Beleq §15.2: sound-wave explosion radius in meters.")]
        [SerializeField] private float aoeRadiusMeters;

        [Tooltip("Gendang Beleq §15.2: HP damage dealt by the sound-wave.")]
        [SerializeField] private float aoeHpDamage;

        [Tooltip("Gendang Beleq §15.2: ordinary-enemy stop duration in seconds.")]
        [SerializeField] private float ordinaryEnemyStopSeconds;

        [Tooltip("Gendang Beleq §15.2: Elite/Boss Poise damage. Never auto-grants free Boss Stun.")]
        [SerializeField] private float eliteBossPoiseDamage;

        [Tooltip("Forced false for Gendang Beleq (§15.2) — Poise damage only, no free Boss Stun.")]
        [SerializeField] private bool grantsFreeBossStun;

        [Tooltip("Perisai Sasak §15.3 / §11.7: temporary Shield HP pool.")]
        [SerializeField] private float shieldHp;

        [Tooltip("True for Vertical Slice Active Artifacts generated by T-16.")]
        [SerializeField] private bool isVerticalSliceBaseline;

        [Tooltip("True when this catalog entry is deferred beyond Vertical Slice (P2+).")]
        [SerializeField] private bool deferredBeyondVerticalSlice;

        [Tooltip(
            "§15.5: Activation is an explicit player action processed by the central input-priority system. " +
            "Gameplay timing remains controlled by the action system.")]
        [SerializeField] private bool usesExplicitActivationState = true;

        // -------------------------------------------------------------------------
        // Public accessors (legacy names preserved)
        // -------------------------------------------------------------------------

        public string ArtifactId => ItemId;
        public string PassiveDescription => string.IsNullOrWhiteSpace(passiveDescription) ? Description : passiveDescription;
        public Sprite ArtifactVisual => artifactVisual != null ? artifactVisual : Icon;

        public string CulturalOrigin => culturalOrigin;
        public ItemRarity Rarity => rarity;
        public string Trigger => trigger;
        public string EffectDescription => effectDescription;
        public float EffectValue => effectValue;
        public float Duration => duration;
        public float Cooldown => cooldown;
        public int StackCap => stackCap;
        public string BossRule => bossRule;
        public string[] SynergyIds => synergyIds;
        public string[] AntiSynergyIds => antiSynergyIds;
        public string Source => source;
        public string VisualDesign => visualDesign;
        public string LoreId => loreId;
        public string FlavorText => flavorText;

        public ActiveArtifactKind ActiveKind => activeKind;
        public float AoeRadiusMeters => aoeRadiusMeters;
        public float AoeHpDamage => aoeHpDamage;
        public float OrdinaryEnemyStopSeconds => ordinaryEnemyStopSeconds;
        public float EliteBossPoiseDamage => eliteBossPoiseDamage;
        public bool GrantsFreeBossStun => grantsFreeBossStun;
        public float ShieldHp => shieldHp;
        public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;
        public bool DeferredBeyondVerticalSlice => deferredBeyondVerticalSlice;
        public bool UsesExplicitActivationState => usesExplicitActivationState;

        /// <summary>True when this asset authors a remake Active Artifact kind (§15.2–15.3).</summary>
        public bool IsRemakeActiveArtifact => activeKind != ActiveArtifactKind.None;

        /// <summary>True when this is the Gendang Beleq sound-wave Active Artifact.</summary>
        public bool IsGendangBeleq => activeKind == ActiveArtifactKind.GendangBeleq;

        /// <summary>True when this is the Perisai Sasak Shield Active Artifact.</summary>
        public bool IsPerisaiSasak => activeKind == ActiveArtifactKind.PerisaiSasak;

        // -------------------------------------------------------------------------
        // §15.4 input mapping helpers
        // -------------------------------------------------------------------------

        /// <summary>
        /// Returns the §15.4 keyboard binding for a 0-based Active Artifact slot index.
        /// Slot 0 → Alpha1, Slot 1 → Alpha2. Out of range → KeyCode.None.
        /// </summary>
        public static KeyCode GetKeyboardBindingForSlot(int slotIndex)
        {
            return slotIndex switch
            {
                0 => RemakeArtifactSlot1Keyboard,
                1 => RemakeArtifactSlot2Keyboard,
                _ => KeyCode.None
            };
        }

        /// <summary>
        /// Returns the §15.4 gamepad binding label for a 0-based Active Artifact slot index.
        /// Slot 0 → LB, Slot 1 → RB. Out of range → empty.
        /// </summary>
        public static string GetGamepadBindingLabelForSlot(int slotIndex)
        {
            return slotIndex switch
            {
                0 => RemakeArtifactSlot1GamepadLabel,
                1 => RemakeArtifactSlot2GamepadLabel,
                _ => string.Empty
            };
        }

        /// <summary>Clamps a slot index into the remake Active Artifact slot range [0, SlotCount).</summary>
        public static int ClampSlotIndex(int slotIndex)
        {
            if (slotIndex < 0)
                return 0;
            if (slotIndex >= RemakeActiveArtifactSlotCount)
                return RemakeActiveArtifactSlotCount - 1;
            return slotIndex;
        }

        // -------------------------------------------------------------------------
        // §15.5 interruption / activation policy
        // -------------------------------------------------------------------------

        /// <summary>
        /// Evaluates §15.5 Artifact activation policy for the given combat context.
        /// Never silently interrupts — Rejected means the action system must refuse activation.
        /// </summary>
        public static ArtifactActivationGate EvaluateActivationGate(ArtifactActivationContext context)
        {
            switch (context)
            {
                case ArtifactActivationContext.Locomotion:
                    return ArtifactActivationGate.Allowed;
                case ArtifactActivationContext.LightAttack:
                    return ArtifactActivationGate.AllowedViaCancelTransition;
                case ArtifactActivationContext.HeavyFinisher:
                case ArtifactActivationContext.Dash:
                case ArtifactActivationContext.Parry:
                case ArtifactActivationContext.MandatoryHitReaction:
                case ArtifactActivationContext.Knockdown:
                case ArtifactActivationContext.Death:
                case ArtifactActivationContext.CinematicBossParry:
                    return ArtifactActivationGate.Rejected;
                default:
                    return ArtifactActivationGate.Rejected;
            }
        }

        /// <summary>True when §15.5 permits activation in <paramref name="context"/> (including cancel-gated).</summary>
        public static bool IsActivationPermitted(ArtifactActivationContext context)
        {
            ArtifactActivationGate gate = EvaluateActivationGate(context);
            return gate == ArtifactActivationGate.Allowed
                   || gate == ArtifactActivationGate.AllowedViaCancelTransition;
        }

        /// <summary>True when activation is hard-rejected in <paramref name="context"/>.</summary>
        public static bool IsActivationRejected(ArtifactActivationContext context)
        {
            return EvaluateActivationGate(context) == ArtifactActivationGate.Rejected;
        }

        /// <summary>
        /// True when Light Attack activation requires an authorized cancel transition (§15.5).
        /// </summary>
        public static bool RequiresAuthorizedCancelTransition(ArtifactActivationContext context)
        {
            return EvaluateActivationGate(context) == ArtifactActivationGate.AllowedViaCancelTransition;
        }

        // -------------------------------------------------------------------------
        // §15.2 Gendang Beleq helpers
        // -------------------------------------------------------------------------

        /// <summary>Canonical cooldown for a remake Active Artifact kind.</summary>
        public static float GetCanonicalCooldownSeconds(ActiveArtifactKind kind)
        {
            return kind switch
            {
                ActiveArtifactKind.GendangBeleq => RemakeGendangBeleqCooldownSeconds,
                ActiveArtifactKind.PerisaiSasak => RemakePerisaiSasakCooldownSeconds,
                _ => 0f
            };
        }

        /// <summary>
        /// Resolves ordinary-enemy stop duration for Gendang Beleq.
        /// Returns 0 for non-Gendang kinds. Bosses are never auto-stunned (§15.2).
        /// </summary>
        public float ResolveOrdinaryEnemyStopSeconds()
        {
            if (activeKind != ActiveArtifactKind.GendangBeleq)
                return 0f;
            return ordinaryEnemyStopSeconds;
        }

        /// <summary>
        /// Resolves Elite/Boss Poise damage for Gendang Beleq.
        /// Never implies free Boss Stun — callers must apply Poise only.
        /// </summary>
        public float ResolveEliteBossPoiseDamage()
        {
            if (activeKind != ActiveArtifactKind.GendangBeleq)
                return 0f;
            return eliteBossPoiseDamage;
        }

        /// <summary>§15.2 lock: Gendang Beleq must not auto-grant free Boss Stun.</summary>
        public bool WouldGrantFreeBossStun()
        {
            if (activeKind != ActiveArtifactKind.GendangBeleq)
                return false;
            return grantsFreeBossStun;
        }

        // -------------------------------------------------------------------------
        // §15.3 / §11.7 Perisai Sasak Shield helpers
        // -------------------------------------------------------------------------

        /// <summary>
        /// Applies Shield absorption (§11.7): Shield absorbs eligible damage before HP.
        /// Remaining damage affects HP only if Shield is depleted.
        /// Does not grant invulnerability. Does not remove status effects.
        /// </summary>
        /// <param name="incomingDamage">Eligible damage before Shield.</param>
        /// <param name="currentShieldHp">Current Shield HP pool (≥ 0).</param>
        /// <param name="remainingShieldHp">Shield HP after absorption.</param>
        /// <param name="damageToHealth">Overflow damage applied to HP (0 if fully absorbed).</param>
        /// <param name="fullyAbsorbed">True when Shield absorbed the entire hit.</param>
        public static void ApplyShieldAbsorption(
            float incomingDamage,
            float currentShieldHp,
            out float remainingShieldHp,
            out float damageToHealth,
            out bool fullyAbsorbed)
        {
            float damage = Mathf.Max(0f, incomingDamage);
            float shield = Mathf.Max(0f, currentShieldHp);

            if (damage <= 0f || shield <= 0f)
            {
                remainingShieldHp = shield;
                damageToHealth = damage;
                fullyAbsorbed = false;
                return;
            }

            if (damage <= shield)
            {
                remainingShieldHp = shield - damage;
                damageToHealth = 0f;
                fullyAbsorbed = true;
                return;
            }

            remainingShieldHp = 0f;
            damageToHealth = damage - shield;
            fullyAbsorbed = false;
        }

        /// <summary>
        /// True when unused Shield HP should expire at duration end (§11.7).
        /// Always true for remake Perisai Sasak.
        /// </summary>
        public bool ShouldExpireUnusedShieldWithDuration()
        {
            return activeKind == ActiveArtifactKind.PerisaiSasak && RemakeShieldUnusedHpExpiresWithDuration;
        }

        /// <summary>§11.7: Shield never grants invulnerability / automatic hit immunity.</summary>
        public bool ShieldGrantsInvulnerability => RemakeShieldGrantsInvulnerability;

        /// <summary>§11.7: Shield never auto-removes status effects.</summary>
        public bool ShieldRemovesStatusEffects => RemakeShieldRemovesStatusEffects;

        /// <summary>§11.7: Fully absorbed hits may still produce impact feedback.</summary>
        public bool AbsorbedDamageProducesImpactFeedback => RemakeShieldAbsorbedDamageProducesImpactFeedback;

        /// <summary>Resolves authored Shield HP for Perisai Sasak; 0 for other kinds.</summary>
        public float ResolveShieldHp()
        {
            if (activeKind != ActiveArtifactKind.PerisaiSasak)
                return 0f;
            return shieldHp;
        }

        /// <summary>Resolves authored Shield duration for Perisai Sasak; 0 for other kinds.</summary>
        public float ResolveShieldDurationSeconds()
        {
            if (activeKind != ActiveArtifactKind.PerisaiSasak)
                return 0f;
            return duration;
        }

        // -------------------------------------------------------------------------
        // Legacy + remake editor write paths
        // -------------------------------------------------------------------------

        public void ApplyDesignData(
            string id,
            string displayName,
            string origin,
            ItemRarity itemRarity,
            string effectTrigger,
            string effectDesc,
            float value,
            float effectDuration,
            float effectCooldown,
            int stacks,
            string bossRuleText,
            string[] synergy,
            string[] antiSynergy,
            string itemSource,
            string visual,
            string lore,
            string flavor)
        {
            SetIdentity(NormalizeArtifactItemId(id), displayName, effectDesc);
            culturalOrigin = origin;
            rarity = itemRarity;
            trigger = effectTrigger;
            effectDescription = effectDesc;
            effectValue = value;
            duration = effectDuration;
            cooldown = effectCooldown;
            stackCap = stacks;
            bossRule = bossRuleText;
            synergyIds = synergy ?? Array.Empty<string>();
            antiSynergyIds = antiSynergy ?? Array.Empty<string>();
            source = itemSource;
            visualDesign = visual;
            loreId = lore;
            flavorText = flavor;
            passiveDescription = string.IsNullOrWhiteSpace(effectDesc) ? flavor : effectDesc;
        }

        /// <summary>
        /// Editor / generator write path for remake Vertical Slice Active Artifacts (§15 / T-16).
        /// Applies canonical sheet values for <see cref="ActiveArtifactKind.GendangBeleq"/> or
        /// <see cref="ActiveArtifactKind.PerisaiSasak"/>.
        /// </summary>
        public void EditorConfigureRemakeVerticalSliceActive(
            ActiveArtifactKind kind,
            string id,
            string displayName,
            string origin,
            ItemRarity itemRarity,
            string itemSource,
            string lore,
            string flavor,
            string visual)
        {
            if (kind == ActiveArtifactKind.None)
                throw new ArgumentException("Remake VS Active Artifact kind must not be None.", nameof(kind));

            string effectDesc;
            string effectTrigger;
            string bossRuleText;
            float value;
            float effectDuration;
            float effectCooldown;

            switch (kind)
            {
                case ActiveArtifactKind.GendangBeleq:
                    effectTrigger = "Active Artifact (explicit activation)";
                    effectDesc =
                        "Sound-wave explosion: 5.5m radius, 45 HP damage, 2.5s ordinary-enemy stop, " +
                        "90 Elite/Boss Poise damage. Does not auto-grant free Boss Stun (§15.2).";
                    bossRuleText = "Poise damage only — never free Boss Stun (§15.2).";
                    value = RemakeGendangBeleqHpDamage;
                    effectDuration = RemakeGendangBeleqOrdinaryEnemyStopSeconds;
                    effectCooldown = RemakeGendangBeleqCooldownSeconds;
                    break;

                case ActiveArtifactKind.PerisaiSasak:
                    effectTrigger = "Active Artifact (explicit activation)";
                    effectDesc =
                        "Temporary protective shield: 35 Shield HP for 4.0s. Absorbs eligible damage before HP; " +
                        "does not grant invulnerability (§15.3 / §11.7).";
                    bossRuleText = "Shield follows §11.7 — no invulnerability, no auto status clear.";
                    value = RemakePerisaiSasakShieldHp;
                    effectDuration = RemakePerisaiSasakDurationSeconds;
                    effectCooldown = RemakePerisaiSasakCooldownSeconds;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unsupported ActiveArtifactKind.");
            }

            ApplyDesignData(
                id,
                displayName,
                origin,
                itemRarity,
                effectTrigger,
                effectDesc,
                value,
                effectDuration,
                effectCooldown,
                stacks: 1,
                bossRuleText,
                synergy: Array.Empty<string>(),
                antiSynergy: Array.Empty<string>(),
                itemSource,
                visual,
                lore,
                flavor);

            activeKind = kind;
            isVerticalSliceBaseline = true;
            deferredBeyondVerticalSlice = false;
            usesExplicitActivationState = true;
            stackCap = 1;

            ApplyCanonicalActivePayload(kind);
        }

        /// <summary>Marks a catalog artifact as out of Vertical Slice baseline scope (P2+).</summary>
        public void EditorMarkDeferredBeyondVerticalSlice(bool deferred = true)
        {
            deferredBeyondVerticalSlice = deferred;
            if (deferred)
            {
                isVerticalSliceBaseline = false;
                // Leave activeKind as-authored so tooling can still inspect; generator only marks legacy None.
            }
        }

        /// <summary>Forces canonical remake payload numbers for the current <see cref="ActiveKind"/>.</summary>
        public void EditorApplyCanonicalActivePayload()
        {
            if (activeKind == ActiveArtifactKind.None)
                return;
            ApplyCanonicalActivePayload(activeKind);
            cooldown = GetCanonicalCooldownSeconds(activeKind);
            if (activeKind == ActiveArtifactKind.GendangBeleq)
            {
                effectValue = RemakeGendangBeleqHpDamage;
                duration = RemakeGendangBeleqOrdinaryEnemyStopSeconds;
            }
            else if (activeKind == ActiveArtifactKind.PerisaiSasak)
            {
                effectValue = RemakePerisaiSasakShieldHp;
                duration = RemakePerisaiSasakDurationSeconds;
            }
        }

        private void ApplyCanonicalActivePayload(ActiveArtifactKind kind)
        {
            switch (kind)
            {
                case ActiveArtifactKind.GendangBeleq:
                    aoeRadiusMeters = RemakeGendangBeleqRadiusMeters;
                    aoeHpDamage = RemakeGendangBeleqHpDamage;
                    ordinaryEnemyStopSeconds = RemakeGendangBeleqOrdinaryEnemyStopSeconds;
                    eliteBossPoiseDamage = RemakeGendangBeleqEliteBossPoiseDamage;
                    grantsFreeBossStun = RemakeGendangBeleqGrantsFreeBossStun;
                    shieldHp = 0f;
                    break;

                case ActiveArtifactKind.PerisaiSasak:
                    aoeRadiusMeters = 0f;
                    aoeHpDamage = 0f;
                    ordinaryEnemyStopSeconds = 0f;
                    eliteBossPoiseDamage = 0f;
                    grantsFreeBossStun = false;
                    shieldHp = RemakePerisaiSasakShieldHp;
                    break;

                default:
                    aoeRadiusMeters = 0f;
                    aoeHpDamage = 0f;
                    ordinaryEnemyStopSeconds = 0f;
                    eliteBossPoiseDamage = 0f;
                    grantsFreeBossStun = false;
                    shieldHp = 0f;
                    break;
            }
        }

        private static string NormalizeArtifactItemId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return string.Empty;

            return id.Trim().ToLowerInvariant().Replace(' ', '.');
        }

        protected override void OnValidate()
        {
            SetCategory(ItemCategory.Artifact);
            base.OnValidate();

            usesExplicitActivationState = true;

            if (isVerticalSliceBaseline)
            {
                deferredBeyondVerticalSlice = false;

                if (activeKind == ActiveArtifactKind.None)
                {
                    Debug.LogWarning(
                        $"[{nameof(ArtifactDefinitionSO)}] '{name}' ({ItemId}) VS baseline requires an ActiveArtifactKind.",
                        this);
                }
                else
                {
                    ApplyCanonicalActivePayload(activeKind);
                    cooldown = GetCanonicalCooldownSeconds(activeKind);

                    if (activeKind == ActiveArtifactKind.GendangBeleq)
                    {
                        effectValue = RemakeGendangBeleqHpDamage;
                        duration = RemakeGendangBeleqOrdinaryEnemyStopSeconds;
                        if (grantsFreeBossStun)
                        {
                            Debug.LogWarning(
                                $"[{nameof(ArtifactDefinitionSO)}] '{name}' ({ItemId}) Gendang Beleq must not " +
                                "auto-grant free Boss Stun (§15.2). Forcing false.",
                                this);
                            grantsFreeBossStun = false;
                        }
                    }
                    else if (activeKind == ActiveArtifactKind.PerisaiSasak)
                    {
                        effectValue = RemakePerisaiSasakShieldHp;
                        duration = RemakePerisaiSasakDurationSeconds;
                        shieldHp = RemakePerisaiSasakShieldHp;
                    }
                }
            }
            else if (activeKind != ActiveArtifactKind.None)
            {
                // Non-baseline but remake-kind authored: keep payload coherent without forcing VS flag.
                if (activeKind == ActiveArtifactKind.GendangBeleq)
                    grantsFreeBossStun = false;
            }

            cooldown = Mathf.Max(0f, cooldown);
            duration = Mathf.Max(0f, duration);
            aoeRadiusMeters = Mathf.Max(0f, aoeRadiusMeters);
            aoeHpDamage = Mathf.Max(0f, aoeHpDamage);
            ordinaryEnemyStopSeconds = Mathf.Max(0f, ordinaryEnemyStopSeconds);
            eliteBossPoiseDamage = Mathf.Max(0f, eliteBossPoiseDamage);
            shieldHp = Mathf.Max(0f, shieldHp);
            stackCap = Mathf.Max(0, stackCap);

            // Active remake artifacts are activation-driven; empty passive StatModifiers is valid.
            if (!IsRemakeActiveArtifact && (statModifiers == null || statModifiers.Count == 0) && !deferredBeyondVerticalSlice)
            {
                Debug.LogWarning(
                    $"[{nameof(ArtifactDefinitionSO)}] '{name}' ({ItemId}) belum memiliki StatModifiers pasif.",
                    this);
            }
        }
    }
}
