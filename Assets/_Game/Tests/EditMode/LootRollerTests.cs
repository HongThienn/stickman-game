using NUnit.Framework;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Tests
{
    public class LootRollerTests
    {
        [Test]
        public void GuaranteedItemsAlwaysDrop_AndTotalNeverExceedsCap()
        {
            var guaranteedItem = ScriptableObject.CreateInstance<ItemDefinitionSO>();
            guaranteedItem.ItemId = "mat_guaranteed";
            guaranteedItem.Rarity = ItemRarity.Common;

            var rareItem = ScriptableObject.CreateInstance<ItemDefinitionSO>();
            rareItem.ItemId = "wpn_rare";
            rareItem.Rarity = ItemRarity.Rare;

            var epicItem = ScriptableObject.CreateInstance<ItemDefinitionSO>();
            epicItem.ItemId = "acc_epic";
            epicItem.Rarity = ItemRarity.Epic;

            var table = ScriptableObject.CreateInstance<LootTableSO>();
            table.MaxDropsPerKill = 2;
            table.Entries.Add(new LootEntry { Item = guaranteedItem, DropChance = 1.0f, MinQuantity = 1, MaxQuantity = 1, Priority = 10 });
            table.Entries.Add(new LootEntry { Item = rareItem, DropChance = 0.4f, MinQuantity = 1, MaxQuantity = 1, Priority = 5 });
            table.Entries.Add(new LootEntry { Item = epicItem, DropChance = 0.2f, MinQuantity = 1, MaxQuantity = 1, Priority = 8 });

            var rng = new System.Random(12345);
            int rareDropsNoLuck = 0;

            for (int i = 0; i < 1000; i++)
            {
                var drops = LootRoller.Roll(table, 0f, rng);
                Assert.LessOrEqual(drops.Count, table.MaxDropsPerKill);
                Assert.IsTrue(drops.Exists(d => d.Item == guaranteedItem), "100% item must always drop");
                if (drops.Exists(d => d.Item == rareItem)) rareDropsNoLuck++;
            }

            int rareDropsWithLuck = 0;
            var rngLuck = new System.Random(12345);
            for (int i = 0; i < 1000; i++)
            {
                var drops = LootRoller.Roll(table, 0.25f, rngLuck);
                Assert.LessOrEqual(drops.Count, table.MaxDropsPerKill);
                Assert.IsTrue(drops.Exists(d => d.Item == guaranteedItem));
                if (drops.Exists(d => d.Item == rareItem)) rareDropsWithLuck++;
            }

            Assert.Greater(rareDropsWithLuck, rareDropsNoLuck);

            Object.DestroyImmediate(table);
            Object.DestroyImmediate(guaranteedItem);
            Object.DestroyImmediate(rareItem);
            Object.DestroyImmediate(epicItem);
        }
    }
}
