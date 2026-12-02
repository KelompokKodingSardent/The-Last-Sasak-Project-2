using UnityEngine;
using TheLastSasak.Data;

namespace TheLastSasak.Items.Definitions
{
    [CreateAssetMenu(fileName = "Artifact_", menuName = "The Last Sasak/Items/Artifact Definition")]
    public class ArtifactDefinitionSO : EquipmentDefinitionSO
    {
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
            synergyIds = synergy ?? System.Array.Empty<string>();
            antiSynergyIds = antiSynergy ?? System.Array.Empty<string>();
            source = itemSource;
            visualDesign = visual;
            loreId = lore;
            flavorText = flavor;
            passiveDescription = string.IsNullOrWhiteSpace(effectDesc) ? flavor : effectDesc;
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

            if (statModifiers == null || statModifiers.Count == 0)
            {
                Debug.LogWarning($"[ArtifactDefinitionSO] '{name}' ({ItemId}) belum memiliki StatModifiers pasif.", this);
            }
        }
    }
}