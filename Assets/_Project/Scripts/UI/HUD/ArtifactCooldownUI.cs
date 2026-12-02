using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastSasak.UI.HUD
{
    /// <summary>Two Active Artifact slots + cooldown rings (§15.1 / §37 / T-111).</summary>
    public sealed class ArtifactCooldownUI : MonoBehaviour
    {
        [SerializeField] ArtifactController artifacts;
        [SerializeField] Image[] icons = new Image[2];
        [SerializeField] Image[] cooldownFills = new Image[2];
        [SerializeField] Text[] cooldownLabels = new Text[2];
        [SerializeField] Text[] promptLabels = new Text[2];
        [SerializeField] PlayerInputReader inputReader;

        public void Bind(ArtifactController controller, PlayerInputReader reader = null)
        {
            if (artifacts != null)
            {
                artifacts.OnCooldownChanged -= HandleCooldown;
                artifacts.OnArtifactsChanged -= RefreshIcons;
                artifacts.OnArtifactEquipped -= HandleEquipped;
            }

            artifacts = controller;
            if (reader != null)
                inputReader = reader;

            if (artifacts != null)
            {
                artifacts.OnCooldownChanged += HandleCooldown;
                artifacts.OnArtifactsChanged += RefreshIcons;
                artifacts.OnArtifactEquipped += HandleEquipped;
            }

            RefreshIcons();
            RefreshPrompts();
        }

        void OnEnable()
        {
            PlayerInputReader.OnActiveDeviceFamilyChanged += HandleDeviceChanged;
            PlayerInputReader.OnBindingsChanged += RefreshPrompts;
        }

        void OnDisable()
        {
            PlayerInputReader.OnActiveDeviceFamilyChanged -= HandleDeviceChanged;
            PlayerInputReader.OnBindingsChanged -= RefreshPrompts;

            if (artifacts != null)
            {
                artifacts.OnCooldownChanged -= HandleCooldown;
                artifacts.OnArtifactsChanged -= RefreshIcons;
                artifacts.OnArtifactEquipped -= HandleEquipped;
            }
        }

        void Update()
        {
            if (artifacts == null)
                return;

            int slots = Mathf.Min(2, artifacts.SlotCount);
            for (int i = 0; i < slots; i++)
                ApplyCooldown(i, artifacts.GetCooldownRemaining(i));
        }

        void HandleCooldown(int slot, float remaining) => ApplyCooldown(slot, remaining);

        void HandleEquipped(int slot, ArtifactDefinitionSO def) => RefreshIcons();

        void HandleDeviceChanged(InputPromptDeviceFamily _) => RefreshPrompts();

        void RefreshIcons()
        {
            if (artifacts == null)
                return;

            int slots = Mathf.Min(2, artifacts.SlotCount);
            for (int i = 0; i < slots; i++)
            {
                ArtifactDefinitionSO def = artifacts.GetArtifactInSlot(i);
                if (icons != null && i < icons.Length && icons[i] != null)
                {
                    icons[i].enabled = def != null && def.Icon != null;
                    icons[i].sprite = def != null ? def.Icon : null;
                    icons[i].color = def != null ? Color.white : new Color(1f, 1f, 1f, 0.25f);
                }
            }
        }

        void ApplyCooldown(int slot, float remaining)
        {
            ArtifactDefinitionSO def = artifacts != null ? artifacts.GetArtifactInSlot(slot) : null;
            float maxCd = def != null ? Mathf.Max(0.01f, def.Cooldown) : 1f;
            float fill = def == null ? 0f : Mathf.Clamp01(remaining / maxCd);

            if (cooldownFills != null && slot < cooldownFills.Length && cooldownFills[slot] != null)
            {
                cooldownFills[slot].type = Image.Type.Filled;
                cooldownFills[slot].fillAmount = fill;
                cooldownFills[slot].enabled = remaining > 0.01f;
            }

            if (cooldownLabels != null && slot < cooldownLabels.Length && cooldownLabels[slot] != null)
            {
                cooldownLabels[slot].text = remaining > 0.05f ? remaining.ToString("0.0") : string.Empty;
            }
        }

        void RefreshPrompts()
        {
            if (promptLabels == null)
                return;

            InputPromptDeviceFamily family = inputReader != null
                ? inputReader.ActiveDeviceFamily
                : InputPromptDeviceFamily.KeyboardMouse;

            if (promptLabels.Length > 0 && promptLabels[0] != null)
            {
                promptLabels[0].text = inputReader != null
                    ? inputReader.GetPromptLabel("Artifact1", family)
                    : PlayerInputReader.GetDefaultPromptLabel("Artifact1", family);
            }

            if (promptLabels.Length > 1 && promptLabels[1] != null)
            {
                promptLabels[1].text = inputReader != null
                    ? inputReader.GetPromptLabel("Artifact2", family)
                    : PlayerInputReader.GetDefaultPromptLabel("Artifact2", family);
            }
        }
    }
}
