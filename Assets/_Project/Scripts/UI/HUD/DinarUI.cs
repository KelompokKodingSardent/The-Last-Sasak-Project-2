using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace TheLastSasak.UI.HUD
{
    /// <summary>
    /// Run Dinar display (§29 / §37 / T-111). Label is always "Dinar" — never "Souls".
    /// </summary>
    public sealed class DinarUI : MonoBehaviour
    {
        [FormerlySerializedAs("SoulsLabel")]
        [SerializeField] Text dinarLabel;
        [SerializeField] string labelPrefix = "Dinar";

        public Text DinarLabel
        {
            get => dinarLabel;
            set => dinarLabel = value;
        }

        void OnEnable()
        {
            CurrencyWallet.OnDinarChanged += Handle;
            GameEvents.OnCurrencyChanged += Handle;
            int value = CurrencyWallet.Instance != null ? CurrencyWallet.Instance.Dinar : 0;
            Handle(value);
        }

        void OnDisable()
        {
            CurrencyWallet.OnDinarChanged -= Handle;
            GameEvents.OnCurrencyChanged -= Handle;
        }

        void Handle(int value)
        {
            if (dinarLabel == null)
                return;

            string name = CurrencyWallet.Instance != null
                ? CurrencyWallet.Instance.CurrencyDisplayName
                : labelPrefix;
            if (string.IsNullOrWhiteSpace(name) ||
                name.IndexOf("soul", System.StringComparison.OrdinalIgnoreCase) >= 0)
                name = "Dinar";

            dinarLabel.text = $"{name} {Mathf.Max(0, value)}";
        }
    }
}
