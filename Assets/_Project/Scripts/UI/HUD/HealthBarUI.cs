using TheLastSasak.Player.Health;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Player / target HP bar (Re-make §37 / T-111). Prefers <see cref="PlayerHealthComponent"/>;
/// legacy <see cref="Health"/> binding preserved for prefab cutover.
/// </summary>
public class HealthBarUI : MonoBehaviour
{
    [FormerlySerializedAs("Target")]
    [SerializeField] Health legacyTarget;
    [SerializeField] PlayerHealthComponent playerHealth;
    [FormerlySerializedAs("Slider")]
    [SerializeField] Slider slider;
    [FormerlySerializedAs("Label")]
    [SerializeField] Text label;

    // Legacy public fields preserved for existing prefab wiring.
    public Health Target
    {
        get => legacyTarget;
        set => Bind(value);
    }

    public Slider Slider
    {
        get => slider;
        set => slider = value;
    }

    public Text Label
    {
        get => label;
        set => label = value;
    }

    public void Bind(Health health)
    {
        Unbind();
        legacyTarget = health;
        playerHealth = health != null ? health.GetComponent<PlayerHealthComponent>() : null;

        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += Handle;
            Handle(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            return;
        }

        if (legacyTarget != null)
        {
            legacyTarget.OnHealthChanged += Handle;
            Handle(legacyTarget.CurrentHealth, legacyTarget.MaxHealth);
        }
    }

    public void Bind(PlayerHealthComponent health)
    {
        Unbind();
        playerHealth = health;
        legacyTarget = health != null ? health.GetComponent<Health>() : null;
        if (playerHealth == null)
            return;

        playerHealth.OnHealthChanged += Handle;
        Handle(playerHealth.CurrentHealth, playerHealth.MaxHealth);
    }

    void OnDisable() => Unbind();

    void Unbind()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged -= Handle;
        if (legacyTarget != null)
            legacyTarget.OnHealthChanged -= Handle;
    }

    void Handle(float current, float max)
    {
        if (slider != null)
        {
            slider.maxValue = Mathf.Max(0.01f, max);
            slider.value = Mathf.Clamp(current, 0f, slider.maxValue);
        }

        if (label != null)
            label.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }
}
