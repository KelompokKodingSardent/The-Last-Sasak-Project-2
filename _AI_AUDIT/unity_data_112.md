# unity_data — Part 112


## `Docs/Map-doc/todolist2.md`

```markdown
Berikut implementasi **Phase 03 — Room Data & Catalog**. Seluruh script diletakkan di global namespace agar langsung terhubung dengan `RoomController`, `RoomFootprint`, `RoomConnector`, dan `RoomPrefabValidator` tanpa mengubah referensi yang sudah ada.

### 1. `RoomDefinitionSO.cs`

Mendefinisikan identitas, peran topologi (`RoomRole`), aturan rotasi, batasan kedalaman run, serta sinkronisasi otomatis ukuran `FootprintCells` dan daftar arah `RoomConnector` langsung dari prefab yang di-assign.

```csharp
using System.Collections.Generic;
using UnityEngine;

public enum RoomRole
{
    Start,
    Traversal,
    Combat,
    Reward,
    Elite,
    Exit
}

[CreateAssetMenu(fileName = "RoomDef_Forest_New", menuName = "TLS/World/Room Definition")]
public class RoomDefinitionSO : ScriptableObject
{
    [Header("Identity")]
    public string RoomID = "forest_combat_open_01";
    public string DisplayName = "Forest Clearing";
    public BiomeType Biome = BiomeType.Forest;
    public RoomRole Role = RoomRole.Combat;
    public ArenaLayoutArchetype LayoutArchetype = ArenaLayoutArchetype.Open;

    [Header("Prefab Reference")]
    public GameObject Prefab;

    [Header("Tags & Encounter Compatibility")]
    public List<string> RoomTags = new List<string>();
    [Tooltip("Jika diisi, generator hanya memilih encounter dari daftar ini untuk ruangan ini.")]
    public List<EncounterCompositionSO> OverrideEncounters = new List<EncounterCompositionSO>();

    [Header("Placement & Rotation Rules")]
    public bool AllowRotate90 = true;
    public bool AllowRotate180 = true;
    public bool AllowRotate270 = true;

    [Header("Run Depth & Weighting")]
    [Min(1)] public int MinRunDepth = 1;
    [Min(1)] public int MaxRunDepth = 99;
    [Min(0.01f)] public float GenerationWeight = 1f;
    [Tooltip("0 = tidak dibatasi dalam satu run.")]
    [Min(0)] public int MaxInstancesPerRun = 0;

    [Header("Cached Prefab Metadata (Auto-Synced)")]
    [SerializeField] private Vector2Int footprintCells = new Vector2Int(2, 2);
    [SerializeField] private List<Direction> localConnectorDirections = new List<Direction>();

    public Vector2Int FootprintCells => footprintCells;
    public IReadOnlyList<Direction> LocalConnectorDirections => localConnectorDirections;

    public List<int> GetAllowedRotationAngles()
    {
        List<int> angles = new List<int>(4) { 0 };
        if (AllowRotate90) angles.Add(90);
        if (AllowRotate180) angles.Add(180);
        if (AllowRotate270) angles.Add(270);
        return angles;
    }

    public bool HasTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag) || RoomTags == null)
            return false;

        for (int i = 0; i < RoomTags.Count; i++)
        {
            if (string.Equals(RoomTags[i], tag, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public bool IsDepthAllowed(int runDepth)
    {
        return runDepth >= MinRunDepth && runDepth <= MaxRunDepth;
    }

    public void SyncFromPrefab()
    {
        if (Prefab == null)
            return;

        RoomFootprint fp = Prefab.GetComponent<RoomFootprint>();
        if (fp != null)
            footprintCells = fp.SizeInCells;

        localConnectorDirections.Clear();
        RoomConnector[] connectors = Prefab.GetComponentsInChildren<RoomConnector>(true);
        for (int i = 0; i < connectors.Length; i++)
        {
            if (connectors[i] != null)
                localConnectorDirections.Add(connectors[i].GetWorldDirection());
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (MaxRunDepth < MinRunDepth)
            MaxRunDepth = MinRunDepth;

        SyncFromPrefab();
    }
#endif
}

```

---

### 2. `RoomCatalogSO.cs`

Menjadi satu-satunya sumber daftar ruangan bagi `RoomGraphGenerator` dan `RoomPlacementSolver`. Menyediakan filter berbasis `RoomRole`, `RunDepth`, jumlah pemakaian dalam satu run, serta validasi seluruh katalog menggunakan `RoomPrefabValidator`.

```csharp
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "RoomCatalog_Forest", menuName = "TLS/World/Room Catalog")]
public class RoomCatalogSO : ScriptableObject
{
    public BiomeType TargetBiome = BiomeType.Forest;
    public List<RoomDefinitionSO> Rooms = new List<RoomDefinitionSO>();

    public List<RoomDefinitionSO> GetValidCandidates(
        RoomRole role,
        int runDepth,
        IReadOnlyDictionary<string, int> instanceCounts = null,
        int minRequiredConnectors = 1)
    {
        List<RoomDefinitionSO> results = new List<RoomDefinitionSO>();
        if (Rooms == null)
            return results;

        for (int i = 0; i < Rooms.Count; i++)
        {
            RoomDefinitionSO def = Rooms[i];
            if (def == null || def.Prefab == null)
                continue;

            if (def.Biome != TargetBiome || def.Role != role)
                continue;

            if (!def.IsDepthAllowed(runDepth))
                continue;

            if (def.LocalConnectorDirections.Count < minRequiredConnectors)
                continue;

            if (def.MaxInstancesPerRun > 0 && instanceCounts != null &&
                instanceCounts.TryGetValue(def.RoomID, out int currentCount) &&
                currentCount >= def.MaxInstancesPerRun)
            {
                continue;
            }

            results.Add(def);
        }

        return results;
    }

    public RoomDefinitionSO PickWeightedRoom(
        RoomRole role,
        int runDepth,
        System.Random rng,
        IReadOnlyDictionary<string, int> instanceCounts = null,
        int minRequiredConnectors = 1)
    {
        List<RoomDefinitionSO> candidates = GetValidCandidates(role, runDepth, instanceCounts, minRequiredConnectors);
        if (candidates.Count == 0)
            return null;

        if (candidates.Count == 1)
            return candidates[0];

        double totalWeight = 0;
        for (int i = 0; i < candidates.Count; i++)
            totalWeight += Mathf.Max(0.01f, candidates[i].GenerationWeight);

        double roll = (rng != null ? rng.NextDouble() : 0.5) * totalWeight;
        double cumulative = 0;

        for (int i = 0; i < candidates.Count; i++)
        {
            cumulative += Mathf.Max(0.01f, candidates[i].GenerationWeight);
            if (roll <= cumulative)
                return candidates[i];
        }

        return candidates[candidates.Count - 1];
    }

    public bool ValidateAll(out List<string> reportMessages)
    {
        reportMessages = new List<string>();
        bool allPassed = true;
        HashSet<string> seenIds = new HashSet<string>();

        if (Rooms == null || Rooms.Count == 0)
        {
            reportMessages.Add("Catalog kosong: belum ada RoomDefinitionSO yang ditambahkan.");
            return false;
        }

        for (int i = 0; i < Rooms.Count; i++)
        {
            RoomDefinitionSO def = Rooms[i];
            if (def == null)
            {
                reportMessages.Add($"Index [{i}] pada catalog bernilai null.");
                allPassed = false;
                continue;
            }

            if (string.IsNullOrWhiteSpace(def.RoomID) || !seenIds.Add(def.RoomID))
            {
                reportMessages.Add($"RoomID kosong atau duplikat pada asset '{def.name}': '{def.RoomID}'.");
                allPassed = false;
            }

            def.SyncFromPrefab();
            RoomValidationReport prefabReport = RoomPrefabValidator.Validate(def.Prefab);
            if (!prefabReport.IsValid)
            {
                allPassed = false;
                for (int e = 0; e < prefabReport.Errors.Count; e++)
                    reportMessages.Add($"[{def.RoomID}] {prefabReport.Errors[e]}");
            }
        }

        return allPassed;
    }

#if UNITY_EDITOR
    [ContextMenu("Validate All Rooms In Catalog")]
    private void EditorValidateCatalog()
    {
        if (ValidateAll(out List<string> messages))
        {
            Debug.Log($"<color=#4CAF50>[PASS]</color> <b>{name}</b> valid ({Rooms.Count} room definitions).");
        }
        else
        {
            Debug.LogError($"<color=#F44336>[FAIL]</color> <b>{name}</b> memiliki {messages.Count} masalah:");
            for (int i = 0; i < messages.Count; i++)
                Debug.LogError($"   • {messages[i]}", this);
        }
    }
#endif
}

```

---

### 3. `MapGenerationConfigSO.cs`

Mengatur seluruh parameter pembangkitan topologi graph, cabang opsional, batas percobaan placement solver, dan referensi katalog ruangan/encounter untuk satu profil run (misal `ForestMapConfig_Default` dan `ForestMapConfig_QuickTest`).

```csharp
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MapGenConfig_Forest", menuName = "TLS/World/Map Generation Config")]
public class MapGenerationConfigSO : ScriptableObject
{
    [Header("Profile Identity")]
    public string ConfigName = "Level 01 - Forest Standard";
    public BiomeType Biome = BiomeType.Forest;
    public int GenerationVersion = 1;

    [Header("Catalog & Encounter Pool")]
    public RoomCatalogSO RoomCatalog;
    public List<EncounterCompositionSO> EncounterPool = new List<EncounterCompositionSO>();

    [Header("Seed Control")]
    [Tooltip("Jika aktif, generator selalu memakai FixedSeed untuk reproduksi layout.")]
    public bool UseFixedSeed = false;
    public int FixedSeed = 1001;

    [Header("Layer 1 — Main Path Topology")]
    [Tooltip("Jumlah ruangan Combat/Traversal di jalur utama antara Start dan Exit.")]
    [Range(2, 12)] public int MainPathLength = 4;
    [Range(0f, 1f)] public float TraversalRoomChance = 0.25f;

    [Header("Layer 1 — Optional Branches")]
    [Range(0, 5)] public int MaxBranchCount = 2;
    [Range(0f, 1f)] public float BranchSpawnProbability = 0.6f;
    [Range(1, 3)] public int MaxBranchLength = 2;
    public bool PrioritizeRewardOnDeadEnd = true;
    public bool AllowEliteInRun = false;

    [Header("Layer 2 — Spatial Placement Constraints")]
    [Min(5)] public int MaxPlacementAttempts = 40;
    [Min(1)] public int MaxBacktrackSteps = 8;
    [Tooltip("Batas radius grid dari titik Start (0,0) agar map tidak melebar ekstrem.")]
    [Min(10)] public int MaxGridRadius = 24;

    public int ResolveSeed()
    {
        if (UseFixedSeed)
            return FixedSeed;

        return System.Environment.TickCount ^ GetInstanceID();
    }

    public EncounterCompositionSO PickCompatibleEncounter(RoomDefinitionSO roomDef, int runDepth, System.Random rng)
    {
        List<EncounterCompositionSO> source = (roomDef != null && roomDef.OverrideEncounters != null && roomDef.OverrideEncounters.Count > 0)
            ? roomDef.OverrideEncounters
            : EncounterPool;

        if (source == null || source.Count == 0)
            return null;

        List<EncounterCompositionSO> valid = new List<EncounterCompositionSO>();
        double totalWeight = 0;

        for (int i = 0; i < source.Count; i++)
        {
            EncounterCompositionSO enc = source[i];
            if (enc != null && enc.IsCompatibleWith(roomDef, runDepth))
            {
                valid.Add(enc);
                totalWeight += Mathf.Max(0.01f, enc.SelectionWeight);
            }
        }

        if (valid.Count == 0)
            return null;

        double roll = (rng != null ? rng.NextDouble() : 0.5) * totalWeight;
        double cumulative = 0;

        for (int i = 0; i < valid.Count; i++)
        {
            cumulative += Mathf.Max(0.01f, valid[i].SelectionWeight);
            if (roll <= cumulative)
                return valid[i];
        }

        return valid[valid.Count - 1];
    }
}

```

---

### 4. `EncounterCompositionSO.cs` (Diperluas)

Mempertahankan seluruh field dan `CreatePreset()` lama agar scene `CombatTest` dan `ForestRun` tetap bekerja, sekaligus menambahkan aturan kompatibilitas ruangan (`AllowedLayouts`, `RequiredRoomTags`), kedalaman run (`MinRunDepth`, `MaxRunDepth`), bobot pemilihan, dan preferensi tag spawn point.

```csharp
using System.Collections.Generic;
using UnityEngine;

public enum EncounterPresetType
{
    Basic,      // 3 Vanguard — mengasah ritme dodge & parry
    Pressure,   // 2 Vanguard + 1 Ranger — ancaman jarak dekat & jauh
    Flanking,   // 2 Skirmisher + 1 Vanguard — menguji kesadaran posisi 360 derajat
    Heavy,      // 1 Bulwark + 2 Vanguard — memecah guard & timing serangan
    Control,    // 1 Controller + 2 Skirmisher — prioritas target & kontrol zona
    Elite       // 1 Elite + 2 Vanguard/Skirmisher — uji ketahanan build
}

[System.Serializable]
public struct SpawnTagPreference
{
    public EnemyArchetype Archetype;
    public string PreferredSpawnTag;
}

[CreateAssetMenu(fileName = "NewEncounterComposition", menuName = "TLS/Roguelike/Encounter Composition")]
public class EncounterCompositionSO : ScriptableObject
{
    public string CompositionName = "Flanking Squad";
    public EncounterPresetType PresetType = EncounterPresetType.Flanking;
    public List<EnemyArchetype> Enemies = new List<EnemyArchetype>();

    [Header("Phase 03/05 — Room Compatibility & Depth Scaling")]
    [Min(1)] public int MinRunDepth = 1;
    [Min(1)] public int MaxRunDepth = 99;
    [Min(0.01f)] public float SelectionWeight = 1f;

    [Tooltip("Kosongkan jika encounter boleh muncul di semua jenis layout ruangan.")]
    public List<ArenaLayoutArchetype> AllowedLayouts = new List<ArenaLayoutArchetype>();

    [Tooltip("Tag yang wajib dimiliki RoomDefinitionSO (opsional).")]
    public List<string> RequiredRoomTags = new List<string>();

    [Header("Spawn Point Tag Preferences (Optional)")]
    public List<SpawnTagPreference> SpawnTagPreferences = new List<SpawnTagPreference>();

    public bool IsCompatibleWith(RoomDefinitionSO roomDef, int runDepth)
    {
        if (Enemies == null || Enemies.Count == 0)
            return false;

        if (runDepth < MinRunDepth || runDepth > MaxRunDepth)
            return false;

        if (roomDef == null)
            return true;

        if (AllowedLayouts != null && AllowedLayouts.Count > 0 && !AllowedLayouts.Contains(roomDef.LayoutArchetype))
            return false;

        if (RequiredRoomTags != null)
        {
            for (int i = 0; i < RequiredRoomTags.Count; i++)
            {
                if (!roomDef.HasTag(RequiredRoomTags[i]))
                    return false;
            }
        }

        return true;
    }

    public string GetPreferredTagFor(EnemyArchetype archetype)
    {
        if (SpawnTagPreferences == null)
            return string.Empty;

        for (int i = 0; i < SpawnTagPreferences.Count; i++)
        {
            if (SpawnTagPreferences[i].Archetype == archetype)
                return SpawnTagPreferences[i].PreferredSpawnTag;
        }

        return string.Empty;
    }

    public static EncounterCompositionSO CreatePreset(EncounterPresetType type)
    {
        EncounterCompositionSO comp = CreateInstance<EncounterCompositionSO>();
        comp.PresetType = type;
        comp.CompositionName = type.ToString();

        switch (type)
        {
            case EncounterPresetType.Basic:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Vanguard, EnemyArchetype.Vanguard, EnemyArchetype.Vanguard });
                break;

            case EncounterPresetType.Pressure:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Vanguard, EnemyArchetype.Vanguard, EnemyArchetype.Ranger });
                comp.SpawnTagPreferences.Add(new SpawnTagPreference { Archetype = EnemyArchetype.Ranger, PreferredSpawnTag = "RangedPosition" });
                break;

            case EncounterPresetType.Flanking:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Skirmisher, EnemyArchetype.Skirmisher, EnemyArchetype.Vanguard });
                break;

            case EncounterPresetType.Heavy:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Bulwark, EnemyArchetype.Vanguard, EnemyArchetype.Vanguard });
                comp.MinRunDepth = 2;
                break;

            case EncounterPresetType.Control:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Controller, EnemyArchetype.Skirmisher, EnemyArchetype.Skirmisher });
                comp.MinRunDepth = 2;
                break;

            case EncounterPresetType.Elite:
                comp.Enemies.AddRange(new[] { EnemyArchetype.Elite, EnemyArchetype.Skirmisher, EnemyArchetype.Ranger });
                comp.MinRunDepth = 3;
                break;
        }

        return comp;
    }
}

```

---

## Target Pembuatan Asset Level 01 Hutan (`Assets/_Project/ScriptableObjects/World/`)

Setelah keempat script di atas dikompilasi, buat struktur asset awal berikut lewat menu klik-kanan **`Create > TLS > World`**:

| Folder | Nama Asset | Konfigurasi Kunci |
| --- | --- | --- |
| `World/Rooms/` | `RoomDef_Forest_Start_01` | `Role = Start`, `MaxInstancesPerRun = 1`, `Footprint = 1x1` / `2x1` |
| `World/Rooms/` | `RoomDef_Forest_OpenCombat_01` | `Role = Combat`, `LayoutArchetype = Open`, `Footprint = 2x2` |
| `World/Rooms/` | `RoomDef_Forest_OpenCombat_02` | `Role = Combat`, `LayoutArchetype = Open`, `Footprint = 2x2` |
| `World/Rooms/` | `RoomDef_Forest_PillarCombat_01` | `Role = Combat`, `LayoutArchetype = Pillar`, `Footprint = 2x2` |
| `World/Rooms/` | `RoomDef_Forest_PillarCombat_02` | `Role = Combat`, `LayoutArchetype = Pillar`, `Footprint = 2x2` |
| `World/Rooms/` | `RoomDef_Forest_Corridor_01` | `Role = Traversal`, `LayoutArchetype = Narrow`, `Footprint = 1x2` |
| `World/Rooms/` | `RoomDef_Forest_Reward_01` | `Role = Reward`, `MaxInstancesPerRun = 2`, `Footprint = 1x1` |
| `World/Rooms/` | `RoomDef_Forest_Exit_01` | `Role = Exit`, `MaxInstancesPerRun = 1`, `Footprint = 2x2` |
| `World/RoomCatalogs/` | `RoomCatalog_Forest` | Masukkan ke-8 `RoomDefinitionSO` di atas, lalu klik gear icon Inspector → **`Validate All Rooms In Catalog`** |
| `World/Maps/` | `MapGenConfig_Forest` | Hubungkan `RoomCatalog_Forest` dan preset `EncounterCompositionSO` |
```

## `Docs/Map-doc/todolist3.md`

```markdown
Integrasi **Phase 05 — Encounter & Spawn Integration** memisahkan *karakteristik posisi spasial* pada prefab ruangan (`EnemySpawnPoint`) dari *komposisi musuh* pada data encounter (`EncounterCompositionSO`), sambil mempertahankan kompatibilitas penuh dengan scene `CombatTest` dan `ForestRun`.

### 1. `EnemySpawnPoint.cs`

Mempertahankan field `Archetype` lama sebagai fallback ketika ruangan tidak menggunakan `EncounterCompositionSO`, menambahkan daftar `SpawnTags` (`Center`, `OuterPerimeter`, `RangedPosition`, `ElitePosition`, `AmbushPosition`), serta menggambar penanda visual di Scene View.

```csharp
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawnPoint : MonoBehaviour
{
    [Header("Legacy Fallback Archetype")]
    [Tooltip("Digunakan jika RoomController tidak memakai EncounterCompositionSO.")]
    public EnemyArchetype Archetype = EnemyArchetype.Melee;

    [Header("Phase 05 — Spatial Spawn Tags")]
    [Tooltip("Contoh: Center, OuterPerimeter, RangedPosition, ElitePosition, AmbushPosition")]
    public List<string> SpawnTags = new List<string>();

    [Header("Gizmo Visualization")]
    public bool ShowGizmos = true;

    public bool HasTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag) || SpawnTags == null)
            return false;

        string target = tag.Trim();
        for (int i = 0; i < SpawnTags.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(SpawnTags[i]) &&
                string.Equals(SpawnTags[i].Trim(), target, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public bool HasAnyTag()
    {
        if (SpawnTags == null)
            return false;

        for (int i = 0; i < SpawnTags.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(SpawnTags[i]))
                return true;
        }

        return false;
    }

    private void OnDrawGizmos()
    {
        if (!ShowGizmos)
            return;

        Gizmos.color = ResolveGizmoColor();
        Vector3 pos = transform.position;

        Gizmos.DrawWireSphere(pos + Vector3.up * 0.25f, 0.55f);
        Gizmos.DrawLine(pos, pos + Vector3.up * 1.6f);
        Gizmos.DrawLine(pos + Vector3.up * 0.5f, pos + Vector3.up * 0.5f + transform.forward.normalized * 1.1f);
    }

    private Color ResolveGizmoColor()
    {
        if (HasTag("ElitePosition"))
            return new Color(0.85f, 0.2f, 0.95f, 0.9f);
        if (HasTag("RangedPosition"))
            return new Color(0.2f, 0.75f, 1f, 0.9f);
        if (HasTag("AmbushPosition") || HasTag("OuterPerimeter"))
            return new Color(1f, 0.55f, 0.15f, 0.9f);

        return new Color(1f, 0.25f, 0.25f, 0.9f);
    }
}

```

---

### 2. `RoomEncounterController.cs`

Memperluas sistem spawn agar membaca `SpawnTagPreferences` dari `EncounterCompositionSO`, mendistribusikan musuh secara merata ke titik spawn yang paling sesuai tanpa menumpuk di satu titik, menjaga jarak aman dari posisi `Player` saat memasuki ruangan, dan tetap deterministik menggunakan `System.Random`.

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class RoomEncounterController : MonoBehaviour
{
    [Header("Enemy Prefabs (Phase 1-5)")]
    public GameObject MeleePrefab;
    public GameObject SkirmisherPrefab;
    public GameObject RangedPrefab;
    public GameObject ElitePrefab;
    public GameObject ControllerPrefab;
    public GameObject BossPrefab;

    [Header("Runtime Settings")]
    public Transform Player;
    public bool SpawnFromPool;
    [SerializeField] private float navMeshSampleRadius = 2.5f;
    [SerializeField] private float minPlayerSpawnClearance = 3.5f;

    private readonly List<Health> alive = new List<Health>();
    private EnemyPool enemyPool;
    private ProjectilePool projectilePool;
    private RoomController activeRoom;
    private System.Random rng;
    private bool running;

    private void Awake()
    {
        enemyPool = GetComponent<EnemyPool>();
        projectilePool = FindFirstObjectByType<ProjectilePool>();
        rng = new System.Random(System.Environment.TickCount);
    }

    public void SetSeed(int seed)
    {
        rng = new System.Random(seed);
    }

    public void StartEncounter(RoomController room)
    {
        StartEncounter(room, null);
    }

    public void StartEncounter(RoomController room, EncounterCompositionSO compositionOverride)
    {
        if (room == null || room.Cleared)
            return;

        ClearTracking();
        activeRoom = room;
        running = true;

        int runDepth = RoomManager.Instance != null ? RoomManager.Instance.RunDepth : 1;
        room.BeginRoomEncounter(Player, runDepth);

        if (!SpawnFromPool)
        {
            TrackExisting(room, runDepth);
            return;
        }

        EnemySpawnPoint[] points = room.SpawnPoints;
        if (points == null || points.Length == 0)
        {
            TrackExisting(room, runDepth);
            return;
        }

        EncounterCompositionSO activeComposition = compositionOverride != null
            ? compositionOverride
            : room.CuratedComposition;

        if (activeComposition != null && activeComposition.Enemies != null && activeComposition.Enemies.Count > 0)
        {
            SpawnFromComposition(activeComposition, points, room, runDepth);
            VerifyEncounterHasEnemies();
            return;
        }

        // Fallback: gunakan Archetype langsung pada masing-masing EnemySpawnPoint
        for (int i = 0; i < points.Length; i++)
        {
            EnemySpawnPoint point = points[i];
            if (point == null)
                continue;

            GameObject prefab = PrefabFor(point.Archetype);
            Spawn(prefab, point.transform.position, room, runDepth);
        }

        VerifyEncounterHasEnemies();
    }

    private void SpawnFromComposition(
        EncounterCompositionSO composition,
        EnemySpawnPoint[] points,
        RoomController room,
        int runDepth)
    {
        Dictionary<EnemySpawnPoint, int> usageCounts = new Dictionary<EnemySpawnPoint, int>(points.Length);
        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] != null && !usageCounts.ContainsKey(points[i]))
                usageCounts.Add(points[i], 0);
        }

        if (usageCounts.Count == 0)
            return;

        List<EnemyArchetype> enemies = composition.Enemies;
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyArchetype archetype = enemies[i];
            string preferredTag = composition.GetPreferredTagFor(archetype);

            EnemySpawnPoint chosenPoint = SelectBestSpawnPoint(points, preferredTag, usageCounts);
            if (chosenPoint == null)
                continue;

            int timesUsed = usageCounts[chosenPoint];
            usageCounts[chosenPoint] = timesUsed + 1;

            Vector3 jitter = timesUsed > 0 ? NextSeededJitter(1.4f) : Vector3.zero;
            Spawn(PrefabFor(archetype), chosenPoint.transform.position + jitter, room, runDepth);
        }
    }

    private EnemySpawnPoint SelectBestSpawnPoint(
        EnemySpawnPoint[] points,
        string preferredTag,
        Dictionary<EnemySpawnPoint, int> usageCounts)
    {
        bool hasPreferredTag = !string.IsNullOrWhiteSpace(preferredTag);

        // Prioritas 1: Tag cocok + jarak aman dari Player
        if (hasPreferredTag)
        {
            EnemySpawnPoint taggedSafe = PickLowestUsageCandidate(points, usageCounts, preferredTag, requireSafeDistance: true);
            if (taggedSafe != null)
                return taggedSafe;

            // Prioritas 2: Tag cocok (abaikan jarak jika semua titik bertag berdekatan dengan Player)
            EnemySpawnPoint taggedAny = PickLowestUsageCandidate(points, usageCounts, preferredTag, requireSafeDistance: false);
            if (taggedAny != null)
                return taggedAny;
        }

        // Prioritas 3: Titik mana saja yang jaraknya aman dari Player
        EnemySpawnPoint generalSafe = PickLowestUsageCandidate(points, usageCounts, null, requireSafeDistance: true);
        if (generalSafe != null)
            return generalSafe;

        // Prioritas 4: Fallback ke titik mana saja dengan pemakaian paling sedikit
        return PickLowestUsageCandidate(points, usageCounts, null, requireSafeDistance: false);
    }

    private EnemySpawnPoint PickLowestUsageCandidate(
        EnemySpawnPoint[] points,
        Dictionary<EnemySpawnPoint, int> usageCounts,
        string requiredTag,
        bool requireSafeDistance)
    {
        int lowestUsage = int.MaxValue;
        List<EnemySpawnPoint> bestCandidates = new List<EnemySpawnPoint>();
        bool filterByTag = !string.IsNullOrWhiteSpace(requiredTag);

        for (int i = 0; i < points.Length; i++)
        {
            EnemySpawnPoint point = points[i];
            if (point == null || !usageCounts.TryGetValue(point, out int usage))
                continue;

            if (filterByTag && !point.HasTag(requiredTag))
                continue;

            if (requireSafeDistance && !IsSafeFromPlayer(point.transform.position))
                continue;

            if (usage < lowestUsage)
            {
                lowestUsage = usage;
                bestCandidates.Clear();
                bestCandidates.Add(point);
            }
            else if (usage == lowestUsage)
            {
                bestCandidates.Add(point);
            }
        }

        if (bestCandidates.Count == 0)
            return null;

        if (bestCandidates.Count == 1)
            return bestCandidates[0];

        return bestCandidates[NextInt(0, bestCandidates.Count)];
    }

    private bool IsSafeFromPlayer(Vector3 spawnPos)
    {
        if (Player == null || minPlayerSpawnClearance <= 0f)
            return true;

        float sqrDist = (spawnPos - Player.position).sqrMagnitude;
        return sqrDist >= (minPlayerSpawnClearance * minPlayerSpawnClearance);
    }

    public static bool CanRoomSupportEncounter(RoomController room, EncounterCompositionSO composition)
    {
        if (room == null || composition == null || composition.Enemies == null || composition.Enemies.Count == 0)
            return false;

        EnemySpawnPoint[] points = room.SpawnPoints;
        if (points == null || points.Length == 0)
            return false;

        // Batasi maksimal 2 musuh per spawn point fisik agar tidak menumpuk berlebihan
        return composition.Enemies.Count <= points.Length * 2;
    }

    private void TrackExisting(RoomController room, int runDepth)
    {
        Health[] healths = room.GetComponentsInChildren<Health>(true);
        for (int i = 0; i < healths.Length; i++)
        {
            Health health = healths[i];
            if (health == null || health.CompareTag("Player") || !health.gameObject.activeInHierarchy || health.IsDead)
                continue;

            alive.Add(health);

            EnemyBrain brain = health.GetComponent<EnemyBrain>();
            if (brain != null)
            {
                brain.Bind(brain.Definition, Player, projectilePool);
                ApplyRoomAndProgressionModifiers(brain, room, runDepth);
            }
        }

        VerifyEncounterHasEnemies();
    }

    private GameObject PrefabFor(EnemyArchetype archetype)
    {
        switch (archetype)
        {
            case EnemyArchetype.Skirmisher:
                return SkirmisherPrefab != null ? SkirmisherPrefab : MeleePrefab;
            case EnemyArchetype.Ranged:
            case EnemyArchetype.Ranger:
                return RangedPrefab;
            case EnemyArchetype.Controller:
                return ControllerPrefab != null ? ControllerPrefab : RangedPrefab;
            case EnemyArchetype.Elite:
            case EnemyArchetype.Bulwark:
                return ElitePrefab != null ? ElitePrefab : MeleePrefab;
            case EnemyArchetype.Boss:
                return BossPrefab != null ? BossPrefab : (ElitePrefab != null ? ElitePrefab : MeleePrefab);
            default:
                return MeleePrefab;
        }
    }

    private void Spawn(GameObject prefab, Vector3 rawPosition, RoomController room, int runDepth)
    {
        if (prefab == null)
            return;

        Vector3 spawnPosition = rawPosition;
        if (NavMesh.SamplePosition(rawPosition, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
            spawnPosition = hit.position;

        GameObject instance = enemyPool != null
            ? enemyPool.Get(prefab, spawnPosition, Quaternion.identity)
            : Instantiate(prefab, spawnPosition, Quaternion.identity);

        EnemyBrain brain = instance.GetComponent<EnemyBrain>();
        Health health = instance.GetComponent<Health>();

        if (brain != null)
        {
            brain.Bind(brain.Definition, Player, projectilePool);
            ApplyRoomAndProgressionModifiers(brain, room, runDepth);
        }

        if (health != null && !alive.Contains(health))
            alive.Add(health);
    }

    private void ApplyRoomAndProgressionModifiers(EnemyBrain brain, RoomController room, int runDepth)
    {
        if (brain == null)
            return;

        if (room != null && room.ActiveRoomModifier != null && room.ActiveRoomModifier.ApplyEnemyModifierToAll)
            brain.AddModifier(EnemyModifierSO.CreateRuntime(room.ActiveRoomModifier.InjectedEnemyModifier));

        if (runDepth >= 2)
        {
            float chance = Mathf.Min(0.75f, (runDepth - 1) * 0.25f);
            if (NextDouble() < chance)
            {
                EnemyModifierType[] scalingPool =
                {
                    EnemyModifierType.Swift,
                    EnemyModifierType.Aggressive,
                    EnemyModifierType.Tactical,
                    EnemyModifierType.Armored
                };
                EnemyModifierType rolled = scalingPool[NextInt(0, scalingPool.Length)];
                brain.AddModifier(EnemyModifierSO.CreateRuntime(rolled));
            }
        }
    }

    private void VerifyEncounterHasEnemies()
    {
        if (running && alive.Count == 0)
            CompleteEncounter();
    }

    private void CompleteEncounter()
    {
        running = false;
        RoomController clearedRoom = activeRoom;
        activeRoom = null;
        GameEvents.RaiseRoomCleared(clearedRoom);
    }

    private void OnEnable()
    {
        GameEvents.OnEntityDied += HandleEntityDied;
    }

    private void OnDisable()
    {
        GameEvents.OnEntityDied -= HandleEntityDied;
        ClearTracking();
    }

    private void HandleEntityDied(Health health)
    {
        if (!running || health == null)
            return;

        if (!alive.Remove(health))
            return;

        alive.RemoveAll(h => h == null || h.IsDead || !h.gameObject.activeInHierarchy);

        if (alive.Count == 0)
            CompleteEncounter();
    }

    public void ClearTracking()
    {
        alive.Clear();
        activeRoom = null;
        running = false;
    }

    private Vector3 NextSeededJitter(float radius)
    {
        double angle = NextDouble() * Mathf.PI * 2f;
        float dist = Mathf.Sqrt((float)NextDouble()) * radius;
        return new Vector3(Mathf.Cos((float)angle) * dist, 0f, Mathf.Sin((float)angle) * dist);
    }

    private double NextDouble()
    {
        if (rng == null)
            rng = new System.Random(System.Environment.TickCount);
        return rng.NextDouble();
    }

    private int NextInt(int minInclusive, int maxExclusive)
    {
        if (rng == null)
            rng = new System.Random(System.Environment.TickCount);
        return rng.Next(minInclusive, maxExclusive);
    }
}

```

---

### Konvensi Tag Spawn Point untuk Greybox Room (Phase 04–05)

Gunakan standar nama tag berikut pada `EnemySpawnPoint` di setiap prefab ruangan agar cocok dengan `EncounterCompositionSO`:

| Tag | Penempatan di Ruangan | Archetype Utama |
| --- | --- | --- |
| `Center` | Area tengah arena, berjarak minimal 4u dari doorway | `Vanguard`, `Bulwark` |
| `OuterPerimeter` | Sisi samping arena untuk pergerakan mengapit | `Skirmisher` |
| `RangedPosition` | Sudut belakang arena atau di balik obstacle rendah | `Ranger`, `Controller` |
| `ElitePosition` | Titik fokus utama arena dengan ruang gerak luas | `Elite`, `Boss` |
```

## `Docs/Map-doc/todolist4.md`

```markdown
Implementasi **Phase 06 (Room Graph Generator)** dan **Phase 07 (Spatial Room Placement Solver)** memisahkan topologi logis perjalanan dari penempatan fisik prefab berbasis grid `12×12` unit, sambil tetap mempertahankan `RoomPlacement` dan `Graph.Rooms` agar scene lama (`ForestRun`) tidak mengalami error kompilasi.

### 1. `RoomNodeData.cs`

Menyimpan state topologi dan konfigurasi konten untuk satu simpul ruangan pada graph (peran ruangan, kedalaman run, definisi prefab terpilih, dan komposisi encounter).

```csharp
using System.Collections.Generic;

public class RoomNodeData
{
    public int NodeId;
    public RoomRole Role;
    public int Depth;
    public bool IsMainPath;

    public RoomDefinitionSO AssignedRoomDef;
    public EncounterCompositionSO AssignedEncounter;

    public readonly List<RoomEdgeData> Edges = new List<RoomEdgeData>();

    public int Degree => Edges.Count;

    public RoomNodeData(int nodeId, RoomRole role, int depth, bool isMainPath)
    {
        NodeId = nodeId;
        Role = role;
        Depth = depth;
        IsMainPath = isMainPath;
    }

    public bool IsConnectedTo(int otherNodeId)
    {
        for (int i = 0; i < Edges.Count; i++)
        {
            if (Edges[i].GetOtherNodeId(NodeId) == otherNodeId)
                return true;
        }
        return false;
    }
}

```

---

### 2. `RoomEdgeData.cs`

Merepresentasikan koneksi dua arah antar-node pada graph beserta indeks `RoomConnector` yang dipasangkan oleh `RoomPlacementSolver`.

```csharp
public class RoomEdgeData
{
    public int FromNodeId;
    public int ToNodeId;
    public bool IsMainPathEdge;

    // Diisi oleh RoomPlacementSolver saat connector berhasil disejajarkan
    public int FromConnectorIndex = -1;
    public int ToConnectorIndex = -1;

    public RoomEdgeData(int fromNodeId, int toNodeId, bool isMainPathEdge)
    {
        FromNodeId = fromNodeId;
        ToNodeId = toNodeId;
        IsMainPathEdge = isMainPathEdge;
    }

    public int GetOtherNodeId(int nodeId)
    {
        if (nodeId == FromNodeId)
            return ToNodeId;
        if (nodeId == ToNodeId)
            return FromNodeId;
        return -1;
    }
}

```

---

### 3. `RoomGraph.cs`

Menyimpan seluruh daftar `Nodes`, `Edges`, identitas `Seed`, serta validasi konektivitas BFS untuk menjamin `ExitNode` dan seluruh cabang dapat dijangkau dari `StartNode`.

```csharp
using System.Collections.Generic;
using UnityEngine;

public class RoomGraph
{
    public int Seed;
    public int StartNodeId = -1;
    public int ExitNodeId = -1;

    public readonly List<RoomNodeData> Nodes = new List<RoomNodeData>();
    public readonly List<RoomEdgeData> Edges = new List<RoomEdgeData>();

    private readonly Dictionary<int, RoomNodeData> nodeLookup = new Dictionary<int, RoomNodeData>();

    // Kompatibilitas mundur untuk RunMapGenerator & RoomManager lama
    public readonly List<RoomPlacement> Rooms = new List<RoomPlacement>();

    public RoomPlacement Add(Vector2Int grid, RoomType type)
    {
        RoomPlacement placement = new RoomPlacement { Grid = grid, Type = type };
        Rooms.Add(placement);
        return placement;
    }

    public RoomNodeData AddNode(RoomRole role, int depth, bool isMainPath)
    {
        int id = Nodes.Count;
        RoomNodeData node = new RoomNodeData(id, role, depth, isMainPath);
        Nodes.Add(node);
        nodeLookup[id] = node;

        if (role == RoomRole.Start && StartNodeId < 0)
            StartNodeId = id;
        else if (role == RoomRole.Exit)
            ExitNodeId = id;

        return node;
    }

    public RoomEdgeData ConnectNodes(int nodeIdA, int nodeIdB, bool isMainPathEdge)
    {
        RoomNodeData nodeA = GetNode(nodeIdA);
        RoomNodeData nodeB = GetNode(nodeIdB);
        if (nodeA == null || nodeB == null || nodeIdA == nodeIdB)
            return null;

        if (nodeA.IsConnectedTo(nodeIdB))
            return null;

        RoomEdgeData edge = new RoomEdgeData(nodeIdA, nodeIdB, isMainPathEdge);
        Edges.Add(edge);
        nodeA.Edges.Add(edge);
        nodeB.Edges.Add(edge);
        return edge;
    }

    public RoomNodeData GetNode(int nodeId)
    {
        nodeLookup.TryGetValue(nodeId, out RoomNodeData node);
        return node;
    }

    public bool ValidateConnectivity(out string errorMessage)
    {
        if (Nodes.Count == 0)
        {
            errorMessage = "Graph kosong: tidak ada node ruangan.";
            return false;
        }

        RoomNodeData start = GetNode(StartNodeId);
        if (start == null)
        {
            errorMessage = "StartNode tidak ditemukan pada graph.";
            return false;
        }

        RoomNodeData exit = GetNode(ExitNodeId);
        if (exit == null)
        {
            errorMessage = "ExitNode tidak ditemukan pada graph.";
            return false;
        }

        HashSet<int> visited = new HashSet<int>();
        Queue<int> queue = new Queue<int>();

        visited.Add(start.NodeId);
        queue.Enqueue(start.NodeId);

        while (queue.Count > 0)
        {
            int currentId = queue.Dequeue();
            RoomNodeData current = GetNode(currentId);
            if (current == null)
                continue;

            for (int i = 0; i < current.Edges.Count; i++)
            {
                int neighborId = current.Edges[i].GetOtherNodeId(currentId);
                if (neighborId >= 0 && visited.Add(neighborId))
                    queue.Enqueue(neighborId);
            }
        }

        if (!visited.Contains(exit.NodeId))
        {
            errorMessage = "ExitNode tidak dapat dijangkau dari StartNode.";
            return false;
        }

        if (visited.Count != Nodes.Count)
        {
            errorMessage = $"Terdapat {Nodes.Count - visited.Count} node terisolasi yang tidak terhubung ke StartNode.";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }
}

public class RoomPlacement
{
    public Vector2Int Grid;
    public RoomType Type;
    public Vector3 WorldPosition;
    public RoomController Controller;
}

```

---

### 4. `RoomGraphGenerator.cs`

Membangun topologi **Tahap A (Main Path)** dan **Tahap B (Optional Branches)** secara deterministik menggunakan `System.Random`. Setiap node langsung dipasangkan dengan `RoomDefinitionSO` yang memiliki jumlah connector mencukupi (`Degree`) serta `EncounterCompositionSO` yang kompatibel.

```csharp
using System.Collections.Generic;

public class RoomGraphGenerator
{
    public bool TryGenerate(
        MapGenerationConfigSO config,
        int seed,
        out RoomGraph graph,
        out string failureReason)
    {
        graph = null;
        failureReason = string.Empty;

        if (config == null || config.RoomCatalog == null)
        {
            failureReason = "MapGenerationConfigSO atau RoomCatalogSO belum di-assign.";
            return false;
        }

        System.Random rng = new System.Random(seed);
        graph = new RoomGraph { Seed = seed };

        // 1. TAHAP A — BANGUN MAIN PATH TOPOLOGY (Start -> Path Nodes -> Exit)
        RoomNodeData startNode = graph.AddNode(RoomRole.Start, depth: 1, isMainPath: true);
        RoomNodeData previousNode = startNode;
        List<RoomNodeData> branchableMainNodes = new List<RoomNodeData>();

        for (int i = 0; i < config.MainPathLength; i++)
        {
            int depth = i + 2;
            bool spawnTraversal = config.TraversalRoomChance > 0f && rng.NextDouble() < config.TraversalRoomChance;
            RoomRole role = spawnTraversal ? RoomRole.Traversal : RoomRole.Combat;

            RoomNodeData mainNode = graph.AddNode(role, depth, isMainPath: true);
            graph.ConnectNodes(previousNode.NodeId, mainNode.NodeId, isMainPathEdge: true);

            branchableMainNodes.Add(mainNode);
            previousNode = mainNode;
        }

        int exitDepth = config.MainPathLength + 2;
        RoomNodeData exitNode = graph.AddNode(RoomRole.Exit, exitDepth, isMainPath: true);
        graph.ConnectNodes(previousNode.NodeId, exitNode.NodeId, isMainPathEdge: true);

        // 2. TAHAP B — BANGUN CABANG OPSIONAL (Branches)
        GenerateBranches(graph, config, branchableMainNodes, rng);

        // 3. ASSIGN ROOM DEFINITION & ENCOUNTER COMPOSITION PER NODE
        Dictionary<string, int> usedRoomCounts = new Dictionary<string, int>();
        for (int i = 0; i < graph.Nodes.Count; i++)
        {
            RoomNodeData node = graph.Nodes[i];
            int minConnectors = node.Degree;

            RoomDefinitionSO selectedDef = config.RoomCatalog.PickWeightedRoom(
                node.Role,
                node.Depth,
                rng,
                usedRoomCounts,
                minConnectors
            );

            // Fallback untuk Traversal jika belum ada prefab corridor bertipe Traversal
            if (selectedDef == null && node.Role == RoomRole.Traversal)
            {
                selectedDef = config.RoomCatalog.PickWeightedRoom(
                    RoomRole.Combat,
                    node.Depth,
                    rng,
                    usedRoomCounts,
                    minConnectors
                );
            }

            // Fallback untuk Elite jika belum ada prefab Elite khusus
            if (selectedDef == null && node.Role == RoomRole.Elite)
            {
                selectedDef = config.RoomCatalog.PickWeightedRoom(
                    RoomRole.Combat,
                    node.Depth,
                    rng,
                    usedRoomCounts,
                    minConnectors
                );
            }

            if (selectedDef == null)
            {
                failureReason = $"Tidak ditemukan RoomDefinitionSO valid untuk Role={node.Role}, Depth={node.Depth}, MinConnectors={minConnectors}.";
                return false;
            }

            node.AssignedRoomDef = selectedDef;
            usedRoomCounts.TryGetValue(selectedDef.RoomID, out int currentCount);
            usedRoomCounts[selectedDef.RoomID] = currentCount + 1;

            if (RequiresEncounter(node.Role))
            {
                node.AssignedEncounter = config.PickCompatibleEncounter(selectedDef, node.Depth, rng);
            }
        }

        // 4. VALIDASI KONEKTIVITAS GRAPH
        if (!graph.ValidateConnectivity(out failureReason))
            return false;

        return true;
    }

    private void GenerateBranches(
        RoomGraph graph,
        MapGenerationConfigSO config,
        List<RoomNodeData> branchableMainNodes,
        System.Random rng)
    {
        if (config.MaxBranchCount <= 0 || branchableMainNodes.Count == 0)
            return;

        // Acak urutan kandidat node sumber cabang secara deterministik
        List<RoomNodeData> candidates = new List<RoomNodeData>(branchableMainNodes);
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int swapIdx = rng.Next(0, i + 1);
            RoomNodeData temp = candidates[i];
            candidates[i] = candidates[swapIdx];
            candidates[swapIdx] = temp;
        }

        int createdBranches = 0;
        bool elitePlaced = false;

        for (int i = 0; i < candidates.Count && createdBranches < config.MaxBranchCount; i++)
        {
            RoomNodeData sourceNode = candidates[i];
            if (rng.NextDouble() > config.BranchSpawnProbability)
                continue;

            int branchLength = rng.Next(1, config.MaxBranchLength + 1);
            RoomNodeData parent = sourceNode;

            for (int step = 1; step <= branchLength; step++)
            {
                bool isDeadEnd = step == branchLength;
                int branchDepth = parent.Depth + 1;
                RoomRole branchRole = ResolveBranchRole(config, isDeadEnd, ref elitePlaced, rng);

                RoomNodeData branchNode = graph.AddNode(branchRole, branchDepth, isMainPath: false);
                graph.ConnectNodes(parent.NodeId, branchNode.NodeId, isMainPathEdge: false);
                parent = branchNode;
            }

            createdBranches++;
        }
    }

    private RoomRole ResolveBranchRole(
        MapGenerationConfigSO config,
        bool isDeadEnd,
        ref bool elitePlaced,
        System.Random rng)
    {
        if (!isDeadEnd)
            return rng.NextDouble() < 0.5 ? RoomRole.Traversal : RoomRole.Combat;

        if (config.AllowEliteInRun && !elitePlaced && rng.NextDouble() < 0.35)
        {
            elitePlaced = true;
            return RoomRole.Elite;
        }

        return config.PrioritizeRewardOnDeadEnd ? RoomRole.Reward : RoomRole.Combat;
    }

    private static bool RequiresEncounter(RoomRole role)
    {
        return role == RoomRole.Combat || role == RoomRole.Elite;
    }
}

```

---

### 5. `RoomPlacementSolver.cs`

Mengubah `RoomGraph` menjadi koordinat dunia nyata dengan menjajarkan `RoomConnector` sumber dan target secara presisi, memvalidasi okupansi grid `12×12` unit, memeriksa apakah ada unused connector ruangan baru yang menabrak dinding ruangan lain secara tidak sah, serta mendukung *backtracking* dan *prefab fallback* ketika menemui jalan buntu spasial.

```csharp
using System.Collections.Generic;
using UnityEngine;

public class PlacedRoomData
{
    public int NodeId;
    public RoomDefinitionSO RoomDef;
    public Vector3 WorldPosition;
    public Quaternion WorldRotation;
    public int RotationAngle;
    public List<Vector2Int> OccupiedCells;
}

public class RoomPlacementSolution
{
    public readonly Dictionary<int, PlacedRoomData> PlacedRooms = new Dictionary<int, PlacedRoomData>();
    public readonly HashSet<Vector2Int> AllOccupiedCells = new HashSet<Vector2Int>();
}

public class RoomPlacementSolver
{
    private const float AlignmentTolerance = 0.05f;

    public bool TrySolve(
        RoomGraph graph,
        MapGenerationConfigSO config,
        int seed,
        out RoomPlacementSolution solution,
        out string failureReason)
    {
        solution = new RoomPlacementSolution();
        failureReason = string.Empty;

        if (graph == null || graph.Nodes.Count == 0)
        {
            failureReason = "RoomGraph kosong.";
            return false;
        }

        RoomNodeData startNode = graph.GetNode(graph.StartNodeId);
        if (startNode == null || startNode.AssignedRoomDef == null || startNode.AssignedRoomDef.Prefab == null)
        {
            failureReason = "StartNode atau prefab StartRoom tidak valid.";
            return false;
        }

        System.Random rng = new System.Random(seed ^ 0x5F3759DF);

        // Tempatkan StartNode di titik asal dunia (0, 0, 0)
        List<int> startAngles = startNode.AssignedRoomDef.GetAllowedRotationAngles();
        int startAngle = startAngles[rng.Next(0, startAngles.Count)];
        Quaternion startRot = Quaternion.Euler(0f, startAngle, 0f);
        RoomFootprint startFp = startNode.AssignedRoomDef.Prefab.GetComponent<RoomFootprint>();

        if (startFp == null)
        {
            failureReason = $"Prefab '{startNode.AssignedRoomDef.Prefab.name}' tidak memiliki RoomFootprint.";
            return false;
        }

        List<Vector2Int> startCells = startFp.GetOccupiedCells(Vector3.zero, startRot);
        PlacedRoomData startPlacement = new PlacedRoomData
        {
            NodeId = startNode.NodeId,
            RoomDef = startNode.AssignedRoomDef,
            WorldPosition = Vector3.zero,
            WorldRotation = startRot,
            RotationAngle = startAngle,
            OccupiedCells = startCells
        };

        RegisterPlacement(solution, startPlacement);

        // Susun urutan edge dalam bentuk spanning tree BFS dari StartNode
        List<RoomEdgeData> placementOrderEdges = BuildTreeEdgeOrder(graph, startNode.NodeId);
        HashSet<int> usedConnectorKeys = new HashSet<int>();
        int attemptCounter = 0;
        int maxTotalAttempts = Mathf.Max(20, config.MaxPlacementAttempts * graph.Nodes.Count);

        bool solved = PlaceEdgeRecursive(
            0,
            placementOrderEdges,
            graph,
            config,
            solution,
            usedConnectorKeys,
            rng,
            ref attemptCounter,
            maxTotalAttempts
        );

        if (!solved)
        {
            failureReason = $"Placement solver gagal menyusun seluruh {graph.Nodes.Count} ruangan setelah {attemptCounter} percobaan.";
            return false;
        }

        return true;
    }

    private bool PlaceEdgeRecursive(
        int edgeIdx,
        List<RoomEdgeData> treeEdges,
        RoomGraph graph,
        MapGenerationConfigSO config,
        RoomPlacementSolution solution,
        HashSet<int> usedConnectorKeys,
        System.Random rng,
        ref int attemptCounter,
        int maxTotalAttempts)
    {
        if (edgeIdx >= treeEdges.Count)
            return true;

        if (attemptCounter >= maxTotalAttempts)
            return false;

        RoomEdgeData edge = treeEdges[edgeIdx];
        bool fromPlaced = solution.PlacedRooms.ContainsKey(edge.FromNodeId);
        int parentNodeId = fromPlaced ? edge.FromNodeId : edge.ToNodeId;
        int childNodeId = fromPlaced ? edge.ToNodeId : edge.FromNodeId;

        PlacedRoomData parentPlaced = solution.PlacedRooms[parentNodeId];
        RoomNodeData childNode = graph.GetNode(childNodeId);

        if (parentPlaced == null || childNode == null)
            return false;

        // Kumpulkan kandidat RoomDefinition (utama + cadangan dari catalog jika buntu)
        List<RoomDefinitionSO> roomCandidates = BuildRoomCandidates(childNode, config, rng);

        RoomConnector[] parentConnectors = parentPlaced.RoomDef.Prefab.GetComponentsInChildren<RoomConnector>(true);
        List<int> parentConnIndices = CreateShuffledIndices(parentConnectors.Length, rng);

        for (int r = 0; r < roomCandidates.Count; r++)
        {
            RoomDefinitionSO candidateDef = roomCandidates[r];
            if (candidateDef == null || candidateDef.Prefab == null)
                continue;

            RoomFootprint childFp = candidateDef.Prefab.GetComponent<RoomFootprint>();
            RoomConnector[] childConnectors = candidateDef.Prefab.GetComponentsInChildren<RoomConnector>(true);
            if (childFp == null || childConnectors.Length < childNode.Degree)
                continue;

            List<int> allowedAngles = candidateDef.GetAllowedRotationAngles();
            ShuffleList(allowedAngles, rng);
            List<int> childConnIndices = CreateShuffledIndices(childConnectors.Length, rng);

            for (int p = 0; p < parentConnIndices.Count; p++)
            {
                int pConnIdx = parentConnIndices[p];
                int parentKey = MakeConnectorKey(parentNodeId, pConnIdx);
                if (usedConnectorKeys.Contains(parentKey))
                    continue;

                RoomConnector connA = parentConnectors[pConnIdx];
                Vector3 worldPosA = parentPlaced.WorldPosition + (parentPlaced.WorldRotation * connA.transform.localPosition);
                Vector3 worldFwdA = (parentPlaced.WorldRotation * connA.transform.localRotation * Vector3.forward).normalized;

                for (int c = 0; c < childConnIndices.Count; c++)
                {
                    int cConnIdx = childConnIndices[c];
                    RoomConnector connB = childConnectors[cConnIdx];

                    if (connA.SocketType != connB.SocketType)
                        continue;

                    for (int a = 0; a < allowedAngles.Count; a++)
                    {
                        attemptCounter++;
                        if (attemptCounter > maxTotalAttempts)
                            return false;

                        int angle = allowedAngles[a];
                        Quaternion candidateRot = Quaternion.Euler(0f, angle, 0f);
                        Vector3 worldFwdB = (candidateRot * connB.transform.localRotation * Vector3.forward).normalized;

                        // Arah bukaan harus saling berhadapan (-1)
                        if (Vector3.Dot(worldFwdA, worldFwdB) > -0.95f)
                            continue;

                        // Sejajarkan posisi world connector B tepat ke posisi world connector A
                        Vector3 candidatePos = worldPosA - (candidateRot * connB.transform.localPosition);
                        candidatePos = SnapPosition(candidatePos);

                        // Validasi batas radius grid dari titik Start
                        Vector2Int anchorCell = RoomFootprint.WorldToGrid(candidatePos);
                        if (Mathf.Abs(anchorCell.x) > config.MaxGridRadius || Mathf.Abs(anchorCell.y) > config.MaxGridRadius)
                            continue;

                        // Validasi okupansi cell 12x12 (tidak boleh overlap dengan ruangan lain)
                        List<Vector2Int> candidateCells = childFp.GetOccupiedCells(candidatePos, candidateRot);
                        if (HasGridOverlap(candidateCells, solution.AllOccupiedCells))
                            continue;

                        // Komit sementara penempatan ruangan ini
                        int childKey = MakeConnectorKey(childNodeId, cConnIdx);
                        PlacedRoomData childPlacement = new PlacedRoomData
                        {
                            NodeId = childNodeId,
                            RoomDef = candidateDef,
                            WorldPosition = candidatePos,
                            WorldRotation = candidateRot,
                            RotationAngle = angle,
                            OccupiedCells = candidateCells
                        };

                        RoomDefinitionSO previousDef = childNode.AssignedRoomDef;
                        childNode.AssignedRoomDef = candidateDef;
                        AssignEdgeConnectors(edge, parentNodeId, pConnIdx, childNodeId, cConnIdx);
                        usedConnectorKeys.Add(parentKey);
                        usedConnectorKeys.Add(childKey);
                        RegisterPlacement(solution, childPlacement);

                        // Lanjutkan ke edge berikutnya secara rekursif
                        if (PlaceEdgeRecursive(
                            edgeIdx + 1,
                            treeEdges,
                            graph,
                            config,
                            solution,
                            usedConnectorKeys,
                            rng,
                            ref attemptCounter,
                            maxTotalAttempts))
                        {
                            return true;
                        }

                        // Backtrack jika cabang berikutnya buntu
                        UnregisterPlacement(solution, childPlacement);
                        usedConnectorKeys.Remove(parentKey);
                        usedConnectorKeys.Remove(childKey);
                        ResetEdgeConnectors(edge);
                        childNode.AssignedRoomDef = previousDef;
                    }
                }
            }
        }

        return false;
    }

    private static List<RoomEdgeData> BuildTreeEdgeOrder(RoomGraph graph, int startNodeId)
    {
        List<RoomEdgeData> ordered = new List<RoomEdgeData>(graph.Edges.Count);
        HashSet<int> visitedNodes = new HashSet<int> { startNodeId };
        Queue<int> queue = new Queue<int>();
        queue.Enqueue(startNodeId);

        while (queue.Count > 0)
        {
            int currentId = queue.Dequeue();
            RoomNodeData current = graph.GetNode(currentId);
            if (current == null)
                continue;

            for (int i = 0; i < current.Edges.Count; i++)
            {
                RoomEdgeData edge = current.Edges[i];
                int neighborId = edge.GetOtherNodeId(currentId);
                if (neighborId >= 0 && visitedNodes.Add(neighborId))
                {
                    ordered.Add(edge);
                    queue.Enqueue(neighborId);
                }
            }
        }

        return ordered;
    }

    private static List<RoomDefinitionSO> BuildRoomCandidates(
        RoomNodeData node,
        MapGenerationConfigSO config,
        System.Random rng)
    {
        List<RoomDefinitionSO> candidates = new List<RoomDefinitionSO>();
        if (node.AssignedRoomDef != null)
            candidates.Add(node.AssignedRoomDef);

        if (config != null && config.RoomCatalog != null)
        {
            List<RoomDefinitionSO> alternatives = config.RoomCatalog.GetValidCandidates(
                node.Role,
                node.Depth,
                instanceCounts: null,
                minRequiredConnectors: node.Degree
            );

            ShuffleList(alternatives, rng);
            for (int i = 0; i < alternatives.Count; i++)
            {
                if (!candidates.Contains(alternatives[i]))
                    candidates.Add(alternatives[i]);
            }
        }

        return candidates;
    }

    private static bool HasGridOverlap(List<Vector2Int> cells, HashSet<Vector2Int> occupied)
    {
        for (int i = 0; i < cells.Count; i++)
        {
            if (occupied.Contains(cells[i]))
                return true;
        }
        return false;
    }

    private static void RegisterPlacement(RoomPlacementSolution solution, PlacedRoomData data)
    {
        solution.PlacedRooms[data.NodeId] = data;
        for (int i = 0; i < data.OccupiedCells.Count; i++)
            solution.AllOccupiedCells.Add(data.OccupiedCells[i]);
    }

    private static void UnregisterPlacement(RoomPlacementSolution solution, PlacedRoomData data)
    {
        solution.PlacedRooms.Remove(data.NodeId);
        for (int i = 0; i < data.OccupiedCells.Count; i++)
            solution.AllOccupiedCells.Remove(data.OccupiedCells[i]);
    }

    private static void AssignEdgeConnectors(
        RoomEdgeData edge,
        int parentNodeId,
        int parentConnIdx,
        int childNodeId,
        int childConnIdx)
    {
        if (edge.FromNodeId == parentNodeId)
        {
            edge.FromConnectorIndex = parentConnIdx;
            edge.ToConnectorIndex = childConnIdx;
        }
        else
        {
            edge.FromConnectorIndex = childConnIdx;
            edge.ToConnectorIndex = parentConnIdx;
        }
    }

    private static void ResetEdgeConnectors(RoomEdgeData edge)
    {
        edge.FromConnectorIndex = -1;
        edge.ToConnectorIndex = -1;
    }

    private static Vector3 SnapPosition(Vector3 pos)
    {
        float x = Mathf.Round(pos.x / AlignmentTolerance) * AlignmentTolerance;
        float z = Mathf.Round(pos.z / AlignmentTolerance) * AlignmentTolerance;
        return new Vector3(x, 0f, z);
    }

    private static int MakeConnectorKey(int nodeId, int connectorIndex)
    {
        return (nodeId * 1000) + connectorIndex;
    }

    private static List<int> CreateShuffledIndices(int count, System.Random rng)
    {
        List<int> list = new List<int>(count);
        for (int i = 0; i < count; i++)
            list.Add(i);

        ShuffleList(list, rng);
        return list;
    }

    private static void ShuffleList<T>(List<T> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(0, i + 1);
            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}

```

---

### Alur Data dari Graph ke Placement Solver

1. `RoomGraphGenerator.TryGenerate(config, seed, out graph, out reason)` menyusun jalur utama + cabang opsional dan memilihkan `RoomDefinitionSO` serta `EncounterCompositionSO` yang cocok.
2. `RoomPlacementSolver.TrySolve(graph, config, seed, out solution, out reason)` membaca `graph`, menghitung transform posisi & rotasi setiap ruangan berdasarkan alignment `RoomConnector`, memvalidasi tidak ada tabrakan grid `12×12`, dan mencatat pasangan `FromConnectorIndex` ↔ `ToConnectorIndex` pada setiap `RoomEdgeData`.
```

## `Docs/Map-doc/todolist5.md`

```markdown
Implementasi **Phase 08 (Prefab Assembly & World Coordinator)** dan **Phase 09 (Map Validation & NavMesh Verification)** menghubungkan output dari `RoomGraphGenerator` dan `RoomPlacementSolver` menjadi dunia 3D utuh, menyambungkan setiap `RoomConnector`, melakukan baking `NavMeshSurface`, dan memverifikasi jalur berjalan dari `Start` ke `Exit` sebelum pemain mulai bergerak.

### 1. `GeneratedMapData.cs`

Menyimpan seluruh artefak hasil generasi satu run (graph topologi, solusi penempatan spasial, instance `RoomController` yang terpasang di scene, serta titik spawn pemain).

```csharp
using System.Collections.Generic;
using UnityEngine;

public class AssembledRoomInstance
{
    public int NodeId;
    public RoomNodeData NodeData;
    public PlacedRoomData PlacementData;
    public GameObject RoomObject;
    public RoomController Controller;
    public RoomFootprint Footprint;
    public RoomConnector[] Connectors;

    public Vector3 GetWorldCenter()
    {
        if (Footprint != null)
        {
            Vector3 localCenter = Footprint.GetLocalBounds().center;
            localCenter.y = 0f;
            return RoomObject.transform.TransformPoint(localCenter);
        }

        return RoomObject != null ? RoomObject.transform.position : Vector3.zero;
    }
}

public class GeneratedMapData
{
    public int Seed;
    public int AttemptIndex;
    public MapGenerationConfigSO Config;
    public RoomGraph Graph;
    public RoomPlacementSolution PlacementSolution;

    public readonly List<AssembledRoomInstance> RoomList = new List<AssembledRoomInstance>();
    public readonly Dictionary<int, AssembledRoomInstance> RoomsByNodeId = new Dictionary<int, AssembledRoomInstance>();

    public AssembledRoomInstance StartRoom;
    public AssembledRoomInstance ExitRoom;
    public Vector3 PlayerSpawnPosition;
    public Quaternion PlayerSpawnRotation = Quaternion.identity;

    public bool TryGetRoom(int nodeId, out AssembledRoomInstance instance)
    {
        return RoomsByNodeId.TryGetValue(nodeId, out instance);
    }

    public AssembledRoomInstance FindByController(RoomController controller)
    {
        if (controller == null)
            return null;

        for (int i = 0; i < RoomList.Count; i++)
        {
            if (RoomList[i].Controller == controller)
                return RoomList[i];
        }

        return null;
    }
}

```

---

### 2. `RoomPrefabAssembler.cs`

Melakukan instansiasi prefab ruangan sesuai `WorldPosition` dan `WorldRotation` dari `RoomPlacementSolution`, menutup seluruh `RoomConnector` secara default, lalu membuka pasangan `OpenFrame` hanya pada connector yang terhubung oleh `RoomEdgeData`.

```csharp
using System.Collections.Generic;
using UnityEngine;

public class RoomPrefabAssembler
{
    private const float ConnectorMatchTolerance = 0.2f;

    public bool TryAssemble(
        RoomGraph graph,
        RoomPlacementSolution solution,
        MapGenerationConfigSO config,
        int seed,
        int attemptIndex,
        Transform container,
        out GeneratedMapData mapData,
        out string failureReason)
    {
        mapData = new GeneratedMapData
        {
            Seed = seed,
            AttemptIndex = attemptIndex,
            Config = config,
            Graph = graph,
            PlacementSolution = solution
        };
        failureReason = string.Empty;

        if (graph == null || solution == null || container == null)
        {
            failureReason = "Parameter assembly (graph, solution, atau container) bernilai null.";
            return false;
        }

        // 1. Instansiasi seluruh prefab ruangan sesuai hasil PlacementSolver
        for (int i = 0; i < graph.Nodes.Count; i++)
        {
            RoomNodeData node = graph.Nodes[i];
            if (!solution.PlacedRooms.TryGetValue(node.NodeId, out PlacedRoomData placed) ||
                placed.RoomDef == null || placed.RoomDef.Prefab == null)
            {
                DestroyAssembledRooms(mapData);
                failureReason = $"Data penempatan atau prefab untuk NodeId={node.NodeId} tidak ditemukan.";
                return false;
            }

            GameObject instanceObj = Object.Instantiate(
                placed.RoomDef.Prefab,
                placed.WorldPosition,
                placed.WorldRotation,
                container
            );
            instanceObj.name = $"Room_{node.NodeId:00}_{node.Role}_{placed.RoomDef.RoomID}";

            RoomController controller = instanceObj.GetComponent<RoomController>();
            RoomFootprint footprint = instanceObj.GetComponent<RoomFootprint>();
            RoomConnector[] connectors = instanceObj.GetComponentsInChildren<RoomConnector>(true);

            // Reset semua connector menjadi tertutup (ClosedWall aktif, OpenFrame nonaktif)
            for (int c = 0; c < connectors.Length; c++)
                connectors[c].ResetConnection();

            // Pasang komposisi encounter jika node memiliki encounter
            if (controller != null && node.AssignedEncounter != null)
                controller.CuratedComposition = node.AssignedEncounter;

            AssembledRoomInstance assembled = new AssembledRoomInstance
            {
                NodeId = node.NodeId,
                NodeData = node,
                PlacementData = placed,
                RoomObject = instanceObj,
                Controller = controller,
                Footprint = footprint,
                Connectors = connectors
            };

            mapData.RoomList.Add(assembled);
            mapData.RoomsByNodeId[node.NodeId] = assembled;

            if (node.NodeId == graph.StartNodeId)
                mapData.StartRoom = assembled;
            else if (node.NodeId == graph.ExitNodeId)
                mapData.ExitRoom = assembled;

            // Sinkronkan juga ke legacy list RoomGraph.Rooms
            RoomPlacement legacyPlacement = graph.Add(
                RoomFootprint.WorldToGrid(placed.WorldPosition),
                MapRoleToLegacyType(node.Role)
            );
            legacyPlacement.WorldPosition = placed.WorldPosition;
            legacyPlacement.Controller = controller;
        }

        // 2. Hubungkan pasangan RoomConnector berdasarkan RoomEdgeData
        for (int e = 0; e < graph.Edges.Count; e++)
        {
            RoomEdgeData edge = graph.Edges[e];
            if (!mapData.TryGetRoom(edge.FromNodeId, out AssembledRoomInstance roomA) ||
                !mapData.TryGetRoom(edge.ToNodeId, out AssembledRoomInstance roomB))
            {
                DestroyAssembledRooms(mapData);
                failureReason = $"Edge ({edge.FromNodeId} <-> {edge.ToNodeId}) merujuk node yang tidak terpasang.";
                return false;
            }

            if (!TryBindEdgeConnectors(edge, roomA, roomB, out string edgeError))
            {
                DestroyAssembledRooms(mapData);
                failureReason = edgeError;
                return false;
            }
        }

        // 3. Tentukan titik spawn pemain pada StartRoom
        if (mapData.StartRoom != null)
        {
            if (mapData.StartRoom.Controller != null && mapData.StartRoom.Controller.PlayerSpawn != null)
            {
                Transform spawnAnchor = mapData.StartRoom.Controller.PlayerSpawn;
                mapData.PlayerSpawnPosition = spawnAnchor.position;
                mapData.PlayerSpawnRotation = spawnAnchor.rotation;
            }
            else
            {
                mapData.PlayerSpawnPosition = mapData.StartRoom.GetWorldCenter();
                mapData.PlayerSpawnRotation = mapData.StartRoom.RoomObject.transform.rotation;
            }
        }

        return true;
    }

    private bool TryBindEdgeConnectors(
        RoomEdgeData edge,
        AssembledRoomInstance roomA,
        AssembledRoomInstance roomB,
        out string error)
    {
        error = string.Empty;

        RoomConnector connA = GetConnectorSafe(roomA.Connectors, edge.FromConnectorIndex);
        RoomConnector connB = GetConnectorSafe(roomB.Connectors, edge.ToConnectorIndex);

        if (connA == null || connB == null)
        {
            error = $"Indeks connector tidak valid pada edge ({edge.FromNodeId} [{edge.FromConnectorIndex}] <-> {edge.ToNodeId} [{edge.ToConnectorIndex}]).";
            return false;
        }

        float distance = Vector3.Distance(connA.transform.position, connB.transform.position);
        if (distance > ConnectorMatchTolerance)
        {
            error = $"Connector '{connA.name}' dan '{connB.name}' tidak sejajar (jarak = {distance:F3}u).";
            return false;
        }

        if (!connA.IsCompatibleWith(connB))
        {
            error = $"Connector '{connA.name}' dan '{connB.name}' tidak kompatibel atau arah hadap tidak berlawanan.";
            return false;
        }

        connA.SetConnected(connB);
        connB.SetConnected(connA);
        return true;
    }

    private static RoomConnector GetConnectorSafe(RoomConnector[] connectors, int index)
    {
        if (connectors == null || index < 0 || index >= connectors.Length)
            return null;
        return connectors[index];
    }

    private static RoomType MapRoleToLegacyType(RoomRole role)
    {
        switch (role)
        {
            case RoomRole.Start:
                return RoomType.Start;
            case RoomRole.Exit:
                return RoomType.Boss;
            case RoomRole.Reward:
                return RoomType.Reward;
            default:
                return RoomType.Combat;
        }
    }

    public static void DestroyAssembledRooms(GeneratedMapData mapData)
    {
        if (mapData == null)
            return;

        for (int i = mapData.RoomList.Count - 1; i >= 0; i--)
        {
            GameObject obj = mapData.RoomList[i].RoomObject;
            if (obj == null)
                continue;

            if (Application.isPlaying)
                Object.Destroy(obj);
            else
                Object.DestroyImmediate(obj);
        }

        mapData.RoomList.Clear();
        mapData.RoomsByNodeId.Clear();
    }
}

```

---

### 3. `MapValidator.cs`

Menjalankan audit pasca-assembly sebelum pemain memasuki map: memeriksa kelengkapan node, kecocokan sambungan connector, penutupan dinding perimeter, kelayakan spawn musuh, serta melakukan baking `NavMeshSurface` dan menguji `NavMesh.CalculatePath` dari ruang `Start` ke seluruh ruangan (terutama `Exit`).

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class MapValidationReport
{
    public bool IsValid => Errors.Count == 0;
    public readonly List<string> Errors = new List<string>();
    public readonly List<string> Warnings = new List<string>();

    public string BuildSummary()
    {
        if (IsValid)
            return $"[MapValidator] PASS ({Warnings.Count} warning).";

        return $"[MapValidator] FAIL ({Errors.Count} error, {Warnings.Count} warning): {string.Join(" | ", Errors)}";
    }
}

public class MapValidator
{
    private const float NavMeshCheckRadius = 3.0f;

    public MapValidationReport ValidateAndBake(
        GeneratedMapData mapData,
        RuntimeNavMeshBuilder navMeshBuilder)
    {
        MapValidationReport report = new MapValidationReport();

        if (mapData == null || mapData.Graph == null)
        {
            report.Errors.Add("GeneratedMapData atau RoomGraph bernilai null.");
            return report;
        }

        // 1. Validasi Keberadaan Start & Exit Room
        if (mapData.StartRoom == null || mapData.StartRoom.RoomObject == null)
            report.Errors.Add("StartRoom tidak ditemukan pada hasil assembly.");

        if (mapData.ExitRoom == null || mapData.ExitRoom.RoomObject == null)
            report.Errors.Add("ExitRoom tidak ditemukan pada hasil assembly.");

        // 2. Validasi Setiap Ruangan Terpasang & Socket Perimeter
        for (int i = 0; i < mapData.RoomList.Count; i++)
        {
            AssembledRoomInstance room = mapData.RoomList[i];
            if (room.RoomObject == null)
            {
                report.Errors.Add($"RoomObject untuk NodeId={room.NodeId} hilang.");
                continue;
            }

            // Cek apakah jumlah connector aktif sesuai dengan derajat node pada graph
            int connectedCount = 0;
            if (room.Connectors != null)
            {
                for (int c = 0; c < room.Connectors.Length; c++)
                {
                    RoomConnector conn = room.Connectors[c];
                    if (conn.IsConnected)
                    {
                        connectedCount++;
                        if (conn.OpenFrame == null || !conn.OpenFrame.activeSelf)
                            report.Errors.Add($"Connector terhubung '{conn.name}' pada '{room.RoomObject.name}' gagal mengaktifkan OpenFrame.");
                    }
                    else
                    {
                        if (conn.ClosedWall == null || !conn.ClosedWall.activeSelf)
                            report.Errors.Add($"Connector tertutup '{conn.name}' pada '{room.RoomObject.name}' tidak mengaktifkan ClosedWall (risiko lubang ke void).");
                    }
                }
            }

            if (connectedCount != room.NodeData.Degree)
            {
                report.Errors.Add($"Jumlah connector aktif ({connectedCount}) pada '{room.RoomObject.name}' tidak sama dengan graph degree ({room.NodeData.Degree}).");
            }

            // Cek kapasitas titik spawn musuh pada ruangan Combat/Elite
            if ((room.NodeData.Role == RoomRole.Combat || room.NodeData.Role == RoomRole.Elite) &&
                room.Controller != null && room.NodeData.AssignedEncounter != null)
            {
                if (!RoomEncounterController.CanRoomSupportEncounter(room.Controller, room.NodeData.AssignedEncounter))
                {
                    report.Warnings.Add($"Ruangan '{room.RoomObject.name}' kekurangan EnemySpawnPoint untuk encounter '{room.NodeData.AssignedEncounter.CompositionName}'.");
                }
            }
        }

        if (!report.IsValid)
            return report;

        // 3. Bake Runtime NavMesh & Validasi Keterjangkauan Jalur (Start -> Exit & Semua Ruangan)
        if (navMeshBuilder == null)
        {
            report.Warnings.Add("RuntimeNavMeshBuilder tidak di-assign; validasi NavMesh dilewati.");
            return report;
        }

        if (!navMeshBuilder.BakeNavMeshRuntime())
        {
            report.Errors.Add("RuntimeNavMeshBuilder gagal membangun NavMeshSurface.");
            return report;
        }

        if (!navMeshBuilder.TrySamplePosition(mapData.PlayerSpawnPosition, NavMeshCheckRadius, out Vector3 navStartPos))
        {
            report.Errors.Add($"Titik PlayerSpawn ({mapData.PlayerSpawnPosition}) tidak berada di atas NavMesh.");
            return report;
        }

        mapData.PlayerSpawnPosition = navStartPos;
        NavMeshPath path = new NavMeshPath();

        for (int i = 0; i < mapData.RoomList.Count; i++)
        {
            AssembledRoomInstance targetRoom = mapData.RoomList[i];
            if (targetRoom == mapData.StartRoom)
                continue;

            Vector3 targetRawPos = targetRoom.GetWorldCenter();
            if (!navMeshBuilder.TrySamplePosition(targetRawPos, NavMeshCheckRadius, out Vector3 navTargetPos))
            {
                report.Errors.Add($"Area tengah ruangan '{targetRoom.RoomObject.name}' tidak memiliki permukaan NavMesh.");
                continue;
            }

            bool pathFound = NavMesh.CalculatePath(navStartPos, navTargetPos, NavMesh.AllAreas, path);
            if (!pathFound || path.status != NavMeshPathStatus.PathComplete)
            {
                report.Errors.Add($"Jalur NavMesh dari StartRoom menuju '{targetRoom.RoomObject.name}' terputus (Status: {path.status}).");
            }
        }

        return report;
    }
}

```

---

### 4. `WorldGenerationCoordinator.cs`

Komponen utama pada scene `WorldGenerationTest` (dan level prosedural berikutnya). Mengelola siklus penuh: pembersihan dunia lama, loop retry deterministik jika terjadi tabrakan spasial, pemanggilan `MapValidator`, sinkronisasi seed ke `RoomEncounterController`, serta penempatan aman objek `Player` ke `StartRoom`.

```csharp
using System;
using UnityEngine;
using UnityEngine.AI;

public class WorldGenerationCoordinator : MonoBehaviour
{
    [Header("Configuration")]
    public MapGenerationConfigSO Config;

    [Header("Scene References")]
    [Tooltip("Parent container tempat seluruh prefab ruangan akan di-instantiate.")]
    public Transform MapContainer;
    public RuntimeNavMeshBuilder NavMeshBuilder;
    public RoomEncounterController EncounterController;
    [Tooltip("Opsional: Jika diisi, Player akan dipindahkan ke titik StartRoom setelah NavMesh siap.")]
    public Transform PlayerTransform;

    [Header("Execution Settings")]
    public bool GenerateOnStart = true;
    [Range(1, 15)] public int MaxPipelineRetries = 6;
    public bool VerboseLogging = true;

    [Header("Runtime Debug Info (Read Only)")]
    [SerializeField] private int lastUsedSeed;
    [SerializeField] private int lastGeneratedRoomCount;
    [SerializeField] private bool lastGenerationSucceeded;

    public GeneratedMapData CurrentMap { get; private set; }
    public event Action<GeneratedMapData> OnWorldGenerated;

    private readonly RoomGraphGenerator graphGenerator = new RoomGraphGenerator();
    private readonly RoomPlacementSolver placementSolver = new RoomPlacementSolver();
    private readonly RoomPrefabAssembler prefabAssembler = new RoomPrefabAssembler();
    private readonly MapValidator mapValidator = new MapValidator();

    private void Start()
    {
        if (GenerateOnStart)
            GenerateWorld();
    }

    [ContextMenu("Generate World Now")]
    public bool GenerateWorld()
    {
        if (Config == null)
        {
            Debug.LogError("[WorldGenerationCoordinator] MapGenerationConfigSO belum di-assign.", this);
            return false;
        }

        int baseSeed = Config.ResolveSeed();
        return GenerateWorld(baseSeed);
    }

    public bool GenerateWorld(int baseSeed)
    {
        if (Config == null || Config.RoomCatalog == null)
        {
            Debug.LogError("[WorldGenerationCoordinator] Config atau RoomCatalog belum lengkap.", this);
            return false;
        }

        EnsureMapContainer();

        // Validasi katalog prefab terlebih dahulu
        if (!Config.RoomCatalog.ValidateAll(out var catalogErrors))
        {
            Debug.LogError($"[WorldGenerationCoordinator] RoomCatalog '{Config.RoomCatalog.name}' gagal validasi:\n• {string.Join("\n• ", catalogErrors)}", this);
            lastGenerationSucceeded = false;
            return false;
        }

        int retries = Mathf.Max(1, MaxPipelineRetries);

        for (int attempt = 0; attempt < retries; attempt++)
        {
            int attemptSeed = attempt == 0 ? baseSeed : unchecked(baseSeed + (attempt * 7919));
            ClearWorld();

            // Phase 06 — Layer 1: Bangun Topologi Graph
            if (!graphGenerator.TryGenerate(Config, attemptSeed, out RoomGraph graph, out string graphReason))
            {
                if (VerboseLogging)
                    Debug.LogWarning($"[WorldGen] Attempt {attempt + 1}/{retries} (Seed {attemptSeed}) gagal di GraphGenerator: {graphReason}");
                continue;
            }

            // Phase 07 — Layer 2: Selesaikan Penempatan Grid 12x12 & Connector Alignment
            if (!placementSolver.TrySolve(graph, Config, attemptSeed, out RoomPlacementSolution solution, out string solveReason))
            {
                if (VerboseLogging)
                    Debug.LogWarning($"[WorldGen] Attempt {attempt + 1}/{retries} (Seed {attemptSeed}) gagal di PlacementSolver: {solveReason}");
                continue;
            }

            // Phase 08 — Assembly Prefab & Sambungkan Doorway
            if (!prefabAssembler.TryAssemble(graph, solution, Config, attemptSeed, attempt, MapContainer, out GeneratedMapData assembledMap, out string assembleReason))
            {
                if (VerboseLogging)
                    Debug.LogWarning($"[WorldGen] Attempt {attempt + 1}/{retries} (Seed {attemptSeed}) gagal di PrefabAssembler: {assembleReason}");
                continue;
            }

            // Phase 09 — Validasi Struktural, Bake NavMesh & Uji Pathfinding Start -> Exit
            MapValidationReport validationReport = mapValidator.ValidateAndBake(assembledMap, NavMeshBuilder);
            if (!validationReport.IsValid)
            {
                if (VerboseLogging)
                    Debug.LogWarning($"[WorldGen] Attempt {attempt + 1}/{retries} (Seed {attemptSeed}) gagal validasi:\n{validationReport.BuildSummary()}");

                RoomPrefabAssembler.DestroyAssembledRooms(assembledMap);
                if (NavMeshBuilder != null)
                    NavMeshBuilder.ClearNavMesh();
                continue;
            }

            // Berhasil menyusun & memvalidasi dunia
            CurrentMap = assembledMap;
            lastUsedSeed = attemptSeed;
            lastGeneratedRoomCount = assembledMap.RoomList.Count;
            lastGenerationSucceeded = true;

            if (EncounterController != null)
                EncounterController.SetSeed(attemptSeed);

            PositionPlayerAtStart(assembledMap);

            if (VerboseLogging)
            {
                Debug.Log($"<color=#4CAF50>[WorldGen SUCCESS]</color> Seed={attemptSeed} | Rooms={assembledMap.RoomList.Count} | Edges={graph.Edges.Count} | Attempt={attempt + 1}");
            }

            OnWorldGenerated?.Invoke(CurrentMap);
            return true;
        }

        lastGenerationSucceeded = false;
        Debug.LogError($"[WorldGenerationCoordinator] Gagal membangkitkan dunia setelah {retries} percobaan (BaseSeed={baseSeed}). Periksa variasi footprint dan jumlah connector pada RoomCatalog.", this);
        return false;
    }

    [ContextMenu("Clear World")]
    public void ClearWorld()
    {
        if (EncounterController != null)
            EncounterController.ClearTracking();

        if (CurrentMap != null)
        {
            RoomPrefabAssembler.DestroyAssembledRooms(CurrentMap);
            CurrentMap = null;
        }

        if (MapContainer != null)
        {
            for (int i = MapContainer.childCount - 1; i >= 0; i--)
            {
                GameObject child = MapContainer.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
        }

        if (NavMeshBuilder != null)
            NavMeshBuilder.ClearNavMesh();
    }

    private void EnsureMapContainer()
    {
        if (MapContainer != null)
            return;

        GameObject containerObj = new GameObject("GeneratedWorld_Container");
        containerObj.transform.SetParent(transform, false);
        MapContainer = containerObj.transform;
    }

    private void PositionPlayerAtStart(GeneratedMapData mapData)
    {
        if (PlayerTransform == null || mapData == null)
            return;

        Vector3 targetPos = mapData.PlayerSpawnPosition;
        Quaternion targetRot = mapData.PlayerSpawnRotation;

        CharacterController charController = PlayerTransform.GetComponent<CharacterController>();
        if (charController != null)
            charController.enabled = false;

        PlayerTransform.SetPositionAndRotation(targetPos, targetRot);

        if (charController != null)
            charController.enabled = true;

        NavMeshAgent agent = PlayerTransform.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled)
        {
            agent.Warp(targetPos);
            if (agent.isOnNavMesh)
                agent.ResetPath();
        }
    }
}

```

---

## Panduan Setup Scene `WorldGenerationTest.unity`

1. Buat scene baru bernama **`WorldGenerationTest`** di `Assets/_Project/Scenes/`.
2. Tambahkan tiga root GameObject utama:
* **`WorldSystems`**: Pasang **`WorldGenerationCoordinator`**, **`RuntimeNavMeshBuilder`** (`BakeOnStart = false`), **`RoomEncounterController`** (`SpawnFromPool = true`), dan **`EnemyPool`** / **`ObjectPoolManager`**.
* **`GeneratedWorld_Container`**: Empty Transform di `(0, 0, 0)` dan hubungkan ke `MapContainer` pada `WorldGenerationCoordinator`.
* **`Player`** (dan kamera / HUD combat dari `CombatTest`): Hubungkan ke `PlayerTransform` pada `WorldGenerationCoordinator` serta `Player` pada `RoomEncounterController`.


3. Assign asset `MapGenConfig_Forest` ke field `Config` pada `WorldGenerationCoordinator`.
4. Klik tombol **Play** (atau klik kanan komponen `WorldGenerationCoordinator` di Edit Mode → **`Generate World Now`**) untuk melihat ruangan terangkai otomatis, doorway tersambung mulus, dan NavMesh hijau ter-bake di seluruh jalur `Start` → `Exit`.
```

## `Docs/pembagiantugas.md`

```markdown
Menurutku, cara paling aman adalah **membagi pekerjaan berdasarkan domain sistem, bukan membagi jumlah script secara rata**. Jadi kamu dan temanmu punya wilayah kerja masing-masing, bisa melakukan review, perbaikan, dan testing secara bersamaan tanpa harus menunggu satu sama lain.

Aku sudah membaca kedua dokumen: `README.md` dan `SISTEM_GAMEPLAY.md`. Keduanya menggambarkan proyek **The Last Sasak: The Unknown Land**, termasuk arsitektur, status fitur, scene, script, dan roadmap-nya.

Ada satu hal penting: pembagian di bawah ini berdasarkan dokumentasi proyek. Untuk memastikan bug atau kualitas implementasi yang sebenarnya, tetap perlu memeriksa source code dan Inspector Unity.

# **1. Pembagian tugas yang aku rekomendasikan**

Dokumentasi sebenarnya sudah mencantumkan PIC awal:

- Bagas: GameManager, Inventory, SaveSystem.
- Keanu: Player, ItemSwitching, Enemy AI, CombatSystem, UI, Camera.
- Assassin Lead: arsitektur, integrasi, dan review.&#x20;

  Pasted markdown.md



Aku sarankan pembagian tersebut dipertahankan, tetapi ruang lingkupnya diperjelas.

**TRACK A — Keanu**

Gameplay & Feel

Fokus: bagaimana game dimainkan, dirasakan, dan merespons aksi pemain.

**Tanggung jawab utama**

- Player input, movement, facing, dan action controller.
- Attack, dodge, parry, hitbox, dan i-frame.
- CombatSystem dan CombatResolver.
- EnemyBrain, EnemyMovement, dan EnemyAttackController.
- Camera, Cinemachine, hitstop, dan camera shake.
- HUD dan feedback gameplay.

**Review dan upgrade**

- Hilangkan potensi konflik `PlayerMovement` lama dengan `PlayerMotor`.
- Periksa alur serangan, parry, dodge, dan cancel.
- Evaluasi perilaku AI Idle → Chase → Attack.
- Perbaiki telegraph serangan dan respons musuh.
- Tuning `AttackDefinitionSO` dan `EnemyDefinitionSO`.
- Pastikan camera shake dan hitstop tidak mengganggu kontrol.

**Scene utama untuk testing:** `CombatTest` dan `ForestRun`.

**TRACK B — Bagas**

Core & Progression

Fokus: stabilitas game, alur run, penyimpanan data, dan progression.

**Tanggung jawab utama**

- GameManager dan GameState.
- GameEvents dan lifecycle service.
- SaveSystem, SaveData, dan SaveValidator.
- CurrencyWallet, Souls Coin, dan ExperienceSystem.
- Inventory, InventorySlot, dan InventoryItem.
- PermanentUpgradeSystem.
- MainMenu, Hub, dan scene transition.

**Review dan upgrade**

- Pastikan Retry kembali ke scene run yang benar.
- Periksa perpindahan scene dan singleton `DontDestroyOnLoad`.
- Pastikan data Souls dan permanent HP tidak hilang setelah aplikasi ditutup.
- Uji EXP yang harus reset ketika run baru dimulai.
- Evaluasi validasi save dan penanganan data tidak valid.
- Kembangkan sistem Inventory dari model sederhana menjadi sistem yang lebih siap dipakai UI.
- Pastikan UI Inventory dan HUD membaca data dari sistem yang sama.

**Scene utama untuk testing:** `MainMenu` dan `Hub`.

Pembagian ini cukup seimbang dari sisi tanggung jawab, meskipun Track A cenderung lebih banyak pekerjaan gameplay dan Track B lebih banyak pekerjaan stabilitas sistem.

# **2. Bagaimana supaya kalian tidak saling menunggu?**

Ini justru bagian paling penting. Gunakan sistem **parallel development dengan kontrak antar-sistem**.

Artinya, kalian tidak perlu menunggu fitur teman selesai. Kalian hanya perlu menyepakati cara sistem kalian berkomunikasi.

Contoh:

**Contoh: Inventory**

**Bagas**

Mengerjakan data Inventory, item, slot, penambahan dan penghapusan item.

**Keanu**

Mengerjakan tampilan Inventory, slot UI, ikon, deskripsi, dan interaksi.

**Kontrak yang disepakati bersama**

- Bagas menentukan struktur data item dan cara membaca Inventory.
- Keanu menggunakan struktur tersebut untuk menampilkan UI.
- Nama class, properti publik, dan event yang digunakan disepakati terlebih dahulu.
- Keduanya tidak mengubah API yang sama secara sepihak.

  Bisa dikerjakan bersamaan

Pola yang sama juga berlaku untuk sistem lainnya.

| Integrasi               | Pemilik utama | Yang boleh dikerjakan paralel                             |
| ----------------------- | ------------- | --------------------------------------------------------- |
| GameManager ↔ UI        | Bagas ↔ Keanu | Bagas mengurus state dan scene; Keanu menyiapkan tampilan |
| Inventory ↔ InventoryUI | Bagas ↔ Keanu | Data dan tampilan                                         |
| Health ↔ CombatSystem   | Keanu         | Testing HUD dan feedback tanpa mengubah kontrak Health    |
| EnemyBrain ↔ Encounter  | Keanu         | AI dan pengujian encounter dengan kontrak yang tetap      |
| SaveSystem ↔ Hub        | Bagas         | Penyimpanan dan tampilan interaksi upgrade                |

**Aturan penting:** jangan mengubah nama class, signature event, enum, atau field publik yang digunakan sistem lain tanpa memberi tahu pemilik sistem tersebut.

Dokumentasi juga sudah menentukan beberapa kontrak seperti `EnemyBrain.Bind(...)`, `Health.OnDied`, dan `RoomController`. Jadikan kontrak tersebut sebagai batas kerja, bukan langsung dirombak ketika sedang review.&#x20;

Pasted markdown.md



# **3. Setup Git agar pekerjaan tidak saling menimpa**

Aku sangat menyarankan menggunakan Git dengan dua branch terpisah.

```

main
│
├── review/keanu-gameplay
│   ├── player-review
│   ├── combat-review
│   ├── enemy-ai-review
│   └── camera-polish
│
└── review/bagas-core
    ├── game-manager-review
    ├── save-system-review
    ├── inventory-review
    └── progression-review

```

Alur kerjanya:

1. Kalian berdua memulai dari commit `main` yang sama.
2. Masing-masing mengerjakan branch sendiri.
3. Commit perubahan kecil dan spesifik.
4. Tes perubahan di branch masing-masing.
5. Setelah lolos, buat merge request atau pull request ke `main`.
6. Lakukan integration testing setelah perubahan digabung.

**Khusus Unity:** hindari mengedit scene yang sama secara bersamaan. File `.unity` dan `.prefab` bisa menghasilkan konflik Git yang cukup merepotkan.

Pembagian scene yang aku rekomendasikan:

| Area                                | Pemilik edit |
| ----------------------------------- | ------------ |
| CombatTest                          | Keanu        |
| ForestRun                           | Keanu        |
| MainMenu                            | Bagas        |
| Hub                                 | Bagas        |
| ProjectSettings                     | Bagas        |
| Player dan Enemy prefab             | Keanu        |
| Save / Inventory / Progression data | Bagas        |

Kalau satu orang perlu memeriksa scene milik orang lain, lakukan secara read-only terlebih dahulu. Catat temuan, lalu serahkan perbaikannya kepada pemilik scene.

Pastikan kedua komputer menggunakan Unity `6000.3.23f1`, versi package yang sama, dan aturan `.meta` tetap terjaga. Jangan menghapus atau membuat `.meta` secara manual. Hal ini juga sudah ditekankan dalam README.&#x20;

Pasted markdown.md



# **4. Potential review points yang paling layak di-upgrade**

Aku kelompokkan menjadi tiga prioritas supaya kalian tidak terjebak memperbaiki hal kecil sementara fondasi game belum stabil.

## P&#x30;**&#x20;Prioritas pertama — Reliability dan bug**

| Review point         | Yang harus diperiksa                                                      | PIC           |
| -------------------- | ------------------------------------------------------------------------- | ------------- |
| Duplicate component  | Apakah `PlayerMovement` masih berjalan bersama `PlayerMotor`?             | Keanu         |
| Legacy Enemy AI      | Apakah `EnemyController` lama bentrok dengan `EnemyBrain`?                | Keanu         |
| Scene transition     | Apakah semua tombol menu membuka scene yang sesuai?                       | Bagas         |
| Retry system         | Apakah Retry kembali ke `LastRunScene`?                                   | Bagas         |
| Singleton            | Apakah service DDOL mengalami duplikasi atau kehilangan referensi?        | Bagas         |
| Event lifecycle      | Apakah subscription dilepas ketika object dinonaktifkan atau dihancurkan? | Bersama       |
| Inspector references | Missing Script, null reference, dan komponen yang salah terpasang         | Pemilik scene |
| Save system          | Apakah data tetap benar setelah aplikasi ditutup dan dibuka lagi?         | Bagas         |
| NavMesh              | Apakah semua musuh bisa mencapai target dengan benar?                     | Keanu         |

Ada satu hal yang cukup menarik dari dokumen kalian:

**Status Retry belum konsisten antara kedua dokumen.**

README menuliskan Retry menggunakan `GameManager.LastRunScene` sebagai pekerjaan roadmap, sedangkan `SISTEM_GAMEPLAY.md` menjelaskan `RestartRun()` sudah memuat scene run terakhir. Ini wajib diperiksa langsung di source code agar dokumentasi dan implementasi tidak berbeda.&#x20;

Pasted markdown.md

Pasted markdown (2).md



## P&#x31;**&#x20;Prioritas kedua — Gameplay quality dan sistem**

[Ravenswatch Review | NoobFeed](https://images.openai.com/static-rsc-4/PAcM_5TNCrNo8wqbD6SvMWU4hwhg4tQouOjXVyMeRyEayAEqjsx7awOgMibWvbIYVBSd_CCrl8uwNS385uQSPNACy4WZOUkSyZTOSioixLA5OSkFsDZP59KB2vdaSln_s5nvARRvnZRBXQ4Mt_iu3rJLsgw_tx6LNCUssYaI0Yk?purpose=inline)

**1. Combat feel**

- Startup, active, dan recovery attack.
- Hit detection tidak menghasilkan double hit.
- Parry punya feedback yang jelas.
- Dodge dan i-frame konsisten.
- Hitstop tidak merusak pause atau scene transition.

  PIC: Keanu

[Ruins of Albion on Steam](https://images.openai.com/static-rsc-4/zP3MywELI7q9YWJSggdHLQTiO_nl3QmxTI2pkf5GwffZ217gF0ciQBMaZ3aJLCcJhOSS7t_UsUSbs7zNcMLH1d5fEDnYTUQyfHKpbzVSRGetJWhncJt_Utt866m8u7ZbcuzzLBufGrMqiiJqS1O_ssHX-JUPgptRfa_UywKIWDQ?purpose=inline)

**2. Enemy AI**

- Perilaku Idle, Chase, dan Attack.
- Jarak detect dan attack berbeda tiap archetype.
- Musuh tidak terus-terusan bertabrakan di posisi yang sama.
- Ranged enemy menjaga jarak dengan baik.
- Elite mempunyai stagger dan telegraph yang jelas.

  PIC: Keanu

[🗡️ Armor? Ring? Sword? - Here's how my icons could look in your RPG inventory! - Release Announcements - itch.io](https://images.openai.com/static-rsc-4/xwdQOgYCV7KxFUczhCgDyb0AViGZzqI8ZnmJ0-EGeoMCIAC6LmjDcUtuj0SRNhU21kV262Co6QzdYBDloKoofgD663hUtZuq3dXlUva1egvud0-H23Yz44qOzxit9bmqoprQpuuoXZaHhEIPnM-IVBWF6H8WSmtfKbtND3wiPcw?purpose=inline)

**3. Inventory dan progression**

- Struktur item lebih jelas.
- Inventory UI tidak hanya menampilkan `Bag N`.
- Item mempunyai definisi dan perilaku yang konsisten.
- EXP dan Souls mempunyai aturan yang mudah dipahami.
- Permanent upgrade benar-benar bertahan setelah restart.

  Data PIC: Bagas · UI PIC: Keanu

[Stories: The Path Of Destinies im Test - Mehr Konsequenzen als bei Telltale!](https://images.openai.com/static-rsc-4/iGl5BUHv7TgT9-hgS22iKkWXTWBuuYPyRP_YC-qbG4kxG96Lv_LYf7KEGRQaEvRsLeKbxXHA69C4YUbWK_q2i5jptuntAjsFT_H6fV3tq3e4DFNKhJejno01rf45_RxP0wqL8XVACVvVieZ65WFT1xDkUZ_0Na1Bq3wuFenM7XQ?purpose=inline)

**4. Camera dan presentation**

- Follow camera tidak terlalu kaku.
- Cinemachine Impulse sesuai jenis serangan.
- Pergerakan kamera tetap nyaman saat combat.
- Feedback damage, parry, dan elite lebih informatif.

  PIC: Keanu

## P&#x32;**&#x20;Prioritas ketiga — Polish dan ekspansi**

| Area            | Potensi upgrade                                             | PIC     |
| --------------- | ----------------------------------------------------------- | ------- |
| Room generation | Modular room prefab, graph, seed, dan validasi konektivitas | Bersama |
| Elite encounter | Mengaktifkan elite dan StaggerBarUI sebagai tes terpisah    | Keanu   |
| Artifact        | Passive stat modifier menggunakan `IStatModifier`           | Bagas   |
| Hub             | Dialogue dan interaksi NPC                                  | Bagas   |
| VFX             | Attack, parry, dodge, hit, dan death effects                | Keanu   |
| Audio           | SFX combat, UI, ambience, dan feedback                      | Bersama |
| Build           | Build Windows dan testing di luar Unity Editor              | Bersama |

Catatan: `RunMapGenerator` masih berupa stub dan generator lama tidak digunakan di scene playable. Jangan langsung menghabiskan waktu untuk procedural generation sebelum vertical slice stabil. Itu memang urutan yang direkomendasikan di roadmap proyek.&#x20;

Pasted markdown.md



# **5. Manual setup dan audit Unity Editor**

Ini bagian yang sering terlewat ketika project dibuat dengan AI. Script bisa terlihat rapi, tetapi konfigurasi Inspector, prefab, layer, atau scene ternyata belum benar.

Aku sarankan membuat satu checklist audit khusus yang dikerjakan sambil kalian mengerjakan task masing-masing.

**Unity Editor audit checklist**

# **0/30**

**Project configuration**

Bagas

Unity Editor 6000.3.23f1 dan package sesuai manifest

Build Settings berisi scene yang benar

Input System aktif dan tidak ada konfigurasi input ganda

Tag dan Layer cocok dengan GameplayLayers

Physics collision matrix diperiksa

Asset Serialization dan Meta Files konsisten

**Scene dan Inspector**

Bagas + Keanu

Tidak ada Missing Script di scene playable

Semua serialized reference terisi dengan benar

Tidak ada komponen ganda yang menjalankan fungsi sama

Prefab override diperiksa

ScriptableObject menggunakan asset yang benar

Service DDOL tidak terduplikasi setelah pindah scene

**Player dan combat**

Keanu

CharacterController radius, height, center, dan step offset

PlayerMotor menjadi satu-satunya penggerak player

AttackPoint dan hitbox berada di posisi benar

Layer mask serangan dan collision sudah sesuai

Parry, dodge, dan i-frame diuji

Kamera mengikuti CameraTarget dengan benar

**Enemy dan world**

Keanu

NavMeshSurface meliputi area yang dapat dilalui

NavMeshAgent radius, speed, dan stopping distance

Spawn point berada pada posisi valid

Melee dan ranged enemy memakai definition yang benar

Encounter menghitung musuh hidup secara tepat

Gerbang hanya terbuka setelah room cleared

**Save dan progression**

Bagas

Souls bertahan setelah aplikasi ditutup

EXP reset ketika run baru dimulai

Permanent HP tersimpan setelah upgrade

SaveValidator menangani data yang tidak valid

Hub memeriksa jumlah Souls sebelum pembelian

Retry tidak menghapus data permanen

Reset checklist

Checklist tersebut adalah target pemeriksaan yang aku rekomendasikan, bukan klaim bahwa semua konfigurasi itu saat ini salah atau belum diterapkan.

# **6. Jadwal kerja yang bisa dilakukan bersamaan**

Supaya progres kalian kelihatan, aku sarankan menggunakan sprint kecil seperti ini.

| Tahap            | Keanu                    | Bagas                       |
| ---------------- | ------------------------ | --------------------------- |
| 1. Audit         | Player, combat, AI       | Core, save, inventory       |
| 2. Perbaikan     | Movement, combat, AI     | Scene flow, persistence     |
| 3. Polish        | Camera, HUD, feedback    | Inventory, progression, Hub |
| 4. Testing       | CombatTest, ForestRun    | MainMenu, Hub, save/reload  |
| 5. Integrasi     | Periksa koneksi gameplay | Periksa koneksi core        |
| 6. Release check | Gameplay regression      | Save/build regression       |

Setiap task harus memiliki *definition of done* yang sama:

- Perubahan sesuai scope.
- Tidak merusak sistem yang sudah bekerja.
- Tidak ada error compile.
- Inspector dan prefab yang relevan sudah dicek.
- Skenario testing berhasil.
- Perubahan sudah di-commit.
- Temuan atau keterbatasan dicatat.

Jangan menghitung progres hanya dari jumlah script yang diedit. Satu bug serius yang berhasil ditemukan dan diperbaiki jauh lebih bernilai daripada sepuluh script yang sekadar di-refactor.

# **7. Urutan yang paling aku rekomendasikan**

Menurutku, jangan langsung mengejar penambahan fitur baru. Target pertama kalian sebaiknya adalah membuat vertical slice yang benar-benar solid.

1. **Stabilkan fondasi**

   Bereskan Missing Script, Inspector reference, duplicate component, scene transition, dan save.
2. **Perbaiki kualitas gameplay**

   Movement, combat, AI, camera, serta respons UI.
3. **Rapikan progression**

   Inventory, EXP, Souls, permanent upgrade, dan save.
4. **Integrasikan dan regression test**

   Pastikan MainMenu → CombatTest / ForestRun → Game Over → Retry / Hub berjalan konsisten.
5. **Baru ekspansi**

   Modular procedural rooms, elite, artefak, VFX, audio, dan build final.

**Kesimpulan:** gunakan Keanu sebagai pemilik domain Gameplay dan Bagas sebagai pemilik domain Core & Progression. Keduanya bisa mengerjakan review serta upgrade secara bersamaan dengan syarat kontrak antar-sistem dibekukan sementara, kepemilikan file/scene jelas, dan perubahan masuk ke `main` melalui integrasi terkontrol.

Langkah paling efektif berikutnya adalah mengubah pembagian ini menjadi **task board proyek** berisi task, PIC, prioritas, file yang boleh diedit, dependency, status, dan acceptance criteria agar kalian tinggal mengikuti pekerjaan tanpa saling menunggu.

If you want, I can:

- Create a detailed task board based on the recommended sprint schedule
- Draft a communication plan to manage API and contract changes between teams
- Outline a Git workflow with branch strategy and merge process for collaboration
```
