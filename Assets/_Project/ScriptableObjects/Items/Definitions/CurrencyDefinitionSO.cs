using UnityEngine;

namespace TheLastSasak.Items.Definitions
{
    /// <summary>
    /// Run currency definition (Re-make §29 / T-22). Primary currency is Dinar
    /// (legacy "Souls Coin" naming retired via remake display fields; script GUID preserved).
    /// </summary>
    [CreateAssetMenu(fileName = "CUR-", menuName = "The Last Sasak/Definitions/Currency")]
    public class CurrencyDefinitionSO : ScriptableObject
    {
        public const string RemakeDinarId = "CUR-001";
        public const string RemakeDinarDisplayName = "Dinar";
        public const string RemakeDinarEnglishName = "Dinar";
        public const string RemakeDinarDescription =
            "Primary run currency (Dinar). Used for vendor Stamp / Heal purchases and in-run economy (§29).";

        public string id = RemakeDinarId;
        public string displayName = RemakeDinarDisplayName;
        public string englishName = RemakeDinarEnglishName;
        [TextArea(2, 3)] public string description = RemakeDinarDescription;
        public bool isPersistentMeta = false;

        [Header("Remake Naming (§29 / T-22)")]
        [SerializeField] private string remakeCurrencyCode = "DINAR";
        [SerializeField] private bool isPrimaryRunCurrency = true;
        [SerializeField] private bool renamedFromSoulsCoin = true;

        public string RemakeCurrencyCode => remakeCurrencyCode;
        public bool IsPrimaryRunCurrency => isPrimaryRunCurrency;
        public bool RenamedFromSoulsCoin => renamedFromSoulsCoin;

        /// <summary>Canonical remake display name (Dinar).</summary>
        public string RemakeDisplayName =>
            string.IsNullOrWhiteSpace(displayName) ? RemakeDinarDisplayName : displayName;

        public void EditorApplyRemakeDinarNaming()
        {
            id = RemakeDinarId;
            displayName = RemakeDinarDisplayName;
            englishName = RemakeDinarEnglishName;
            description = RemakeDinarDescription;
            isPersistentMeta = false;
            remakeCurrencyCode = "DINAR";
            isPrimaryRunCurrency = true;
            renamedFromSoulsCoin = true;
        }
    }
}