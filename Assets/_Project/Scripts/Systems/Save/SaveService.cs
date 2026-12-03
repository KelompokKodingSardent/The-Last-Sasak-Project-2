using System;
using System.Collections.Generic;
using System.IO;
using TheLastSasak.Core;
using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Systems.Save
{
    public interface ISaveableSystem
    {
        void WriteToSave(TLS_SaveData data);
        void ReadFromSave(TLS_SaveData data);
    }

    /// <summary>
    /// Versioned JSON SaveService (Re-make §40.2–40.4 / §41.1). RenameInPlace from SaveSystem —
    /// script GUID <c>a5233613…</c> preserved. Atomic <c>.tmp</c> write + <c>.bak</c> backup;
    /// corruption falls back to bak then safe defaults without destroying the last valid save.
    /// </summary>
    public class SaveService : MonoBehaviour
    {
        public static SaveService Instance { get; private set; }

        [Header("File Settings")]
        [SerializeField] private string saveFileName = "tls_save.json";
        [SerializeField] private bool prettyPrintJson = true;
        [SerializeField] private bool autoLoadOnStart = true;

        [Header("Dependencies")]
        [SerializeField] private ItemPersistenceCoordinator itemPersistence;

        private readonly List<ISaveableSystem> _externalSaveables = new List<ISaveableSystem>();
        private TLS_SaveData _currentSaveData = new TLS_SaveData();

        public event Action<TLS_SaveData> OnGameSaved;
        public event Action<TLS_SaveData> OnGameLoaded;

        public string SaveFilePath => Path.Combine(Application.persistentDataPath, saveFileName);
        public string TempSaveFilePath => SaveFilePath + ".tmp";
        public string BackupSaveFilePath => SaveFilePath + ".bak";
        public TLS_SaveData CurrentSaveData => _currentSaveData;
        public bool HasLoadedData { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
#pragma warning disable CS0618 // Bind obsolete SaveSystem facade for legacy callers
            SaveSystem.Bind(this);
#pragma warning restore CS0618

            if (itemPersistence == null)
                itemPersistence = FindFirstObjectByType<ItemPersistenceCoordinator>();
        }

        private void Start()
        {
            if (autoLoadOnStart)
                LoadGame();
        }

        public void RegisterSaveable(ISaveableSystem saveable)
        {
            if (saveable == null)
                return;

            if (!_externalSaveables.Contains(saveable))
                _externalSaveables.Add(saveable);

            if (HasLoadedData && _currentSaveData != null)
                saveable.ReadFromSave(_currentSaveData);
        }

        public void UnregisterSaveable(ISaveableSystem saveable)
        {
            if (saveable != null)
                _externalSaveables.Remove(saveable);
        }

        public bool HasSaveFile() => File.Exists(SaveFilePath);

        public bool HasBackupSaveFile() => File.Exists(BackupSaveFilePath);

        [ContextMenu("Save Game")]
        public bool SaveGame()
        {
            try
            {
                _currentSaveData ??= SaveValidator.CreateSafeDefault();
                _currentSaveData.SaveVersion = TLS_SaveData.LatestSaveVersion;
                _currentSaveData.LastSavedUtc = DateTime.UtcNow.ToString("o");
                CaptureRunMetadata(_currentSaveData);
                _currentSaveData.EnsureValidStructure();

                for (int i = 0; i < _externalSaveables.Count; i++)
                    _externalSaveables[i]?.WriteToSave(_currentSaveData);

                if (itemPersistence != null)
                    itemPersistence.CaptureToSaveData(_currentSaveData);

                string json = JsonUtility.ToJson(_currentSaveData, prettyPrintJson);
                if (!TryWriteAtomicText(SaveFilePath, TempSaveFilePath, BackupSaveFilePath, json, out string writeError))
                {
                    Debug.LogError($"[SaveService] Gagal atomic write: {writeError}", this);
                    return false;
                }

                OnGameSaved?.Invoke(_currentSaveData);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveService] Gagal menyimpan game: {ex.Message}", this);
                return false;
            }
        }

        [ContextMenu("Load Game")]
        public bool LoadGame()
        {
            TLS_SaveData loadedData = null;
            string source = null;

            if (TryLoadFromPath(SaveFilePath, out loadedData, out string mainError))
            {
                source = "main";
            }
            else if (TryLoadFromPath(BackupSaveFilePath, out loadedData, out string bakError))
            {
                source = "bak";
                Debug.LogWarning(
                    $"[SaveService] Main save corrupt/unusable ({mainError}). Recovered from .bak. ({bakError})",
                    this);
            }
            else
            {
                if (!string.IsNullOrEmpty(mainError) && HasSaveFile())
                    Debug.LogError($"[SaveService] Main save failed: {mainError}", this);

                if (!string.IsNullOrEmpty(bakError) && HasBackupSaveFile())
                    Debug.LogError($"[SaveService] Backup save failed: {bakError}", this);

                // §40.4 Safe default recovery — never silently destroy last valid files.
                loadedData = SaveValidator.CreateSafeDefault();
                source = "safe-default";
                Debug.LogWarning("[SaveService] No valid save found. Using safe defaults.", this);
            }

            return ApplyLoadedData(loadedData, source);
        }

        /// <summary>
        /// §40.2 — wipe run-scoped save mirrors while keeping permanent unlocks.
        /// Prefer <c>LoomMetaManager.ApplyDeathPersistenceRules</c> as the gameplay entry point (T-96).
        /// </summary>
        public void ApplyDeathPersistenceReset()
        {
            _currentSaveData ??= SaveValidator.CreateSafeDefault();
            _currentSaveData.EnsureValidStructure();
            _currentSaveData.ClearRunTransientState();
        }

        public void SetBenangTakdir(int amount)
        {
            _currentSaveData ??= SaveValidator.CreateSafeDefault();
            _currentSaveData.EnsureValidStructure();
            _currentSaveData.PermanentUnlockData.BenangTakdir = Mathf.Max(0, amount);
        }

        public int GetBenangTakdir()
        {
            _currentSaveData ??= SaveValidator.CreateSafeDefault();
            _currentSaveData.EnsureValidStructure();
            return Mathf.Max(0, _currentSaveData.PermanentUnlockData.BenangTakdir);
        }

        public LoomProgressionSaveData GetLoomProgression()
        {
            _currentSaveData ??= SaveValidator.CreateSafeDefault();
            _currentSaveData.EnsureValidStructure();
            return _currentSaveData.LoomProgressionData;
        }

        public PermanentUnlockSaveData GetPermanentUnlocks()
        {
            _currentSaveData ??= SaveValidator.CreateSafeDefault();
            _currentSaveData.EnsureValidStructure();
            return _currentSaveData.PermanentUnlockData;
        }

        public bool TryUnlockWeapon(string weaponId) =>
            TryAddUniqueId(_currentSaveData?.PermanentUnlockData?.UnlockedWeaponIds, weaponId);

        public bool TryUnlockArmor(string armorId) =>
            TryAddUniqueId(_currentSaveData?.PermanentUnlockData?.UnlockedArmorIds, armorId);

        public bool TryUnlockMemoryFragment(string fragmentId) =>
            TryAddUniqueId(_currentSaveData?.PermanentUnlockData?.UnlockedMemoryFragmentIds, fragmentId);

        public bool TryRecordBossDialogue(string dialogueId) =>
            TryAddUniqueId(_currentSaveData?.PermanentUnlockData?.BossDialogueHistoryIds, dialogueId);

        [ContextMenu("Delete Save File")]
        public void DeleteSaveFile()
        {
            HasLoadedData = false;
            TryDeleteFile(SaveFilePath);
            TryDeleteFile(TempSaveFilePath);
            // Keep .bak unless explicitly wiped — safer for recovery; wipe bak too on full reset.
            TryDeleteFile(BackupSaveFilePath);
            _currentSaveData = SaveValidator.CreateSafeDefault();
            Debug.Log($"[SaveService] Save files cleared under {Application.persistentDataPath}", this);
        }

        /// <summary>Legacy debug/menu alias used by TLSDebugMenu reflection.</summary>
        public void DeleteSave() => DeleteSaveFile();

        public static void SaveNow()
        {
            if (Instance == null)
                Instance = FindFirstObjectByType<SaveService>();

            Instance?.SaveGame();
        }

        public void AddPermanentHealth(float amount = 0f)
        {
            if (amount <= 0f)
                return;

            _currentSaveData ??= SaveValidator.CreateSafeDefault();
            _currentSaveData.EnsureValidStructure();
            _currentSaveData.PlayerProgressionData.PermanentUpgradeIds.Add($"max_health_{amount}");
            SaveGame();
        }

        private bool ApplyLoadedData(TLS_SaveData loadedData, string source)
        {
            if (loadedData == null)
                return false;

            if (!SaveVersionMigrator.TryMigrateToLatest(loadedData, out _))
            {
                Debug.LogError($"[SaveService] Migration failed for source={source}. Falling back to safe defaults.", this);
                loadedData = SaveValidator.CreateSafeDefault();
            }

            if (!SaveValidator.IsValid(loadedData))
            {
                Debug.LogError($"[SaveService] Validasi gagal setelah migrasi (source={source}). Safe defaults applied.", this);
                loadedData = SaveValidator.CreateSafeDefault();
            }

            _currentSaveData = loadedData;
            HasLoadedData = true;

            for (int i = 0; i < _externalSaveables.Count; i++)
                _externalSaveables[i]?.ReadFromSave(_currentSaveData);

            if (itemPersistence != null)
                itemPersistence.ApplyFromSaveData(_currentSaveData);

            OnGameLoaded?.Invoke(_currentSaveData);
            return source != "safe-default" || !HasSaveFile();
        }

        private static bool TryLoadFromPath(string path, out TLS_SaveData data, out string error)
        {
            data = null;
            error = null;

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                error = "file missing";
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    error = "empty file";
                    return false;
                }

                data = JsonUtility.FromJson<TLS_SaveData>(json);
                if (data == null)
                {
                    error = "json parse null";
                    return false;
                }

                data.EnsureValidStructure();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                data = null;
                return false;
            }
        }

        /// <summary>
        /// §40.4 — write <paramref name="tempPath"/>, promote previous main to <paramref name="backupPath"/>,
        /// then atomically replace main. A failed write must not destroy the last valid main.
        /// </summary>
        public static bool TryWriteAtomicText(
            string mainPath,
            string tempPath,
            string backupPath,
            string content,
            out string error)
        {
            error = null;

            try
            {
                string directory = Path.GetDirectoryName(mainPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                // Always stage into .tmp first.
                File.WriteAllText(tempPath, content);

                if (File.Exists(mainPath))
                {
                    // File.Replace atomically swaps temp→main and writes previous main→bak when supported.
                    try
                    {
                        File.Replace(tempPath, mainPath, backupPath, ignoreMetadataErrors: true);
                        return true;
                    }
                    catch (PlatformNotSupportedException)
                    {
                        // Fallback path for platforms without Replace.
                    }
                    catch (IOException)
                    {
                        // Fall through to copy/move fallback.
                    }

                    File.Copy(mainPath, backupPath, overwrite: true);
                    File.Copy(tempPath, mainPath, overwrite: true);
                    TryDeleteFile(tempPath);
                    return true;
                }

                // No existing main — move tmp into place; leave any prior bak untouched.
                if (File.Exists(mainPath))
                    File.Delete(mainPath);

                File.Move(tempPath, mainPath);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                // Leave main + bak intact; best-effort purge a partial tmp.
                TryDeleteFile(tempPath);
                return false;
            }
        }

        private static void CaptureRunMetadata(TLS_SaveData data)
        {
            data.RunMetadata ??= new RunMetadataSaveData();
            data.RunMetadata.EnsureInitialized();

            if (RunDirector.Instance != null)
            {
                data.RunMetadata.GeneratorVersion = Mathf.Max(1, RunDirector.Instance.GeneratorVersion);
                if (RunDirector.Instance.RunSeed != 0)
                    data.RunMetadata.LastCompletedRunSeed = RunDirector.Instance.RunSeed;
            }
            else if (data.RunMetadata.GeneratorVersion < 1)
            {
                data.RunMetadata.GeneratorVersion = CombatTaxonomy.ChunkGeneratorVersion;
            }
        }

        private bool TryAddUniqueId(List<string> list, string id)
        {
            if (list == null || string.IsNullOrWhiteSpace(id))
                return false;

            _currentSaveData ??= SaveValidator.CreateSafeDefault();
            _currentSaveData.EnsureValidStructure();

            string normalized = id.Trim().ToLowerInvariant();
            if (list.Contains(normalized))
                return false;

            list.Add(normalized);
            return true;
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] Gagal hapus file '{path}': {ex.Message}");
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
#pragma warning disable CS0618
                SaveSystem.Bind(null);
#pragma warning restore CS0618
            }
        }
    }

    /// <summary>
    /// Compile-safe legacy facade after RenameInPlace to <see cref="SaveService"/> (T-39).
    /// Scene components bind via the preserved script GUID on SaveService.cs.
    /// </summary>
    [Obsolete("Use SaveService (T-39 RenameInPlace).")]
    public static class SaveSystem
    {
        public static SaveService Instance { get; private set; }

        internal static void Bind(SaveService service)
        {
            Instance = service;
        }

        public static void SaveNow() => SaveService.SaveNow();
    }
}
