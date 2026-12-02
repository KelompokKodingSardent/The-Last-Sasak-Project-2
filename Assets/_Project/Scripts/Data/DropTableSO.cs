using System;
using UnityEngine;

namespace TheLastSasak.Data
{
    [Serializable]
    public class DropTableEntry
    {
        public DropSourceType sourceType;
        public string sourceId;
        public string itemId;
        public float weight = 1f;
        public int minQty = 1;
        public int maxQty = 1;
        public string pityRule;
    }

    [CreateAssetMenu(fileName = "DRP-", menuName = "The Last Sasak/Data/Drop Table")]
    public class DropTableSO : ScriptableObject
    {
        public string id;
        public string displayName;
        public DropTableEntry[] entries = Array.Empty<DropTableEntry>();
    }
}
