using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Inventory;
using TheLastSasak.Player.Health;
using TheLastSasak.UI.HUD;
using TheLastSasak.UI.Inventory;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Combat HUD orchestrator (Re-make §37 / T-111). Binds HP, Shield, Artifacts, XP, Dinar,
/// Zone/Timer, Counter Opportunity, Elite/Boss bars. Must not obscure telegraphs.
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("Legacy Wiring (preserved)")]
    [FormerlySerializedAs("PlayerHealth")]
    public Health PlayerHealth;
    public HealthBarUI HealthBar;

    [FormerlySerializedAs("SoulsLabel")]
    public Text SoulsLabel;
    public Text ExpLabel;
    public Text RoomLabel;
    public InventoryUI InventoryView;

    [Header("Remake HUD (§37)")]
    [SerializeField] PlayerHealthComponent playerHealthComponent;
    [SerializeField] ShieldBarUI shieldBar;
    [SerializeField] ArtifactCooldownUI artifactCooldown;
    [SerializeField] XpBarUI xpBar;
    [SerializeField] DinarUI dinarUI;
    [SerializeField] ZoneRunTimerUI zoneRunTimer;
    [SerializeField] CounterOpportunityUI counterOpportunity;
    [SerializeField] BossPhaseUI bossPhase;
    [SerializeField] StaggerBarUI elitePoiseBar;

    [Header("Optional Player Refs")]
    [SerializeField] ArtifactController artifactController;
    [SerializeField] CounterOpportunityController counterOpportunityController;
    [SerializeField] ParryDodgeController parryDodgeController;
    [SerializeField] PlayerInputReader inputReader;
    [SerializeField] PlayerShieldRuntime shieldRuntime;

    void Start()
    {
        ResolvePlayerRefs();
        BindAll();
    }

    void OnEnable()
    {
        GameEvents.OnCurrencyChanged += HandleCurrencyLegacy;
        GameEvents.OnExperienceChanged += HandleExpLegacy;
        GameEvents.OnRoomCleared += HandleCleared;
        GameEvents.OnRoomEntered += HandleRoomEntered;
        CurrencyWallet.OnDinarChanged += HandleDinar;
    }

    void OnDisable()
    {
        GameEvents.OnCurrencyChanged -= HandleCurrencyLegacy;
        GameEvents.OnExperienceChanged -= HandleExpLegacy;
        GameEvents.OnRoomCleared -= HandleCleared;
        GameEvents.OnRoomEntered -= HandleRoomEntered;
        CurrencyWallet.OnDinarChanged -= HandleDinar;
    }

    public void BindAll()
    {
        if (playerHealthComponent != null)
            HealthBar?.Bind(playerHealthComponent);
        else
            HealthBar?.Bind(PlayerHealth);

        InventoryView?.Bind(
            playerHealthComponent != null
                ? playerHealthComponent.GetComponent<Inventory>()
                : (PlayerHealth != null ? PlayerHealth.GetComponent<Inventory>() : null));

        shieldBar?.Bind(shieldRuntime != null
            ? shieldRuntime
            : playerHealthComponent != null ? playerHealthComponent.Shield : null);

        artifactCooldown?.Bind(artifactController, inputReader);
        xpBar?.BindFromEvents();
        counterOpportunity?.Bind(counterOpportunityController, parryDodgeController, inputReader);

        int dinar = CurrencyWallet.Instance != null ? CurrencyWallet.Instance.Dinar : 0;
        HandleDinar(dinar);
        HandleCurrencyLegacy(dinar);

        if (ExperienceSystem.Instance != null)
            HandleExpLegacy(ExperienceSystem.Instance.CurrentExp, ExperienceSystem.Instance.Level);
        else
            HandleExpLegacy(0, 1);

        if (RoomLabel != null && string.IsNullOrEmpty(RoomLabel.text))
            RoomLabel.text = "Encounter";
    }

    void ResolvePlayerRefs()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            return;

        if (PlayerHealth == null)
            PlayerHealth = player.GetComponent<Health>();
        if (playerHealthComponent == null)
            playerHealthComponent = player.GetComponent<PlayerHealthComponent>();
        if (shieldRuntime == null)
            shieldRuntime = player.GetComponent<PlayerShieldRuntime>()
                            ?? playerHealthComponent?.Shield;
        if (artifactController == null)
            artifactController = player.GetComponent<ArtifactController>();
        if (counterOpportunityController == null)
            counterOpportunityController = player.GetComponent<CounterOpportunityController>();
        if (parryDodgeController == null)
            parryDodgeController = player.GetComponent<ParryDodgeController>();
        if (inputReader == null)
            inputReader = player.GetComponent<PlayerInputReader>();
    }

    void HandleDinar(int value)
    {
        // Prefer DinarUI; keep legacy SoulsLabel text remapped to Dinar.
        if (SoulsLabel != null && dinarUI == null)
            SoulsLabel.text = $"Dinar {value}";
    }

    void HandleCurrencyLegacy(int value) => HandleDinar(value);

    void HandleExpLegacy(int exp, int level)
    {
        if (ExpLabel != null && xpBar == null)
            ExpLabel.text = $"Lv {level}  EXP {exp}";
    }

    void HandleCleared(RoomController room)
    {
        if (RoomLabel != null)
            RoomLabel.text = "Room Cleared";
        zoneRunTimer?.SetZoneName(RoomLabel != null ? RoomLabel.text : "Cleared");
    }

    void HandleRoomEntered(RoomController room)
    {
        if (room == null)
            return;
        string zone = room.name.Replace("(Clone)", string.Empty).Trim();
        if (RoomLabel != null)
            RoomLabel.text = zone;
        zoneRunTimer?.SetZoneName(zone);
    }
}
