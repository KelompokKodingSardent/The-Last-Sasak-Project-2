using TheLastSasak.Core;
using TheLastSasak.Systems.Progression;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Game Over + Victory overlays (Re-make §40.2 / T-114). Death applies Loom persistence rules.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    public CanvasGroup Group;

    [SerializeField] CanvasGroup victoryGroup;
    [SerializeField] Button retryButton;
    [SerializeField] Button hubButton;
    [SerializeField] Button menuButton;
    [SerializeField] Button victoryContinueButton;
    [SerializeField] Text titleLabel;
    [SerializeField] string gameOverTitle = "Fallen";
    [SerializeField] string victoryTitle = "Victory";

    void Awake()
    {
        if (Group == null)
            Group = GetComponent<CanvasGroup>();

        if (retryButton != null)
            retryButton.onClick.AddListener(Retry);
        if (hubButton != null)
            hubButton.onClick.AddListener(BackToHub);
        if (menuButton != null)
            menuButton.onClick.AddListener(BackToMenu);
        if (victoryContinueButton != null)
            victoryContinueButton.onClick.AddListener(BackToHub);

        SetGameOverVisible(false);
        SetVictoryVisible(false);
    }

    void OnEnable()
    {
        GameEvents.OnGameStateChanged += HandleState;
        GameEvents.OnPlayerDied += HandlePlayerDied;
    }

    void OnDisable()
    {
        GameEvents.OnGameStateChanged -= HandleState;
        GameEvents.OnPlayerDied -= HandlePlayerDied;
    }

    void OnDestroy()
    {
        if (retryButton != null)
            retryButton.onClick.RemoveListener(Retry);
        if (hubButton != null)
            hubButton.onClick.RemoveListener(BackToHub);
        if (menuButton != null)
            menuButton.onClick.RemoveListener(BackToMenu);
        if (victoryContinueButton != null)
            victoryContinueButton.onClick.RemoveListener(BackToHub);
    }

    void HandlePlayerDied()
    {
        // §40.2 — clear run XP/Dinar/Jampi/Stamps/evolution; keep permanent unlocks.
        LoomMetaManager.Instance?.ApplyDeathPersistenceRules();
        TimeScaleCoordinator.TryEnsureGameplayRunning();
    }

    void HandleState(GameState state)
    {
        bool gameOver = state == GameState.GameOver;
        bool victory = state == GameState.Victory;
        SetGameOverVisible(gameOver);
        SetVictoryVisible(victory);

        if (titleLabel != null)
        {
            if (victory)
                titleLabel.text = victoryTitle;
            else if (gameOver)
                titleLabel.text = gameOverTitle;
        }
    }

    public void Retry()
    {
        TimeScaleCoordinator.TryEnsureGameplayRunning();
        GameManager.Instance?.RestartRun();
    }

    public void BackToHub()
    {
        TimeScaleCoordinator.TryEnsureGameplayRunning();
        GameManager.Instance?.OpenHub();
    }

    public void BackToMenu()
    {
        TimeScaleCoordinator.TryEnsureGameplayRunning();
        GameManager.Instance?.ReturnToMainMenu();
    }

    void SetGameOverVisible(bool visible)
    {
        ApplyGroup(Group, visible);
    }

    void SetVictoryVisible(bool visible)
    {
        ApplyGroup(victoryGroup, visible);
    }

    static void ApplyGroup(CanvasGroup group, bool visible)
    {
        if (group == null)
            return;
        group.gameObject.SetActive(visible);
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
