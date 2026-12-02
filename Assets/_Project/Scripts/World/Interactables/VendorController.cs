using TheLastSasak.Data;
using TheLastSasak.Player.Health;
using TheLastSasak.Progression;
using TheLastSasak.Systems.Progression;
using UnityEngine;
using UnityEngine.Events;

namespace TheLastSasak.World.Interactables
{
    /// <summary>
    /// Traveling Vendor (Re-make §29.2 / §25.3 / T-85 / T-94).
    /// Stamp: 60 Dinar · Heal: 30 Dinar · Combined 90 is a player choice, not a guarantee (§29.3).
    /// Stamp equip routes through <see cref="LootEconomyManager"/> (max 3 slots).
    /// Blue interactable greybox — sockets into Zone II chunk library.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class VendorController : Interactable
    {
        public enum VendorOffer
        {
            None = 0,
            Stamp = 1,
            Heal = 2
        }

        [Header("§29.2 Costs")]
        [SerializeField] DinarEconomyConfigSO economyConfig;
        [SerializeField] int stampCost = DinarEconomyConfigSO.RemakeVendorStampCost;
        [SerializeField] int healCost = DinarEconomyConfigSO.RemakeVendorHealCost;
        [SerializeField] float healAmount = 40f;

        [Header("Stock")]
        [SerializeField] StampDefinitionSO stampForSale;
        [SerializeField] bool stampPurchased;
        [SerializeField] bool healPurchased;
        [SerializeField] VendorOffer pendingOffer = VendorOffer.Stamp;

        [Header("Events (UI / T-94 stub)")]
        public UnityEvent<StampDefinitionSO> OnStampPurchased;
        public UnityEvent OnHealPurchased;
        public UnityEvent<string> OnVendorMessage;

        public int StampCost => economyConfig != null ? economyConfig.VendorStampCost : stampCost;
        public int HealCost => economyConfig != null ? economyConfig.VendorHealCost : healCost;
        public int CombinedCost => StampCost + HealCost;
        public bool StampPurchased => stampPurchased;
        public bool HealPurchased => healPurchased;
        public StampDefinitionSO StampForSale => stampForSale;

        void Awake()
        {
            if (string.IsNullOrWhiteSpace(Prompt))
                Prompt = "Vendor";

            Collider col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;

            interactOnce = false;
        }

        public override string GetPrompt()
        {
            if (!CanInteract)
                return "Vendor (sold out)";

            if (pendingOffer == VendorOffer.Heal)
                return $"[E] Heal — {HealCost} Dinar";
            if (pendingOffer == VendorOffer.Stamp && stampForSale != null)
                return $"[E] Buy {stampForSale.DisplayName} — {StampCost} Dinar";
            return $"[E] Vendor (Stamp {StampCost} / Heal {HealCost})";
        }

        public override bool CanInteract
        {
            get
            {
                if (consumed)
                    return false;
                return !(stampPurchased && healPurchased);
            }
        }

        public void SetPendingOffer(VendorOffer offer) => pendingOffer = offer;

        public void SetStampStock(StampDefinitionSO stamp)
        {
            stampForSale = stamp;
            stampPurchased = false;
        }

        protected override void OnInteracted()
        {
            if (pendingOffer == VendorOffer.Heal)
            {
                TryPurchaseHeal();
                return;
            }

            if (pendingOffer == VendorOffer.Stamp)
            {
                TryPurchaseStamp();
                return;
            }

            // Default cycle: prefer stamp if available, else heal.
            if (!stampPurchased && stampForSale != null)
                TryPurchaseStamp();
            else if (!healPurchased)
                TryPurchaseHeal();
            else
                OnVendorMessage?.Invoke("Vendor has nothing left.");
        }

        public bool TryPurchaseStamp()
        {
            if (stampPurchased || stampForSale == null)
            {
                OnVendorMessage?.Invoke("Stamp already purchased or unavailable.");
                return false;
            }

            LootEconomyManager loot = LootEconomyManager.Instance != null
                ? LootEconomyManager.Instance
                : FindFirstObjectByType<LootEconomyManager>();

            // Prefer LootEconomyManager so slot caps (3) and equip happen atomically with spend.
            if (loot != null)
            {
                if (!loot.HasFreeStampSlot)
                {
                    OnVendorMessage?.Invoke("Stamp slots full (max 3).");
                    return false;
                }

                if (loot.OwnsStamp(stampForSale))
                {
                    OnVendorMessage?.Invoke("You already own this Stamp.");
                    return false;
                }

                if (!loot.TryPurchaseStampFromVendor(stampForSale))
                {
                    OnVendorMessage?.Invoke($"Need {StampCost} Dinar for Stamp (or slots unavailable).");
                    return false;
                }

                stampPurchased = true;
                OnStampPurchased?.Invoke(stampForSale);
                OnVendorMessage?.Invoke($"Purchased {stampForSale.DisplayName} for {StampCost} Dinar.");
                if (stampPurchased && healPurchased)
                    consumed = true;
                return true;
            }

            CurrencyWallet wallet = CurrencyWallet.Instance;
            if (wallet == null || !wallet.Spend(StampCost))
            {
                OnVendorMessage?.Invoke($"Need {StampCost} Dinar for Stamp.");
                return false;
            }

            stampPurchased = true;
            OnStampPurchased?.Invoke(stampForSale);
            OnVendorMessage?.Invoke($"Purchased {stampForSale.DisplayName} for {StampCost} Dinar.");

            // §29.3: combined purchase is choice — do not auto-buy heal.
            if (stampPurchased && healPurchased)
                consumed = true;
            return true;
        }

        public bool TryPurchaseHeal()
        {
            if (healPurchased)
            {
                OnVendorMessage?.Invoke("Heal already purchased.");
                return false;
            }

            CurrencyWallet wallet = CurrencyWallet.Instance;
            if (wallet == null || !wallet.Spend(HealCost))
            {
                OnVendorMessage?.Invoke($"Need {HealCost} Dinar for Heal.");
                return false;
            }

            healPurchased = true;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                PlayerHealthComponent php = player.GetComponent<PlayerHealthComponent>();
                if (php != null)
                    php.Heal(healAmount);
                else
                {
                    Health health = player.GetComponent<Health>();
                    health?.Heal(healAmount);
                }
            }

            OnHealPurchased?.Invoke();
            OnVendorMessage?.Invoke($"Purchased Heal for {HealCost} Dinar.");

            if (stampPurchased && healPurchased)
                consumed = true;
            return true;
        }

        /// <summary>§29.3 helper for UI: can the player afford both right now?</summary>
        public bool CanAffordStampAndHeal()
        {
            CurrencyWallet wallet = CurrencyWallet.Instance;
            if (wallet == null)
                return false;
            if (economyConfig != null)
                return economyConfig.CanAffordStampAndHeal(wallet.Dinar);
            return wallet.Dinar >= CombinedCost;
        }
    }
}
