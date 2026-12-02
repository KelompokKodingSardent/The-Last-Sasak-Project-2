# code — Part 11


## `Assets/_Project/Scripts/UI/HUD/WorldDebugHUD.cs`

```csharp
using UnityEngine;
using UnityEngine.AI;

public class WorldDebugHUD : MonoBehaviour
{
    [Header("References (Auto-Resolved if Empty)")]
    public WorldGenerationCoordinator WorldCoordinator;
    public RoomManager RoomManagerRef;

    [Header("HUD Settings")]
    public KeyCode ToggleKey = KeyCode.F1;
    public bool StartExpanded = true;

    private bool isExpanded;
    private string seedInputText = "1001";
    private string statusMessage = "Siap.";
    private GUIStyle panelStyle;
    private GUIStyle headerStyle;
    private GUIStyle labelStyle;

    private void Awake()
    {
        isExpanded = StartExpanded;

        if (WorldCoordinator == null)
            WorldCoordinator = FindFirstObjectByType<WorldGenerationCoordinator>();

        if (RoomManagerRef == null)
            RoomManagerRef = FindFirstObjectByType<RoomManager>();
    }

    private void OnEnable()
    {
        if (WorldCoordinator != null)
            WorldCoordinator.OnWorldGenerated += HandleWorldGenerated;
    }

    private void Start()
    {
        if (WorldCoordinator != null && WorldCoordinator.CurrentMap != null)
            HandleWorldGenerated(WorldCoordinator.CurrentMap);
    }

    private void OnDisable()
    {
        if (WorldCoordinator != null)
            WorldCoordinator.OnWorldGenerated -= HandleWorldGenerated;
    }

    private void Update()
    {
        if (Input.GetKeyDown(ToggleKey))
            isExpanded = !isExpanded;
    }

    private void HandleWorldGenerated(GeneratedMapData mapData)
    {
        if (mapData == null)
            return;

        seedInputText = mapData.Seed.ToString();
        statusMessage = $"Generated ({mapData.RoomList.Count} rooms, attempt #{mapData.AttemptIndex + 1})";
    }

    private void OnGUI()
    {
        EnsureStyles();

        if (!isExpanded)
        {
            if (GUI.Button(new Rect(12f, 12f, 150f, 28f), $"World Debug [{ToggleKey}]"))
                isExpanded = true;
            return;
        }

        const float width = 320f;
        const float height = 345f;
        GUILayout.BeginArea(new Rect(12f, 12f, width, height), panelStyle);

        // Header Bar
        GUILayout.BeginHorizontal();
        GUILayout.Label($"THE LAST SASAK — WORLD DEBUG [{ToggleKey}]", headerStyle);
        if (GUILayout.Button("—", GUILayout.Width(28f)))
            isExpanded = false;
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);

        // Seed Input & Regeneration Controls
        GUILayout.BeginHorizontal();
        GUILayout.Label("Seed:", labelStyle, GUILayout.Width(45f));
        seedInputText = GUILayout.TextField(seedInputText, GUILayout.Width(135f));
        if (GUILayout.Button("Generate", GUILayout.Width(115f)))
            GenerateFromInputSeed();
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Random Seed & Generate"))
            GenerateRandomSeed();

        if (GUILayout.Button("Reset Run", GUILayout.Width(95f)))
            ResetRun();
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);

        // Map & Topology Telemetry
        GeneratedMapData map = WorldCoordinator != null ? WorldCoordinator.CurrentMap : null;
        int depth = RoomManagerRef != null ? RoomManagerRef.RunDepth : 1;

        if (map != null && map.Graph != null)
        {
            int mainCount = 0;
            int branchCount = 0;
            for (int i = 0; i < map.Graph.Nodes.Count; i++)
            {
                if (map.Graph.Nodes[i].IsMainPath)
                    mainCount++;
                else
                    branchCount++;
            }

            GUILayout.Label($"Run Depth: {depth}   |   Active Seed: {map.Seed}", labelStyle);
            GUILayout.Label($"Total Rooms: {map.RoomList.Count} (Main: {mainCount}, Branch: {branchCount})", labelStyle);
            GUILayout.Label($"Graph Edges: {map.Graph.Edges.Count}", labelStyle);
        }
        else
        {
            GUILayout.Label($"Run Depth: {depth}   |   Map: Belum ter-generate", labelStyle);
        }

        GUILayout.Space(6f);

        // Current Active Room Info
        RoomController activeRoom = RoomManagerRef != null ? RoomManagerRef.CurrentRoom : null;
        if (activeRoom != null)
        {
            string encounterName = activeRoom.CuratedComposition != null
                ? activeRoom.CuratedComposition.CompositionName
                : "None";

            GUILayout.Label($"Current Room: #{activeRoom.NodeId:00} [{activeRoom.Role}]", labelStyle);
            GUILayout.Label($"Room State: {activeRoom.State} | Layout: {activeRoom.LayoutArchetype}", labelStyle);
            GUILayout.Label($"Encounter: {encounterName}", labelStyle);
        }
        else
        {
            GUILayout.Label("Current Room: Di luar trigger ruangan", labelStyle);
        }

        GUILayout.Space(8f);

        // QA Traversal Helpers
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Force Clear Room"))
            ForceClearCurrentRoom(activeRoom);

        if (GUILayout.Button("Teleport to Exit"))
            TeleportPlayerToExit(map);
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);
        GUILayout.Label($"Status: {statusMessage}", labelStyle);

        GUILayout.EndArea();
    }

    private void GenerateFromInputSeed()
    {
        if (WorldCoordinator == null)
        {
            statusMessage = "WorldGenerationCoordinator tidak ditemukan.";
            return;
        }

        if (!int.TryParse(seedInputText, out int parsedSeed))
            parsedSeed = seedInputText.GetHashCode();

        bool ok = WorldCoordinator.GenerateWorld(parsedSeed);
        if (!ok)
            statusMessage = $"Gagal generate seed {parsedSeed}.";
    }

    private void GenerateRandomSeed()
    {
        if (WorldCoordinator == null)
        {
            statusMessage = "WorldGenerationCoordinator tidak ditemukan.";
            return;
        }

        int randomSeed = UnityEngine.Random.Range(1000, 999999);
        seedInputText = randomSeed.ToString();
        bool ok = WorldCoordinator.GenerateWorld(randomSeed);
        if (!ok)
            statusMessage = $"Gagal generate random seed {randomSeed}.";
    }

    private void ResetRun()
    {
        if (RoomManagerRef != null)
            RoomManagerRef.ResetRun();
        else if (WorldCoordinator != null)
            WorldCoordinator.GenerateWorld();
    }

    private void ForceClearCurrentRoom(RoomController activeRoom)
    {
        if (activeRoom == null)
        {
            statusMessage = "Tidak ada ruangan aktif untuk di-clear.";
            return;
        }

        GameEvents.RaiseRoomCleared(activeRoom);
        statusMessage = $"Room #{activeRoom.NodeId:00} dipaksa Cleared.";
    }

    private void TeleportPlayerToExit(GeneratedMapData map)
    {
        if (map == null || map.ExitRoom == null || WorldCoordinator == null || WorldCoordinator.PlayerTransform == null)
        {
            statusMessage = "ExitRoom atau PlayerTransform tidak tersedia.";
            return;
        }

        Vector3 dest = map.ExitRoom.GetWorldCenter();
        if (NavMesh.SamplePosition(dest, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            dest = hit.position;

        Transform player = WorldCoordinator.PlayerTransform;
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null)
            cc.enabled = false;

        player.position = dest;

        if (cc != null)
            cc.enabled = true;

        NavMeshAgent agent = player.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled)
            agent.Warp(dest);

        statusMessage = "Player dipindahkan ke ExitRoom.";
    }

    private void EnsureStyles()
    {
        if (panelStyle != null)
            return;

        Texture2D bgTex = new Texture2D(1, 1);
        bgTex.SetPixel(0, 0, new Color(0.08f, 0.1f, 0.12f, 0.88f));
        bgTex.Apply();

        panelStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = bgTex },
            padding = new RectOffset(10, 10, 8, 8)
        };

        headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            fontSize = 11,
            normal = { textColor = new Color(0.45f, 0.92f, 0.62f) }
        };

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            normal = { textColor = Color.white }
        };
    }
}
```

## `Assets/_Project/Scripts/UI/HUD/WorldGraphGizmoDrawer.cs`

```csharp
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class WorldGraphGizmoDrawer : MonoBehaviour
{
    [Header("References")]
    public WorldGenerationCoordinator WorldCoordinator;

    [Header("Gizmo Display Toggles")]
    public bool DrawGraphOverlay = true;
    public bool DrawNodeLabels = true;
    public bool DrawConnectorLinks = true;
    public bool ColorByRuntimeState = false;

    [Header("Visual Offsets")]
    [SerializeField] private float verticalOffset = 3.5f;
    [SerializeField] private float nodeSphereRadius = 1.15f;

    private void OnValidate()
    {
        if (WorldCoordinator == null)
            WorldCoordinator = GetComponent<WorldGenerationCoordinator>();
    }

    private void OnDrawGizmos()
    {
        if (!DrawGraphOverlay)
            return;

        if (WorldCoordinator == null)
            WorldCoordinator = GetComponent<WorldGenerationCoordinator>();

        if (WorldCoordinator == null || WorldCoordinator.CurrentMap == null)
            return;

        GeneratedMapData map = WorldCoordinator.CurrentMap;
        RoomGraph graph = map.Graph;
        if (graph == null)
            return;

        // 1. Gambar Garis Koneksi Edge Antar-Ruangan
        for (int i = 0; i < graph.Edges.Count; i++)
        {
            RoomEdgeData edge = graph.Edges[i];
            if (!map.TryGetRoom(edge.FromNodeId, out AssembledRoomInstance fromRoom) ||
                !map.TryGetRoom(edge.ToNodeId, out AssembledRoomInstance toRoom))
            {
                continue;
            }

            Vector3 posA = fromRoom.GetWorldCenter() + Vector3.up * verticalOffset;
            Vector3 posB = toRoom.GetWorldCenter() + Vector3.up * verticalOffset;

            Color edgeColor = edge.IsMainPathEdge
                ? new Color(1f, 0.85f, 0.2f, 0.95f)   // Emas untuk jalur utama
                : new Color(0.25f, 0.85f, 1f, 0.9f);   // Biru muda untuk cabang opsional

            DrawThickLine(posA, posB, edgeColor, edge.IsMainPathEdge ? 4f : 2.5f);

            // Gambar titik tengah edge sebagai penanda arah koneksi
            Vector3 mid = Vector3.Lerp(posA, posB, 0.5f);
            Gizmos.color = edgeColor;
            Gizmos.DrawSphere(mid, 0.35f);
        }

        // 2. Gambar Node Ruangan & Label Metadata
        for (int i = 0; i < map.RoomList.Count; i++)
        {
            AssembledRoomInstance room = map.RoomList[i];
            if (room == null || room.NodeData == null)
                continue;

            Vector3 nodePos = room.GetWorldCenter() + Vector3.up * verticalOffset;
            Color nodeColor = ResolveNodeColor(room);

            Gizmos.color = nodeColor;
            Gizmos.DrawSphere(nodePos, nodeSphereRadius);
            Gizmos.DrawLine(room.GetWorldCenter(), nodePos);

            if (DrawConnectorLinks && room.Connectors != null)
            {
                for (int c = 0; c < room.Connectors.Length; c++)
                {
                    RoomConnector conn = room.Connectors[c];
                    if (conn != null && conn.IsConnected)
                    {
                        Gizmos.color = new Color(0.2f, 1f, 0.45f, 0.9f);
                        Gizmos.DrawWireCube(conn.transform.position + Vector3.up * 2f, new Vector3(1.2f, 4f, 1.2f));
                    }
                }
            }

#if UNITY_EDITOR
            if (DrawNodeLabels)
            {
                string stateSuffix = Application.isPlaying && room.Controller != null
                    ? $"\n[{room.Controller.State}]"
                    : string.Empty;

                string pathTag = room.NodeData.IsMainPath ? "MAIN" : "BRANCH";
                string labelText = $"#{room.NodeId:00} {room.NodeData.Role} (D:{room.NodeData.Depth} | {pathTag}){stateSuffix}";

                GUIStyle style = new GUIStyle(EditorStyles.boldLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11,
                    normal = { textColor = Color.white }
                };

                Handles.Label(nodePos + Vector3.up * 1.6f, labelText, style);
            }
#endif
        }
    }

    private Color ResolveNodeColor(AssembledRoomInstance room)
    {
        if (ColorByRuntimeState && Application.isPlaying && room.Controller != null)
        {
            switch (room.Controller.State)
            {
                case RoomState.ActiveCombat:
                    return new Color(1f, 0.2f, 0.2f, 0.95f);
                case RoomState.Cleared:
                case RoomState.RewardReady:
                    return new Color(0.2f, 0.9f, 0.4f, 0.95f);
                default:
                    return new Color(0.6f, 0.65f, 0.7f, 0.9f);
            }
        }

        switch (room.NodeData.Role)
        {
            case RoomRole.Start:
                return new Color(0.15f, 0.95f, 0.55f, 0.95f);
            case RoomRole.Exit:
                return new Color(0.95f, 0.25f, 0.65f, 0.95f);
            case RoomRole.Elite:
                return new Color(0.7f, 0.25f, 0.95f, 0.95f);
            case RoomRole.Reward:
                return new Color(1f, 0.8f, 0.15f, 0.95f);
            case RoomRole.Traversal:
                return new Color(0.35f, 0.75f, 0.95f, 0.95f);
            default:
                return new Color(0.95f, 0.42f, 0.2f, 0.95f);
        }
    }

    private static void DrawThickLine(Vector3 a, Vector3 b, Color color, float thickness)
    {
#if UNITY_EDITOR
        Color prev = Handles.color;
        Handles.color = color;
        Handles.DrawAAPolyLine(thickness, a, b);
        Handles.color = prev;
#else
        Gizmos.color = color;
        Gizmos.DrawLine(a, b);
#endif
    }
}
```

## `Assets/_Project/Scripts/UI/Inventory/InventoryFeedbackUI.cs`

```csharp
using System.Collections;
using TMPro;
using UnityEngine;

namespace TheLastSasak.UI.Inventory
{
    public class InventoryFeedbackUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text messageText;

        [Header("Colors & Timing")]
        [SerializeField] private Color infoColor = new Color(0.92f, 0.90f, 0.84f, 1f);
        [SerializeField] private Color warningColor = new Color(0.95f, 0.42f, 0.35f, 1f);
        [SerializeField] private float displayDuration = 2.0f;
        [SerializeField] private float fadeDuration = 0.35f;

        private Coroutine _activeRoutine;

        private void Awake()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
        }

        public void ShowInfo(string message)
        {
            ShowMessage(message, infoColor);
        }

        public void ShowWarning(string message)
        {
            ShowMessage(message, warningColor);
        }

        private void ShowMessage(string message, Color color)
        {
            if (messageText == null || canvasGroup == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
            }

            messageText.text = message;
            messageText.color = color;
            _activeRoutine = StartCoroutine(AnimateToast());
        }

        private IEnumerator AnimateToast()
        {
            canvasGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(displayDuration);

            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                yield return null;
            }

            canvasGroup.alpha = 0f;
            _activeRoutine = null;
        }
    }
}
```

## `Assets/_Project/Scripts/UI/Inventory/InventorySlotUI.cs`

```csharp
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Inventory;

namespace TheLastSasak.UI.Inventory
{
    public class InventorySlotUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Button slotButton;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text quantityText;
        [SerializeField] private GameObject equippedBadge;
        [SerializeField] private GameObject selectionHighlight;

        private InventorySlot _boundSlot;
        private Action<InventorySlotUI> _onClicked;

        public InventorySlot BoundSlot => _boundSlot;
        public ItemDefinitionSO ItemDefinition => _boundSlot != null && !_boundSlot.IsEmpty ? _boundSlot.ItemDefinition : null;

        private void Awake()
        {
            if (slotButton != null)
            {
                slotButton.onClick.AddListener(HandleClick);
            }
        }

        private void OnDestroy()
        {
            if (slotButton != null)
            {
                slotButton.onClick.RemoveListener(HandleClick);
            }
        }

        public void Bind(InventorySlot slot, bool isEquipped, bool isSelected, Action<InventorySlotUI> onClicked)
        {
            _boundSlot = slot;
            _onClicked = onClicked;

            bool hasItem = slot != null && !slot.IsEmpty && slot.ItemDefinition != null;

            if (iconImage != null)
            {
                iconImage.enabled = hasItem && slot.ItemDefinition.Icon != null;
                iconImage.sprite = hasItem ? slot.ItemDefinition.Icon : null;
            }

            if (quantityText != null)
            {
                bool showQuantity = hasItem && slot.Quantity > 1;
                quantityText.gameObject.SetActive(showQuantity);
                if (showQuantity)
                {
                    quantityText.text = slot.Quantity.ToString();
                }
            }

            if (equippedBadge != null)
            {
                equippedBadge.SetActive(hasItem && isEquipped);
            }

            SetSelected(hasItem && isSelected);
        }

        public void SetSelected(bool selected)
        {
            if (selectionHighlight != null)
            {
                selectionHighlight.SetActive(selected);
            }
        }

        private void HandleClick()
        {
            _onClicked?.Invoke(this);
        }
    }
}
```

## `Assets/_Project/Scripts/UI/Inventory/InventoryUI.cs`

```csharp
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Items.Inventory;
using TheLastSasak.UI.Equipment;
using PlayerInventory = TheLastSasak.Items.Inventory.Inventory;

namespace TheLastSasak.UI.Inventory
{
    public class InventoryUI : MonoBehaviour
    {
        [Header("Domain Dependencies")]
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private ArtifactController artifactController;

        [Header("UI Sub-Views")]
        [SerializeField] private Transform slotGridContainer;
        [SerializeField] private InventorySlotUI slotPrefab;
        [SerializeField] private ItemCategoryFilter categoryFilter;
        [SerializeField] private ItemDetailUI itemDetailUI;
        [SerializeField] private StatComparisonUI statComparisonUI;
        [SerializeField] private TMP_Text capacityCounterText;

        private readonly List<InventorySlotUI> _spawnedSlots = new List<InventorySlotUI>();
        private ItemDefinitionSO _selectedItem;

        public ItemDefinitionSO SelectedItem => _selectedItem;

        private void Awake()
        {
            if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
            if (equipmentController == null) equipmentController = FindFirstObjectByType<EquipmentController>();
            if (artifactController == null) artifactController = FindFirstObjectByType<ArtifactController>();
        }

        private void OnEnable()
        {
            if (inventory != null) inventory.OnInventoryChanged += RefreshGrid;
            if (equipmentController != null) equipmentController.OnEquipmentChanged += RefreshGrid;
            if (artifactController != null) artifactController.OnArtifactsChanged += RefreshGrid;
            if (categoryFilter != null) categoryFilter.OnFilterChanged += HandleFilterChanged;

            RefreshGrid();
        }

        private void OnDisable()
        {
            if (inventory != null) inventory.OnInventoryChanged -= RefreshGrid;
            if (equipmentController != null) equipmentController.OnEquipmentChanged -= RefreshGrid;
            if (artifactController != null) artifactController.OnArtifactsChanged -= RefreshGrid;
            if (categoryFilter != null) categoryFilter.OnFilterChanged -= HandleFilterChanged;
        }

        private void HandleFilterChanged(InventoryFilterMode _)
        {
            RefreshGrid();
        }

        public void SelectItem(ItemDefinitionSO item)
        {
            _selectedItem = item;
            UpdateSelectionHighlights();

            if (itemDetailUI != null)
            {
                itemDetailUI.ShowItem(item);
            }

            if (statComparisonUI != null)
            {
                statComparisonUI.ShowComparison(item as EquipmentDefinitionSO);
            }
        }

        public void RefreshGrid()
        {
            if (inventory == null || slotGridContainer == null || slotPrefab == null)
            {
                return;
            }

            IReadOnlyList<InventorySlot> allSlots = inventory.GetSlots();
            InventoryFilterMode filterMode = categoryFilter != null
                ? categoryFilter.CurrentFilter
                : InventoryFilterMode.All;

            // Kumpulkan slot yang ditampilkan berdasarkan filter
            List<InventorySlot> visibleSlots = new List<InventorySlot>(allSlots.Count);
            int usedCount = 0;

            for (int i = 0; i < allSlots.Count; i++)
            {
                InventorySlot slot = allSlots[i];
                if (!slot.IsEmpty)
                {
                    usedCount++;
                }

                if (filterMode == InventoryFilterMode.All)
                {
                    visibleSlots.Add(slot);
                }
                else if (!slot.IsEmpty && categoryFilter != null && categoryFilter.Matches(slot.ItemDefinition))
                {
                    visibleSlots.Add(slot);
                }
            }

            EnsureSlotPoolSize(visibleSlots.Count);

            // Reset seleksi jika item terpilih tidak lagi ada di inventory
            if (_selectedItem != null && !inventory.HasItem(_selectedItem))
            {
                _selectedItem = null;
            }

            for (int i = 0; i < _spawnedSlots.Count; i++)
            {
                InventorySlotUI slotUI = _spawnedSlots[i];
                if (i < visibleSlots.Count)
                {
                    slotUI.gameObject.SetActive(true);
                    InventorySlot data = visibleSlots[i];
                    bool equipped = !data.IsEmpty && IsItemCurrentlyEquipped(data.ItemDefinition);
                    bool selected = !data.IsEmpty && data.ItemDefinition == _selectedItem;
                    slotUI.Bind(data, equipped, selected, HandleSlotClicked);
                }
                else
                {
                    slotUI.gameObject.SetActive(false);
                }
            }

            if (capacityCounterText != null)
            {
                capacityCounterText.text = $"{usedCount} / {inventory.Capacity}";
            }

            if (itemDetailUI != null)
            {
                itemDetailUI.ShowItem(_selectedItem);
            }

            if (statComparisonUI != null)
            {
                statComparisonUI.ShowComparison(_selectedItem as EquipmentDefinitionSO);
            }
        }

        private void EnsureSlotPoolSize(int requiredCount)
        {
            while (_spawnedSlots.Count < requiredCount)
            {
                InventorySlotUI instance = Instantiate(slotPrefab, slotGridContainer);
                _spawnedSlots.Add(instance);
            }
        }

        private void HandleSlotClicked(InventorySlotUI clickedSlot)
        {
            if (clickedSlot == null || clickedSlot.ItemDefinition == null)
            {
                SelectItem(null);
                return;
            }

            SelectItem(clickedSlot.ItemDefinition);
        }

        private void UpdateSelectionHighlights()
        {
            for (int i = 0; i < _spawnedSlots.Count; i++)
            {
                InventorySlotUI slotUI = _spawnedSlots[i];
                if (slotUI.gameObject.activeSelf)
                {
                    slotUI.SetSelected(slotUI.ItemDefinition != null && slotUI.ItemDefinition == _selectedItem);
                }
            }
        }

        private bool IsItemCurrentlyEquipped(ItemDefinitionSO item)
        {
            if (item == null) return false;

            if (equipmentController != null)
            {
                if (item is WeaponDefinitionSO weapon && equipmentController.State.IsWeaponEquipped(weapon))
                {
                    return true;
                }

                if (item is ArmorDefinitionSO armor && equipmentController.EquippedArmor == armor)
                {
                    return true;
                }
            }

            if (artifactController != null && item is ArtifactDefinitionSO artifact)
            {
                return artifactController.IsArtifactEquipped(artifact);
            }

            return false;
        }
public void Bind(PlayerInventory targetInventory)
{
    if (inventory == targetInventory) return;
    if (isActiveAndEnabled && inventory != null) inventory.OnInventoryChanged -= RefreshGrid;
    inventory = targetInventory;
    if (isActiveAndEnabled && inventory != null) inventory.OnInventoryChanged += RefreshGrid;
    RefreshGrid();
}

    }
}
```

## `Assets/_Project/Scripts/UI/Inventory/ItemCategoryFilter.cs`

```csharp
using System;
using UnityEngine;
using UnityEngine.UI;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.UI.Inventory
{
    public enum InventoryFilterMode
    {
        All = 0,
        Weapon = 1,
        Armor = 2,
        Artifact = 3
    }

    public class ItemCategoryFilter : MonoBehaviour
    {
        [Header("Filter Buttons")]
        [SerializeField] private Button allButton;
        [SerializeField] private Button weaponButton;
        [SerializeField] private Button armorButton;
        [SerializeField] private Button artifactButton;

        [Header("Visual Highlight")]
        [SerializeField] private Color activeTabColor = new Color(0.92f, 0.78f, 0.42f, 1f);
        [SerializeField] private Color inactiveTabColor = new Color(0.25f, 0.25f, 0.28f, 1f);

        private InventoryFilterMode _currentFilter = InventoryFilterMode.All;

        public event Action<InventoryFilterMode> OnFilterChanged;

        public InventoryFilterMode CurrentFilter => _currentFilter;

        private void Awake()
        {
            if (allButton != null) allButton.onClick.AddListener(() => SetFilter(InventoryFilterMode.All));
            if (weaponButton != null) weaponButton.onClick.AddListener(() => SetFilter(InventoryFilterMode.Weapon));
            if (armorButton != null) armorButton.onClick.AddListener(() => SetFilter(InventoryFilterMode.Armor));
            if (artifactButton != null) artifactButton.onClick.AddListener(() => SetFilter(InventoryFilterMode.Artifact));
        }

        private void Start()
        {
            RefreshTabVisuals();
        }

        private void OnDestroy()
        {
            if (allButton != null) allButton.onClick.RemoveAllListeners();
            if (weaponButton != null) weaponButton.onClick.RemoveAllListeners();
            if (armorButton != null) armorButton.onClick.RemoveAllListeners();
            if (artifactButton != null) artifactButton.onClick.RemoveAllListeners();
        }

        public void SetFilter(InventoryFilterMode newFilter)
        {
            if (_currentFilter == newFilter)
            {
                return;
            }

            _currentFilter = newFilter;
            RefreshTabVisuals();
            OnFilterChanged?.Invoke(_currentFilter);
        }

        public bool Matches(ItemDefinitionSO item)
        {
            if (item == null)
            {
                return _currentFilter == InventoryFilterMode.All;
            }

            return _currentFilter switch
            {
                InventoryFilterMode.All => true,
                InventoryFilterMode.Weapon => item.Category == ItemCategory.Weapon,
                InventoryFilterMode.Armor => item.Category == ItemCategory.Armor,
                InventoryFilterMode.Artifact => item.Category == ItemCategory.Artifact,
                _ => true
            };
        }

        private void RefreshTabVisuals()
        {
            UpdateButtonColor(allButton, _currentFilter == InventoryFilterMode.All);
            UpdateButtonColor(weaponButton, _currentFilter == InventoryFilterMode.Weapon);
            UpdateButtonColor(armorButton, _currentFilter == InventoryFilterMode.Armor);
            UpdateButtonColor(artifactButton, _currentFilter == InventoryFilterMode.Artifact);
        }

        private void UpdateButtonColor(Button button, bool isActive)
        {
            if (button != null && button.targetGraphic != null)
            {
                button.targetGraphic.color = isActive ? activeTabColor : inactiveTabColor;
            }
        }
    }
}
```

## `Assets/_Project/Scripts/UI/Inventory/ItemDetailUI.cs`

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;

namespace TheLastSasak.UI.Inventory
{
    public class ItemDetailUI : MonoBehaviour
    {
        [Header("Domain Dependencies")]
        [SerializeField] private EquipmentTransactionHandler transactionHandler;
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private ArtifactController artifactController;
        [SerializeField] private InventoryFeedbackUI feedbackUI;

        [Header("Detail Views")]
        [SerializeField] private GameObject contentRoot;
        [SerializeField] private Image itemIconImage;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private TMP_Text categoryText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text equippedStatusText;

        [Header("Action Buttons")]
        [SerializeField] private Button primaryEquipButton;
        [SerializeField] private TMP_Text primaryEquipLabel;
        [SerializeField] private Button secondaryEquipButton;
        [SerializeField] private TMP_Text secondaryEquipLabel;
        [SerializeField] private Button unequipButton;

        private ItemDefinitionSO _currentItem;

        private void Awake()
        {
            if (transactionHandler == null) transactionHandler = FindFirstObjectByType<EquipmentTransactionHandler>();
            if (equipmentController == null) equipmentController = FindFirstObjectByType<EquipmentController>();
            if (artifactController == null) artifactController = FindFirstObjectByType<ArtifactController>();

            if (primaryEquipButton != null) primaryEquipButton.onClick.AddListener(HandlePrimaryEquipClick);
            if (secondaryEquipButton != null) secondaryEquipButton.onClick.AddListener(HandleSecondaryEquipClick);
            if (unequipButton != null) unequipButton.onClick.AddListener(HandleUnequipClick);
        }

        private void OnDestroy()
        {
            if (primaryEquipButton != null) primaryEquipButton.onClick.RemoveAllListeners();
            if (secondaryEquipButton != null) secondaryEquipButton.onClick.RemoveAllListeners();
            if (unequipButton != null) unequipButton.onClick.RemoveAllListeners();
        }

        public void ShowItem(ItemDefinitionSO item)
        {
            _currentItem = item;

            if (item == null)
            {
                if (contentRoot != null) contentRoot.SetActive(false);
                return;
            }

            if (contentRoot != null) contentRoot.SetActive(true);

            if (itemIconImage != null)
            {
                Sprite displaySprite = item is ArtifactDefinitionSO art ? art.ArtifactVisual : item.Icon;
                itemIconImage.enabled = displaySprite != null;
                itemIconImage.sprite = displaySprite;
            }

            if (itemNameText != null)
            {
                itemNameText.text = item.DisplayName;
            }

            if (categoryText != null)
            {
                categoryText.text = item.Category.ToString().ToUpperInvariant();
            }

            if (descriptionText != null)
            {
                descriptionText.text = item is ArtifactDefinitionSO artifact
                    ? artifact.PassiveDescription
                    : item.Description;
            }

            ConfigureActionButtons(item);
        }

        private void ConfigureActionButtons(ItemDefinitionSO item)
        {
            SetButtonVisible(primaryEquipButton, false);
            SetButtonVisible(secondaryEquipButton, false);
            SetButtonVisible(unequipButton, false);

            if (equippedStatusText != null)
            {
                equippedStatusText.text = string.Empty;
            }

            if (item is WeaponDefinitionSO weapon && equipmentController != null)
            {
                WeaponSlotType equippedSlot = equipmentController.State.FindSlotOfWeapon(weapon);
                bool isEquipped = equippedSlot != WeaponSlotType.None;

                if (equippedStatusText != null)
                {
                    equippedStatusText.text = isEquipped ? $"Terpasang di Weapon {equippedSlot}" : string.Empty;
                }

                if (equippedSlot != WeaponSlotType.Slot1)
                {
                    SetButtonVisible(primaryEquipButton, true);
                    if (primaryEquipLabel != null) primaryEquipLabel.text = "Equip Slot 1";
                }

                if (equippedSlot != WeaponSlotType.Slot2)
                {
                    SetButtonVisible(secondaryEquipButton, true);
                    if (secondaryEquipLabel != null) secondaryEquipLabel.text = "Equip Slot 2";
                }

                SetButtonVisible(unequipButton, isEquipped);
            }
            else if (item is ArmorDefinitionSO armor && equipmentController != null)
            {
                bool isEquipped = equipmentController.EquippedArmor == armor;

                if (equippedStatusText != null)
                {
                    equippedStatusText.text = isEquipped ? "Terpasang di Armor Slot" : string.Empty;
                }

                SetButtonVisible(primaryEquipButton, !isEquipped);
                if (primaryEquipLabel != null) primaryEquipLabel.text = "Equip Armor";
                SetButtonVisible(unequipButton, isEquipped);
            }
            else if (item is ArtifactDefinitionSO artifact && artifactController != null)
            {
                int slotIndex = artifactController.FindSlotOfArtifact(artifact);
                bool isEquipped = slotIndex != -1;

                if (equippedStatusText != null)
                {
                    equippedStatusText.text = isEquipped ? $"Terpasang di Artifact Slot {slotIndex + 1}" : string.Empty;
                }

                if (slotIndex != 0)
                {
                    SetButtonVisible(primaryEquipButton, true);
                    if (primaryEquipLabel != null) primaryEquipLabel.text = "Equip Slot 1";
                }

                if (slotIndex != 1 && artifactController.SlotCount >= 2)
                {
                    SetButtonVisible(secondaryEquipButton, true);
                    if (secondaryEquipLabel != null) secondaryEquipLabel.text = "Equip Slot 2";
                }

                SetButtonVisible(unequipButton, isEquipped);
            }
        }

        private void HandlePrimaryEquipClick()
        {
            if (_currentItem == null) return;

            bool success = false;
            if (_currentItem is WeaponDefinitionSO && transactionHandler != null)
            {
                success = transactionHandler.TryEquipFromInventory(_currentItem, WeaponSlotType.Slot1);
            }
            else if (_currentItem is ArmorDefinitionSO && transactionHandler != null)
            {
                success = transactionHandler.TryEquipFromInventory(_currentItem);
            }
            else if (_currentItem is ArtifactDefinitionSO artifact && artifactController != null)
            {
                success = artifactController.TryEquipArtifact(0, artifact);
            }

            NotifyTransactionResult(success, $"{_currentItem.DisplayName} terpasang.", "Gagal memasang perlengkapan.");
        }

        private void HandleSecondaryEquipClick()
        {
            if (_currentItem == null) return;

            bool success = false;
            if (_currentItem is WeaponDefinitionSO && transactionHandler != null)
            {
                success = transactionHandler.TryEquipFromInventory(_currentItem, WeaponSlotType.Slot2);
            }
            else if (_currentItem is ArtifactDefinitionSO artifact && artifactController != null)
            {
                success = artifactController.TryEquipArtifact(1, artifact);
            }

            NotifyTransactionResult(success, $"{_currentItem.DisplayName} terpasang ke Slot 2.", "Gagal memasang perlengkapan.");
        }

        private void HandleUnequipClick()
        {
            if (_currentItem == null) return;

            bool success = false;
            if (_currentItem is WeaponDefinitionSO weapon && equipmentController != null)
            {
                WeaponSlotType slot = equipmentController.State.FindSlotOfWeapon(weapon);
                if (slot != WeaponSlotType.None)
                {
                    success = equipmentController.TryUnequipWeapon(slot);
                }
            }
            else if (_currentItem is ArmorDefinitionSO && equipmentController != null)
            {
                success = equipmentController.TryUnequipArmor();
            }
            else if (_currentItem is ArtifactDefinitionSO artifact && artifactController != null)
            {
                int slotIndex = artifactController.FindSlotOfArtifact(artifact);
                if (slotIndex != -1)
                {
                    success = artifactController.TryUnequipArtifact(slotIndex);
                }
            }

            NotifyTransactionResult(success, $"{_currentItem.DisplayName} dilepas.", "Tidak dapat melepas perlengkapan sekarang.");
        }

        private void NotifyTransactionResult(bool success, string successMsg, string failMsg)
        {
            if (feedbackUI == null) return;

            if (success)
            {
                feedbackUI.ShowInfo(successMsg);
            }
            else
            {
                feedbackUI.ShowWarning(failMsg);
            }
        }

        private static void SetButtonVisible(Button button, bool visible)
        {
            if (button != null)
            {
                button.gameObject.SetActive(visible);
            }
        }
    }
}
```

## `Assets/_Project/Scripts/UI/MainMenu/MainMenuUI.cs`

```csharp
using UnityEngine;

public class MainMenuUI : MonoBehaviour
{
    public void StartCombatTest()
    {
        GameManager.Instance?.StartGame();
    }

    public void StartForestRun()
    {
        GameManager.Instance?.StartForest();
    }

    public void OpenHub()
    {
        GameManager.Instance?.OpenHub();
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}

```

## `Assets/_Project/Scripts/Weapon/EquipmentController.cs`

```csharp
using System;
using UnityEngine;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Player.Stats;
namespace TheLastSasak.Items.Equipment
{
    public class EquipmentController : MonoBehaviour
    {
        [Header("Initial Loadout (Optional)")]
        [SerializeField] private WeaponDefinitionSO initialWeaponSlot1;
        [SerializeField] private WeaponDefinitionSO initialWeaponSlot2;
        [SerializeField] private ArmorDefinitionSO initialArmor;

        [Header("Scene-Authored Weapon Visuals")]
        [SerializeField] private GameObject weaponSlot1Visual;
        [SerializeField] private GameObject weaponSlot2Visual;

        [Header("Armor Visual")]
        [SerializeField] private Renderer armorRenderer;

        [Header("Legacy Fallback")]
        [SerializeField] private AttackDefinitionSO[] loadout;

        private readonly PlayerEquipmentState state = new PlayerEquipmentState();

        private PlayerStatController statController;
        private PlayerActionController actionController;
        private Animator animator;
        private RuntimeAnimatorController defaultAnimatorController;
        private Material defaultArmorMaterial;

        public PlayerEquipmentState State => state;
        public WeaponDefinitionSO WeaponSlot1 => state.WeaponSlot1;
        public WeaponDefinitionSO WeaponSlot2 => state.WeaponSlot2;
        public WeaponDefinitionSO ActiveWeapon => state.GetActiveWeapon();
        public WeaponSlotType ActiveWeaponSlot => state.ActiveWeaponSlot;
        public ArmorDefinitionSO EquippedArmor => state.EquippedArmor;
        public AttackDefinitionSO[] Loadout => loadout;

        public event Action<WeaponSlotType, WeaponDefinitionSO> OnWeaponEquipped;
        public event Action<WeaponSlotType, WeaponDefinitionSO> OnWeaponUnequipped;
        public event Action<WeaponSlotType, WeaponDefinitionSO> OnWeaponSwitched;
        public event Action<ArmorDefinitionSO> OnArmorEquipped;
        public event Action<ArmorDefinitionSO> OnArmorUnequipped;
        public event Action OnEquipmentChanged;

        private void Awake()
        {
            statController = GetComponent<PlayerStatController>();
            actionController = GetComponent<PlayerActionController>();
            animator = GetComponentInChildren<Animator>();

            if (animator != null)
                defaultAnimatorController = animator.runtimeAnimatorController;

            if (armorRenderer != null)
                defaultArmorMaterial = armorRenderer.sharedMaterial;
        }

        private void Start()
        {
            if (state.WeaponSlot1 == null && initialWeaponSlot1 != null)
                state.SetWeapon(WeaponSlotType.Slot1, initialWeaponSlot1);

            if (state.WeaponSlot2 == null && initialWeaponSlot2 != null)
                state.SetWeapon(WeaponSlotType.Slot2, initialWeaponSlot2);

            if (state.ActiveWeaponSlot == WeaponSlotType.None)
            {
                if (state.WeaponSlot1 != null)
                    state.SetActiveWeaponSlot(WeaponSlotType.Slot1);
                else if (state.WeaponSlot2 != null)
                    state.SetActiveWeaponSlot(WeaponSlotType.Slot2);
            }

            if (state.EquippedArmor == null && initialArmor != null)
                state.SetArmor(initialArmor);

            RefreshPresentationAndStats();
        }

        public bool TryEquipWeapon(WeaponSlotType slot, WeaponDefinitionSO weapon)
        {
            if (weapon == null || (slot != WeaponSlotType.Slot1 && slot != WeaponSlotType.Slot2))
                return false;

            if (!CanModifyEquipment())
                return false;

            state.SetWeapon(slot, weapon);
            OnWeaponEquipped?.Invoke(slot, weapon);

            if (state.ActiveWeaponSlot == WeaponSlotType.None)
            {
                state.SetActiveWeaponSlot(slot);
                OnWeaponSwitched?.Invoke(slot, weapon);
            }

            RefreshPresentationAndStats();
            OnEquipmentChanged?.Invoke();
            return true;
        }

        public bool TryUnequipWeapon(WeaponSlotType slot)
        {
            if (!CanModifyEquipment())
                return false;

            ForceUnequipWeapon(slot);
            return true;
        }

        public void ForceUnequipWeapon(WeaponSlotType slot)
        {
            if (slot != WeaponSlotType.Slot1 && slot != WeaponSlotType.Slot2)
                return;

            WeaponDefinitionSO currentWeapon = state.GetWeapon(slot);
            if (currentWeapon == null)
                return;

            state.SetWeapon(slot, null);
            OnWeaponUnequipped?.Invoke(slot, currentWeapon);

            if (state.ActiveWeaponSlot == slot)
            {
                WeaponSlotType fallbackSlot = slot == WeaponSlotType.Slot1
                    ? WeaponSlotType.Slot2
                    : WeaponSlotType.Slot1;

                WeaponSlotType nextActive = state.GetWeapon(fallbackSlot) != null
                    ? fallbackSlot
                    : WeaponSlotType.None;

                state.SetActiveWeaponSlot(nextActive);
                OnWeaponSwitched?.Invoke(state.ActiveWeaponSlot, state.GetActiveWeapon());
            }

            RefreshPresentationAndStats();
            OnEquipmentChanged?.Invoke();
        }

        public bool TrySwitchWeaponSlot(WeaponSlotType targetSlot)
        {
            if (targetSlot != WeaponSlotType.Slot1 && targetSlot != WeaponSlotType.Slot2)
                return false;

            if (state.ActiveWeaponSlot == targetSlot)
                return false;

            if (state.GetWeapon(targetSlot) == null)
                return false;

            if (!CanModifyEquipment())
                return false;

            state.SetActiveWeaponSlot(targetSlot);
            RefreshPresentationAndStats();
            OnWeaponSwitched?.Invoke(targetSlot, state.GetActiveWeapon());
            OnEquipmentChanged?.Invoke();
            return true;
        }

        public bool TrySwitchWeaponSlot(int zeroBasedSlotIndex)
        {
            WeaponSlotType targetSlot = zeroBasedSlotIndex switch
            {
                0 => WeaponSlotType.Slot1,
                1 => WeaponSlotType.Slot2,
                _ => WeaponSlotType.None
            };
            return TrySwitchWeaponSlot(targetSlot);
        }

        public bool TryToggleWeaponSlot()
        {
            WeaponSlotType nextSlot = state.ActiveWeaponSlot == WeaponSlotType.Slot1
                ? WeaponSlotType.Slot2
                : WeaponSlotType.Slot1;

            return TrySwitchWeaponSlot(nextSlot);
        }

        public bool TryEquipArmor(ArmorDefinitionSO armor)
        {
            if (armor == null || !CanModifyEquipment())
                return false;

            state.SetArmor(armor);
            RefreshPresentationAndStats();
            OnArmorEquipped?.Invoke(armor);
            OnEquipmentChanged?.Invoke();
            return true;
        }

        public bool TryUnequipArmor()
        {
            if (!CanModifyEquipment())
                return false;

            ForceUnequipArmor();
            return true;
        }

        public void ForceUnequipArmor()
        {
            ArmorDefinitionSO previousArmor = state.EquippedArmor;
            if (previousArmor == null)
                return;

            state.SetArmor(null);
            RefreshPresentationAndStats();
            OnArmorUnequipped?.Invoke(previousArmor);
            OnEquipmentChanged?.Invoke();
        }

        public void RestoreEquipmentState(
            WeaponDefinitionSO slot1,
            WeaponDefinitionSO slot2,
            WeaponSlotType activeSlot,
            ArmorDefinitionSO armor)
        {
            state.Clear();

            if (slot1 != null)
            {
                state.SetWeapon(WeaponSlotType.Slot1, slot1);
                OnWeaponEquipped?.Invoke(WeaponSlotType.Slot1, slot1);
            }

            if (slot2 != null && slot2 != slot1)
            {
                state.SetWeapon(WeaponSlotType.Slot2, slot2);
                OnWeaponEquipped?.Invoke(WeaponSlotType.Slot2, slot2);
            }

            if (armor != null)
            {
                state.SetArmor(armor);
                OnArmorEquipped?.Invoke(armor);
            }

            if (state.GetWeapon(activeSlot) != null)
                state.SetActiveWeaponSlot(activeSlot);
            else if (state.WeaponSlot1 != null)
                state.SetActiveWeaponSlot(WeaponSlotType.Slot1);
            else if (state.WeaponSlot2 != null)
                state.SetActiveWeaponSlot(WeaponSlotType.Slot2);
            else
                state.SetActiveWeaponSlot(WeaponSlotType.None);

            RefreshPresentationAndStats();
            OnWeaponSwitched?.Invoke(state.ActiveWeaponSlot, state.GetActiveWeapon());
            OnEquipmentChanged?.Invoke();
        }

        private bool CanModifyEquipment()
        {
            return actionController == null || actionController.CanSwitchWeapon();
        }

        private void RefreshPresentationAndStats()
        {
            ApplyWeaponPresentation();
            ApplyArmorPresentation();
            statController?.RecalculateStats();
        }

        private void ApplyWeaponPresentation()
        {
            if (weaponSlot1Visual != null)
                weaponSlot1Visual.SetActive(state.ActiveWeaponSlot == WeaponSlotType.Slot1 && state.WeaponSlot1 != null);

            if (weaponSlot2Visual != null)
                weaponSlot2Visual.SetActive(state.ActiveWeaponSlot == WeaponSlotType.Slot2 && state.WeaponSlot2 != null);

            WeaponDefinitionSO active = state.GetActiveWeapon();

            if (animator != null)
            {
                animator.runtimeAnimatorController = (active != null && active.AnimatorOverride != null)
                    ? active.AnimatorOverride
                    : defaultAnimatorController;
            }

            if (active != null && active.ComboChain != null && active.ComboChain.Count > 0)
            {
                loadout = System.Linq.Enumerable.ToArray(active.ComboChain);
            }
        }

        private void ApplyArmorPresentation()
        {
            if (armorRenderer == null)
                return;

            if (state.EquippedArmor != null && state.EquippedArmor.ArmorMaterial != null)
                armorRenderer.sharedMaterial = state.EquippedArmor.ArmorMaterial;
            else if (defaultArmorMaterial != null)
                armorRenderer.sharedMaterial = defaultArmorMaterial;
        }
        private IItemOwnershipQuery ownershipQuery;

public void SetOwnershipQuery(IItemOwnershipQuery query)
{
    ownershipQuery = query;
}
    }
}
```

## `Assets/_Project/Scripts/Weapon/Projectile.cs`

```csharp
using UnityEngine;

public class Projectile : MonoBehaviour, IParryable, IPoolable
{
    public float Speed = 10f;
    public float Damage = 8f;
    public float Life = 4f;
    public float DeflectSpeedMultiplier = 1.45f;
    public float DeflectDamageMultiplier = 1.5f;
    public GameObject Owner;
    public bool FromPlayer;

    public PoolLeaseId CurrentLeaseId { get; private set; }

    private Vector3 _direction;
    private float _currentSpeed;
    private float _age;
    private bool _spent;
    private Collider _col;
    private TrailRenderer _trail;

    private void Awake()
    {
        _col = GetComponent<Collider>();
        if (_col != null)
            _col.isTrigger = true;
        _trail = GetComponentInChildren<TrailRenderer>(true);
    }

    public void OnRentFromPool(PoolLeaseId leaseId)
    {
        CurrentLeaseId = leaseId;
        _age = 0f;
        _spent = false;
        if (_trail != null)
            _trail.Clear();
    }

    public void OnReturnToPool()
    {
        CurrentLeaseId = default;
        Owner = null;
        FromPlayer = false;
        _spent = true;
        _age = 0f;
        if (_trail != null)
            _trail.Clear();
    }

    public void Launch(Vector3 dir, GameObject owner, bool fromPlayer, float damage)
    {
        _direction = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
        Owner = owner;
        FromPlayer = fromPlayer;
        Damage = damage;
        _currentSpeed = Speed;
        _age = 0f;
        _spent = false;

        if (_trail != null)
            _trail.Clear();

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
    }

    private void Update()
    {
        if (_spent)
            return;

        transform.position += _direction * _currentSpeed * Time.deltaTime;
        if (_direction.sqrMagnitude > 0.01f)
            transform.forward = _direction;

        _age += Time.deltaTime;
        if (_age >= Life)
            Despawn();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_spent || other == null)
            return;

        if (Owner != null && (other.gameObject == Owner || other.transform.IsChildOf(Owner.transform)))
            return;

        int envLayer = GameplayLayers.Environment;
        if (envLayer >= 0 && other.gameObject.layer == envLayer && !other.isTrigger)
        {
            Despawn();
            return;
        }

        if (!FromPlayer)
        {
            Health health = other.GetComponentInParent<Health>();
            if (health != null && health.CompareTag("Player"))
            {
                DamageInfo info = DamageInfo.Create(Damage, gameObject);
                info.CanBeParried = true;
                DamageResult result = CombatSystem.Instance != null
                    ? CombatSystem.Instance.ApplyDamage(health, info)
                    : health.TakeDamage(info);

                if (result.Outcome == DamageOutcome.Parried)
                    return;

                Despawn();
            }
            return;
        }

        Health enemyHealth = other.GetComponentInParent<Health>();
        if (other.CompareTag("Enemy") || (enemyHealth != null && !enemyHealth.CompareTag("Player")))
        {
            DamageInfo info = DamageInfo.Create(Damage, Owner != null ? Owner : gameObject, false);
            info.Stagger = 15f;
            CombatSystem.Instance?.ApplyDamage(other, info);
            Despawn();
        }
    }

    public void OnParried(Transform parrySource)
    {
        if (_spent)
            return;

        GameObject originalShooter = Owner;
        FromPlayer = true;
        Owner = parrySource != null ? parrySource.gameObject : Owner;
        Damage *= DeflectDamageMultiplier;
        _currentSpeed = Speed * DeflectSpeedMultiplier;
        _spent = false;
        _age = 0f;

        if (parrySource != null)
        {
            PlayerFacingController facing = parrySource.GetComponent<PlayerFacingController>();
            if (facing != null)
            {
                _direction = facing.GetAimDirection();
            }
            else if (originalShooter != null)
            {
                Vector3 toShooter = originalShooter.transform.position - transform.position;
                toShooter.y = 0f;
                _direction = toShooter.sqrMagnitude > 0.01f ? toShooter.normalized : -_direction;
            }
            else
            {
                _direction = -_direction;
            }
        }
        else
        {
            _direction = -_direction;
        }
    }

    private void Despawn()
    {
        if (_spent)
            return;

        _spent = true;
        Owner = null;
        FromPlayer = false;

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.Release(gameObject);
        else
            gameObject.SetActive(false);
    }
}
```

## `Assets/_Project/Scripts/World/GeneratedMapData.cs`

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

## `Assets/_Project/Scripts/World/Generation/RoomGraph.cs`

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

## `Assets/_Project/Scripts/World/Generation/RoomGraphGenerator.cs`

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

## `Assets/_Project/Scripts/World/Generation/RunMapGenerator.cs`

```csharp
using UnityEngine;
using Unity.AI.Navigation;

// Generator ini tidak membuat geometri. Pasang RoomController di scene, lalu isi ExampleRooms.
public class RunMapGenerator : MonoBehaviour
{
    public MapGenerationConfigSO Config;
    public RoomGraph Graph { get; private set; }

    public RoomGraph Generate(Transform parent)
    {
        Graph = new RoomGraph();
        RoomController[] rooms = parent != null
            ? parent.GetComponentsInChildren<RoomController>(true)
            : GetComponentsInChildren<RoomController>(true);

        for (int i = 0; i < rooms.Length; i++)
        {
            RoomController room = rooms[i];
            if (room == null)
                continue;

            RoomType type = i == 0 ? RoomType.Start : (i == rooms.Length - 1 ? RoomType.Boss : RoomType.Combat);
            RoomPlacement placement = Graph.Add(Vector2Int.up * i, type);
            placement.WorldPosition = room.transform.position;
            placement.Controller = room;
        }

        return Graph;
    }

    public bool AllReachable()
    {
        return Graph != null && Graph.Rooms.Count > 0;
    }

    public void BakeNavMesh()
    {
        NavMeshSurface surface = GetComponent<NavMeshSurface>();
        if (surface != null)
            surface.BuildNavMesh();
    }
}

```

## `Assets/_Project/Scripts/World/Interactable.cs`

```csharp
using UnityEngine;
using UnityEngine.Events;

public class Interactable : MonoBehaviour
{
    public string Prompt = "Interact";
    public UnityEvent OnInteract;

    public void Interact()
    {
        OnInteract?.Invoke();
    }
}

```

## `Assets/_Project/Scripts/World/MapValidator.cs`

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

## `Assets/_Project/Scripts/World/Rooms/EnemySpawnPoint.cs`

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

## `Assets/_Project/Scripts/World/Rooms/RoomConnector.cs`

```csharp
using UnityEngine;

public enum ConnectorSocketType
{
    Standard,
    BossGate,
    RewardDoor
}

public class RoomConnector : MonoBehaviour
{
    [Header("Connector Metadata")]
    public ConnectorSocketType SocketType = ConnectorSocketType.Standard;
    public float OpeningWidth = 5f;
    public float OpeningHeight = 4f;

    [Header("Socket Visual & Collision Toggle")]
    [Tooltip("Aktif saat connector tersambung ke ruangan lain di graph.")]
    public GameObject OpenFrame;

    [Tooltip("Aktif saat connector tidak dipakai (menutup lubang ke void).")]
    public GameObject ClosedWall;

    [Tooltip("Opsional: Gerbang yang terkunci saat encounter ruangan aktif.")]
    public GameObject CombatGate;

    public bool IsConnected { get; private set; }
    public RoomConnector ConnectedPartner { get; private set; }
    public RoomController OwnerRoom { get; private set; }

    private void Awake()
    {
        OwnerRoom = GetComponentInParent<RoomController>();
    }

    /// <summary>
    /// Menghitung arah mata angin dunia berdasarkan arah transform.forward saat ini
    /// (otomatis memperhitungkan rotasi ruangan 0/90/180/270 derajat).
    /// </summary>
    public Direction GetWorldDirection()
    {
        Vector3 fwd = transform.forward;
        if (Mathf.Abs(fwd.x) > Mathf.Abs(fwd.z))
            return fwd.x >= 0f ? Direction.East : Direction.West;

        return fwd.z >= 0f ? Direction.North : Direction.South;
    }

    public bool IsCompatibleWith(RoomConnector other)
    {
        if (other == null || other == this)
            return false;

        if (SocketType != other.SocketType)
            return false;

        // Arah forward harus saling berhadapan (dot product mendekati -1)
        float facingDot = Vector3.Dot(transform.forward.normalized, other.transform.forward.normalized);
        return facingDot <= -0.95f;
    }

    public void SetConnected(RoomConnector partner)
    {
        IsConnected = partner != null;
        ConnectedPartner = partner;
        ApplySocketVisuals();
    }

    public void ResetConnection()
    {
        IsConnected = false;
        ConnectedPartner = null;
        ApplySocketVisuals();
        SetCombatGateLocked(false);
    }

    public void ApplySocketVisuals()
    {
        if (OpenFrame != null)
            OpenFrame.SetActive(IsConnected);

        if (ClosedWall != null)
            ClosedWall.SetActive(!IsConnected);
    }

    public void SetCombatGateLocked(bool locked)
    {
        if (CombatGate != null)
            CombatGate.SetActive(IsConnected && locked);
    }

    private void OnDrawGizmos()
    {
        Vector3 pos = transform.position;
        Vector3 fwd = transform.forward.normalized;
        Vector3 right = transform.right.normalized;

        // Warna hijau jika aktif/valid, kuning jika belum tersambung di scene
        Gizmos.color = IsConnected ? Color.green : new Color(1f, 0.75f, 0.1f, 0.95f);

        // Gambar bingkai bukaan doorway (Width x Height)
        float halfW = OpeningWidth * 0.5f;
        Vector3 bl = pos - right * halfW;
        Vector3 br = pos + right * halfW;
        Vector3 tl = bl + Vector3.up * OpeningHeight;
        Vector3 tr = br + Vector3.up * OpeningHeight;

        Gizmos.DrawLine(bl, br);
        Gizmos.DrawLine(br, tr);
        Gizmos.DrawLine(tr, tl);
        Gizmos.DrawLine(tl, bl);

        // Gambar panah arah keluar (+Z)
        Vector3 arrowStart = pos + Vector3.up * 0.5f;
        Vector3 arrowEnd = arrowStart + fwd * 2.5f;
        Gizmos.DrawLine(arrowStart, arrowEnd);
        Gizmos.DrawLine(arrowEnd, arrowEnd - fwd * 0.6f + right * 0.4f);
        Gizmos.DrawLine(arrowEnd, arrowEnd - fwd * 0.6f - right * 0.4f);
    }
}
```

## `Assets/_Project/Scripts/World/Rooms/RoomController.cs`

```csharp
using UnityEngine;

public enum RoomState
{
    Unvisited,
    ActiveCombat,
    Cleared,
    RewardReady
}

public enum ArenaLayoutArchetype
{
    Open,
    Pillar,
    Narrow,
    Arena
}

public class RoomController : MonoBehaviour
{
    [Header("Room Identity & Layout")]
    public RoomRole Role = RoomRole.Combat;
    public ArenaLayoutArchetype LayoutArchetype = ArenaLayoutArchetype.Open;

    [Header("Anchors & Encounter")]
    public Transform PlayerSpawn;
    public EnemySpawnPoint[] SpawnPoints;
    public EncounterCompositionSO CuratedComposition;
    public RoomModifierSO ActiveRoomModifier;

    [Header("Physical Traversal Trigger")]
    [Tooltip("Otomatis membuat BoxCollider trigger di dalam batas RoomFootprint jika belum ada.")]
    [SerializeField] private bool autoCreateEntryTrigger = true;
    [Tooltip("Jarak masuk dari tepi pintu agar CombatGate tidak menjepit Player di ambang pintu.")]
    [SerializeField] private float entryTriggerInset = 1.75f;

    public RoomState State { get; private set; } = RoomState.Unvisited;
    public bool Cleared => State == RoomState.Cleared || State == RoomState.RewardReady;
    public int NodeId { get; private set; } = -1;
    public bool IsMainPath { get; private set; } = true;
    public RoomConnector[] Connectors { get; private set; }

    private BoxCollider entryTrigger;
    private bool initializedFromGraph;

    private void Awake()
    {
        CacheComponents();
        EnsureEntryTrigger();
    }

    private void CacheComponents()
    {
        Connectors = GetComponentsInChildren<RoomConnector>(true);

        if (SpawnPoints == null || SpawnPoints.Length == 0)
            SpawnPoints = GetComponentsInChildren<EnemySpawnPoint>(true);
    }

    /// <summary>
    /// Dipanggil oleh RoomManager / WorldGenerationCoordinator setelah graph terpasang.
    /// </summary>
    public void InitializeFromGraph(RoomNodeData nodeData)
    {
        CacheComponents();
        EnsureEntryTrigger();

        if (nodeData == null)
            return;

        initializedFromGraph = true;
        NodeId = nodeData.NodeId;
        Role = nodeData.Role;
        IsMainPath = nodeData.IsMainPath;

        if (nodeData.AssignedRoomDef != null)
            LayoutArchetype = nodeData.AssignedRoomDef.LayoutArchetype;

        if (nodeData.AssignedEncounter != null)
            CuratedComposition = nodeData.AssignedEncounter;

        // Ruang Start langsung Cleared agar gerbang tidak terkunci saat spawn
        if (Role == RoomRole.Start)
        {
            State = RoomState.Cleared;
            SetAllCombatGatesLocked(false);
        }
        else
        {
            State = RoomState.Unvisited;
            SetAllCombatGatesLocked(false);
        }
    }

    private void EnsureEntryTrigger()
    {
        if (!autoCreateEntryTrigger || entryTrigger != null)
            return;

        // Cari trigger collider yang sudah ada di root jika desainer memasangnya manual
        BoxCollider[] existingBoxes = GetComponents<BoxCollider>();
        for (int i = 0; i < existingBoxes.Length; i++)
        {
            if (existingBoxes[i].isTrigger)
            {
                entryTrigger = existingBoxes[i];
                return;
            }
        }

        RoomFootprint footprint = GetComponent<RoomFootprint>();
        if (footprint == null)
            return;

        float totalW = footprint.WidthCells * RoomFootprint.CellSize;
        float totalD = footprint.DepthCells * RoomFootprint.CellSize;
        float inset = Mathf.Min(entryTriggerInset, Mathf.Min(totalW, totalD) * 0.25f);

        entryTrigger = gameObject.AddComponent<BoxCollider>();
        entryTrigger.isTrigger = true;
        entryTrigger.center = new Vector3(totalW * 0.5f, 2.0f, totalD * 0.5f);
        entryTrigger.size = new Vector3(
            Mathf.Max(2f, totalW - (inset * 2f)),
            4.0f,
            Mathf.Max(2f, totalD - (inset * 2f))
        );
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null || !other.CompareTag("Player"))
            return;

        HandlePlayerEntered(other.transform);
    }

    public void HandlePlayerEntered(Transform playerTransform)
    {
        GameEvents.RaiseRoomEntered(this);

        if (State != RoomState.Unvisited)
            return;

        if (ShouldTriggerCombatOnEnter())
        {
            State = RoomState.ActiveCombat;
            SetAllCombatGatesLocked(true);

            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.NotifyCombatRoomEntered(this, playerTransform);
            }
            else
            {
                RoomEncounterController fallbackEncounter = FindFirstObjectByType<RoomEncounterController>();
                if (fallbackEncounter != null)
                {
                    if (fallbackEncounter.Player == null)
                        fallbackEncounter.Player = playerTransform;
                    fallbackEncounter.StartEncounter(this);
                }
            }
            return;
        }

        if (Role == RoomRole.Reward)
        {
            State = RoomState.RewardReady;
            return;
        }

        State = RoomState.Cleared;
    }

    /// <summary>
    /// Dipanggil oleh RoomEncounterController saat gelombang musuh dimulai.
    /// </summary>
    public void BeginRoomEncounter(Transform player, int runDepth)
    {
        if (Cleared)
            return;

        State = RoomState.ActiveCombat;
        SetAllCombatGatesLocked(true);
    }

    /// <summary>
    /// Dipanggil saat seluruh musuh di ruangan ini dikalahkan.
    /// </summary>
    public void CompleteRoomEncounter()
    {
        if (Cleared)
            return;

        State = RoomState.Cleared;
        SetAllCombatGatesLocked(false);
    }

    public void SetAllCombatGatesLocked(bool locked)
    {
        if (Connectors == null)
            return;

        for (int i = 0; i < Connectors.Length; i++)
        {
            RoomConnector conn = Connectors[i];
            if (conn == null || !conn.IsConnected)
                continue;

            conn.SetCombatGateLocked(locked);

            // Kunci juga CombatGate milik ruangan tetangga yang terhubung pada pintu ini
            if (conn.ConnectedPartner != null)
                conn.ConnectedPartner.SetCombatGateLocked(locked);
        }
    }

    private bool ShouldTriggerCombatOnEnter()
    {
        if (!initializedFromGraph)
        {
            // Mode legacy / standalone scene: cek apakah ada encounter atau spawn point
            return (CuratedComposition != null && CuratedComposition.Enemies.Count > 0) ||
                   (SpawnPoints != null && SpawnPoints.Length > 0);
        }

        if (Role == RoomRole.Combat || Role == RoomRole.Elite)
            return true;

        // Izinkan Exit room memiliki encounter penjaga jika di-assign CuratedComposition
        if (Role == RoomRole.Exit && CuratedComposition != null && CuratedComposition.Enemies.Count > 0)
            return true;

        return false;
    }
}
```

## `Assets/_Project/Scripts/World/Rooms/RoomEncounterController.cs`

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

## `Assets/_Project/Scripts/World/Rooms/RoomExit.cs`

```csharp
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class RoomExit : MonoBehaviour
{
    [Header("Activation Rules")]
    [Tooltip("Jika true, Player harus menekan tombol interaksi di dalam zona Exit.")]
    public bool RequireInteractInput = false;
    public KeyCode InteractKey = KeyCode.E;

    [Tooltip("Jika true, semua ruangan Combat di jalur utama harus Cleared sebelum Exit terbuka.")]
    public bool RequireAllMainPathCleared = true;

    [Header("Visual State Feedback (Optional)")]
    public GameObject LockedVisual;
    public GameObject UnlockedVisual;

    public bool IsPlayerInRange { get; private set; }
    public bool IsExitUnlocked { get; private set; }

    private RoomController ownerRoom;
    private bool triggered;

    private void Awake()
    {
        ownerRoom = GetComponentInParent<RoomController>();

        Collider col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    private void OnEnable()
    {
        triggered = false;
        IsPlayerInRange = false;
        GameEvents.OnRoomInstanceCleared += HandleAnyRoomCleared;
        GameEvents.OnRoomEntered += HandleAnyRoomEntered;
        RefreshExitAvailability();
    }

    private void OnDisable()
    {
        GameEvents.OnRoomInstanceCleared -= HandleAnyRoomCleared;
        GameEvents.OnRoomEntered -= HandleAnyRoomEntered;
    }

    private void Update()
    {
        if (triggered || !IsPlayerInRange || !RequireInteractInput)
            return;

        if (!IsExitUnlocked)
        {
            RefreshExitAvailability();
            if (!IsExitUnlocked)
                return;
        }

        if (Input.GetKeyDown(InteractKey))
            ActivateExit();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered || other == null || !other.CompareTag("Player"))
            return;

        IsPlayerInRange = true;
        RefreshExitAvailability();

        if (!RequireInteractInput && IsExitUnlocked)
            ActivateExit();
    }

    private void OnTriggerExit(Collider other)
    {
        if (other == null || !other.CompareTag("Player"))
            return;

        IsPlayerInRange = false;
    }

    private void HandleAnyRoomCleared(RoomController _)
    {
        RefreshExitAvailability();
    }

    private void HandleAnyRoomEntered(RoomController _)
    {
        RefreshExitAvailability();
    }

    public void RefreshExitAvailability()
    {
        bool roomReady = ownerRoom == null || ownerRoom.Cleared;
        bool mainPathReady = !RequireAllMainPathCleared ||
                             RoomManager.Instance == null ||
                             RoomManager.Instance.AreAllMainPathCombatRoomsCleared();

        IsExitUnlocked = roomReady && mainPathReady;

        if (LockedVisual != null)
            LockedVisual.SetActive(!IsExitUnlocked);

        if (UnlockedVisual != null)
            UnlockedVisual.SetActive(IsExitUnlocked);
    }

    public void ActivateExit()
    {
        if (triggered || !IsExitUnlocked)
            return;

        triggered = true;

        if (RoomManager.Instance != null)
            RoomManager.Instance.AdvanceToNextDepth();
    }
}
```

## `Assets/_Project/Scripts/World/Rooms/RoomManager.cs`

```csharp
using System;
using UnityEngine;

public class RoomManager : MonoBehaviour
{
    public static RoomManager Instance { get; private set; }

    [Header("Scene References (Auto-Resolved if Empty)")]
    public WorldGenerationCoordinator WorldCoordinator;
    public RoomEncounterController EncounterController;

    [Header("Run Progression State")]
    [Min(1)] [SerializeField] private int startingRunDepth = 1;

    public int RunDepth { get; private set; } = 1;
    public RoomController CurrentRoom { get; private set; }
    public GeneratedMapData ActiveMap { get; private set; }

    public event Action<int> OnRunDepthChanged;
    public event Action<RoomController> OnActiveRoomChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        RunDepth = Mathf.Max(1, startingRunDepth);

        if (WorldCoordinator == null)
            WorldCoordinator = FindFirstObjectByType<WorldGenerationCoordinator>();

        if (EncounterController == null)
            EncounterController = FindFirstObjectByType<RoomEncounterController>();
    }

    private void OnEnable()
    {
        if (WorldCoordinator != null)
            WorldCoordinator.OnWorldGenerated += HandleWorldGenerated;

        GameEvents.OnRoomEntered += HandleRoomEntered;
        GameEvents.OnRoomInstanceCleared += HandleRoomInstanceCleared;
    }

    private void Start()
    {
        // Tangkap map jika WorldGenerationCoordinator sudah selesai generate di Start() lebih dulu
        if (WorldCoordinator != null && WorldCoordinator.CurrentMap != null && ActiveMap != WorldCoordinator.CurrentMap)
        {
            HandleWorldGenerated(WorldCoordinator.CurrentMap);
        }
    }

    private void OnDisable()
    {
        if (WorldCoordinator != null)
            WorldCoordinator.OnWorldGenerated -= HandleWorldGenerated;

        GameEvents.OnRoomEntered -= HandleRoomEntered;
        GameEvents.OnRoomInstanceCleared -= HandleRoomInstanceCleared;
    }

    private void HandleWorldGenerated(GeneratedMapData mapData)
    {
        ActiveMap = mapData;
        if (mapData == null)
            return;

        for (int i = 0; i < mapData.RoomList.Count; i++)
        {
            AssembledRoomInstance assembled = mapData.RoomList[i];
            if (assembled.Controller != null)
                assembled.Controller.InitializeFromGraph(assembled.NodeData);
        }

        if (mapData.StartRoom != null && mapData.StartRoom.Controller != null)
        {
            CurrentRoom = mapData.StartRoom.Controller;
            OnActiveRoomChanged?.Invoke(CurrentRoom);
        }
    }

    private void HandleRoomEntered(RoomController room)
    {
        if (room == null)
            return;

        if (CurrentRoom != room)
        {
            CurrentRoom = room;
            OnActiveRoomChanged?.Invoke(CurrentRoom);
        }
    }

    public void NotifyCombatRoomEntered(RoomController room, Transform playerTransform)
    {
        if (room == null || EncounterController == null)
            return;

        if (EncounterController.Player == null && playerTransform != null)
            EncounterController.Player = playerTransform;

        EncounterController.StartEncounter(room);
    }

    private void HandleRoomInstanceCleared(RoomController clearedRoom)
    {
        RoomController targetRoom = clearedRoom != null ? clearedRoom : CurrentRoom;
        if (targetRoom != null)
            targetRoom.CompleteRoomEncounter();
    }

    public bool AreAllMainPathCombatRoomsCleared()
    {
        if (ActiveMap == null)
            return true;

        for (int i = 0; i < ActiveMap.RoomList.Count; i++)
        {
            AssembledRoomInstance room = ActiveMap.RoomList[i];
            if (room.NodeData == null || !room.NodeData.IsMainPath)
                continue;

            if (room.NodeData.Role == RoomRole.Combat || room.NodeData.Role == RoomRole.Elite)
            {
                if (room.Controller != null && !room.Controller.Cleared)
                    return false;
            }
        }

        return true;
    }

    public void AdvanceToNextDepth()
    {
        RunDepth++;
        OnRunDepthChanged?.Invoke(RunDepth);

        if (WorldCoordinator != null)
        {
            WorldCoordinator.GenerateWorld();
        }
        else
        {
            Debug.Log($"[RoomManager] RunDepth meningkat ke {RunDepth} (mode non-prosedural).");
        }
    }

    public void ResetRun()
    {
        RunDepth = Mathf.Max(1, startingRunDepth);
        OnRunDepthChanged?.Invoke(RunDepth);

        if (WorldCoordinator != null)
            WorldCoordinator.GenerateWorld();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
```

## `Assets/_Project/Scripts/World/Rooms/RoomPlacementSolver.cs`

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
