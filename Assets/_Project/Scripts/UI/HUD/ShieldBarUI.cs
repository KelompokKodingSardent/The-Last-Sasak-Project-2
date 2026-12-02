using TheLastSasak.Player.Health;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastSasak.UI.HUD
{
    /// <summary>Player Shield HP + duration (§11.7 / §37 / T-111).</summary>
    public sealed class ShieldBarUI : MonoBehaviour
    {
        [SerializeField] PlayerShieldRuntime shield;
        [SerializeField] Slider hpSlider;
        [SerializeField] Slider durationSlider;
        [SerializeField] Text label;
        [SerializeField] GameObject rootVisual;

        float _maxHpSeen = 35f;
        float _maxDurationSeen = 4f;

        public void Bind(PlayerShieldRuntime runtime)
        {
            if (shield != null)
                shield.OnShieldChanged -= Handle;

            shield = runtime;
            if (shield != null)
            {
                shield.OnShieldChanged += Handle;
                Handle(shield.CurrentShieldHp, shield.RemainingDuration);
            }
            else
            {
                SetVisible(false);
            }
        }

        void OnDisable()
        {
            if (shield != null)
                shield.OnShieldChanged -= Handle;
        }

        void Update()
        {
            if (shield == null)
                return;

            // Duration ticks on shield; refresh continuously for smooth bar while active.
            Handle(shield.CurrentShieldHp, shield.RemainingDuration);
        }

        void Handle(float hp, float duration)
        {
            bool active = hp > 0.01f && duration > 0.01f;
            SetVisible(active);
            if (!active)
                return;

            _maxHpSeen = Mathf.Max(_maxHpSeen, hp);
            _maxDurationSeen = Mathf.Max(_maxDurationSeen, duration);

            if (hpSlider != null)
            {
                hpSlider.maxValue = _maxHpSeen;
                hpSlider.value = hp;
            }

            if (durationSlider != null)
            {
                durationSlider.maxValue = _maxDurationSeen;
                durationSlider.value = duration;
            }

            if (label != null)
                label.text = $"Shield {Mathf.CeilToInt(hp)} · {duration:0.0}s";
        }

        void SetVisible(bool visible)
        {
            if (rootVisual != null)
                rootVisual.SetActive(visible);
            else
                gameObject.SetActive(visible || shield != null);
        }
    }
}
