using System;
using System.Collections.Generic;
using UnityEngine;

namespace StickmanRPG.Core
{
    public struct RolledLootItem
    {
        public ItemDefinitionSO Item;
        public int Quantity;
        public bool WasGuaranteed;
    }

    /// <summary>
    /// Roll vật phẩm rơi theo luật đã chốt:
    /// 1) Mỗi bảng có tối đa n món; món 100% luôn rơi và không bị Luck làm sai lệch.
    /// 2) Các món khác xét xác suất độc lập (Luck chỉ tăng cơ hội rơi thêm).
    /// 3) Cắt gọn tổng số món theo ngưỡng k (MaxDropsPerKill), luôn ưu tiên món 100%.
    /// </summary>
    public static class LootRoller
    {
        public static List<RolledLootItem> Roll(LootTableSO table, float luckBonusDropChance = 0f, System.Random rng = null)
        {
            var result = new List<RolledLootItem>();
            if (table == null || table.Entries == null || table.Entries.Count == 0)
                return result;

            int cap = Mathf.Max(1, table.MaxDropsPerKill);
            var guaranteed = new List<RolledLootItem>();
            var optional = new List<(RolledLootItem drop, int priority, ItemRarity rarity)>();

            for (int i = 0; i < table.Entries.Count; i++)
            {
                var entry = table.Entries[i];
                if (entry == null || entry.Item == null) continue;

                int minQ = Mathf.Max(1, entry.MinQuantity);
                int maxQ = Mathf.Max(minQ, entry.MaxQuantity);
                int qty = rng != null
                    ? rng.Next(minQ, maxQ + 1)
                    : UnityEngine.Random.Range(minQ, maxQ + 1);

                if (entry.DropChance >= 0.9999f)
                {
                    guaranteed.Add(new RolledLootItem
                    {
                        Item = entry.Item,
                        Quantity = qty,
                        WasGuaranteed = true
                    });
                }
                else
                {
                    float effectiveChance = Mathf.Clamp01(entry.DropChance + Mathf.Max(0f, luckBonusDropChance));
                    float roll = rng != null ? (float)rng.NextDouble() : UnityEngine.Random.value;
                    if (roll <= effectiveChance)
                    {
                        optional.Add((new RolledLootItem
                        {
                            Item = entry.Item,
                            Quantity = qty,
                            WasGuaranteed = false
                        }, entry.Priority, entry.Item.Rarity));
                    }
                }
            }

            // Always include guaranteed items first up to cap
            for (int i = 0; i < guaranteed.Count && result.Count < cap; i++)
            {
                result.Add(guaranteed[i]);
            }

            // Sort remaining optional drops by Priority desc, then Rarity desc
            optional.Sort((a, b) =>
            {
                int p = b.priority.CompareTo(a.priority);
                return p != 0 ? p : b.rarity.CompareTo(a.rarity);
            });

            for (int i = 0; i < optional.Count && result.Count < cap; i++)
            {
                result.Add(optional[i].drop);
            }

            return result;
        }
    }
}
