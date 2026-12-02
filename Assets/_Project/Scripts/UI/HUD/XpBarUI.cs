using UnityEngine;
using UnityEngine.UI;

namespace TheLastSasak.UI.HUD
{
    /// <summary>XP bar + player level (§28 / §37 / T-111).</summary>
    public sealed class XpBarUI : MonoBehaviour
    {
        [SerializeField] Slider xpSlider;
        [SerializeField] Text levelLabel;
        [SerializeField] Text xpLabel;

        public void BindFromEvents()
        {
            if (ExperienceSystem.Instance != null)
                Handle(ExperienceSystem.Instance.CurrentExp, ExperienceSystem.Instance.Level);
            else
                Handle(0, 1);
        }

        void OnEnable()
        {
            GameEvents.OnExperienceChanged += Handle;
            ExperienceSystem.OnLevelUp += HandleLevelUp;
            BindFromEvents();
        }

        void OnDisable()
        {
            GameEvents.OnExperienceChanged -= Handle;
            ExperienceSystem.OnLevelUp -= HandleLevelUp;
        }

        void HandleLevelUp(int level)
        {
            if (ExperienceSystem.Instance != null)
                Handle(ExperienceSystem.Instance.CurrentExp, level);
            else
                Handle(0, level);
        }

        void Handle(int exp, int level)
        {
            int toNext = ExperienceSystem.Instance != null
                ? Mathf.Max(1, ExperienceSystem.Instance.ExperienceToNextLevel)
                : 50;

            if (xpSlider != null)
            {
                xpSlider.maxValue = toNext;
                xpSlider.value = Mathf.Clamp(exp, 0, toNext);
            }

            if (levelLabel != null)
                levelLabel.text = $"Lv {level}";

            if (xpLabel != null)
                xpLabel.text = $"{exp} / {toNext}";
        }
    }
}
