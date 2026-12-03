using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Items.Modifiers;
using UnityEngine;

namespace TheLastSasak.Items.Definitions
{
    /// <summary>
    /// Weapon data contract (legacy fields preserved + remake vertical-slice authority, Re-make §13 / §25.1).
    /// Runtime combat timing authority for remake is <see cref="RemakeComboChain"/> (<see cref="AttackComboSO"/>).
    /// Legacy <see cref="ComboChain"/> remains for pre-remake callers until T-52/T-58 cutover.
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon_", menuName = "The Last Sasak/Items/Weapon Definition")]
    public class WeaponDefinitionSO : EquipmentDefinitionSO
    {
        /// <summary>Remake weapon progression cap (Re-make §25.1 Level 1–7).</summary>
        public const int RemakeMaxWeaponLevel = 7;

        // --- §13.1 baseline constants (design sheet) ---

        public const float KerisBaseHpDamage = 18f;
        public const float KerisBasePoiseDamage = 12f;
        public const float KerisCritChance = 0.15f;
        public const float KerisCritMultiplier = 1.50f;
        public const float KerisAttackRangeMeters = 2.4f;
        public const float KerisAttackAngleDegrees = 85f;
        public const int KerisComboHits = 5;
        public const float KerisTotalComboDurationSeconds = 1.65f;
        public const float KerisWindProjectileRangeMeters = 4.5f;

        public const float KujangBaseHpDamage = 34f;
        public const float KujangBasePoiseDamage = 32f;
        public const float KujangCritChance = 0.10f;
        public const float KujangCritMultiplier = 1.60f;
        public const float KujangAttackRangeMeters = 3.1f;
        public const float KujangAttackAngleDegrees = 180f;
        public const int KujangComboHits = 3;
        public const float KujangTotalComboDurationSeconds = 1.75f;
        public const float KujangGroundSlamRadiusMeters = 2.8f;

        /// <summary>§13.4 expected Keris theoretical DPS after crit factor (design sheet).</summary>
        public const float KerisExpectedTheoreticalDps = 63.9f;

        /// <summary>§13.4 expected Kujang theoretical DPS after crit factor (design sheet).</summary>
        public const float KujangExpectedTheoreticalDps = 71.1f;

        private const float ComboDurationToleranceSeconds = 0.08f;
        private const float BalanceDpsTolerance = 0.15f;

        [Header("Weapon Classification")]
        [SerializeField] private WeaponType weaponType = WeaponType.Sword;

        [Header("Design Data (balance sheet)")]
        [SerializeField] private string englishName;
        [SerializeField] private string culturalOrigin;
        [SerializeField] private ItemRarity rarity;
        [SerializeField] private int unlockLevel = 1;
        [SerializeField] private float baseDamage = 10f;
        [SerializeField] private float attackSpeed = 1f;
        [SerializeField] private float range = 1.8f;
        [Range(0f, 1f)]
        [SerializeField] private float critChance = 0.1f;
        [SerializeField] private float critMultiplier = 1.75f;
        [SerializeField] private ParryType parryType = ParryType.Balanced;
        [TextArea(2, 4)]
        [SerializeField] private string uniqueMechanic;
        [SerializeField] private string activeSkillName;
        [TextArea(2, 4)]
        [SerializeField] private string activeSkillDescription;
        [SerializeField] private int maxUpgradeLevel = RemakeMaxWeaponLevel;
        [SerializeField] private string source;
        [SerializeField] private string loreId;
        [TextArea(2, 3)]
        [SerializeField] private string flavorText;

        [Header("Combat & Animation (Legacy)")]
        [Tooltip("Legacy combo chain. Prefer RemakeComboChain (AttackComboSO) for remake combat.")]
        [SerializeField] private AttackDefinitionSO[] comboChain;
        [Tooltip("Opsional. Kosongkan jika menggunakan default Animator player.")]
        [SerializeField] private AnimatorOverrideController animatorOverride;

        [Header("Remake Combat (§13 / T-12)")]
        [Tooltip("Base Poise damage per connected hit before AttackComboSO.poiseMultiplier.")]
        [SerializeField] private float basePoiseDamage;
        [Tooltip("Melee sweep angle in degrees (Keris 85°, Kujang 180°).")]
        [SerializeField] private float attackAngleDegrees = 90f;
        [Tooltip("Design-sheet combo hit count (Keris 5 / Kujang 3).")]
        [SerializeField] private int comboHitCount;
        [Tooltip("Design-sheet total uninterrupted combo duration in seconds.")]
        [SerializeField] private float totalComboDuration;
        [Tooltip("Remake authority combo chain (AttackComboSO). Last entry is the finisher.")]
        [SerializeField] private AttackComboSO[] remakeComboChain;
        [SerializeField] private WeaponFinisherKind finisherKind = WeaponFinisherKind.None;
        [Tooltip("Keris §13.2: fifth-hit wind wave baseline range (meters).")]
        [SerializeField] private float finisherProjectileRange;
        [Tooltip("Kujang §13.3: third-hit ground slam baseline radius (meters).")]
        [SerializeField] private float finisherAoERadius;
        [Tooltip("True for Vertical Slice playable weapons (Keris / Kujang).")]
        [SerializeField] private bool isVerticalSliceWeapon;
        [Tooltip("True when this catalog entry is deferred beyond Vertical Slice (P2+).")]
        [SerializeField] private bool deferredBeyondVerticalSlice;

        [Header("Presentation & Stats")]
        [Tooltip("ID object visual di bawah WeaponSocket (contoh: KlewangVisual).")]
        [SerializeField] private string weaponVisualId;
        [TextArea(2, 4)]
        [SerializeField] private string weaponDescription;
        [SerializeField] private List<StatModifier> baseModifiers = new List<StatModifier>();

        // Alias kompatibilitas dengan rancangan & kode lama
        public string WeaponId => ItemId;
        public WeaponType WeaponType => weaponType;
        public IReadOnlyList<AttackDefinitionSO> ComboChain => comboChain;
        public AnimatorOverrideController AnimatorOverride => animatorOverride;
        public string WeaponVisualId => weaponVisualId;
        public string WeaponDescription => string.IsNullOrWhiteSpace(weaponDescription) ? Description : weaponDescription;
        public IReadOnlyList<StatModifier> BaseModifiers => baseModifiers;

        public string EnglishName => englishName;
        public string CulturalOrigin => culturalOrigin;
        public ItemRarity Rarity => rarity;
        public int UnlockLevel => unlockLevel;
        public float BaseDamage => baseDamage;
        public float AttackSpeed => attackSpeed;
        public float Range => range;
        public float CritChance => critChance;
        public float CritMultiplier => critMultiplier;
        public ParryType ParryType => parryType;
        public string UniqueMechanic => uniqueMechanic;
        public string ActiveSkillName => activeSkillName;
        public string ActiveSkillDescription => activeSkillDescription;
        public int MaxUpgradeLevel => maxUpgradeLevel;
        public string Source => source;
        public string LoreId => loreId;
        public string FlavorText => flavorText;

        public float BasePoiseDamage => basePoiseDamage;
        public float AttackAngleDegrees => attackAngleDegrees;
        public int ComboHitCount => comboHitCount;
        public float TotalComboDuration => totalComboDuration;
        public IReadOnlyList<AttackComboSO> RemakeComboChain => remakeComboChain;
        public WeaponFinisherKind FinisherKind => finisherKind;
        public float FinisherProjectileRange => finisherProjectileRange;
        public float FinisherAoERadius => finisherAoERadius;
        public bool IsVerticalSliceWeapon => isVerticalSliceWeapon;
        public bool DeferredBeyondVerticalSlice => deferredBeyondVerticalSlice;

        /// <summary>
        /// Prefer remake <see cref="AttackComboSO"/> chain when authored; otherwise empty.
        /// </summary>
        public bool HasRemakeComboChain =>
            remakeComboChain != null && remakeComboChain.Length > 0;

        public float GetRawDps()
        {
            return CombatCalculator.CalculateRawDps(baseDamage, attackSpeed, critChance, critMultiplier);
        }

        /// <summary>
        /// Uninterrupted single-target combo damage assuming Light hits = base and
        /// final hit uses Heavy Finisher damage multiplier (§13.4 / §6.4).
        /// </summary>
        public float ComputeTheoreticalComboDamage()
        {
            int hits = ResolveComboHitCount();
            if (hits <= 0 || baseDamage <= 0f)
                return 0f;

            float finisherMul = CombatTaxonomy.HeavyFinisherDamageMultiplier;
            if (hits == 1)
                return baseDamage * finisherMul;

            return ((hits - 1) * baseDamage) + (baseDamage * finisherMul);
        }

        /// <summary>
        /// Theoretical uninterrupted DPS before crit expectation (§13.4).
        /// </summary>
        public float ComputeTheoreticalDpsUninterrupted()
        {
            float duration = ResolveTotalComboDuration();
            if (duration <= 0f)
                return 0f;
            return ComputeTheoreticalComboDamage() / duration;
        }

        /// <summary>
        /// Expected critical factor: 1 + (critChance × (critMultiplier − 1)) (§13.4).
        /// </summary>
        public float ComputeExpectedCriticalFactor()
        {
            float chance = Mathf.Clamp01(critChance);
            float bonus = Mathf.Max(0f, critMultiplier - 1f);
            return 1f + (chance * bonus);
        }

        /// <summary>
        /// Expected theoretical DPS including crit expectation (§13.4).
        /// Excludes miss, movement, recovery, reactions, counters, upgrades, anomaly, defenses.
        /// </summary>
        public float ComputeExpectedTheoreticalDps()
        {
            return ComputeTheoreticalDpsUninterrupted() * ComputeExpectedCriticalFactor();
        }

        /// <summary>
        /// Sum of authored remake combo action durations (seconds). 0 when chain empty.
        /// </summary>
        public float SumRemakeComboDurations()
        {
            if (remakeComboChain == null || remakeComboChain.Length == 0)
                return 0f;

            float sum = 0f;
            for (int i = 0; i < remakeComboChain.Length; i++)
            {
                if (remakeComboChain[i] != null)
                    sum += remakeComboChain[i].TotalActionDuration;
            }

            return sum;
        }

        /// <summary>Maps legacy DefinitionSO weapon enum names to balance-sheet WeaponType.</summary>
        public static WeaponType MapLegacyWeaponTypeName(string legacyName)
        {
            if (string.IsNullOrWhiteSpace(legacyName))
                return WeaponType.Sword;

            switch (legacyName.Trim())
            {
                case "Klewang":
                    return WeaponType.Sword;
                case "FastSword":
                    return WeaponType.Dagger;
                case "HeavyBlade":
                    return WeaponType.Axe;
                case "Keris":
                case "Kris":
                    return WeaponType.Keris;
                case "Kujang":
                    return WeaponType.Kujang;
                case "Badik":
                    return WeaponType.Badik;
                default:
                    return System.Enum.TryParse(legacyName, true, out WeaponType parsed)
                        ? parsed
                        : WeaponType.Other;
            }
        }

        public void ApplyDesignData(
            string id,
            string displayName,
            string english,
            WeaponType type,
            string origin,
            ItemRarity itemRarity,
            int unlock,
            float dmg,
            float atkSpd,
            float weaponRange,
            float crit,
            float critMult,
            ParryType parry,
            string mechanic,
            string activeName,
            string activeDesc,
            int maxUpgrade,
            string itemSource,
            string lore,
            string flavor)
        {
            SetIdentity(NormalizeWeaponItemId(id), displayName, mechanic);
            englishName = english;
            weaponType = type;
            culturalOrigin = origin;
            rarity = itemRarity;
            unlockLevel = Mathf.Max(1, unlock);
            baseDamage = dmg;
            attackSpeed = atkSpd;
            range = weaponRange;
            critChance = crit;
            critMultiplier = critMult;
            parryType = parry;
            uniqueMechanic = mechanic;
            activeSkillName = activeName;
            activeSkillDescription = activeDesc;
            maxUpgradeLevel = Mathf.Max(1, maxUpgrade);
            source = itemSource;
            loreId = lore;
            flavorText = flavor;
            if (!string.IsNullOrWhiteSpace(flavor))
                weaponDescription = flavor;

            RebuildBaseModifiersFromDesign();
        }

        /// <summary>
        /// Editor / generator write path for remake vertical-slice weapon stats (§13 / §25.1).
        /// Does not mutate shared AttackComboSO assets — only assigns references.
        /// </summary>
        public void EditorConfigureRemakeVerticalSlice(
            string id,
            string displayName,
            string english,
            WeaponType type,
            string origin,
            ItemRarity itemRarity,
            float hpDamage,
            float poiseDamage,
            float weaponRange,
            float angleDegrees,
            float crit,
            float critMult,
            int hits,
            float comboDurationSeconds,
            WeaponFinisherKind finisher,
            float projectileRange,
            float aoeRadius,
            AttackComboSO[] remakeChain,
            ParryType parry,
            string mechanic,
            string activeName,
            string activeDesc,
            string itemSource,
            string lore,
            string flavor,
            string visualId)
        {
            ApplyDesignData(
                id,
                displayName,
                english,
                type,
                origin,
                itemRarity,
                unlock: 1,
                dmg: hpDamage,
                atkSpd: 1f,
                weaponRange: weaponRange,
                crit: crit,
                critMult: critMult,
                parry: parry,
                mechanic: mechanic,
                activeName: activeName,
                activeDesc: activeDesc,
                maxUpgrade: RemakeMaxWeaponLevel,
                itemSource: itemSource,
                lore: lore,
                flavor: flavor);

            basePoiseDamage = Mathf.Max(0f, poiseDamage);
            attackAngleDegrees = Mathf.Max(0f, angleDegrees);
            comboHitCount = Mathf.Max(0, hits);
            totalComboDuration = Mathf.Max(0f, comboDurationSeconds);
            remakeComboChain = remakeChain ?? System.Array.Empty<AttackComboSO>();
            finisherKind = finisher;
            finisherProjectileRange = Mathf.Max(0f, projectileRange);
            finisherAoERadius = Mathf.Max(0f, aoeRadius);
            isVerticalSliceWeapon = true;
            deferredBeyondVerticalSlice = false;
            weaponVisualId = visualId ?? string.Empty;
        }

        /// <summary>Marks a catalog weapon as out of Vertical Slice scope (P2+).</summary>
        public void EditorMarkDeferredBeyondVerticalSlice(bool deferred = true)
        {
            deferredBeyondVerticalSlice = deferred;
            if (deferred)
                isVerticalSliceWeapon = false;
        }

        public void SetRemakeComboChain(AttackComboSO[] chain)
        {
            remakeComboChain = chain ?? System.Array.Empty<AttackComboSO>();
        }

        public void SetLegacyComboChain(AttackDefinitionSO[] chain)
        {
            comboChain = chain ?? System.Array.Empty<AttackDefinitionSO>();
        }

        public void SetBaseModifiers(List<StatModifier> modifiers)
        {
            baseModifiers = modifiers ?? new List<StatModifier>();
        }

        protected void RebuildBaseModifiersFromDesign()
        {
            var list = new List<StatModifier>();
            if (Mathf.Abs(baseDamage) > 0.0001f)
            {
                list.Add(new StatModifier(StatType.AttackDamage, ModifierOperation.Additive, baseDamage));
            }

            if (Mathf.Abs(attackSpeed) > 0.0001f)
            {
                list.Add(new StatModifier(StatType.AttackSpeed, ModifierOperation.Multiplicative, attackSpeed - 1f));
            }

            baseModifiers = list;
        }

        private static string NormalizeWeaponItemId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return string.Empty;

            return id.Trim().ToLowerInvariant().Replace(' ', '.');
        }

        public override IEnumerable<StatModifier> GetScopedModifiers()
        {
            for (int i = 0; i < baseModifiers.Count; i++)
            {
                yield return baseModifiers[i].WithSource(ItemId);
            }
        }

        private int ResolveComboHitCount()
        {
            if (comboHitCount > 0)
                return comboHitCount;
            if (remakeComboChain != null && remakeComboChain.Length > 0)
                return remakeComboChain.Length;
            if (comboChain != null && comboChain.Length > 0)
                return comboChain.Length;
            return 0;
        }

        private float ResolveTotalComboDuration()
        {
            if (totalComboDuration > 0f)
                return totalComboDuration;
            float summed = SumRemakeComboDurations();
            return summed > 0f ? summed : 0f;
        }

        protected override void OnValidate()
        {
            SetCategory(ItemCategory.Weapon);
            base.OnValidate();

            unlockLevel = Mathf.Max(1, unlockLevel);
            maxUpgradeLevel = Mathf.Max(1, maxUpgradeLevel);
            baseDamage = Mathf.Max(0f, baseDamage);
            basePoiseDamage = Mathf.Max(0f, basePoiseDamage);
            attackSpeed = Mathf.Max(0f, attackSpeed);
            range = Mathf.Max(0f, range);
            attackAngleDegrees = Mathf.Max(0f, attackAngleDegrees);
            critChance = Mathf.Clamp01(critChance);
            critMultiplier = Mathf.Max(0f, critMultiplier);
            comboHitCount = Mathf.Max(0, comboHitCount);
            totalComboDuration = Mathf.Max(0f, totalComboDuration);
            finisherProjectileRange = Mathf.Max(0f, finisherProjectileRange);
            finisherAoERadius = Mathf.Max(0f, finisherAoERadius);

            if (isVerticalSliceWeapon)
            {
                deferredBeyondVerticalSlice = false;
                if (maxUpgradeLevel > RemakeMaxWeaponLevel)
                {
                    Debug.LogWarning(
                        $"[WeaponDefinitionSO] '{name}' ({ItemId}) VS weapon maxUpgradeLevel {maxUpgradeLevel} " +
                        $"exceeds remake cap {RemakeMaxWeaponLevel} (§25.1).",
                        this);
                }
            }

            ValidateLegacyComboChain();
            ValidateRemakeComboChain();
            ValidateVerticalSliceInvariants();
            ValidateBalanceSheet();

            if (string.IsNullOrWhiteSpace(weaponVisualId))
            {
                Debug.LogWarning($"[WeaponDefinitionSO] '{name}' ({ItemId}) belum memiliki WeaponVisualId.", this);
            }
        }

        private void ValidateLegacyComboChain()
        {
            bool hasLegacy = comboChain != null && comboChain.Length > 0;
            bool hasRemake = HasRemakeComboChain;

            if (!hasLegacy && !hasRemake)
            {
                if (!deferredBeyondVerticalSlice)
                {
                    Debug.LogWarning(
                        $"[WeaponDefinitionSO] '{name}' ({ItemId}) has empty ComboChain and RemakeComboChain.",
                        this);
                }

                return;
            }

            if (!hasLegacy)
                return;

            for (int i = 0; i < comboChain.Length; i++)
            {
                if (comboChain[i] == null)
                {
                    Debug.LogError(
                        $"[WeaponDefinitionSO] '{name}' ({ItemId}) memiliki elemen null pada ComboChain index {i}.",
                        this);
                }
            }
        }

        private void ValidateRemakeComboChain()
        {
            if (!HasRemakeComboChain)
                return;

            for (int i = 0; i < remakeComboChain.Length; i++)
            {
                if (remakeComboChain[i] == null)
                {
                    Debug.LogError(
                        $"[WeaponDefinitionSO] '{name}' ({ItemId}) has null RemakeComboChain index {i}.",
                        this);
                }
            }

            if (comboHitCount > 0 && remakeComboChain.Length != comboHitCount)
            {
                Debug.LogWarning(
                    $"[WeaponDefinitionSO] '{name}' ({ItemId}) comboHitCount={comboHitCount} but " +
                    $"RemakeComboChain.Length={remakeComboChain.Length}.",
                    this);
            }

            AttackComboSO last = remakeComboChain[remakeComboChain.Length - 1];
            if (last != null && last.AttackCategory != AttackCategory.Heavy && finisherKind != WeaponFinisherKind.None)
            {
                Debug.LogWarning(
                    $"[WeaponDefinitionSO] '{name}' ({ItemId}) finisher slot should be AttackCategory.Heavy " +
                    $"(found {last.AttackCategory}).",
                    this);
            }

            if (totalComboDuration > 0f)
            {
                float summed = SumRemakeComboDurations();
                if (summed > 0f && Mathf.Abs(summed - totalComboDuration) > ComboDurationToleranceSeconds)
                {
                    Debug.LogWarning(
                        $"[WeaponDefinitionSO] '{name}' ({ItemId}) RemakeComboChain duration sum {summed:F3}s " +
                        $"differs from totalComboDuration {totalComboDuration:F3}s (§13.1).",
                        this);
                }
            }
        }

        private void ValidateVerticalSliceInvariants()
        {
            if (!isVerticalSliceWeapon)
                return;

            switch (weaponType)
            {
                case WeaponType.Keris:
                    ValidateKerisInvariants();
                    break;
                case WeaponType.Kujang:
                    ValidateKujangInvariants();
                    break;
            }
        }

        private void ValidateKerisInvariants()
        {
            if (comboHitCount > 0 && comboHitCount != KerisComboHits)
            {
                Debug.LogWarning(
                    $"[WeaponDefinitionSO] '{name}' Keris comboHitCount should be {KerisComboHits} (§13.1).",
                    this);
            }

            if (finisherKind != WeaponFinisherKind.WindProjectile)
            {
                Debug.LogWarning(
                    $"[WeaponDefinitionSO] '{name}' Keris finisherKind should be WindProjectile (§13.2).",
                    this);
            }

            if (finisherProjectileRange > 0f &&
                Mathf.Abs(finisherProjectileRange - KerisWindProjectileRangeMeters) > 0.01f)
            {
                Debug.LogWarning(
                    $"[WeaponDefinitionSO] '{name}' Keris wind range should be {KerisWindProjectileRangeMeters}m (§13.2).",
                    this);
            }

            if (attackAngleDegrees > 0f &&
                Mathf.Abs(attackAngleDegrees - KerisAttackAngleDegrees) > 0.5f)
            {
                Debug.LogWarning(
                    $"[WeaponDefinitionSO] '{name}' Keris attackAngleDegrees should be {KerisAttackAngleDegrees} (§13.1).",
                    this);
            }
        }

        private void ValidateKujangInvariants()
        {
            if (comboHitCount > 0 && comboHitCount != KujangComboHits)
            {
                Debug.LogWarning(
                    $"[WeaponDefinitionSO] '{name}' Kujang comboHitCount should be {KujangComboHits} (§13.1).",
                    this);
            }

            if (finisherKind != WeaponFinisherKind.GroundSlam)
            {
                Debug.LogWarning(
                    $"[WeaponDefinitionSO] '{name}' Kujang finisherKind should be GroundSlam (§13.3).",
                    this);
            }

            if (finisherAoERadius > 0f &&
                Mathf.Abs(finisherAoERadius - KujangGroundSlamRadiusMeters) > 0.01f)
            {
                Debug.LogWarning(
                    $"[WeaponDefinitionSO] '{name}' Kujang slam radius should be {KujangGroundSlamRadiusMeters}m (§13.3).",
                    this);
            }

            if (attackAngleDegrees > 0f &&
                Mathf.Abs(attackAngleDegrees - KujangAttackAngleDegrees) > 0.5f)
            {
                Debug.LogWarning(
                    $"[WeaponDefinitionSO] '{name}' Kujang attackAngleDegrees should be {KujangAttackAngleDegrees} (§13.1).",
                    this);
            }
        }

        private void ValidateBalanceSheet()
        {
            if (!isVerticalSliceWeapon)
                return;

            float expected = weaponType switch
            {
                WeaponType.Keris => KerisExpectedTheoreticalDps,
                WeaponType.Kujang => KujangExpectedTheoreticalDps,
                _ => -1f
            };

            if (expected < 0f)
                return;

            float actual = ComputeExpectedTheoreticalDps();
            if (Mathf.Abs(actual - expected) > BalanceDpsTolerance)
            {
                Debug.LogWarning(
                    $"[WeaponDefinitionSO] '{name}' expected theoretical DPS ~{expected:F1} but computed {actual:F2} (§13.4).",
                    this);
            }
        }
    }
}
