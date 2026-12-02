using TMPro;
using TheLastSasak.Data;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Progression;
using TheLastSasak.Systems.Progression;
using TheLastSasak.UI.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastSasak.UI.Equipment
{
    /// <summary>
    /// Hub equipment + in-run build summary (Re-make §14.1 / §15.1 / §25.3 / T-112).
    /// Hub: 4 armor slots editable. In-run pause: read-only build summary (no random armor swaps).
    /// </summary>
    public class EquipmentUI : MonoBehaviour
    {
        public enum PresentationMode : byte
        {
            HubEditable = 0,
            RunBuildSummary = 1
        }

        [Header("Domain Dependencies")]
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private ArtifactController artifactController;
        [SerializeField] private LootEconomyManager lootEconomy;
        [SerializeField] private InventoryUI inventoryUI;
        [SerializeField] private InventoryFeedbackUI feedbackUI;
        [SerializeField] private StatComparisonUI statComparisonUI;

        [Header("Mode")]
        [SerializeField] private PresentationMode mode = PresentationMode.HubEditable;
        [SerializeField] private TMP_Text modeLabel;
        [SerializeField] private GameObject hubControlsRoot;
        [SerializeField] private GameObject buildSummaryRoot;

        [Header("Weapon Slots")]
        [SerializeField] private EquipmentSlotUI weaponSlot1UI;
        [SerializeField] private EquipmentSlotUI weaponSlot2UI;
        [SerializeField] private Button switchActiveWeaponButton;
        [SerializeField] private TMP_Text activeWeaponLabel;

        [Header("Armor Slots (§14.1)")]
        [SerializeField] private EquipmentSlotUI armorHeadUI;
        [SerializeField] private EquipmentSlotUI armorChestUI;
        [SerializeField] private EquipmentSlotUI armorThighUI;
        [SerializeField] private EquipmentSlotUI armorLegsUI;
        [SerializeField] private EquipmentSlotUI armorSlotUI; // legacy single — maps to Chest

        [Header("Artifact Slots (§15.1)")]
        [SerializeField] private EquipmentSlotUI artifactSlot1UI;
        [SerializeField] private EquipmentSlotUI artifactSlot2UI;

        [Header("StampSlots (§25.3 max 3)")]
        [SerializeField] private EquipmentSlotUI stampSlot1UI;
        [SerializeField] private EquipmentSlotUI stampSlot2UI;
        [SerializeField] private EquipmentSlotUI stampSlot3UI;
        [SerializeField] private TMP_Text buildSummaryText;

        private void Awake()
        {
            if (equipmentController == null) equipmentController = FindFirstObjectByType<EquipmentController>();
            if (artifactController == null) artifactController = FindFirstObjectByType<ArtifactController>();
            if (lootEconomy == null) lootEconomy = LootEconomyManager.Instance ?? FindFirstObjectByType<LootEconomyManager>();
            if (inventoryUI == null) inventoryUI = FindFirstObjectByType<InventoryUI>();

            if (switchActiveWeaponButton != null)
                switchActiveWeaponButton.onClick.AddListener(HandleSwitchWeaponClick);

            ApplyMode(mode);
        }

        private void OnEnable()
        {
            if (equipmentController != null) equipmentController.OnEquipmentChanged += RefreshEquipmentSlots;
            if (artifactController != null) artifactController.OnArtifactsChanged += RefreshEquipmentSlots;
            LootEconomyManager.OnStampsChanged += RefreshEquipmentSlots;
            RefreshEquipmentSlots();
        }

        private void OnDisable()
        {
            if (equipmentController != null) equipmentController.OnEquipmentChanged -= RefreshEquipmentSlots;
            if (artifactController != null) artifactController.OnArtifactsChanged -= RefreshEquipmentSlots;
            LootEconomyManager.OnStampsChanged -= RefreshEquipmentSlots;
        }

        private void OnDestroy()
        {
            if (switchActiveWeaponButton != null)
                switchActiveWeaponButton.onClick.RemoveAllListeners();
        }

        public void SetPresentationMode(PresentationMode next)
        {
            mode = next;
            ApplyMode(mode);
            RefreshEquipmentSlots();
        }

        public void ShowHubEditable() => SetPresentationMode(PresentationMode.HubEditable);
        public void ShowRunBuildSummary() => SetPresentationMode(PresentationMode.RunBuildSummary);

        public void RefreshEquipmentSlots()
        {
            bool editable = mode == PresentationMode.HubEditable;

            if (equipmentController != null)
            {
                equipmentController.SetHubEquipmentMode(editable);
                PlayerEquipmentState state = equipmentController.State;

                BindWeapon(weaponSlot1UI, "Weapon Slot 1", state.WeaponSlot1,
                    state.ActiveWeaponSlot == WeaponSlotType.Slot1, editable,
                    () => equipmentController.TryUnequipWeapon(WeaponSlotType.Slot1));

                BindWeapon(weaponSlot2UI, "Weapon Slot 2", state.WeaponSlot2,
                    state.ActiveWeaponSlot == WeaponSlotType.Slot2, editable,
                    () => equipmentController.TryUnequipWeapon(WeaponSlotType.Slot2));

                BindArmor(armorHeadUI, "Head", ArmorSlot.Head, state.HeadArmor, editable);
                BindArmor(armorChestUI, "Chest", ArmorSlot.Chest, state.ChestArmor, editable);
                BindArmor(armorThighUI, "Thigh", ArmorSlot.Thigh, state.ThighArmor, editable);
                BindArmor(armorLegsUI, "Legs", ArmorSlot.Legs, state.LegsArmor, editable);

                // Legacy single armor view → Chest
                if (armorSlotUI != null)
                    BindArmor(armorSlotUI, "Armor (Chest)", ArmorSlot.Chest, state.ChestArmor ?? state.EquippedArmor, editable);

                if (activeWeaponLabel != null)
                {
                    WeaponDefinitionSO active = state.GetActiveWeapon();
                    activeWeaponLabel.text = active != null
                        ? $"Active: {active.DisplayName} ({state.ActiveWeaponSlot})"
                        : "Active: None";
                }
            }

            if (artifactController != null)
            {
                BindArtifact(artifactSlot1UI, "Artifact 1", 0, editable);
                BindArtifact(artifactSlot2UI, "Artifact 2", 1, editable);
            }

            if (lootEconomy != null)
            {
                BindStamp(stampSlot1UI, "Stamp 1", 0, editable);
                BindStamp(stampSlot2UI, "Stamp 2", 1, editable);
                BindStamp(stampSlot3UI, "Stamp 3", 2, editable);
            }

            RefreshBuildSummary();
        }

        void ApplyMode(PresentationMode presentationMode)
        {
            bool hub = presentationMode == PresentationMode.HubEditable;
            if (modeLabel != null)
                modeLabel.text = hub ? "Hub Equipment" : "Build Summary";
            if (hubControlsRoot != null)
                hubControlsRoot.SetActive(hub);
            if (buildSummaryRoot != null)
                buildSummaryRoot.SetActive(!hub);
            if (switchActiveWeaponButton != null)
                switchActiveWeaponButton.interactable = hub;
        }

        void BindWeapon(
            EquipmentSlotUI ui,
            string title,
            WeaponDefinitionSO weapon,
            bool active,
            bool editable,
            System.Action unequip)
        {
            if (ui == null)
                return;
            ui.Bind(title, weapon, active, HandleSlotSelected, editable ? unequip : null);
            ui.SetInteractable(editable);
        }

        void BindArmor(
            EquipmentSlotUI ui,
            string title,
            ArmorSlot slot,
            ArmorDefinitionSO armor,
            bool editable)
        {
            if (ui == null)
                return;
            ui.Bind(
                title,
                armor,
                false,
                HandleSlotSelected,
                editable ? () => equipmentController.TryUnequipArmorSlot(slot) : null);
            ui.SetInteractable(editable);
        }

        void BindArtifact(EquipmentSlotUI ui, string title, int slot, bool editable)
        {
            if (ui == null || artifactController == null)
                return;
            ArtifactDefinitionSO art = artifactController.GetArtifactInSlot(slot);
            ui.Bind(
                title,
                art,
                false,
                HandleSlotSelected,
                editable ? () => artifactController.TryUnequipArtifact(slot) : null);
            ui.SetInteractable(editable);
        }

        void BindStamp(EquipmentSlotUI ui, string title, int slot, bool editable)
        {
            if (ui == null || lootEconomy == null)
                return;
            StampDefinitionSO stamp = lootEconomy.GetStamp(slot);
            ui.BindStamp(
                title,
                stamp,
                editable ? () => lootEconomy.TryUnequipStamp(slot) : null);
            ui.SetInteractable(editable);
        }

        void RefreshBuildSummary()
        {
            if (buildSummaryText == null)
                return;

            System.Text.StringBuilder sb = new System.Text.StringBuilder(256);
            if (equipmentController != null)
            {
                PlayerEquipmentState state = equipmentController.State;
                sb.AppendLine($"Weapons: {NameOf(state.WeaponSlot1)} / {NameOf(state.WeaponSlot2)}");
                sb.AppendLine($"Active: {NameOf(state.GetActiveWeapon())}");
                sb.AppendLine($"Armor H/C/T/L: {NameOf(state.HeadArmor)} | {NameOf(state.ChestArmor)} | {NameOf(state.ThighArmor)} | {NameOf(state.LegsArmor)}");
            }

            if (artifactController != null)
            {
                sb.AppendLine(
                    $"Artifacts: {NameOf(artifactController.GetArtifactInSlot(0))} | {NameOf(artifactController.GetArtifactInSlot(1))}");
            }

            if (lootEconomy != null)
            {
                sb.Append("Stamps: ");
                for (int i = 0; i < LootEconomyManager.MaxStampSlots; i++)
                {
                    if (i > 0) sb.Append(" | ");
                    StampDefinitionSO s = lootEconomy.GetStamp(i);
                    sb.Append(s != null ? s.DisplayName : "—");
                }
            }

            buildSummaryText.text = sb.ToString();
        }

        static string NameOf(EquipmentDefinitionSO item) => item != null ? item.DisplayName : "—";

        private void HandleSlotSelected(EquipmentDefinitionSO item)
        {
            if (inventoryUI != null && item != null)
                inventoryUI.SelectItem(item);
            if (statComparisonUI != null)
                statComparisonUI.ShowComparison(item);
        }

        private void HandleSwitchWeaponClick()
        {
            if (equipmentController == null || mode != PresentationMode.HubEditable)
                return;

            bool switched = equipmentController.TryToggleWeaponSlot();
            if (!switched && feedbackUI != null)
                feedbackUI.ShowWarning("Cannot switch weapons right now.");
        }
    }
}

