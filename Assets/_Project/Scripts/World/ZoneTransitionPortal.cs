using TheLastSasak.Data;
using TheLastSasak.World.Generation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

/// <summary>
/// Zone / level exit portal (T-84).
/// Supports StoryZone transitions along a streamed chunk route, or scene loads (Hub / Boss override).
/// Only the selected Fork branch is ever present in the streamed map — portals never instantiate
/// unselected branches.
/// </summary>
[DisallowMultipleComponent]
public class ZoneTransitionPortal : MonoBehaviour
{
    public enum ActivationMode
    {
        InteractPrompt,
        AutoOnEnter
    }

    public enum TransitionKind
    {
        LoadScene,
        AdvanceStoryZone,
        JumpToBossArenaChunk
    }

    [Header("Mode")]
    [SerializeField] TransitionKind transitionKind = TransitionKind.LoadScene;
    [SerializeField] ActivationMode mode = ActivationMode.InteractPrompt;

    [Header("Scene Transition")]
    [FormerlySerializedAs("targetSceneName")]
    [SerializeField] private string targetSceneName = "Hub";

    [Header("Zone Transition (§23.2)")]
    [SerializeField] StoryZone fromZone = StoryZone.ZoneI_Arrival;
    [SerializeField] StoryZone toZone = StoryZone.ZoneII_Escalation;
    [SerializeField] LevelConfigSO levelConfig;
    [SerializeField] ChunkStreamingController streamingController;

    [Header("Prompt")]
    [SerializeField] private string promptText = "[E] Enter";
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private bool requirePlayerTag = true;
    [SerializeField] private bool requireZoneCleared = false;

    private bool _playerInside;
    private bool _zoneGateOpen = true;
    private PlayerInputReader _playerInput;

    public string PromptText => promptText;
    public bool PlayerInside => _playerInside;
    public StoryZone FromZone => fromZone;
    public StoryZone ToZone => toZone;
    public TransitionKind Kind => transitionKind;

    public void SetZoneGateOpen(bool open) => _zoneGateOpen = open;

    public void ConfigureZoneAdvance(StoryZone from, StoryZone to, LevelConfigSO config)
    {
        transitionKind = TransitionKind.AdvanceStoryZone;
        fromZone = from;
        toZone = to;
        levelConfig = config;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
            return;

        _playerInside = true;
        _playerInput = other.GetComponentInParent<PlayerInputReader>();
        if (mode == ActivationMode.AutoOnEnter)
            Transition();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other))
            return;
        _playerInside = false;
        _playerInput = null;
    }

    private void Update()
    {
        if (!_playerInside || mode != ActivationMode.InteractPrompt)
            return;

        if (WasInteractPressed())
            Transition();
    }

    private bool WasInteractPressed()
    {
        if (_playerInput != null)
            return _playerInput.InteractPressed;

        return KeyboardInputUtil.WasPressedThisFrame(interactKey);
    }

    public void Transition()
    {
        if (requireZoneCleared && !_zoneGateOpen)
        {
            Debug.Log($"[ZoneTransitionPortal] {name} gate closed until zone objectives clear.", this);
            return;
        }

        switch (transitionKind)
        {
            case TransitionKind.AdvanceStoryZone:
                AdvanceZone();
                break;
            case TransitionKind.JumpToBossArenaChunk:
                JumpToBossArena();
                break;
            default:
                LoadTargetScene();
                break;
        }
    }

    void AdvanceZone()
    {
        if (streamingController == null)
            streamingController = ChunkStreamingController.Instance
                                  ?? FindFirstObjectByType<ChunkStreamingController>();

        GeneratedChunkMap map = streamingController != null ? streamingController.ActiveMap : null;
        if (map == null || map.Route == null || map.Route.Count == 0)
        {
            Debug.LogWarning($"[ZoneTransitionPortal] No active chunk map for zone advance {fromZone}→{toZone}.", this);
            return;
        }

        // Move player to first chunk of destination zone (selected fork already the only branch).
        for (int i = 0; i < map.Route.Count; i++)
        {
            ChunkPlanEntry entry = map.Route[i];
            if (entry == null || entry.Zone != toZone)
                continue;

            Transform player = GameObject.FindGameObjectWithTag("Player")?.transform;
            if (player == null)
                return;

            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null)
                cc.enabled = false;
            player.SetPositionAndRotation(entry.WorldPosition + Vector3.up * 0.1f, entry.WorldRotation);
            if (cc != null)
                cc.enabled = true;

            Debug.Log(
                $"[ZoneTransitionPortal] Advanced {fromZone} → {toZone} at chunk '{entry.ChunkId}' " +
                $"(fork-unselected count={map.UnselectedForkBranches.Count}, never instantiated).",
                this);
            return;
        }

        Debug.LogWarning($"[ZoneTransitionPortal] No chunk found for destination zone {toZone}.", this);
    }

    void JumpToBossArena()
    {
        if (streamingController == null)
            streamingController = ChunkStreamingController.Instance
                                  ?? FindFirstObjectByType<ChunkStreamingController>();

        GeneratedChunkMap map = streamingController != null ? streamingController.ActiveMap : null;
        if (map == null)
        {
            if (!string.IsNullOrWhiteSpace(levelConfig != null ? levelConfig.BossArenaSceneOverride : null))
            {
                SceneManager.LoadScene(levelConfig.BossArenaSceneOverride);
                return;
            }

            LoadTargetScene();
            return;
        }

        for (int i = map.Route.Count - 1; i >= 0; i--)
        {
            ChunkPlanEntry entry = map.Route[i];
            if (entry == null || !entry.IsBossArena)
                continue;

            Transform player = GameObject.FindGameObjectWithTag("Player")?.transform;
            if (player == null)
                return;

            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null)
                cc.enabled = false;
            player.SetPositionAndRotation(entry.WorldPosition + Vector3.up * 0.1f, entry.WorldRotation);
            if (cc != null)
                cc.enabled = true;
            return;
        }

        LoadTargetScene();
    }

    void LoadTargetScene()
    {
        string scene = targetSceneName;
        if (string.IsNullOrWhiteSpace(scene) && levelConfig != null)
            scene = levelConfig.HubSceneName;

        if (string.IsNullOrWhiteSpace(scene))
        {
            Debug.LogWarning($"[ZoneTransitionPortal] {name} has empty targetSceneName.", this);
            return;
        }

        SceneManager.LoadScene(scene);
    }

    private bool IsPlayer(Collider other)
    {
        if (!requirePlayerTag)
            return true;
        return other.CompareTag("Player") || other.GetComponentInParent<PlayerMotor>() != null;
    }
}

/// <summary>Alias component for LevelExitTrigger naming in design docs.</summary>
public class LevelExitTrigger : ZoneTransitionPortal
{
}
