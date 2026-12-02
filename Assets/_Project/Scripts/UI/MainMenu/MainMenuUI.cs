using TheLastSasak.Core;
using TheLastSasak.Systems.Save;
using TheLastSasak.UI.Options;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Main menu flow (Re-make §40 / T-114). MainMenu → Hub/Run.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [SerializeField] Button startRunButton;
    [SerializeField] Button hubButton;
    [SerializeField] Button continueButton;
    [SerializeField] Button optionsButton;
    [SerializeField] Button quitButton;
    [SerializeField] GameObject optionsPanel;
    [SerializeField] AccessibilitySettings accessibilitySettings;

    void Awake()
    {
        if (startRunButton != null)
            startRunButton.onClick.AddListener(StartCombatTest);
        if (hubButton != null)
            hubButton.onClick.AddListener(OpenHub);
        if (continueButton != null)
            continueButton.onClick.AddListener(ContinueIfSaveExists);
        if (optionsButton != null)
            optionsButton.onClick.AddListener(OpenOptions);
        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);

        if (accessibilitySettings == null)
            accessibilitySettings = AccessibilitySettings.Instance ?? FindFirstObjectByType<AccessibilitySettings>();

        RefreshContinue();
        TimeScaleCoordinator.TryEnsureGameplayRunning();
    }

    void OnDestroy()
    {
        if (startRunButton != null)
            startRunButton.onClick.RemoveListener(StartCombatTest);
        if (hubButton != null)
            hubButton.onClick.RemoveListener(OpenHub);
        if (continueButton != null)
            continueButton.onClick.RemoveListener(ContinueIfSaveExists);
        if (optionsButton != null)
            optionsButton.onClick.RemoveListener(OpenOptions);
        if (quitButton != null)
            quitButton.onClick.RemoveListener(QuitGame);
    }

    public void StartCombatTest()
    {
        TimeScaleCoordinator.TryEnsureGameplayRunning();
        GameManager.Instance?.StartGame();
    }

    public void StartForestRun()
    {
        TimeScaleCoordinator.TryEnsureGameplayRunning();
        GameManager.Instance?.StartForest();
    }

    public void OpenHub()
    {
        TimeScaleCoordinator.TryEnsureGameplayRunning();
        GameManager.Instance?.OpenHub();
    }

    public void ContinueIfSaveExists()
    {
        SaveService save = SaveService.Instance;
        if (save != null && save.HasSaveFile())
            save.LoadGame();
        OpenHub();
    }

    public void OpenOptions()
    {
        if (optionsPanel != null)
            optionsPanel.SetActive(true);
        accessibilitySettings?.ApplyAll();
    }

    public void CloseOptions()
    {
        accessibilitySettings?.PersistNow();
        if (optionsPanel != null)
            optionsPanel.SetActive(false);
    }

    public void QuitGame()
    {
        accessibilitySettings?.PersistNow();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void RefreshContinue()
    {
        if (continueButton == null)
            return;
        bool hasSave = SaveService.Instance != null && SaveService.Instance.HasSaveFile();
        continueButton.interactable = hasSave;
        continueButton.gameObject.SetActive(true);
    }
}
