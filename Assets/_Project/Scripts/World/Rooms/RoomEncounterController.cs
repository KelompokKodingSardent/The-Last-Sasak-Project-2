using TheLastSasak.World.Spawning;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Legacy room-encounter facade (T-73 ReplaceBridge).
/// Forwards spawn/lifecycle to <see cref="EncounterDirector"/> — the sole encounter spawn authority.
/// Prefab/scene GUID on this script is preserved; retire callers toward EncounterDirector after chunk cutover.
/// </summary>
[DisallowMultipleComponent]
public class RoomEncounterController : MonoBehaviour
{
    [Header("Enemy Prefabs (Phase 1-5)")]
    [FormerlySerializedAs("MeleePrefab")]
    public GameObject MeleePrefab;
    [FormerlySerializedAs("SkirmisherPrefab")]
    public GameObject SkirmisherPrefab;
    [FormerlySerializedAs("RangedPrefab")]
    public GameObject RangedPrefab;
    [FormerlySerializedAs("ElitePrefab")]
    public GameObject ElitePrefab;
    [FormerlySerializedAs("ControllerPrefab")]
    public GameObject ControllerPrefab;
    [FormerlySerializedAs("BossPrefab")]
    public GameObject BossPrefab;

    [Header("Runtime Settings")]
    [FormerlySerializedAs("Player")]
    public Transform Player;
    [FormerlySerializedAs("SpawnFromPool")]
    public bool SpawnFromPool;

    [Header("Bridge")]
    [SerializeField] private EncounterDirector encounterDirector;
    [SerializeField] private EncounterPopulationKind populationProfile = EncounterPopulationKind.Normal;
    [SerializeField] private bool autoCreateDirectorIfMissing = true;

    public EncounterDirector Director => ResolveDirector();

    void Awake()
    {
        ResolveDirector();
        PushBindingsToDirector();
    }

    void OnValidate()
    {
        if (encounterDirector == null)
            encounterDirector = GetComponent<EncounterDirector>();
    }

    public void SetSeed(int seed)
    {
        ResolveDirector()?.SetSeed(seed);
    }

    public void StartEncounter(RoomController room)
    {
        StartEncounter(room, null);
    }

    public void StartEncounter(RoomController room, EncounterCompositionSO compositionOverride)
    {
        EncounterDirector director = ResolveDirector();
        if (director == null)
        {
            Debug.LogError("[RoomEncounterController] EncounterDirector missing — cannot start encounter.", this);
            return;
        }

        PushBindingsToDirector();
        director.StartEncounter(room, compositionOverride);
    }

    public void ClearTracking()
    {
        ResolveDirector()?.ClearTracking();
    }

    public void CompleteEncounter()
    {
        ResolveDirector()?.CompleteEncounter();
    }

    public static bool CanRoomSupportEncounter(RoomController room, EncounterCompositionSO composition)
    {
        return EncounterDirector.CanRoomSupportEncounter(room, composition);
    }

    EncounterDirector ResolveDirector()
    {
        if (encounterDirector != null)
            return encounterDirector;

        encounterDirector = GetComponent<EncounterDirector>();
        if (encounterDirector == null)
            encounterDirector = FindFirstObjectByType<EncounterDirector>();

        if (encounterDirector == null && autoCreateDirectorIfMissing)
        {
            encounterDirector = gameObject.AddComponent<EncounterDirector>();
        }

        return encounterDirector;
    }

    void PushBindingsToDirector()
    {
        EncounterDirector director = ResolveDirector();
        if (director == null)
            return;

        director.ImportPrefabBindings(
            MeleePrefab,
            SkirmisherPrefab,
            RangedPrefab,
            ElitePrefab,
            ControllerPrefab,
            BossPrefab,
            Player,
            SpawnFromPool);
        director.PopulationProfile = populationProfile;

        if (director.Player == null && Player != null)
            director.Player = Player;
        else if (Player == null && director.Player != null)
            Player = director.Player;
    }
}
