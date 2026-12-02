using TheLastSasak.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Scene / menu / pause state machine owner (T-32 SplitExtract from GameManager).
/// RunSeed / begin-end run lifecycle lives on <see cref="RunDirector"/>.
/// Script GUID preserved via in-place rename of GameManager.cs.
/// </summary>
public class GameStateController : MonoBehaviour
{
    public static GameStateController Instance { get; private set; }

    [Header("Scene Names")]
    public string MainMenuScene = "MainMenu";
    public string HubScene = "MainMenu";
    public string CombatScene = "EndlessArena";
    public string ForestRunScene = "EndlessArena";

    [SerializeField] private RunDirector runDirector;

    public GameState CurrentState { get; private set; } = GameState.MainMenu;

    /// <summary>Facade: prefers RunDirector when present.</summary>
    public RunId CurrentRunId =>
        RunDirector.Instance != null ? RunDirector.Instance.CurrentRunId : default;

    /// <summary>Facade: active run scene from RunDirector.</summary>
    public string ActiveRunSceneName =>
        RunDirector.Instance != null ? RunDirector.Instance.ActiveRunSceneName : string.Empty;

    private string _pendingSceneTarget;
    private GameState _pendingStateAfterLoad;
    private bool _hasPendingTransition;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureRunDirector();

        Scene activeScene = SceneManager.GetActiveScene();
        SyncInitialStateFromScene(activeScene.name);
    }

    private void OnEnable()
    {
        GameEvents.OnPlayerDied += HandlePlayerDied;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        GameEvents.OnPlayerDied -= HandlePlayerDied;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    public void SetState(GameState newState)
    {
        if (CurrentState == newState)
            return;

        CurrentState = newState;
        GameEvents.RaiseGameStateChanged(CurrentState);
    }

    public void TogglePause()
    {
        if (CurrentState == GameState.Paused)
        {
            SetState(GameState.InRun);
            // §32.2 — Pause Menu release through TimeScaleCoordinator only.
            TimeScaleCoordinator.TryReleasePause(TimeScalePauseSource.PauseMenu);
            TimeScaleCoordinator.TryEnsureGameplayRunning();
        }
        else if (CurrentState == GameState.InRun)
        {
            SetState(GameState.Paused);
            TimeScaleCoordinator.TryRequestPause(TimeScalePauseSource.PauseMenu);
        }
    }

    public void PauseRun()
    {
        if (CurrentState != GameState.InRun)
            return;
        SetState(GameState.Paused);
        TimeScaleCoordinator.TryRequestPause(TimeScalePauseSource.PauseMenu);
    }

    public void ResumeRun()
    {
        if (CurrentState != GameState.Paused)
            return;
        SetState(GameState.InRun);
        TimeScaleCoordinator.TryReleasePause(TimeScalePauseSource.PauseMenu);
        TimeScaleCoordinator.TryEnsureGameplayRunning();
    }

    public void EnterLevelUpDraft()
    {
        if (CurrentState != GameState.InRun && CurrentState != GameState.LevelUpDraft)
            return;

        SetState(GameState.LevelUpDraft);
        // §27 / T-92 — pause exclusively via TimeScaleCoordinator.EnterLevelUpDraft.
        TimeScaleCoordinator.TryEnterLevelUpDraft();
    }

    public void ExitLevelUpDraft()
    {
        TimeScaleCoordinator.TryExitLevelUpDraft();
        if (CurrentState == GameState.LevelUpDraft)
            SetState(GameState.InRun);
    }

    public void StartGame()
    {
        BeginRunInScene(CombatScene);
    }

    public void StartForestRun()
    {
        BeginRunInScene(ForestRunScene);
    }

    public void StartForest() => StartForestRun();

    public void BeginRunInScene(string runSceneName)
    {
        EnsureRunDirector();
        RunDirector director = RunDirector.Instance;
        if (director == null)
            return;

        if (string.IsNullOrWhiteSpace(runSceneName))
            runSceneName = CombatScene;

        director.BeginRun(runSceneName);
        TimeScaleCoordinator.TryEnsureGameplayRunning();
        TransitionToScene(runSceneName, GameState.InRun);
    }

    public void RestartRun()
    {
        EnsureRunDirector();
        RunDirector director = RunDirector.Instance;
        string targetRunScene = director != null && !string.IsNullOrWhiteSpace(director.ActiveRunSceneName)
            ? director.ActiveRunSceneName
            : SceneManager.GetActiveScene().name;

        if (targetRunScene == MainMenuScene || targetRunScene == HubScene)
            targetRunScene = CombatScene;

        BeginRunInScene(targetRunScene);
    }

    public void LoadHub()
    {
        EnsureRunDirector();
        RunDirector.Instance?.EndRun(RunEndReason.AbandonedToHub);
        TimeScaleCoordinator.TryEnsureGameplayRunning();
        TransitionToScene(HubScene, GameState.Hub);
    }

    public void OpenHub() => LoadHub();

    public void ReturnToMainMenu()
    {
        EnsureRunDirector();
        RunDirector.Instance?.EndRun(RunEndReason.AbandonedToMenu);
        TimeScaleCoordinator.TryEnsureGameplayRunning();
        TransitionToScene(MainMenuScene, GameState.MainMenu);
    }

    public void CompleteRunVictory()
    {
        if (CurrentState != GameState.InRun)
            return;

        EnsureRunDirector();
        RunDirector.Instance?.EndRun(RunEndReason.Completed);
        SetState(GameState.Victory);
    }

    public void TransitionToScene(string sceneName, GameState stateAfterLoad)
    {
        _pendingSceneTarget = sceneName;
        _pendingStateAfterLoad = stateAfterLoad;
        _hasPendingTransition = true;
        SetState(GameState.Loading);
        SceneManager.LoadScene(sceneName);
    }

    private void HandlePlayerDied()
    {
        if (CurrentState == GameState.GameOver)
            return;

        EnsureRunDirector();
        RunDirector.Instance?.EndRun(RunEndReason.PlayerDied);
        // §40.2 death persistence — Loom clears run XP/Dinar/Jampi/Stamps/evolution.
        TheLastSasak.Systems.Progression.LoomMetaManager.Instance?.ApplyDeathPersistenceRules();
        TimeScaleCoordinator.TryEnsureGameplayRunning();
        SetState(GameState.GameOver);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (_hasPendingTransition && scene.name == _pendingSceneTarget)
        {
            _hasPendingTransition = false;
            SetState(_pendingStateAfterLoad);

            if (_pendingStateAfterLoad == GameState.InRun)
                RunDirector.Instance?.NotifyRunSceneReady(scene.name);

            return;
        }

        SyncInitialStateFromScene(scene.name);
    }

    private void SyncInitialStateFromScene(string sceneName)
    {
        if (sceneName == MainMenuScene)
        {
            SetState(GameState.MainMenu);
            return;
        }

        if (sceneName == HubScene)
        {
            SetState(GameState.Hub);
            return;
        }

        EnsureRunDirector();
        RunDirector director = RunDirector.Instance;
        if (director != null && !director.IsRunActive)
            director.BeginRun(sceneName, raiseStartedImmediately: true);
        else
            director?.NotifyRunSceneReady(sceneName);

        SetState(GameState.InRun);
    }

    private void EnsureRunDirector()
    {
        if (RunDirector.Instance != null)
            return;

        if (runDirector == null)
            runDirector = GetComponent<RunDirector>();

        if (runDirector == null)
            runDirector = gameObject.AddComponent<RunDirector>();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}

/// <summary>
/// Legacy compile bridge (T-32). Prefer <see cref="GameStateController"/>.
/// Not a MonoBehaviour — scene component GUID points at GameStateController.
/// </summary>
public static class GameManager
{
    public static GameStateController Instance => GameStateController.Instance;
}
