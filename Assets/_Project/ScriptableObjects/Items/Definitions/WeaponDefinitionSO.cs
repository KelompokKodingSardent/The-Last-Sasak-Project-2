using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Items.Modifiers;

namespace TheLastSasak.Items.Definitions
{
    [CreateAssetMenu(fileName = "Weapon_", menuName = "The Last Sasak/Items/Weapon Definition")]
    public class WeaponDefinitionSO : EquipmentDefinitionSO
    {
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
        [SerializeField] private int maxUpgradeLevel = 10;
        [SerializeField] private string source;
        [SerializeField] private string loreId;
        [TextArea(2, 3)]
        [SerializeField] private string flavorText;

        [Header("Combat & Animation")]
        [Tooltip("Urutan serangan combo. Damage, timing, dan hitbox tetap berada di masing-masing AttackDefinitionSO.")]
        [SerializeField] private AttackDefinitionSO[] comboChain;
        [Tooltip("Opsional. Kosongkan jika menggunakan default Animator player.")]
        [SerializeField] private AnimatorOverrideController animatorOverride;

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

        public float GetRawDps()
        {
            return CombatCalculator.CalculateRawDps(baseDamage, attackSpeed, critChance, critMultiplier);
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

        public IEnumerable<StatModifier> GetScopedModifiers()
        {
            for (int i = 0; i < baseModifiers.Count; i++)
            {
                yield return baseModifiers[i].WithSource(ItemId);
            }
        }

        protected override void OnValidate()
        {
            SetCategory(ItemCategory.Weapon);
            base.OnValidate();

            if (comboChain == null || comboChain.Length == 0)
            {
                Debug.LogWarning($"[WeaponDefinitionSO] '{name}' ({ItemId}) memiliki ComboChain kosong.", this);
            }
            else
            {
                for (int i = 0; i < comboChain.Length; i++)
                {
                    if (comboChain[i] == null)
                    {
                        Debug.LogError($"[WeaponDefinitionSO] '{name}' ({ItemId}) memiliki elemen null pada ComboChain index {i}.", this);
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(weaponVisualId))
            {
                Debug.LogWarning($"[WeaponDefinitionSO] '{name}' ({ItemId}) belum memiliki WeaponVisualId.", this);
            }
        }
    }
}