using TheLastSasak.Data;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastSasak.UI.HUD
{
    /// <summary>Dodge / Parry / Cinematic counter prompt (§8.5 / §37 / T-111).</summary>
    public sealed class CounterOpportunityUI : MonoBehaviour
    {
        [SerializeField] CounterOpportunityController counter;
        [SerializeField] ParryDodgeController parryDodge;
        [SerializeField] GameObject rootVisual;
        [SerializeField] Text promptLabel;
        [SerializeField] Image fillImage;
        [SerializeField] PlayerInputReader inputReader;

        float _windowDuration = 0.4f;

        public void Bind(CounterOpportunityController opportunity, ParryDodgeController dodge, PlayerInputReader reader = null)
        {
            counter = opportunity;
            parryDodge = dodge;
            if (reader != null)
                inputReader = reader;
            SetVisible(false);
        }

        void OnEnable()
        {
            if (parryDodge != null)
            {
                parryDodge.OnCounterOpportunityOpened += HandleOpened;
                parryDodge.OnCounterOpportunityClosed += HandleClosed;
            }
        }

        void OnDisable()
        {
            if (parryDodge != null)
            {
                parryDodge.OnCounterOpportunityOpened -= HandleOpened;
                parryDodge.OnCounterOpportunityClosed -= HandleClosed;
            }
        }

        void Update()
        {
            if (parryDodge == null || !parryDodge.IsCounterOpportunityActive)
            {
                SetVisible(false);
                return;
            }

            SetVisible(true);
            float remaining = parryDodge.CounterOpportunityRemaining;
            if (fillImage != null)
            {
                fillImage.type = Image.Type.Filled;
                fillImage.fillAmount = Mathf.Clamp01(remaining / Mathf.Max(0.01f, _windowDuration));
            }

            if (promptLabel != null)
                promptLabel.text = BuildPrompt(parryDodge.ActiveCounterKind);
        }

        void HandleOpened(CounterOpportunityKind kind, GameObject source)
        {
            _windowDuration = Mathf.Max(0.05f, parryDodge != null
                ? Mathf.Max(parryDodge.CounterOpportunityRemaining, 0.4f)
                : 0.4f);
            SetVisible(true);
            if (promptLabel != null)
                promptLabel.text = BuildPrompt(kind);
        }

        void HandleClosed() => SetVisible(false);

        string BuildPrompt(CounterOpportunityKind kind)
        {
            InputPromptDeviceFamily family = inputReader != null
                ? inputReader.ActiveDeviceFamily
                : InputPromptDeviceFamily.KeyboardMouse;
            string attack = inputReader != null
                ? inputReader.GetPromptLabel("Attack", family)
                : PlayerInputReader.GetDefaultPromptLabel("Attack", family);

            switch (kind)
            {
                case CounterOpportunityKind.PerfectDodge:
                    return $"DODGE COUNTER [{attack}]";
                case CounterOpportunityKind.CinematicBossParry:
                    return $"CINEMATIC COUNTER [{attack}]";
                case CounterOpportunityKind.PerfectParry:
                default:
                    return $"PARRY COUNTER [{attack}]";
            }
        }

        void SetVisible(bool visible)
        {
            if (rootVisual != null)
                rootVisual.SetActive(visible);
            else if (promptLabel != null)
                promptLabel.enabled = visible;
        }
    }
}
