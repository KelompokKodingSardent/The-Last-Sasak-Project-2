using System;
using System.Collections.Generic;

namespace TheLastSasak.Systems.Save
{
    [Serializable]
    public class ArtifactSaveData
    {
        public int MaxSlots = 2;
        public List<string> ArtifactIds = new List<string>();

        public void EnsureInitialized()
        {
            if (MaxSlots <= 0) MaxSlots = 2;
            ArtifactIds ??= new List<string>();
        }
    }

    [Serializable]
    public class EquipmentSaveData
    {
        public string WeaponSlot1Id = string.Empty;
        public string WeaponSlot2Id = string.Empty;
        public int ActiveWeaponSlot = 0; // 0 = None, 1 = Slot1, 2 = Slot2

        /// <summary>Legacy single armor id (pre slot split). Migrated into Chest when empty slots.</summary>
        public string ArmorId = string.Empty;

        public string HeadArmorId = string.Empty;
        public string ChestArmorId = string.Empty;
        public string ThighArmorId = string.Empty;
        public string LegsArmorId = string.Empty;

        public ArtifactSaveData Artifacts = new ArtifactSaveData();

        public void EnsureInitialized()
        {
            WeaponSlot1Id ??= string.Empty;
            WeaponSlot2Id ??= string.Empty;
            ArmorId ??= string.Empty;
            HeadArmorId ??= string.Empty;
            ChestArmorId ??= string.Empty;
            ThighArmorId ??= string.Empty;
            LegsArmorId ??= string.Empty;

            // Bridge legacy ArmorId → Chest if remake slots are empty.
            if (string.IsNullOrWhiteSpace(ChestArmorId) && !string.IsNullOrWhiteSpace(ArmorId))
                ChestArmorId = ArmorId;

            Artifacts ??= new ArtifactSaveData();
            Artifacts.EnsureInitialized();
        }
    }
}
