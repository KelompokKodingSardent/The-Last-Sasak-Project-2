using System;
using System.Collections.Generic;
using TheLastSasak.Data;

namespace TheLastSasak.Systems.Save
{
    [Serializable]
    public class PlayerProgressionSaveData
    {
        public int PermanentLevel = 1;
        public List<string> PermanentUpgradeIds = new List<string>();

        public void EnsureInitialized()
        {
            if (PermanentLevel < 1) PermanentLevel = 1;
            PermanentUpgradeIds ??= new List<string>();
        }
    }

    [Serializable]
    public class CurrencySaveData
    {
        /// <summary>Legacy field name; mirrors permanent Dinar wallet when synced.</summary>
        public int Souls = 0;

        /// <summary>§29 / §40.3 permanent meta currency (Dinar). Kept in sync with <see cref="Souls"/>.</summary>
        public int Dinar = 0;

        public void EnsureInitialized()
        {
            if (Souls < 0) Souls = 0;
            if (Dinar < 0) Dinar = 0;

            // Prefer the higher of the two mirrors so v1→v2 migration never loses balance.
            int synced = Math.Max(Souls, Dinar);
            Souls = synced;
            Dinar = synced;
        }
    }

    [Serializable]
    public class SettingsSaveData
    {
        public float MasterVolume = 1.0f;
        public float SfxVolume = 1.0f;
        public float MusicVolume = 1.0f;
        public float DialogueVolume = 1.0f;

        /// <summary>§38 Camera Shake slider (0–1).</summary>
        public float CameraShakeIntensity = 1.0f;
        public bool HitFlashEnabled = true;
        public bool ReducedFlash = false;
        public bool SubtitlesEnabled = true;
        public bool ColorIndependentTelegraphs = true;

        public void EnsureInitialized()
        {
            MasterVolume = Clamp01(MasterVolume);
            SfxVolume = Clamp01(SfxVolume);
            MusicVolume = Clamp01(MusicVolume);
            DialogueVolume = Clamp01(DialogueVolume);
            CameraShakeIntensity = Clamp01(CameraShakeIntensity);
        }

        static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }
    }

    /// <summary>§40.3 Alat Tenun Sukarara / Loom permanent progression.</summary>
    [Serializable]
    public class LoomProgressionSaveData
    {
        public int LoomLevel = 0;
        public int LoomExperience = 0;
        public List<string> UnlockedNodeIds = new List<string>();

        public void EnsureInitialized()
        {
            if (LoomLevel < 0) LoomLevel = 0;
            if (LoomExperience < 0) LoomExperience = 0;
            UnlockedNodeIds ??= new List<string>();
        }
    }

    /// <summary>§40.3 permanent unlock catalogs + narrative history.</summary>
    [Serializable]
    public class PermanentUnlockSaveData
    {
        public int BenangTakdir = 0;
        public List<string> UnlockedWeaponIds = new List<string>();
        public List<string> UnlockedArmorIds = new List<string>();
        public List<string> UnlockedMemoryFragmentIds = new List<string>();
        public List<string> BossDialogueHistoryIds = new List<string>();

        public void EnsureInitialized()
        {
            if (BenangTakdir < 0) BenangTakdir = 0;
            UnlockedWeaponIds ??= new List<string>();
            UnlockedArmorIds ??= new List<string>();
            UnlockedMemoryFragmentIds ??= new List<string>();
            BossDialogueHistoryIds ??= new List<string>();
        }
    }

    /// <summary>§22 / §40 — seed metadata persisted with the save (not run-transient XP/Dinar).</summary>
    [Serializable]
    public class RunMetadataSaveData
    {
        public int GeneratorVersion = CombatTaxonomy.ChunkGeneratorVersion;
        public int LastCompletedRunSeed = 0;

        public void EnsureInitialized()
        {
            if (GeneratorVersion < 1)
                GeneratorVersion = CombatTaxonomy.ChunkGeneratorVersion;
        }
    }

    [Serializable]
    public class TLS_SaveData
    {
        /// <summary>v1 = pre-remake item domain; v2 = §40.3 permanent + GeneratorVersion schema.</summary>
        public const int LatestSaveVersion = 2;

        public int SaveVersion = LatestSaveVersion;
        public string LastSavedUtc = string.Empty;

        public PlayerProgressionSaveData PlayerProgressionData = new PlayerProgressionSaveData();
        public CurrencySaveData CurrencyData = new CurrencySaveData();
        public InventorySaveData InventorySaveData = new InventorySaveData();
        public EquipmentSaveData EquipmentSaveData = new EquipmentSaveData();
        public SettingsSaveData SettingsData = new SettingsSaveData();
        public LoomProgressionSaveData LoomProgressionData = new LoomProgressionSaveData();
        public PermanentUnlockSaveData PermanentUnlockData = new PermanentUnlockSaveData();
        public RunMetadataSaveData RunMetadata = new RunMetadataSaveData();

        public void EnsureValidStructure()
        {
            PlayerProgressionData ??= new PlayerProgressionSaveData();
            PlayerProgressionData.EnsureInitialized();

            CurrencyData ??= new CurrencySaveData();
            CurrencyData.EnsureInitialized();

            InventorySaveData ??= new InventorySaveData();
            InventorySaveData.EnsureInitialized();

            EquipmentSaveData ??= new EquipmentSaveData();
            EquipmentSaveData.EnsureInitialized();

            SettingsData ??= new SettingsSaveData();
            SettingsData.EnsureInitialized();

            LoomProgressionData ??= new LoomProgressionSaveData();
            LoomProgressionData.EnsureInitialized();

            PermanentUnlockData ??= new PermanentUnlockSaveData();
            PermanentUnlockData.EnsureInitialized();

            RunMetadata ??= new RunMetadataSaveData();
            RunMetadata.EnsureInitialized();
        }

        /// <summary>
        /// §40.2 — clear run-scoped values that must not survive death.
        /// Permanent unlocks / Loom / Benang Takdir / Memory Fragments are preserved.
        /// Runtime managers (XP, Dinar wallet, Jampi, Stamps, evolution) are reset by
        /// <c>LoomMetaManager.ApplyDeathPersistenceRules</c> before this save snapshot.
        /// </summary>
        public void ClearRunTransientState()
        {
            EnsureValidStructure();

            // Ensure persisted currency mirrors never carry run Dinar across death.
            CurrencyData.Souls = 0;
            CurrencyData.Dinar = 0;

            // Permanent catalogs (LoomProgressionData / PermanentUnlockData) intentionally untouched.
        }
    }
}
