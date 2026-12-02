using System;
using System.Collections.Generic;

namespace TheLastSasak.Systems.Save
{
    [Serializable]
    public struct InventorySlotSaveEntry
    {
        public int SlotIndex;
        public string ItemId;
        public int Quantity;

        public InventorySlotSaveEntry(int slotIndex, string itemId, int quantity)
        {
            SlotIndex = slotIndex;
            ItemId = itemId;
            Quantity = quantity;
        }
    }

    [Serializable]
    public class InventorySaveData
    {
        public int Capacity = 20;
        public List<InventorySlotSaveEntry> Items = new List<InventorySlotSaveEntry>();

        public void EnsureInitialized()
        {
            if (Capacity <= 0) Capacity = 20;
            Items ??= new List<InventorySlotSaveEntry>();

            for (int i = Items.Count - 1; i >= 0; i--)
            {
                InventorySlotSaveEntry entry = Items[i];
                if (entry.Quantity < 0)
                {
                    entry.Quantity = 0;
                    Items[i] = entry;
                }

                if (string.IsNullOrWhiteSpace(entry.ItemId) && entry.Quantity <= 0)
                    Items.RemoveAt(i);
            }
        }
    }
}
