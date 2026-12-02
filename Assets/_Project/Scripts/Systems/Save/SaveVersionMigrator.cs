using UnityEngine;

namespace TheLastSasak.Systems.Save
{
    public static class SaveVersionMigrator
    {
        public static bool TryMigrateToLatest(TLS_SaveData data, out string migrationReport)
        {
            if (data == null)
            {
                migrationReport = "SaveData null.";
                return false;
            }

            data.EnsureValidStructure();

            if (data.SaveVersion > TLS_SaveData.LatestSaveVersion)
            {
                migrationReport =
                    $"SaveVersion {data.SaveVersion} lebih baru dari versi aplikasi ({TLS_SaveData.LatestSaveVersion}).";
                Debug.LogError($"[SaveVersionMigrator] {migrationReport}");
                return false;
            }

            int originalVersion = data.SaveVersion;

            if (data.SaveVersion < 1)
            {
                MigrateV0ToV1(data);
                data.SaveVersion = 1;
            }

            if (data.SaveVersion == 1)
            {
                MigrateV1ToV2(data);
                data.SaveVersion = 2;
            }

            data.EnsureValidStructure();

            migrationReport = originalVersion == TLS_SaveData.LatestSaveVersion
                ? $"SaveVersion {data.SaveVersion} valid."
                : $"Migrasi SaveVersion {originalVersion} ke {data.SaveVersion} berhasil.";

            if (originalVersion != TLS_SaveData.LatestSaveVersion)
                Debug.Log($"[SaveVersionMigrator] {migrationReport}");

            return true;
        }

        private static void MigrateV0ToV1(TLS_SaveData data)
        {
            for (int i = 0; i < data.InventorySaveData.Items.Count; i++)
            {
                InventorySlotSaveEntry entry = data.InventorySaveData.Items[i];
                if (!string.IsNullOrWhiteSpace(entry.ItemId))
                {
                    entry.ItemId = entry.ItemId.Trim().ToLowerInvariant();
                    data.InventorySaveData.Items[i] = entry;
                }
            }

            NormalizeId(ref data.EquipmentSaveData.WeaponSlot1Id);
            NormalizeId(ref data.EquipmentSaveData.WeaponSlot2Id);
            NormalizeId(ref data.EquipmentSaveData.ArmorId);
        }

        private static void MigrateV1ToV2(TLS_SaveData data)
        {
            data.CurrencyData ??= new CurrencySaveData();
            data.CurrencyData.Dinar = Mathf.Max(data.CurrencyData.Dinar, data.CurrencyData.Souls);
            data.CurrencyData.Souls = data.CurrencyData.Dinar;
            data.CurrencyData.EnsureInitialized();

            data.EquipmentSaveData ??= new EquipmentSaveData();
            data.EquipmentSaveData.EnsureInitialized();

            data.LoomProgressionData ??= new LoomProgressionSaveData();
            data.LoomProgressionData.EnsureInitialized();

            data.PermanentUnlockData ??= new PermanentUnlockSaveData();
            data.PermanentUnlockData.EnsureInitialized();

            data.RunMetadata ??= new RunMetadataSaveData();
            data.RunMetadata.EnsureInitialized();

            NormalizeId(ref data.EquipmentSaveData.HeadArmorId);
            NormalizeId(ref data.EquipmentSaveData.ChestArmorId);
            NormalizeId(ref data.EquipmentSaveData.ThighArmorId);
            NormalizeId(ref data.EquipmentSaveData.LegsArmorId);
        }

        private static void NormalizeId(ref string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                id = string.Empty;
                return;
            }

            id = id.Trim().ToLowerInvariant();
        }
    }
}
