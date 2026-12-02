using UnityEngine;

namespace TheLastSasak.Items.Definitions
{
    [CreateAssetMenu(fileName = "CUR-", menuName = "The Last Sasak/Definitions/Currency")]
    public class CurrencyDefinitionSO : ScriptableObject
    {
        public string id = "CUR-001";
        public string displayName = "Souls Coin";
        public string englishName = "Souls Coin";
        [TextArea(2, 3)] public string description = "Primary run currency used for weapon upgrades and hub services.";
        public bool isPersistentMeta = false;
    }
}
