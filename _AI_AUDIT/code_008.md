# code — Part 8


## `Assets/_Project/Scripts/Diagnostics/TLSDebugMenu.cs`

```csharp
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TheLastSasak.Diagnostics;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Catalog;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Items.Loot;
using TheLastSasak.Items.Modifiers;
using TheLastSasak.Player.Stats;
using TheLastSasak.Systems.Save;
using PlayerInventory = TheLastSasak.Items.Inventory.Inventory;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace TheLastSasak.Diagnostics
{
    public class TLSDebugMenu : MonoBehaviour
    {
        public static TLSDebugMenu Instance { get; private set; }

        [Header("Window & Input Settings")]
        [SerializeField] private Key toggleKey = Key.F1;
        [SerializeField] private bool startVisible = false;
        [SerializeField] private bool persistAcrossScenes = true;

        [Header("Optional Manual Databases (Auto-Filled in Editor)")]
        [SerializeField] private ItemCatalogSO itemCatalog;
        [SerializeField] private List<ItemDefinitionSO> allItems = new List<ItemDefinitionSO>();
        [SerializeField] private List<LootDefinitionSO> allLoots = new List<LootDefinitionSO>();
        [SerializeField] private List<CutsceneSequence> allCutscenes = new List<CutsceneSequence>();
        [SerializeField] private List<GameObject> enemyPrefabs = new List<GameObject>();

        // UI State
        private bool _isOpen;
        private int _selectedTab;
        private readonly string[] _tabNames = { "Player", "Items & Equip", "Combat & Enemy", "World & Scene", "System & Save" };
        private Rect _windowRect = new Rect(20, 20, 580, 700);
        private Vector2 _scrollPos;
        private string _searchQuery = "";
        private int _itemCategoryFilter;
        private readonly string[] _categoryFilters = { "All", "Weapon", "Armor", "Artifact", "Consumable", "Material" };
        private bool _showInventorySlots = true;
        private bool _showActiveModifiers = false;
        private bool _includeNonEnemyHealth = false;
        private string _statusLog = "Siap. Tekan F1 untuk toggle Debug Console.";

        // Cheats & Toggles
        private bool _godMode;
        private bool _infiniteStamina;
        private bool _oneHitKill;
        private bool _clickTeleportMode;
        private bool _hasSavedPosition;
        private Vector3 _savedPosition;
        private string _tpX = "0";
        private string _tpY = "0";
        private string _tpZ = "0";
        private int _customCurrencyAmount = 500;
        private int _customExpAmount = 250;
        private int _enemySpawnCounter;
        private float _deleteSaveConfirmUntil;

        // Cached Player References
        private GameObject _playerObj;
        private Health _playerHealth;
        private Component _playerStamina;
        private PlayerStatController _playerStats;
        private PlayerInventory _playerInventory;
        private EquipmentController _equipmentController;
        private EquipmentTransactionHandler _equipmentTransaction;
        private ArtifactController _artifactController;
        private LootDropController _lootDropController;

        // Cached Styles
        private GUIStyle _headerStyle;
        private GUIStyle _boxStyle;
        private GUIStyle _logStyle;
        private GUIStyle _mutedStyle;
        private bool _stylesInitialized;

        private const string DebugBuffSource = "tls_debug_buff";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (persistAcrossScenes)
            {
                DontDestroyOnLoad(gameObject);
            }

            _isOpen = startVisible;

#if UNITY_EDITOR
            AutoPopulateEditorAssets();
#endif
            MergeCatalogItems();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            RefreshPlayerReferences();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _enemySpawnCounter = 0;
            RefreshPlayerReferences();
            Log($"Scene dimuat: {scene.name}");
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
            {
                _isOpen = !_isOpen;
                if (_isOpen)
                {
                    RefreshPlayerReferences();
                    SyncTeleportInputsFromPlayer();
                }
            }

            // God Mode maintenance (termasuk proteksi terhadap serangan one-shot)
            if (_godMode)
            {
                if (_playerHealth == null) RefreshPlayerReferences();
                if (_playerHealth != null)
                {
                    if (_playerHealth.IsDead)
                    {
                        _playerHealth.ResetHealth();
                        _playerHealth.Heal(_playerHealth.MaxHealth);
                    }
                    else if (_playerHealth.CurrentHealth < _playerHealth.MaxHealth)
                    {
                        _playerHealth.Heal(_playerHealth.MaxHealth);
                    }
                }
            }

            // Infinite Stamina maintenance
            if (_infiniteStamina)
            {
                if (_playerStamina == null) RefreshPlayerReferences();
                RefillPlayerStamina(silent: true);
            }

            // One-Hit Kill: pantau musuh yang HP-nya berkurang dan langsung eliminasi
            if (_oneHitKill)
            {
                EnforceOneHitKill();
            }

            // Click-to-Teleport
            if (_clickTeleportMode && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                HandleClickTeleport();
            }
        }

        private void RefreshPlayerReferences()
        {
            _playerObj = GameObject.FindGameObjectWithTag("Player");
            if (_playerObj != null)
            {
                _playerHealth = _playerObj.GetComponentInChildren<Health>(true);
                _playerStats = _playerObj.GetComponentInChildren<PlayerStatController>(true);
                _playerInventory = _playerObj.GetComponentInChildren<PlayerInventory>(true);
                _equipmentController = _playerObj.GetComponentInChildren<EquipmentController>(true);
                _equipmentTransaction = _playerObj.GetComponentInChildren<EquipmentTransactionHandler>(true);
                _artifactController = _playerObj.GetComponentInChildren<ArtifactController>(true);
                _playerStamina = FindComponentByTypeName(_playerObj, "Stamina");
            }
            else
            {
                _playerHealth = null;
                _playerStamina = null;
                _playerStats = null;
                _playerInventory = null;
                _equipmentController = null;
                _equipmentTransaction = null;
                _artifactController = null;
            }

            if (_playerStats == null) _playerStats = FindFirstObjectByType<PlayerStatController>();
            if (_playerInventory == null) _playerInventory = FindFirstObjectByType<PlayerInventory>();
            if (_equipmentController == null) _equipmentController = FindFirstObjectByType<EquipmentController>();
            if (_equipmentTransaction == null) _equipmentTransaction = FindFirstObjectByType<EquipmentTransactionHandler>();
            if (_artifactController == null) _artifactController = FindFirstObjectByType<ArtifactController>();
            if (_lootDropController == null) _lootDropController = FindFirstObjectByType<LootDropController>();
        }

        private void MergeCatalogItems()
        {
            if (itemCatalog != null && itemCatalog.AllItems != null)
            {
                foreach (var item in itemCatalog.AllItems)
                {
                    if (item != null && !allItems.Contains(item))
                    {
                        allItems.Add(item);
                    }
                }
            }
            allItems = allItems.Where(i => i != null).OrderBy(i => i.Category).ThenBy(i => i.DisplayName).ToList();
        }

#if UNITY_EDITOR
        [ContextMenu("Auto-Populate All Project Assets")]
        private void AutoPopulateEditorAssets()
        {
            allItems.Clear();
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDefinitionSO", new[] { "Assets/_Project" });
            foreach (string guid in itemGuids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<ItemDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && !allItems.Contains(asset)) allItems.Add(asset);
            }

            allLoots.Clear();
            string[] lootGuids = AssetDatabase.FindAssets("t:LootDefinitionSO", new[] { "Assets/_Project" });
            foreach (string guid in lootGuids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<LootDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && !allLoots.Contains(asset)) allLoots.Add(asset);
            }

            allCutscenes.Clear();
            string[] csGuids = AssetDatabase.FindAssets("t:CutsceneSequence", new[] { "Assets/_Project" });
            foreach (string guid in csGuids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<CutsceneSequence>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && !allCutscenes.Contains(asset)) allCutscenes.Add(asset);
            }

            enemyPrefabs.Clear();
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" });
            foreach (string guid in prefabGuids)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go != null && (go.GetComponent<EnemyController>() != null || go.GetComponent<EnemyBrain>() != null || go.name.ToLower().Contains("enemy")))
                {
                    if (!enemyPrefabs.Contains(go)) enemyPrefabs.Add(go);
                }
            }
        }
#endif

        private void InitStyles()
        {
            if (_stylesInitialized) return;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 13,
                normal = { textColor = new Color(1f, 0.85f, 0.35f) }
            };

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(8, 8, 6, 6)
            };

            _logStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                wordWrap = true,
                normal = { textColor = new Color(0.65f, 1f, 0.75f) }
            };

            _mutedStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                normal = { textColor = new Color(0.75f, 0.75f, 0.75f) }
            };

            _stylesInitialized = true;
        }

        private void OnGUI()
        {
            if (!_isOpen) return;

            InitStyles();
            _windowRect.width = Mathf.Min(580f, Screen.width - 20f);
            _windowRect.height = Mathf.Min(700f, Screen.height - 20f);
            _windowRect.x = Mathf.Clamp(_windowRect.x, 10f, Mathf.Max(10f, Screen.width - _windowRect.width - 10f));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 10f, Mathf.Max(10f, Screen.height - _windowRect.height - 10f));
            _windowRect = GUI.Window(987654, _windowRect, DrawWindow, $"THE LAST SASAK — MASTER DEBUG MENU [{toggleKey}]");
        }

        private void DrawWindow(int windowId)
        {
            GUILayout.BeginHorizontal();
            _selectedTab = GUILayout.Toolbar(_selectedTab, _tabNames, GUILayout.Height(28));
            if (GUILayout.Button("X", GUILayout.Width(28), GUILayout.Height(28)))
            {
                _isOpen = false;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));
            switch (_selectedTab)
            {
                case 0: DrawPlayerTab(); break;
                case 1: DrawItemsAndEquipTab(); break;
                case 2: DrawCombatAndEnemyTab(); break;
                case 3: DrawWorldAndSceneTab(); break;
                case 4: DrawSystemAndSaveTab(); break;
            }
            GUILayout.EndScrollView();

            GUILayout.Space(4);
            GUILayout.BeginVertical(_boxStyle);
            GUILayout.Label($"> {_statusLog}", _logStyle);
            GUILayout.EndVertical();

            GUI.DragWindow(new Rect(0, 0, 10000, 24));
        }

        // =====================================================================
        // TAB 1: PLAYER & STATS
        // =====================================================================
        private void DrawPlayerTab()
        {
            if (_playerObj == null)
            {
                GUILayout.Label("Player dengan tag 'Player' tidak ditemukan di scene ini.");
                if (GUILayout.Button("Cari Ulang Player")) RefreshPlayerReferences();
                return;
            }

            GUILayout.Label("Survival & Cheats", _headerStyle);
            GUILayout.BeginVertical(_boxStyle);
            GUILayout.BeginHorizontal();
            bool newGod = GUILayout.Toggle(_godMode, " God Mode (Immortal)", GUILayout.Height(24));
            if (newGod != _godMode)
            {
                _godMode = newGod;
                Log($"God Mode: {(_godMode ? "AKTIF" : "NONAKTIF")}");
            }

            bool newInfStamina = GUILayout.Toggle(_infiniteStamina, " Infinite Stamina", GUILayout.Height(24));
            if (newInfStamina != _infiniteStamina)
            {
                _infiniteStamina = newInfStamina;
                Log($"Infinite Stamina: {(_infiniteStamina ? "AKTIF" : "NONAKTIF")}");
            }
            GUILayout.EndHorizontal();

            bool newClickTp = GUILayout.Toggle(_clickTeleportMode, " Click-to-Teleport (Klik Kiri di Ground)", GUILayout.Height(22));
            if (newClickTp != _clickTeleportMode)
            {
                _clickTeleportMode = newClickTp;
                Log($"Click-to-Teleport: {(_clickTeleportMode ? "AKTIF" : "NONAKTIF")}");
            }

            if (_playerHealth != null)
            {
                GUILayout.Space(2);
                GUILayout.Label($"HP: {_playerHealth.CurrentHealth:F1} / {_playerHealth.MaxHealth:F1} (Dead: {_playerHealth.IsDead})");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Full Heal"))
                {
                    if (_playerHealth.IsDead) _playerHealth.ResetHealth();
                    else _playerHealth.Heal(_playerHealth.MaxHealth);
                    Log("HP Player dipulihkan penuh.");
                }
                if (GUILayout.Button("Heal +25"))
                {
                    _playerHealth.Heal(25f);
                    Log("HP +25.");
                }
                if (GUILayout.Button("Damage -25"))
                {
                    _playerHealth.TakeDamage(DamageInfo.Create(25f, gameObject, false));
                    Log("Player menerima 25 damage.");
                }
                if (GUILayout.Button("Kill Player"))
                {
                    _godMode = false;
                    _playerHealth.TakeDamage(DamageInfo.Create(99999f, gameObject, false));
                    Log("Player dieliminasi.");
                }
                GUILayout.EndHorizontal();
            }

            if (_playerStamina != null)
            {
                GUILayout.Space(4);
                float curStam = ReadFloatMember(_playerStamina, "CurrentStamina", "Current", "Stamina", "Value");
                float maxStam = ReadFloatMember(_playerStamina, "MaxStamina", "Max", "Capacity");
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Stamina: {curStam:F1} / {maxStam:F1}");
                if (GUILayout.Button("Refill Stamina", GUILayout.Width(130)))
                {
                    RefillPlayerStamina(silent: false);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            GUILayout.Space(6);
            GUILayout.Label("Stat Modifiers & Live Stats", _headerStyle);
            GUILayout.BeginVertical(_boxStyle);
            if (_playerStats != null)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("+100 ATK")) AddDebugStatBuff(StatType.AttackDamage, ModifierOperation.Additive, 100f, "+100 ATK");
                if (GUILayout.Button("+50% AtkSpd")) AddDebugStatBuff(StatType.AttackSpeed, ModifierOperation.Multiplicative, 0.5f, "+50% Attack Speed");
                if (GUILayout.Button("+50% MoveSpd")) AddDebugStatBuff(StatType.MoveSpeed, ModifierOperation.Multiplicative, 0.5f, "+50% Move Speed");
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("+80% DmgRed")) AddDebugStatBuff(StatType.DamageReduction, ModifierOperation.Additive, 0.8f, "+80% Damage Reduction");
                if (GUILayout.Button("+500 Poise")) AddDebugStatBuff(StatType.PoiseResistance, ModifierOperation.Additive, 500f, "+500 Poise");
                if (GUILayout.Button("Reset Debug Buffs"))
                {
                    _playerStats.RemoveTemporaryModifiersBySource(DebugBuffSource);
                    Log("Semua Debug Stat Buff dihapus.");
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(4);
                GUILayout.Label(
                    $"MaxHP: {_playerStats.FinalMaxHealth:F0} | ATK: {_playerStats.FinalAttackDamage:F1} | AtkSpd: {_playerStats.FinalAttackSpeed:F2}x\n" +
                    $"MoveSpd: {_playerStats.FinalMoveSpeed:F1} | DmgRed: {_playerStats.FinalDamageReduction * 100f:F0}% | Poise: {_playerStats.FinalPoiseResistance:F0}\n" +
                    $"KnockbackRes: {_playerStats.FinalKnockbackResistance * 100f:F0}% | StaminaRegen: {_playerStats.FinalStaminaRegen:F1}/s");

                List<string> activeMods = GetActiveStatModifierSummaries(_playerStats);
                _showActiveModifiers = GUILayout.Toggle(_showActiveModifiers, $" Active Stat Modifiers ({activeMods.Count})", GUILayout.Height(20));
                if (_showActiveModifiers)
                {
                    if (activeMods.Count == 0)
                    {
                        GUILayout.Label("  Tidak ada modifier aktif.", _mutedStyle);
                    }
                    else
                    {
                        foreach (string modLine in activeMods)
                        {
                            GUILayout.Label($"  • {modLine}", _mutedStyle);
                        }
                    }
                }
            }
            else
            {
                GUILayout.Label("PlayerStatController tidak ditemukan pada Player.");
            }
            GUILayout.EndVertical();

            GUILayout.Space(6);
            GUILayout.Label("Position & Teleport", _headerStyle);
            GUILayout.BeginVertical(_boxStyle);
            Vector3 pos = _playerObj.transform.position;
            GUILayout.Label($"Koordinat Saat Ini: ({pos.x:F2}, {pos.y:F2}, {pos.z:F2})");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save Pos"))
            {
                _savedPosition = pos;
                _hasSavedPosition = true;
                SyncTeleportInputsFromPlayer();
                Log($"Posisi disimpan: {_savedPosition}");
            }
            GUI.enabled = _hasSavedPosition;
            if (GUILayout.Button("Load Pos"))
            {
                TeleportPlayer(_savedPosition);
                Log($"Teleport ke posisi tersimpan: {_savedPosition}");
            }
            GUI.enabled = true;
            if (GUILayout.Button("TP ke RoomExit"))
            {
                var exit = FindFirstObjectByType<RoomExit>();
                if (exit != null)
                {
                    TeleportPlayer(exit.transform.position + Vector3.up * 0.5f);
                    Log("Teleport ke RoomExit.");
                }
                else Log("RoomExit tidak ditemukan di scene.");
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUILayout.Label("X:", GUILayout.Width(16));
            _tpX = GUILayout.TextField(_tpX, GUILayout.Width(65));
            GUILayout.Label("Y:", GUILayout.Width(16));
            _tpY = GUILayout.TextField(_tpY, GUILayout.Width(65));
            GUILayout.Label("Z:", GUILayout.Width(16));
            _tpZ = GUILayout.TextField(_tpZ, GUILayout.Width(65));
            if (GUILayout.Button("Current", GUILayout.Width(62)))
            {
                SyncTeleportInputsFromPlayer();
            }
            if (GUILayout.Button("TP Koordinat"))
            {
                if (float.TryParse(_tpX, out float x) && float.TryParse(_tpY, out float y) && float.TryParse(_tpZ, out float z))
                {
                    Vector3 target = new Vector3(x, y, z);
                    TeleportPlayer(target);
                    Log($"Teleport ke koordinat: {target}");
                }
                else
                {
                    Log("Format koordinat X/Y/Z tidak valid.");
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        // =====================================================================
        // TAB 2: ITEMS, EQUIPMENT & ARTIFACTS
        // =====================================================================
        private void DrawItemsAndEquipTab()
        {
            GUILayout.Label("Active Equipment & Artifact Loadout", _headerStyle);
            GUILayout.BeginVertical(_boxStyle);

            if (_equipmentController != null)
            {
                var state = _equipmentController.State;
                string s1 = state.WeaponSlot1 != null ? state.WeaponSlot1.DisplayName : "Kosong";
                string s2 = state.WeaponSlot2 != null ? state.WeaponSlot2.DisplayName : "Kosong";
                string arm = state.EquippedArmor != null ? state.EquippedArmor.DisplayName : "Kosong";

                GUILayout.Label($"Active Slot: {state.ActiveWeaponSlot} | Slot 1: {s1} | Slot 2: {s2}");
                GUILayout.Label($"Armor: {arm}");

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Switch Weapon"))
                {
                    _equipmentController.TryToggleWeaponSlot();
                    Log("Switch weapon slot.");
                }
                if (GUILayout.Button("Unequip Wpn 1"))
                {
                    _equipmentController.TryUnequipWeapon(WeaponSlotType.Slot1);
                    Log("Weapon Slot 1 dilepas.");
                }
                if (GUILayout.Button("Unequip Wpn 2"))
                {
                    _equipmentController.TryUnequipWeapon(WeaponSlotType.Slot2);
                    Log("Weapon Slot 2 dilepas.");
                }
                if (GUILayout.Button("Unequip Armor"))
                {
                    _equipmentController.TryUnequipArmor();
                    Log("Armor dilepas.");
                }
                GUILayout.EndHorizontal();
            }

            if (_artifactController != null)
            {
                GUILayout.Space(4);
                GUILayout.BeginHorizontal();
                for (int i = 0; i < _artifactController.SlotCount; i++)
                {
                    var art = _artifactController.GetArtifactInSlot(i);
                    string label = art != null ? $"Slot {i}: {art.DisplayName} [X]" : $"Slot {i}: Kosong";
                    if (GUILayout.Button(label))
                    {
                        if (art != null)
                        {
                            _artifactController.TryUnequipArtifact(i);
                            Log($"Artefak slot {i} ({art.DisplayName}) dilepas.");
                        }
                    }
                }
                GUILayout.EndHorizontal();
            }

            if (_playerInventory != null)
            {
                GUILayout.Space(4);
                if (_playerInventory.Controller == null)
                {
                    GUILayout.Label("InventoryController belum terinisialisasi.");
                }
                else
                {
                    var rawSlots = _playerInventory.Controller.GetSlots();
                    int occupiedCount = CountOccupiedSlots(rawSlots);

                    GUILayout.BeginHorizontal();
                    _showInventorySlots = GUILayout.Toggle(
                        _showInventorySlots,
                        $" Inventory Slots ({occupiedCount} / {_playerInventory.Capacity} Terpakai)",
                        GUILayout.Height(22));
                    if (GUILayout.Button("Clear Inventory", GUILayout.Width(130)))
                    {
                        _playerInventory.Controller.ClearInventory();
                        Log("Inventory dikosongkan.");
                    }
                    GUILayout.EndHorizontal();

                    if (_showInventorySlots)
                    {
                        DrawInventorySlotsGrid(rawSlots);
                    }
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(6);
            GUILayout.Label($"Database Item ({allItems.Count})", _headerStyle);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Cari:", GUILayout.Width(35));
            _searchQuery = GUILayout.TextField(_searchQuery);
            if (GUILayout.Button("Clear", GUILayout.Width(50))) _searchQuery = "";
            GUILayout.EndHorizontal();

            _itemCategoryFilter = GUILayout.Toolbar(_itemCategoryFilter, _categoryFilters);
            GUILayout.Space(4);

            int shown = 0;
            foreach (var item in allItems)
            {
                if (item == null) continue;

                if (_itemCategoryFilter > 0 && (int)item.Category != (_itemCategoryFilter - 1))
                    continue;

                if (!string.IsNullOrWhiteSpace(_searchQuery))
                {
                    bool matchName = !string.IsNullOrEmpty(item.DisplayName) && item.DisplayName.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool matchId = !string.IsNullOrEmpty(item.ItemId) && item.ItemId.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!matchName && !matchId) continue;
                }

                shown++;
                int maxStack = GetItemMaxStack(item);
                string stackInfo = item.IsStackable ? $"MaxStack: {maxStack}" : "Non-Stackable (Max: 1)";

                GUILayout.BeginHorizontal(_boxStyle);
                GUILayout.Label($"[{item.Category}] {item.DisplayName}\n<size=10>{item.ItemId} | {stackInfo}</size>");
                GUILayout.FlexibleSpace();

                if (GUILayout.Button("+1", GUILayout.Width(34), GUILayout.Height(30)))
                {
                    GiveItemToPlayer(item, 1);
                }
                if (item.IsStackable)
                {
                    if (GUILayout.Button("+5", GUILayout.Width(34), GUILayout.Height(30)))
                    {
                        GiveItemToPlayer(item, 5);
                    }
                    if (maxStack > 1 && GUILayout.Button($"+{maxStack}", GUILayout.Width(44), GUILayout.Height(30)))
                    {
                        GiveItemToPlayer(item, maxStack);
                    }
                }

                if (item.Category == ItemCategory.Weapon)
                {
                    if (GUILayout.Button("Eq 1", GUILayout.Width(42), GUILayout.Height(30)))
                    {
                        GiveAndEquipWeaponToSlot(item, WeaponSlotType.Slot1);
                    }
                    if (GUILayout.Button("Eq 2", GUILayout.Width(42), GUILayout.Height(30)))
                    {
                        GiveAndEquipWeaponToSlot(item, WeaponSlotType.Slot2);
                    }
                }
                else if (item.Category == ItemCategory.Armor || item.Category == ItemCategory.Artifact)
                {
                    if (GUILayout.Button("Equip", GUILayout.Width(54), GUILayout.Height(30)))
                    {
                        GiveAndEquipItem(item);
                    }
                }
                GUILayout.EndHorizontal();
            }

            if (shown == 0)
            {
                GUILayout.Label("Tidak ada item yang cocok dengan filter.");
            }

            if (allLoots.Count > 0)
            {
                GUILayout.Space(8);
                GUILayout.Label($"Spawn World Loot ({allLoots.Count})", _headerStyle);
                foreach (var loot in allLoots)
                {
                    if (loot == null) continue;
                    string dropSummary = GetLootDropSummary(loot);
                    GUILayout.BeginHorizontal(_boxStyle);
                    GUILayout.Label($"{loot.GetDisplayLabel()} ({loot.LootId}){dropSummary}");
                    if (GUILayout.Button("Drop di Depan Player", GUILayout.Width(150)))
                    {
                        SpawnLootNearPlayer(loot);
                    }
                    GUILayout.EndHorizontal();
                }
            }
        }

        // =====================================================================
        // TAB 3: COMBAT & ENEMY
        // =====================================================================
        private void DrawCombatAndEnemyTab()
        {
            GUILayout.Label("Combat Cheats & Arena Tools", _headerStyle);
            GUILayout.BeginVertical(_boxStyle);

            GUILayout.BeginHorizontal();
            bool newOneHit = GUILayout.Toggle(_oneHitKill, " One-Hit Kill Mode (Musuh terluka langsung mati)", GUILayout.Height(24));
            if (newOneHit != _oneHitKill)
            {
                _oneHitKill = newOneHit;
                Log($"One-Hit Kill Mode: {(_oneHitKill ? "AKTIF" : "NONAKTIF")}");
            }
            _includeNonEnemyHealth = GUILayout.Toggle(_includeNonEnemyHealth, " Include Props/NPC", GUILayout.Width(145), GUILayout.Height(24));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Kill All Enemies", GUILayout.Height(28)))
            {
                int killed = DamageAllEnemies(999999f);
                Log($"Berhasil mengeliminasi {killed} target.");
            }
            if (GUILayout.Button("Damage All (-50)", GUILayout.Height(28)))
            {
                int hit = DamageAllEnemies(50f);
                Log($"Memberikan 50 damage ke {hit} target.");
            }
            if (GUILayout.Button("Stagger All", GUILayout.Height(28)))
            {
                int staggered = StaggerAllEnemies();
                Log($"Memicu Stagger ke {staggered} target.");
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Heal All Enemies"))
            {
                int healed = HealAllEnemies();
                Log($"Memulihkan HP {healed} target.");
            }
            if (GUILayout.Button("Spawn Test Hazard Zone"))
            {
                Vector3 spawnPos = _playerObj != null
                    ? _playerObj.transform.position + _playerObj.transform.forward * 3.5f
                    : Vector3.zero;
                ArenaHazardZone.Create(spawnPos, 2.5f, 10f, 5f, 0.75f, gameObject, GameplayLayers.PlayerMask);
                Log($"Hazard Zone muncul di {spawnPos}.");
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            if (enemyPrefabs.Count > 0)
            {
                GUILayout.Space(6);
                GUILayout.Label("Spawn Enemy Prefab", _headerStyle);
                GUILayout.BeginVertical(_boxStyle);
                foreach (var prefab in enemyPrefabs)
                {
                    if (prefab == null) continue;
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(prefab.name);
                    if (GUILayout.Button("Spawn Depan Player", GUILayout.Width(150)))
                    {
                        Vector3 pos = GetNextEnemySpawnPosition();
                        Instantiate(prefab, pos, Quaternion.identity);
                        Log($"Spawn musuh: {prefab.name} di {pos}");
                    }
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndVertical();
            }

            GUILayout.Space(6);
            GUILayout.Label("Active Enemies in Scene", _headerStyle);
            Health[] allHealths = FindObjectsByType<Health>(FindObjectsSortMode.None);
            int activeEnemyCount = 0;

            foreach (var h in allHealths)
            {
                if (!IsValidCombatTarget(h))
                    continue;

                activeEnemyCount++;
                float dist = _playerObj != null ? Vector3.Distance(_playerObj.transform.position, h.transform.position) : 0f;
                var stagger = h.GetComponent<StaggerComponent>() ?? h.GetComponentInParent<StaggerComponent>();
                string staggerText = "";
                if (stagger != null)
                {
                    float curStg = ReadFloatMember(stagger, "CurrentStagger", "Current", "Value", "Stagger");
                    float maxStg = ReadFloatMember(stagger, "MaxStagger", "Max", "Threshold", "Capacity");
                    staggerText = maxStg > 0f ? $" | Stg: {curStg:F0}/{maxStg:F0}" : $" | Stg: {curStg:F0}";
                }

                GUILayout.BeginHorizontal(_boxStyle);
                GUILayout.Label($"{h.gameObject.name} | HP: {h.CurrentHealth:F0}/{h.MaxHealth:F0}{staggerText} | {dist:F1}m");
                if (GUILayout.Button("Stagger", GUILayout.Width(60)))
                {
                    stagger?.Add(9999f);
                    Log($"Stagger: {h.gameObject.name}");
                }
                if (GUILayout.Button("Kill", GUILayout.Width(45)))
                {
                    ApplyDamageSafe(h.gameObject, 999999f);
                    Log($"Kill: {h.gameObject.name}");
                }
                GUILayout.EndHorizontal();
            }

            if (activeEnemyCount == 0)
            {
                GUILayout.Label("Tidak ada musuh hidup di scene saat ini.");
            }
        }

        // =====================================================================
        // TAB 4: WORLD, ROOMS, CUTSCENE & SCENES
        // =====================================================================
        private void DrawWorldAndSceneTab()
        {
            string activeSceneName = SceneManager.GetActiveScene().name;
            GUILayout.Label($"Scene Quick Switcher (Aktif: {activeSceneName})", _headerStyle);
            GUILayout.BeginVertical(_boxStyle);

            List<string> scenes = GetCombinedSceneList();
            int cols = 3;
            for (int i = 0; i < scenes.Count; i += cols)
            {
                GUILayout.BeginHorizontal();
                for (int j = 0; j < cols && (i + j) < scenes.Count; j++)
                {
                    string sceneName = scenes[i + j];
                    bool isCurrent = string.Equals(sceneName, activeSceneName, StringComparison.OrdinalIgnoreCase);
                    Color prevBg = GUI.backgroundColor;
                    if (isCurrent) GUI.backgroundColor = new Color(0.55f, 1f, 0.65f);

                    string btnLabel = isCurrent ? $"* {sceneName}" : sceneName;
                    if (GUILayout.Button(btnLabel))
                    {
                        LoadSceneSafe(sceneName);
                    }
                    GUI.backgroundColor = prevBg;
                }
                GUILayout.EndHorizontal();
            }

            if (GameManager.Instance != null)
            {
                GUILayout.Space(4);
                GUILayout.Label($"GameState: {GameManager.Instance.CurrentState} | RunId: {GameManager.Instance.CurrentRunId}");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Restart Run")) GameManager.Instance.RestartRun();
                if (GUILayout.Button("Force Victory")) GameManager.Instance.CompleteRunVictory();
                if (GUILayout.Button("State: InRun")) GameManager.Instance.SetState(GameState.InRun);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            GUILayout.Space(6);
            GUILayout.Label("Room & Encounter Controls", _headerStyle);
            GUILayout.BeginVertical(_boxStyle);
            if (GUILayout.Button("Force Clear Active Room Encounter", GUILayout.Height(28)))
            {
                ForceClearRooms();
            }

            RoomController[] rooms = FindObjectsByType<RoomController>(FindObjectsSortMode.None);
            GUILayout.Label($"Total RoomController aktif: {rooms.Length}");
            for (int i = 0; i < rooms.Length; i++)
            {
                RoomController r = rooms[i];
                if (r == null) continue;
                string roomStatus = GetRoomStatusSummary(r);

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Room [{i}]: {r.name} {roomStatus}");
                if (GUILayout.Button("TP ke Room", GUILayout.Width(95)))
                {
                    TeleportPlayer(r.transform.position + Vector3.up * 0.5f);
                    Log($"Teleport ke {r.name}");
                }
                if (GUILayout.Button("Clear", GUILayout.Width(55)))
                {
                    GameEvents.RaiseRoomCleared(r);
                    GameEvents.RaiseRoomInstanceCleared(r);
                    InvokeIfExists(r, "ClearRoom");
                    InvokeIfExists(r, "CompleteRoom");
                    Log($"Event RoomCleared dipicu untuk {r.name}");
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            GUILayout.Space(6);
            GUILayout.Label($"Cutscene & Dialogue ({allCutscenes.Count})", _headerStyle);
            GUILayout.BeginVertical(_boxStyle);

            if (SequenceManager.Instance != null)
            {
                string seqStatus = GetSequenceManagerStatus(SequenceManager.Instance);
                GUILayout.Label($"Sequence Status: {seqStatus}");
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Force Hide Active Dialogue"))
            {
                var dlg = FindFirstObjectByType<UIDialogueManager>();
                if (dlg != null)
                {
                    dlg.HideDialogue();
                    Log("Dialogue disembunyikan.");
                }
            }
            if (GUILayout.Button("Stop / Skip Cutscene"))
            {
                if (SequenceManager.Instance != null)
                {
                    bool stopped = InvokeIfExists(SequenceManager.Instance, "SkipCutscene") ||
                                   InvokeIfExists(SequenceManager.Instance, "StopCutscene") ||
                                   InvokeIfExists(SequenceManager.Instance, "EndCutscene") ||
                                   InvokeIfExists(SequenceManager.Instance, "CancelCutscene");
                    Log(stopped ? "Cutscene dihentikan / di-skip." : "Tidak ada cutscene aktif atau method stop tidak tersedia.");
                }
                else
                {
                    Log("SequenceManager.Instance tidak ditemukan.");
                }
            }
            GUILayout.EndHorizontal();

            foreach (var cs in allCutscenes)
            {
                if (cs == null) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label(cs.name);
                if (GUILayout.Button("Play Cutscene", GUILayout.Width(110)))
                {
                    if (SequenceManager.Instance != null)
                    {
                        SequenceManager.Instance.StartCutscene(cs);
                        Log($"Memainkan cutscene: {cs.name}");
                    }
                    else
                    {
                        Log("SequenceManager.Instance tidak ditemukan di scene ini.");
                    }
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
        }

        // =====================================================================
        // TAB 5: PROGRESSION, TIME & SAVE DIAGNOSTICS
        // =====================================================================
        private void DrawSystemAndSaveTab()
        {
            GUILayout.Label("Currency & Experience", _headerStyle);
            GUILayout.BeginVertical(_boxStyle);

            int currentSouls = CurrencyWallet.Instance != null ? CurrencyWallet.Instance.SoulsCoin : 0;
            GUILayout.Label($"Current Souls: {currentSouls}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+100 Souls")) AddCurrencySafe(100);
            if (GUILayout.Button("+1000 Souls")) AddCurrencySafe(1000);
            if (GUILayout.Button("-100 Souls")) ModifyCurrencySafe(-100);
            if (GUILayout.Button("Reset (0)")) SetCurrencyZeroSafe(currentSouls);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Custom Souls:", GUILayout.Width(90));
            string soulsInput = GUILayout.TextField(_customCurrencyAmount.ToString(), GUILayout.Width(80));
            if (string.IsNullOrEmpty(soulsInput)) _customCurrencyAmount = 0;
            else if (int.TryParse(soulsInput, out int parsedSouls)) _customCurrencyAmount = parsedSouls;
            if (GUILayout.Button("Add Custom Souls")) AddCurrencySafe(_customCurrencyAmount);
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label(GetExperienceStatusSummary());
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+100 EXP")) AddExperienceSafe(100);
            if (GUILayout.Button("+500 EXP")) AddExperienceSafe(500);
            if (GUILayout.Button("+2000 EXP")) AddExperienceSafe(2000);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Custom EXP:", GUILayout.Width(90));
            string expInput = GUILayout.TextField(_customExpAmount.ToString(), GUILayout.Width(80));
            if (string.IsNullOrEmpty(expInput)) _customExpAmount = 0;
            else if (int.TryParse(expInput, out int parsedExp)) _customExpAmount = parsedExp;
            if (GUILayout.Button("Add Custom EXP")) AddExperienceSafe(_customExpAmount);
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();

            GUILayout.Space(6);
            GUILayout.Label("Time Scale & Hitstop", _headerStyle);
            GUILayout.BeginVertical(_boxStyle);
            GUILayout.Label($"Current Time.timeScale: {Time.timeScale:F2}x");
            Time.timeScale = GUILayout.HorizontalSlider(Time.timeScale, 0f, 3f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("0.25x (Slow)")) Time.timeScale = 0.25f;
            if (GUILayout.Button("0.5x")) Time.timeScale = 0.5f;
            if (GUILayout.Button("1.0x (Normal)"))
            {
                TimeEffectController.Instance?.CancelAllHitstops(true);
                Time.timeScale = 1f;
                Log("TimeScale di-reset ke 1.0x.");
            }
            if (GUILayout.Button("2.0x (Fast)")) Time.timeScale = 2f;
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(6);
            GUILayout.Label("Save System & System Diagnostics", _headerStyle);
            GUILayout.BeginVertical(_boxStyle);

            string saveStatus = GetSaveSystemStatus();
            GUILayout.Label($"Save File Status: {saveStatus}");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Force Save", GUILayout.Height(28)))
            {
                if (SaveSystem.Instance != null)
                {
                    bool ok = InvokeIfExists(SaveSystem.Instance, "Save") || InvokeIfExists(SaveSystem.Instance, "SaveGame");
                    Log(ok ? "SaveGame dipanggil." : "SaveSystem ditemukan, cek method Save di Console.");
                }
                else Log("SaveSystem.Instance tidak ditemukan.");
            }
            if (GUILayout.Button("Force Load", GUILayout.Height(28)))
            {
                if (SaveSystem.Instance != null)
                {
                    bool ok = InvokeIfExists(SaveSystem.Instance, "Load") || InvokeIfExists(SaveSystem.Instance, "LoadGame");
                    Log(ok ? "LoadGame dipanggil." : "SaveSystem ditemukan, cek method Load di Console.");
                }
                else Log("SaveSystem.Instance tidak ditemukan.");
            }

            bool awaitingDeleteConfirm = Time.unscaledTime < _deleteSaveConfirmUntil;
            string deleteLabel = awaitingDeleteConfirm ? "Confirm Delete?" : "Delete Save";
            if (GUILayout.Button(deleteLabel, GUILayout.Height(28)))
            {
                if (SaveSystem.Instance == null)
                {
                    Log("SaveSystem.Instance tidak ditemukan.");
                }
                else if (!awaitingDeleteConfirm)
                {
                    _deleteSaveConfirmUntil = Time.unscaledTime + 3f;
                    Log("Klik 'Confirm Delete?' sekali lagi dalam 3 detik untuk menghapus save.");
                }
                else
                {
                    _deleteSaveConfirmUntil = 0f;
                    bool ok = InvokeIfExists(SaveSystem.Instance, "DeleteSave") ||
                              InvokeIfExists(SaveSystem.Instance, "DeleteSaveData") ||
                              InvokeIfExists(SaveSystem.Instance, "ClearSave") ||
                              InvokeIfExists(SaveSystem.Instance, "ResetSave");
                    Log(ok ? "Data Save berhasil dihapus." : "Method DeleteSave tidak ditemukan di SaveSystem.");
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            if (GUILayout.Button("Run Full System Smoke Check", GUILayout.Height(30)))
            {
                var runner = FindFirstObjectByType<SystemDiagnosticsRunner>();
                if (runner != null)
                {
                    runner.RunFullSmokeCheck();
                    Log("SystemDiagnosticsRunner.RunFullSmokeCheck() dijalankan! Cek Unity Console.");
                }
                else
                {
                    RunInlineDiagnostic();
                }
            }
            GUILayout.EndVertical();
        }

        // =====================================================================
        // INVENTORY SLOTS GRID HELPERS
        // =====================================================================
        private int CountOccupiedSlots<T>(IReadOnlyList<T> rawSlots)
        {
            if (rawSlots == null) return 0;
            int count = 0;
            for (int i = 0; i < rawSlots.Count; i++)
            {
                if (TryExtractSlotData(rawSlots[i], out _, out _, out _))
                    count++;
            }
            return count;
        }

        private void DrawInventorySlotsGrid<T>(IReadOnlyList<T> rawSlots)
        {
            int capacity = Mathf.Max(1, _playerInventory.Capacity);
            var slotEntries = new (ItemDefinitionSO item, int qty)[capacity];

            if (rawSlots != null)
            {
                for (int i = 0; i < rawSlots.Count; i++)
                {
                    if (TryExtractSlotData(rawSlots[i], out ItemDefinitionSO def, out int qty, out int explicitIndex))
                    {
                        int targetIndex = (explicitIndex >= 0 && explicitIndex < capacity && slotEntries[explicitIndex].item == null)
                            ? explicitIndex
                            : i;

                        if (targetIndex >= 0 && targetIndex < capacity)
                        {
                            slotEntries[targetIndex] = (def, qty);
                        }
                    }
                }
            }

            float cellWidth = Mathf.Max(140f, (_windowRect.width - 64f) * 0.5f);

            GUILayout.BeginVertical(_boxStyle);
            for (int i = 0; i < capacity; i += 2)
            {
                GUILayout.BeginHorizontal();
                DrawSingleInventorySlotCell(i, slotEntries[i], cellWidth);
                if (i + 1 < capacity)
                {
                    DrawSingleInventorySlotCell(i + 1, slotEntries[i + 1], cellWidth);
                }
                else
                {
                    GUILayout.Space(cellWidth);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
        }

        private void DrawSingleInventorySlotCell(int index, (ItemDefinitionSO item, int qty) entry, float cellWidth)
        {
            GUILayout.BeginHorizontal(GUI.skin.box, GUILayout.Width(cellWidth), GUILayout.Height(28));
            if (entry.item != null)
            {
                int maxStack = GetItemMaxStack(entry.item);
                string qtyText = entry.item.IsStackable && maxStack > 1
                    ? $" x{entry.qty}/{maxStack}"
                    : $" x{entry.qty}";

                GUILayout.Label($"[{index:00}] {entry.item.DisplayName}{qtyText}");
                GUILayout.FlexibleSpace();

                bool isEquippable = entry.item.Category == ItemCategory.Weapon ||
                                    entry.item.Category == ItemCategory.Armor ||
                                    entry.item.Category == ItemCategory.Artifact;
                if (isEquippable && GUILayout.Button("Eq", GUILayout.Width(26), GUILayout.Height(20)))
                {
                    GiveAndEquipItem(entry.item);
                }

                if (entry.item.Category == ItemCategory.Consumable && GUILayout.Button("Use", GUILayout.Width(32), GUILayout.Height(20)))
                {
                    UseConsumableFromInventory(entry.item, index);
                }

                if (GUILayout.Button("-1", GUILayout.Width(24), GUILayout.Height(20)))
                {
                    RemoveItemAmountFromInventory(entry.item, index, 1);
                }

                if (entry.qty > 1 && GUILayout.Button("X", GUILayout.Width(22), GUILayout.Height(20)))
                {
                    RemoveItemAmountFromInventory(entry.item, index, entry.qty);
                }
            }
            else
            {
                Color prev = GUI.contentColor;
                GUI.contentColor = new Color(1f, 1f, 1f, 0.45f);
                GUILayout.Label($"[{index:00}] - Kosong -");
                GUI.contentColor = prev;
            }
            GUILayout.EndHorizontal();
        }

        private static bool TryExtractSlotData(object slotObj, out ItemDefinitionSO definition, out int quantity, out int explicitSlotIndex)
        {
            definition = null;
            quantity = 0;
            explicitSlotIndex = -1;

            if (slotObj == null) return false;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = slotObj.GetType();

            // 1. Cari properti atau field bertipe ItemDefinitionSO
            foreach (PropertyInfo prop in type.GetProperties(flags))
            {
                if (prop.GetIndexParameters().Length == 0 && typeof(ItemDefinitionSO).IsAssignableFrom(prop.PropertyType))
                {
                    definition = prop.GetValue(slotObj) as ItemDefinitionSO;
                    if (definition != null) break;
                }
            }

            if (definition == null)
            {
                foreach (FieldInfo field in type.GetFields(flags))
                {
                    if (typeof(ItemDefinitionSO).IsAssignableFrom(field.FieldType))
                    {
                        definition = field.GetValue(slotObj) as ItemDefinitionSO;
                        if (definition != null) break;
                    }
                }
            }

            // 2. Cari jumlah item saat ini (hindari properti MaxStack / StackLimit)
            foreach (PropertyInfo prop in type.GetProperties(flags))
            {
                if (prop.GetIndexParameters().Length == 0 && prop.PropertyType == typeof(int) && IsCurrentQuantityName(prop.Name))
                {
                    quantity = (int)prop.GetValue(slotObj);
                    break;
                }
            }

            if (quantity <= 0)
            {
                foreach (FieldInfo field in type.GetFields(flags))
                {
                    if (field.FieldType == typeof(int) && IsCurrentQuantityName(field.Name))
                    {
                        quantity = (int)field.GetValue(slotObj);
                        break;
                    }
                }
            }

            // 3. Cek jika slot menyimpan index eksplisit
            foreach (PropertyInfo prop in type.GetProperties(flags))
            {
                if (prop.GetIndexParameters().Length == 0 && prop.PropertyType == typeof(int) && IsSlotIndexName(prop.Name))
                {
                    explicitSlotIndex = (int)prop.GetValue(slotObj);
                    break;
                }
            }

            if (explicitSlotIndex < 0)
            {
                foreach (FieldInfo field in type.GetFields(flags))
                {
                    if (field.FieldType == typeof(int) && IsSlotIndexName(field.Name))
                    {
                        explicitSlotIndex = (int)field.GetValue(slotObj);
                        break;
                    }
                }
            }

            return definition != null && quantity > 0;
        }

        private static bool IsCurrentQuantityName(string memberName)
        {
            string lower = memberName.ToLowerInvariant();
            if (lower.Contains("max") || lower.Contains("limit") || lower.Contains("cap"))
                return false;

            return lower.Contains("quant") ||
                   lower.Contains("count") ||
                   lower.Contains("amount") ||
                   lower.Contains("stack") ||
                   lower == "qty" ||
                   lower == "_qty" ||
                   lower == "num";
        }

        private static bool IsSlotIndexName(string memberName)
        {
            string lower = memberName.ToLowerInvariant();
            return lower == "index" || lower == "_index" || lower == "slotindex" || lower == "_slotindex";
        }

        private static int GetItemMaxStack(ItemDefinitionSO item)
        {
            if (item == null || !item.IsStackable) return 1;

            int val = ReadIntMember(item, "MaxStack", "MaxStackSize", "StackLimit", "MaxQuantity", "MaxCount");
            return val > 0 ? val : 99;
        }

        private void RemoveItemAmountFromInventory(ItemDefinitionSO item, int slotIndex, int amount)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            object[] targets = { _playerInventory, _playerInventory.Controller };

            foreach (object t in targets)
            {
                if (t == null) continue;
                Type type = t.GetType();

                MethodInfo mItemInt = type.GetMethod("TryRemoveItem", flags, null, new[] { typeof(ItemDefinitionSO), typeof(int) }, null)
                                   ?? type.GetMethod("RemoveItem", flags, null, new[] { typeof(ItemDefinitionSO), typeof(int) }, null);
                if (mItemInt != null)
                {
                    mItemInt.Invoke(t, new object[] { item, amount });
                    Log($"Menghapus {amount}x {item.DisplayName} dari slot {slotIndex:00}.");
                    return;
                }

                MethodInfo mIdInt = type.GetMethod("TryRemoveItem", flags, null, new[] { typeof(string), typeof(int) }, null)
                                 ?? type.GetMethod("RemoveItem", flags, null, new[] { typeof(string), typeof(int) }, null);
                if (mIdInt != null)
                {
                    mIdInt.Invoke(t, new object[] { item.ItemId, amount });
                    Log($"Menghapus {amount}x {item.DisplayName} dari slot {slotIndex:00}.");
                    return;
                }

                MethodInfo mSlotInt = type.GetMethod("RemoveAt", flags, null, new[] { typeof(int), typeof(int) }, null)
                                   ?? type.GetMethod("TryRemoveAt", flags, null, new[] { typeof(int), typeof(int) }, null)
                                   ?? type.GetMethod("RemoveItemAt", flags, null, new[] { typeof(int), typeof(int) }, null);
                if (mSlotInt != null)
                {
                    mSlotInt.Invoke(t, new object[] { slotIndex, amount });
                    Log($"Menghapus {amount}x {item.DisplayName} dari slot {slotIndex:00}.");
                    return;
                }
            }

            Log($"Method remove item tidak ditemukan untuk {item.DisplayName}.");
        }

        private void UseConsumableFromInventory(ItemDefinitionSO item, int slotIndex)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            List<object> candidates = new List<object> { _playerInventory, _playerInventory?.Controller };

            if (_playerObj != null)
            {
                foreach (var comp in _playerObj.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (comp != null && (comp.GetType().Name.Contains("Consumable") || comp.GetType().Name.Contains("ItemUse") || comp.GetType().Name.Contains("Inventory")))
                    {
                        if (!candidates.Contains(comp)) candidates.Add(comp);
                    }
                }
            }

            string[] methodNames = { "TryUseItem", "UseItem", "TryConsume", "ConsumeItem", "Use" };

            foreach (object target in candidates)
            {
                if (target == null) continue;
                Type type = target.GetType();

                foreach (string mName in methodNames)
                {
                    MethodInfo mItem = type.GetMethod(mName, flags, null, new[] { typeof(ItemDefinitionSO) }, null);
                    if (mItem != null)
                    {
                        mItem.Invoke(target, new object[] { item });
                        Log($"Menggunakan consumable: {item.DisplayName}.");
                        return;
                    }

                    MethodInfo mSlot = type.GetMethod(mName, flags, null, new[] { typeof(int) }, null);
                    if (mSlot != null)
                    {
                        mSlot.Invoke(target, new object[] { slotIndex });
                        Log($"Menggunakan item di slot {slotIndex:00}: {item.DisplayName}.");
                        return;
                    }
                }
            }

            Log($"Handler Use Consumable belum ditemukan untuk {item.DisplayName}.");
        }

        // =====================================================================
        // GENERAL HELPER METHODS
        // =====================================================================
        private void AddDebugStatBuff(StatType stat, ModifierOperation op, float value, string label)
        {
            if (_playerStats == null) return;
            _playerStats.AddTemporaryModifier(new StatModifier(stat, op, value, DebugBuffSource));
            Log($"Buff aktif: {label}");
        }

        private List<string> GetActiveStatModifierSummaries(PlayerStatController stats)
        {
            var result = new List<string>();
            if (stats == null) return result;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = stats.GetType();

            foreach (FieldInfo field in type.GetFields(flags))
            {
                if (typeof(IEnumerable).IsAssignableFrom(field.FieldType) && field.FieldType != typeof(string))
                {
                    if (field.GetValue(stats) is IEnumerable enumerable)
                    {
                        foreach (object entry in enumerable)
                        {
                            if (entry is StatModifier)
                            {
                                result.Add(FormatStatModifierEntry(entry));
                            }
                        }
                    }
                }
            }
            return result;
        }

        private static string FormatStatModifierEntry(object modObj)
        {
            StatType statType = ReadEnumMember<StatType>(modObj);
            ModifierOperation op = ReadEnumMember<ModifierOperation>(modObj);
            float value = ReadFirstFloatMember(modObj);
            string src = ReadStringMember(modObj, "Source", "SourceId", "SourceKey", "SourceName", "Id", "Tag", "Origin");
            if (string.IsNullOrEmpty(src)) src = "Modifier";

            string sign = value >= 0f ? "+" : "";
            string valStr = op == ModifierOperation.Multiplicative
                ? $"{sign}{value * 100f:F0}%"
                : $"{sign}{value:F1}";

            return $"[{src}] {statType}: {valStr}";
        }

        private void RefillPlayerStamina(bool silent)
        {
            if (_playerStamina == null) return;

            bool ok = InvokeIfExists(_playerStamina, "Refill") ||
                      InvokeIfExists(_playerStamina, "RestoreFull") ||
                      InvokeIfExists(_playerStamina, "ResetStamina");

            if (!ok)
            {
                float maxStam = ReadFloatMember(_playerStamina, "MaxStamina", "Max", "Capacity");
                if (maxStam > 0f)
                {
                    ok = InvokeFloatMethod(_playerStamina, "Restore", maxStam) ||
                         InvokeFloatMethod(_playerStamina, "AddStamina", maxStam) ||
                         InvokeFloatMethod(_playerStamina, "SetStamina", maxStam);
                }
            }

            if (!silent)
            {
                Log(ok ? "Stamina Player dipulihkan penuh." : "Method refill stamina tidak ditemukan.");
            }
        }

        private void GiveItemToPlayer(ItemDefinitionSO item, int amount)
        {
            if (_playerInventory == null)
            {
                Log("Gagal: Komponen Inventory tidak ditemukan di Player.");
                return;
            }

            if (_playerInventory.TryAddItem(item, amount, out int added))
            {
                Log($"Menambahkan {added}x {item.DisplayName} ke Inventory.");
            }
            else
            {
                Log($"Gagal menambah {item.DisplayName} (Inventory penuh / duplikat equipment).");
            }
        }

        private void GiveAndEquipWeaponToSlot(ItemDefinitionSO item, WeaponSlotType targetSlot)
        {
            if (item is not WeaponDefinitionSO weapon || _equipmentController == null)
            {
                Log($"Tidak dapat memasang {item.DisplayName} ke {targetSlot}.");
                return;
            }

            if (_playerInventory != null && !_playerInventory.HasItem(item))
            {
                _playerInventory.TryAddItem(item, 1);
            }

            if (_equipmentController.TryEquipWeapon(targetSlot, weapon))
            {
                Log($"Weapon terpasang di {targetSlot}: {weapon.DisplayName}");
            }
            else
            {
                Log($"Gagal memasang {weapon.DisplayName} di {targetSlot} (sedang menyerang/locked).");
            }
        }

        private void GiveAndEquipItem(ItemDefinitionSO item)
        {
            if (_playerInventory != null && !_playerInventory.HasItem(item))
            {
                _playerInventory.TryAddItem(item, 1);
            }

            if (_equipmentTransaction != null && _equipmentTransaction.TryEquipFromInventory(item))
            {
                Log($"Berhasil equip: {item.DisplayName}");
                return;
            }

            if (item is WeaponDefinitionSO weapon && _equipmentController != null)
            {
                WeaponSlotType target = _equipmentController.State.WeaponSlot1 == null ? WeaponSlotType.Slot1 : WeaponSlotType.Slot2;
                if (_equipmentController.TryEquipWeapon(target, weapon))
                    Log($"Weapon terpasang di {target}: {weapon.DisplayName}");
            }
            else if (item is ArmorDefinitionSO armor && _equipmentController != null)
            {
                if (_equipmentController.TryEquipArmor(armor))
                    Log($"Armor terpasang: {armor.DisplayName}");
            }
            else if (item is ArtifactDefinitionSO artifact && _artifactController != null)
            {
                if (_artifactController.TryEquipArtifactAuto(artifact))
                    Log($"Artefak terpasang: {artifact.DisplayName}");
            }
            else
            {
                Log($"Tidak dapat memasang {item.DisplayName} (sedang menyerang/locked atau controller null).");
            }
        }

        private static string GetLootDropSummary(LootDefinitionSO loot)
        {
            if (loot == null) return "";
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (PropertyInfo prop in loot.GetType().GetProperties(flags))
            {
                if (prop.GetIndexParameters().Length == 0 && prop.PropertyType != typeof(string) && typeof(ICollection).IsAssignableFrom(prop.PropertyType))
                {
                    if (prop.GetValue(loot) is ICollection col)
                        return $" | Entries: {col.Count}";
                }
            }
            foreach (FieldInfo field in loot.GetType().GetFields(flags))
            {
                if (field.FieldType != typeof(string) && typeof(ICollection).IsAssignableFrom(field.FieldType))
                {
                    if (field.GetValue(loot) is ICollection col)
                        return $" | Entries: {col.Count}";
                }
            }
            return "";
        }

        private void SpawnLootNearPlayer(LootDefinitionSO loot)
        {
            if (_lootDropController == null)
            {
                _lootDropController = FindFirstObjectByType<LootDropController>();
            }

            if (_lootDropController == null)
            {
                Log("LootDropController tidak ditemukan di scene ini.");
                return;
            }

            Vector3 pos = _playerObj != null
                ? _playerObj.transform.position + _playerObj.transform.forward * 2.2f + Vector3.up * 0.3f
                : Vector3.zero;

            var pickup = _lootDropController.SpawnLoot(loot, pos);
            Log(pickup != null ? $"Loot di-spawn: {loot.GetDisplayLabel()}" : $"Gagal spawn loot: {loot.LootId} (PickupPrefab null?)");
        }

        private void SyncTeleportInputsFromPlayer()
        {
            if (_playerObj == null) return;
            Vector3 pos = _playerObj.transform.position;
            _tpX = pos.x.ToString("F2");
            _tpY = pos.y.ToString("F2");
            _tpZ = pos.z.ToString("F2");
        }

        private void TeleportPlayer(Vector3 targetPos)
        {
            if (_playerObj == null) return;
            CharacterController cc = _playerObj.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _playerObj.transform.position = targetPos;
            if (cc != null) cc.enabled = true;
            SyncTeleportInputsFromPlayer();
        }

        private void HandleClickTeleport()
        {
            if (_playerObj == null || Camera.main == null) return;
            Vector2 mousePos = Mouse.current.position.ReadValue();
            Vector2 guiMousePos = new Vector2(mousePos.x, Screen.height - mousePos.y);
            if (_windowRect.Contains(guiMousePos)) return;

            Ray ray = Camera.main.ScreenPointToRay(mousePos);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                TeleportPlayer(hit.point + Vector3.up * 0.2f);
                Log($"Click-Teleport ke {hit.point}");
            }
        }

        private bool IsValidCombatTarget(Health h)
        {
            if (h == null || h.IsDead) return false;
            if (_playerObj != null && (h.gameObject == _playerObj || h.transform.IsChildOf(_playerObj.transform)))
                return false;

            if (_includeNonEnemyHealth) return true;

            return h.GetComponentInParent<EnemyController>() != null ||
                   h.GetComponentInParent<EnemyBrain>() != null ||
                   h.CompareTag("Enemy");
        }

        private Vector3 GetNextEnemySpawnPosition()
        {
            if (_playerObj == null) return Vector3.zero;

            Vector3 forward = _playerObj.transform.forward * 4f;
            float lateralOffset = ((_enemySpawnCounter % 5) - 2) * 1.4f;
            int row = _enemySpawnCounter / 5;
            _enemySpawnCounter++;

            return _playerObj.transform.position + forward + (_playerObj.transform.right * lateralOffset) + (_playerObj.transform.forward * (row * 1.5f));
        }

        private void EnforceOneHitKill()
        {
            Health[] healths = FindObjectsByType<Health>(FindObjectsSortMode.None);
            for (int i = 0; i < healths.Length; i++)
            {
                Health h = healths[i];
                if (!IsValidCombatTarget(h)) continue;
                if (h.CurrentHealth < h.MaxHealth)
                {
                    ApplyDamageSafe(h.gameObject, 999999f);
                }
            }
        }

        private int DamageAllEnemies(float amount)
        {
            int count = 0;
            Health[] healths = FindObjectsByType<Health>(FindObjectsSortMode.None);
            for (int i = 0; i < healths.Length; i++)
            {
                Health h = healths[i];
                if (!IsValidCombatTarget(h)) continue;
                ApplyDamageSafe(h.gameObject, amount);
                count++;
            }
            return count;
        }

        private int StaggerAllEnemies()
        {
            int count = 0;
            Health[] healths = FindObjectsByType<Health>(FindObjectsSortMode.None);
            for (int i = 0; i < healths.Length; i++)
            {
                Health h = healths[i];
                if (!IsValidCombatTarget(h)) continue;
                var stagger = h.GetComponent<StaggerComponent>() ?? h.GetComponentInParent<StaggerComponent>();
                if (stagger != null)
                {
                    stagger.Add(9999f);
                    count++;
                }
            }
            return count;
        }

        private int HealAllEnemies()
        {
            int count = 0;
            Health[] healths = FindObjectsByType<Health>(FindObjectsSortMode.None);
            for (int i = 0; i < healths.Length; i++)
            {
                Health h = healths[i];
                if (!IsValidCombatTarget(h)) continue;
                h.Heal(h.MaxHealth);
                count++;
            }
            return count;
        }

        private void ApplyDamageSafe(GameObject target, float amount)
        {
            DamageInfo info = DamageInfo.Create(amount, _playerObj != null ? _playerObj : gameObject, false);
            if (CombatSystem.Instance != null)
            {
                CombatSystem.Instance.ApplyDamage(target, info);
            }
            else
            {
                target.GetComponentInParent<IDamageable>()?.TakeDamage(info);
            }
        }

        private static List<string> GetCombinedSceneList()
        {
            var scenes = new List<string>
            {
                "MainMenu", "Hub", "CombatTest", "ForestRun",
                "Level_01", "Level_02", "Level_03",
                "Level_Tes_Dialogue_Scene", "Level_Tes_VFX"
            };

            int buildCount = SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < buildCount; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (string.IsNullOrEmpty(path)) continue;
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!string.IsNullOrEmpty(name) && !scenes.Any(s => string.Equals(s, name, StringComparison.OrdinalIgnoreCase)))
                {
                    scenes.Add(name);
                }
            }
            return scenes;
        }

        private static string GetRoomStatusSummary(RoomController room)
        {
            if (room == null) return "";
            bool isCleared = ReadBoolMember(room, "IsCleared", "Cleared", "IsCompleted");
            bool isLocked = ReadBoolMember(room, "IsLocked", "Locked", "IsActive");
            int aliveEnemies = ReadIntMember(room, "RemainingEnemies", "AliveEnemyCount", "EnemyCount");

            string statePart = isCleared ? "Cleared" : (isLocked ? "Active/Locked" : "Idle");
            return aliveEnemies > 0 ? $"[{statePart} | Enemies: {aliveEnemies}]" : $"[{statePart}]";
        }

        private static string GetSequenceManagerStatus(SequenceManager seqMgr)
        {
            if (seqMgr == null) return "N/A";
            bool isPlaying = ReadBoolMember(seqMgr, "IsPlaying", "IsCutscenePlaying", "IsRunning", "IsActive");
            return isPlaying ? "Sedang Memainkan Cutscene" : "Idle";
        }

        private void ForceClearRooms()
        {
            DamageAllEnemies(999999f);
            var encounters = FindObjectsByType<RoomEncounterController>(FindObjectsSortMode.None);
            foreach (var enc in encounters)
            {
                InvokeIfExists(enc, "ForceComplete");
                InvokeIfExists(enc, "CompleteEncounter");
                InvokeIfExists(enc, "ClearEncounter");
            }

            var rooms = FindObjectsByType<RoomController>(FindObjectsSortMode.None);
            foreach (var r in rooms)
            {
                GameEvents.RaiseRoomCleared(r);
                GameEvents.RaiseRoomInstanceCleared(r);
            }
            Log("Semua musuh dieliminasi & sinyal RoomCleared dipicu.");
        }

        private void LoadSceneSafe(string sceneName)
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                if (sceneName == GameManager.Instance.MainMenuScene) GameManager.Instance.ReturnToMainMenu();
                else if (sceneName == GameManager.Instance.HubScene) GameManager.Instance.LoadHub();
                else GameManager.Instance.BeginRunInScene(sceneName);
            }
            else
            {
                SceneManager.LoadScene(sceneName);
            }
        }

        private void AddCurrencySafe(int amount)
        {
            if (CurrencyWallet.Instance is ICurrencyReceiver receiver)
            {
                receiver.AddCurrency(amount);
                Log($"+{amount} Souls ditambahkan.");
            }
            else if (CurrencyWallet.Instance != null)
            {
                CurrencyWallet.Instance.AddCurrency(amount);
                Log($"+{amount} Souls ditambahkan.");
            }
            else
            {
                Log("CurrencyWallet.Instance tidak ditemukan.");
            }
        }

        private void ModifyCurrencySafe(int delta)
        {
            if (CurrencyWallet.Instance == null)
            {
                Log("CurrencyWallet.Instance tidak ditemukan.");
                return;
            }

            if (delta >= 0)
            {
                AddCurrencySafe(delta);
                return;
            }

            int abs = Mathf.Abs(delta);
            bool ok = InvokeIntMethod(CurrencyWallet.Instance, "SpendCurrency", abs) ||
                      InvokeIntMethod(CurrencyWallet.Instance, "TrySpendCurrency", abs) ||
                      InvokeIntMethod(CurrencyWallet.Instance, "RemoveCurrency", abs) ||
                      InvokeIntMethod(CurrencyWallet.Instance, "DeductCurrency", abs);

            if (ok)
            {
                Log($"-{abs} Souls dikurangi.");
            }
            else
            {
                AddCurrencySafe(delta);
            }
        }

        private void SetCurrencyZeroSafe(int currentSouls)
        {
            if (CurrencyWallet.Instance == null)
            {
                Log("CurrencyWallet.Instance tidak ditemukan.");
                return;
            }

            if (InvokeIfExists(CurrencyWallet.Instance, "ResetCurrency") ||
                InvokeIfExists(CurrencyWallet.Instance, "Clear") ||
                InvokeIntMethod(CurrencyWallet.Instance, "SetCurrency", 0))
            {
                Log("Souls di-reset ke 0.");
            }
            else if (currentSouls > 0)
            {
                ModifyCurrencySafe(-currentSouls);
            }
        }

        private static string GetExperienceStatusSummary()
        {
            if (ExperienceSystem.Instance == null)
                return "ExperienceSystem: Tidak ditemukan";

            var expSys = ExperienceSystem.Instance;
            int level = ReadIntMember(expSys, "CurrentLevel", "Level");
            int curExp = ReadIntMember(expSys, "CurrentExperience", "CurrentExp", "Experience", "Exp");
            int nextExp = ReadIntMember(expSys, "ExperienceToNextLevel", "ExpToNextLevel", "NextLevelExperience", "RequiredExp", "MaxExp");

            if (level > 0 && nextExp > 0)
                return $"Level: {level} | EXP: {curExp} / {nextExp}";
            if (level > 0)
                return $"Level: {level} | EXP: {curExp}";
            return $"Current EXP: {curExp}";
        }

        private void AddExperienceSafe(int amount)
        {
            if (ExperienceSystem.Instance is IExperienceReceiver receiver)
            {
                receiver.AddExperience(amount);
                Log($"+{amount} EXP ditambahkan.");
            }
            else if (ExperienceSystem.Instance != null)
            {
                ExperienceSystem.Instance.AddExperience(amount);
                Log($"+{amount} EXP ditambahkan.");
            }
            else
            {
                Log("ExperienceSystem.Instance tidak ditemukan.");
            }
        }

        private static string GetSaveSystemStatus()
        {
            if (SaveSystem.Instance == null) return "SaveSystem tidak ditemukan";

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = SaveSystem.Instance.GetType();

            string[] boolChecks = { "HasSave", "HasSaveData", "SaveExists", "HasAnySave" };
            foreach (string name in boolChecks)
            {
                PropertyInfo prop = type.GetProperty(name, flags);
                if (prop != null && prop.PropertyType == typeof(bool))
                {
                    bool exists = (bool)prop.GetValue(SaveSystem.Instance);
                    return exists ? "Tersedia (Ada Save)" : "Kosong (Belum Ada Save)";
                }

                MethodInfo method = type.GetMethod(name, flags, null, Type.EmptyTypes, null);
                if (method != null && method.ReturnType == typeof(bool))
                {
                    bool exists = (bool)method.Invoke(SaveSystem.Instance, null);
                    return exists ? "Tersedia (Ada Save)" : "Kosong (Belum Ada Save)";
                }
            }

            return "SaveSystem Aktif";
        }

        private void RunInlineDiagnostic()
        {
            string report =
                $"Scene: {SceneManager.GetActiveScene().name} | " +
                $"Player: {(_playerObj != null ? "OK" : "MISSING")} | " +
                $"Stats: {(_playerStats != null ? "OK" : "MISSING")} | " +
                $"Inv: {(_playerInventory != null ? "OK" : "MISSING")} | " +
                $"Equip: {(_equipmentController != null ? "OK" : "MISSING")} | " +
                $"GameMgr: {(GameManager.Instance != null ? "OK" : "MISSING")} | " +
                $"CombatSys: {(CombatSystem.Instance != null ? "OK" : "MISSING")} | " +
                $"PoolMgr: {(ObjectPoolManager.Instance != null ? "OK" : "MISSING")} | " +
                $"Wallet: {(CurrencyWallet.Instance != null ? "OK" : "MISSING")} | " +
                $"ExpSys: {(ExperienceSystem.Instance != null ? "OK" : "MISSING")} | " +
                $"SaveSys: {(SaveSystem.Instance != null ? "OK" : "MISSING")} | " +
                $"SeqMgr: {(SequenceManager.Instance != null ? "OK" : "MISSING")} | " +
                $"LootCtrl: {(_lootDropController != null ? "OK" : "MISSING")}";

            Debug.Log($"[TLS Debug Diagnostic] {report}");
            Log(report);
        }

        // =====================================================================
        // REFLECTION & COMPONENT HELPERS
        // =====================================================================
        private static Component FindComponentByTypeName(GameObject root, string typeNameSubstring)
        {
            if (root == null) return null;
            foreach (var comp in root.GetComponentsInChildren<Component>(true))
            {
                if (comp != null && comp.GetType().Name.IndexOf(typeNameSubstring, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return comp;
                }
            }
            return null;
        }

        private static float ReadFloatMember(object target, params string[] names)
        {
            if (target == null) return 0f;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = target.GetType();

            foreach (string name in names)
            {
                PropertyInfo prop = type.GetProperty(name, flags);
                if (prop != null && prop.GetIndexParameters().Length == 0)
                {
                    if (prop.PropertyType == typeof(float)) return (float)prop.GetValue(target);
                    if (prop.PropertyType == typeof(int)) return (int)prop.GetValue(target);
                }

                FieldInfo field = type.GetField(name, flags);
                if (field != null)
                {
                    if (field.FieldType == typeof(float)) return (float)field.GetValue(target);
                    if (field.FieldType == typeof(int)) return (int)field.GetValue(target);
                }
            }
            return 0f;
        }

        private static float ReadFirstFloatMember(object target)
        {
            if (target == null) return 0f;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = target.GetType();

            foreach (PropertyInfo prop in type.GetProperties(flags))
            {
                if (prop.GetIndexParameters().Length == 0 && prop.PropertyType == typeof(float))
                    return (float)prop.GetValue(target);
            }
            foreach (FieldInfo field in type.GetFields(flags))
            {
                if (field.FieldType == typeof(float))
                    return (float)field.GetValue(target);
            }
            return 0f;
        }

        private static TEnum ReadEnumMember<TEnum>(object target) where TEnum : struct, Enum
        {
            if (target == null) return default;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = target.GetType();

            foreach (PropertyInfo prop in type.GetProperties(flags))
            {
                if (prop.GetIndexParameters().Length == 0 && prop.PropertyType == typeof(TEnum))
                    return (TEnum)prop.GetValue(target);
            }
            foreach (FieldInfo field in type.GetFields(flags))
            {
                if (field.FieldType == typeof(TEnum))
                    return (TEnum)field.GetValue(target);
            }
            return default;
        }

        private static int ReadIntMember(object target, params string[] names)
        {
            if (target == null) return 0;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = target.GetType();

            foreach (string name in names)
            {
                PropertyInfo prop = type.GetProperty(name, flags);
                if (prop != null && prop.GetIndexParameters().Length == 0 && prop.PropertyType == typeof(int))
                {
                    return (int)prop.GetValue(target);
                }

                FieldInfo field = type.GetField(name, flags);
                if (field != null && field.FieldType == typeof(int))
                {
                    return (int)field.GetValue(target);
                }
            }
            return 0;
        }

        private static bool ReadBoolMember(object target, params string[] names)
        {
            if (target == null) return false;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = target.GetType();

            foreach (string name in names)
            {
                PropertyInfo prop = type.GetProperty(name, flags);
                if (prop != null && prop.GetIndexParameters().Length == 0 && prop.PropertyType == typeof(bool))
                {
                    return (bool)prop.GetValue(target);
                }

                FieldInfo field = type.GetField(name, flags);
                if (field != null && field.FieldType == typeof(bool))
                {
                    return (bool)field.GetValue(target);
                }
            }
            return false;
        }

        private static string ReadStringMember(object target, params string[] names)
        {
            if (target == null) return null;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = target.GetType();

            foreach (string name in names)
            {
                PropertyInfo prop = type.GetProperty(name, flags | BindingFlags.IgnoreCase);
                if (prop != null && prop.GetIndexParameters().Length == 0 && prop.PropertyType == typeof(string))
                {
                    string val = prop.GetValue(target) as string;
                    if (!string.IsNullOrEmpty(val)) return val;
                }

                FieldInfo field = type.GetField(name, flags | BindingFlags.IgnoreCase);
                if (field != null && field.FieldType == typeof(string))
                {
                    string val = field.GetValue(target) as string;
                    if (!string.IsNullOrEmpty(val)) return val;
                }
            }

            foreach (FieldInfo field in type.GetFields(flags))
            {
                if (field.FieldType == typeof(string))
                {
                    string val = field.GetValue(target) as string;
                    if (!string.IsNullOrEmpty(val)) return val;
                }
            }

            return null;
        }

        private static bool InvokeIfExists(object target, string methodName)
        {
            if (target == null) return false;
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (method != null)
            {
                method.Invoke(target, null);
                return true;
            }
            return false;
        }

        private static bool InvokeIntMethod(object target, string methodName, int value)
        {
            if (target == null) return false;
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(int) }, null);
            if (method != null)
            {
                method.Invoke(target, new object[] { value });
                return true;
            }
            return false;
        }

        private static bool InvokeFloatMethod(object target, string methodName, float value)
        {
            if (target == null) return false;
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(float) }, null);
            if (method != null)
            {
                method.Invoke(target, new object[] { value });
                return true;
            }
            return false;
        }

        private void Log(string message)
        {
            _statusLog = message;
        }
    }
}
```

## `Assets/_Project/Scripts/Editor/CoreSystemsValidatorWindow.cs`

```csharp
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheLastSasak.Player.Stats;
using TheLastSasak.Systems.Save;

namespace TheLastSasak.EditorTools
{
    public class CoreSystemsValidatorWindow : EditorWindow
    {
        private Vector2 _scrollPos;
        private readonly List<string> _reportLines = new List<string>();

        [MenuItem("TLS/Diagnostics/Core Systems Validator")]
        public static void ShowWindow()
        {
            GetWindow<CoreSystemsValidatorWindow>("TLS Core Validator");
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("The Last Sasak — Core Systems Audit", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Memeriksa kelengkapan komponen inti, duplikasi singleton, dan missing scripts pada scene yang sedang terbuka.",
                MessageType.Info);

            EditorGUILayout.Space(4);
            if (GUILayout.Button("Audit Active Scene", GUILayout.Height(30)))
            {
                RunSceneAudit();
            }

            EditorGUILayout.Space(8);
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            for (int i = 0; i < _reportLines.Count; i++)
            {
                EditorGUILayout.LabelField(_reportLines[i], EditorStyles.wordWrappedLabel);
            }
            EditorGUILayout.EndScrollView();
        }

        private void RunSceneAudit()
        {
            _reportLines.Clear();
            Scene activeScene = EditorSceneManager.GetActiveScene();
            _reportLines.Add($"=== Audit Scene: {activeScene.name} ===");

            // 1. Cek Missing Scripts
            int missingScriptCount = 0;
            GameObject[] rootObjects = activeScene.GetRootGameObjects();
            for (int i = 0; i < rootObjects.Length; i++)
            {
                Transform[] allTransforms = rootObjects[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < allTransforms.Length; j++)
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allTransforms[j].gameObject);
                    if (missing > 0)
                    {
                        missingScriptCount += missing;
                        _reportLines.Add($"[ERROR] Missing script ({missing}) pada GameObject: {allTransforms[j].name}");
                    }
                }
            }

            if (missingScriptCount == 0)
                _reportLines.Add("[OK] Tidak ada Missing Script pada scene.");

            // 2. Cek Duplikasi Manager Utama
            CheckSingletonCount<GameManager>("GameManager");
            CheckSingletonCount<ObjectPoolManager>("ObjectPoolManager");
            CheckSingletonCount<CombatSystem>("CombatSystem");
            CheckSingletonCount<SaveSystem>("SaveSystem");
            CheckSingletonCount<CurrencyWallet>("CurrencyWallet");
            CheckSingletonCount<ExperienceSystem>("ExperienceSystem");
            CheckSingletonCount<TimeEffectController>("TimeEffectController");

            // 3. Cek Player Setup
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                _reportLines.Add("[WARN] Tidak ditemukan GameObject dengan tag 'Player' di scene ini.");
            }
            else
            {
                bool hasHealth = player.GetComponent<Health>() != null;
                bool hasStats = player.GetComponent<PlayerStatController>() != null;
                _reportLines.Add(hasHealth ? "[OK] Player memiliki Health." : "[ERROR] Player kehilangan komponen Health.");
                _reportLines.Add(hasStats ? "[OK] Player memiliki PlayerStatController." : "[ERROR] Player kehilangan komponen PlayerStatController.");
            }

            _reportLines.Add("=== Audit Selesai ===");
        }

        private void CheckSingletonCount<T>(string label) where T : Component
        {
            T[] found = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (found.Length == 0)
                _reportLines.Add($"[WARN] {label}: 0 instance di scene.");
            else if (found.Length == 1)
                _reportLines.Add($"[OK] {label}: 1 instance ditemukan ({found[0].gameObject.name}).");
            else
                _reportLines.Add($"[ERROR] {label}: Ditemukan {found.Length} instance duplikat! Sisakan hanya 1.");
        }
    }
}
#endif
```
