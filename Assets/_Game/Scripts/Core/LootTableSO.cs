using System;
using System.Collections.Generic;
using UnityEngine;

namespace StickmanRPG.Core
{
    [Serializable]
    public class LootEntry
    {
        public ItemDefinitionSO Item;
        [Range(0f, 1f)]
        public float DropChance = 1.0f;
        public int MinQuantity = 1;
        public int MaxQuantity = 1;
        public int Priority = 0;
    }

    /// <summary>
    /// Bảng rơi cố định tối đa n món: có món 100%, món khác xét riêng theo độ hiếm, giới hạn tối đa k món mỗi lần hạ quái.
    /// </summary>
    [CreateAssetMenu(menuName = "StickmanRPG/Loot Table", fileName = "LootTable_")]
    public class LootTableSO : ScriptableObject
    {
        public string TableId;
        public int MaxDropsPerKill = 2;
        public List<LootEntry> Entries = new List<LootEntry>();
    }
}
