using TheLastSasak.Core;
using TheLastSasak.Systems.Progression;
using TheLastSasak.UI.Equipment;
using TheLastSasak.UI.Options;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastSasak.UI.Pause
{
    /// <summary>
    /// Pause menu host (Re-make §32.2 / §40 / T-114). Uses unscaled time; pause via
    /// <see cref="GameStateController"/> → <see cref="TimeScaleCoordinator"/> PauseMenu source.
    /// Hosts accessibility + build summary.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] GameObject panelRoot;
        [SerializeField] AccessibilitySettings accessibilitySettings;
        [SerializeField] EquipmentUI equipmentUI;
        [SerializeField] PlayerInputReader inputReader;
        [SerializeField] Button resumeButton;
        [SerializeField] Button optionsButton;
        [SerializeField] Button hubButton;
        [SerializeField] Button menuButton;
        [SerializeField] GameObject optionsPanel;
        [SerializeField] GameObject buildSummaryPanel;

        bool _visible;

        void Awake()
        {
            if (group == null)
                group = GetComponent<CanvasGroup>();
            if (accessibilitySettings == null)
                accessibilitySettings = AccessibilitySettings.Instance ?? FindFirstObjectByType<AccessibilitySettings>();
            if (equipmentUI == null)
                equipmentUI = FindFirstObjectByType<EquipmentUI>();

            if (resumeButton != null)
                resumeButton.onClick.AddListener(Resume);
            if (optionsButton != null)
                optionsButton.onClick.AddListener(ShowOptions);
            if (hubButton != null)
                hubButton.onClick.AddListener(AbandonToHub);
            if (menuButton != null)
                menuButton.onClick.AddListener(AbandonToMenu);

            SetVisible(false);
        }

        void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleState;
        }

        void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleState;
        }

        void OnDestroy()
        {
            if (resumeButton != null)
                resumeButton.onClick.RemoveListener(Resume);
            if (optionsButton != null)
                optionsButton.onClick.RemoveListener(ShowOptions);
            if (hubButton != null)
                hubButton.onClick.RemoveListener(AbandonToHub);
            if (menuButton != null)
                menuButton.onClick.RemoveListener(AbandonToMenu);
        }

        void Update()
        {
            // Unscaled poll so Esc works while timeScale == 0.
            if (inputReader == null)
                inputReader = FindFirstObjectByType<PlayerInputReader>();

            if (inputReader != null && inputReader.PausePressed)
                ToggleFromInput();
            else if (inputReader == null &&
                     (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                      UnityEngine.InputSystem.Gamepad.current?.startButton.wasPressedThisFrame == true))
                ToggleFromInput();
        }

        public void ToggleFromInput()
        {
            GameStateController gsm = GameStateController.Instance;
            if (gsm == null)
                return;

            if (gsm.CurrentState == GameState.Paused)
                Resume();
            else if (gsm.CurrentState == GameState.InRun)
                Pause();
        }

        public void Pause()
        {
            GameStateController.Instance?.SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (optionsPanel != null)
                optionsPanel.SetActive(false);
            GameStateController.Instance?.SetState(GameState.InRun);
            TimeScaleCoordinator.TryEnsureGameplayRunning();
            // Ensure PauseMenu source released even if state was already InRun.
            TimeScaleCoordinator.TryReleasePause(TimeScalePauseSource.PauseMenu);
        }

        public void ShowOptions()
        {
            if (optionsPanel != null)
                optionsPanel.SetActive(true);
            if (buildSummaryPanel != null)
                buildSummaryPanel.SetActive(false);
            accessibilitySettings?.ApplyAll();
        }

        public void ShowBuildSummary()
        {
            if (optionsPanel != null)
                optionsPanel.SetActive(false);
            if (buildSummaryPanel != null)
                buildSummaryPanel.SetActive(true);
            equipmentUI?.ShowRunBuildSummary();
        }

        public void AbandonToHub()
        {
            ResumeTimeForTransition();
            GameStateController.Instance?.LoadHub();
        }

        public void AbandonToMenu()
        {
            ResumeTimeForTransition();
            GameStateController.Instance?.ReturnToMainMenu();
        }

        void HandleState(GameState state)
        {
            bool show = state == GameState.Paused;
            SetVisible(show);
            if (show)
            {
                equipmentUI?.ShowRunBuildSummary();
                if (buildSummaryPanel != null)
                    buildSummaryPanel.SetActive(true);
                if (optionsPanel != null)
                    optionsPanel.SetActive(false);
            }
        }

        void SetVisible(bool visible)
        {
            _visible = visible;
            if (panelRoot != null)
                panelRoot.SetActive(visible);

            if (group != null)
            {
                group.alpha = visible ? 1f : 0f;
                group.interactable = visible;
                group.blocksRaycasts = visible;
            }
        }

        static void ResumeTimeForTransition()
        {
            TimeScaleCoordinator.TryEnsureGameplayRunning();
        }
    }
}
