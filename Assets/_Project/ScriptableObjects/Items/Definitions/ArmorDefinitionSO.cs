using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Data;
using TheLastSasak.Items.Modifiers;

namespace TheLastSasak.Items.Definitions
{
    [CreateAssetMenu(fileName = "Armor_", menuName = "The Last Sasak/Items/Armor Definition")]
    public class ArmorDefinitionSO : EquipmentDefinitionSO
    {
        [Header("Design Data (balance sheet)")]
        [SerializeField] private string englishName;
        [SerializeField] private string culturalOrigin;
        [SerializeField] private ItemRarity rarity;
        [SerializeField] private string source;
        [SerializeField] private int unlockLevel = 1;
        [SerializeField] private float modHP;
        [SerializeField] private float modSTR;
        [SerializeField] private float modDEF;
        [SerializeField] private float modSPD;
        [SerializeField] private float modRange;
        [SerializeField] private float modAttackSpeed;
        [SerializeField] private float bonusCDR;
        [TextArea(2, 3)]
        [SerializeField] private string drawback;
        [TextArea(2, 4)]
        [SerializeField] private string specialSkill;
        [SerializeField] private string skillCap;
        [SerializeField] private string[] synergyArtifactIds;
        [SerializeField] private string loreId;
        [TextArea(2, 3)]
        [SerializeField] private string flavorText;

        [Header("Armor Visuals")]
        [Tooltip("Material visual yang diterapkan ke Renderer di ArmorSocket.")]
        [SerializeField] private Material armorMaterial;
        [Tooltip("ID child visual di bawah ArmorSocket bila menggunakan pergantian mesh.")]
        [SerializeField] private string armorVisualId;

        [Header("Gameplay Info")]
        [TextArea(2, 4)]
        [SerializeField] private string armorDescription;

        public string ArmorId => ItemId;
        public Material ArmorMaterial => armorMaterial;
        public string ArmorVisualId => armorVisualId;
        public string ArmorDescription => string.IsNullOrWhiteSpace(armorDescription) ? Description : armorDescription;

        public string EnglishName => englishName;
        public string CulturalOrigin => culturalOrigin;
        public ItemRarity Rarity => rarity;
        public string Source => source;
        public int UnlockLevel => unlockLevel;
        public float ModHP => modHP;
        public float ModSTR => modSTR;
        public float ModDEF => modDEF;
        public float ModSPD => modSPD;
        public float ModRange => modRange;
        public float ModAttackSpeed => modAttackSpeed;
        public float BonusCDR => bonusCDR;
        public string Drawback => drawback;
        public string SpecialSkill => specialSkill;
        public string SkillCap => skillCap;
        public string[] SynergyArtifactIds => synergyArtifactIds;
        public string LoreId => loreId;
        public string FlavorText => flavorText;

        public void ApplyDesignData(
            string id,
            string displayName,
            string english,
            string origin,
            ItemRarity itemRarity,
            string itemSource,
            int unlock,
            float hp,
            float str,
            float def,
            float spd,
            float rangeMod,
            float attackSpdMod,
            float cdr,
            string armorDrawback,
            string skill,
            string cap,
            string[] synergyIds,
            string lore,
            string flavor)
        {
            SetIdentity(NormalizeArmorItemId(id), displayName, flavor);
            englishName = english;
            culturalOrigin = origin;
            rarity = itemRarity;
            source = itemSource;
            unlockLevel = Mathf.Max(1, unlock);
            modHP = hp;
            modSTR = str;
            modDEF = def;
            modSPD = spd;
            modRange = rangeMod;
            modAttackSpeed = attackSpdMod;
            bonusCDR = cdr;
            drawback = armorDrawback;
            specialSkill = skill;
            skillCap = cap;
            synergyArtifactIds = synergyIds ?? System.Array.Empty<string>();
            loreId = lore;
            flavorText = flavor;
            if (!string.IsNullOrWhiteSpace(flavor))
                armorDescription = flavor;

            SetStatModifiers(BuildStatModifiersFromMods());
        }

        private static string NormalizeArmorItemId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return string.Empty;

            return id.Trim().ToLowerInvariant().Replace(' ', '.');
        }

        private List<StatModifier> BuildStatModifiersFromMods()
        {
            var list = new List<StatModifier>();
            AppendMultiplicativeIfNonZero(list, StatType.MaxHealth, modHP);
            AppendMultiplicativeIfNonZero(list, StatType.AttackDamage, modSTR);
            AppendMultiplicativeIfNonZero(list, StatType.DamageReduction, modDEF);
            AppendMultiplicativeIfNonZero(list, StatType.MoveSpeed, modSPD);
            AppendMultiplicativeIfNonZero(list, StatType.AttackSpeed, modAttackSpeed);
            return list;
        }

        private static void AppendMultiplicativeIfNonZero(List<StatModifier> list, StatType stat, float value)
        {
            if (Mathf.Abs(value) < 0.0001f)
                return;

            list.Add(new StatModifier(stat, ModifierOperation.Multiplicative, value));
        }

        protected override void OnValidate()
        {
            SetCategory(ItemCategory.Armor);
            base.OnValidate();

            if (armorMaterial == null && string.IsNullOrWhiteSpace(armorVisualId))
            {
                Debug.LogWarning($"[ArmorDefinitionSO] '{name}' ({ItemId}) belum memiliki ArmorMaterial maupun ArmorVisualId.", this);
            }
        }
    }
}