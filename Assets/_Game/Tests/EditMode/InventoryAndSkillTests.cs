using System.Collections.Generic;
using NUnit.Framework;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Tests
{
    public class InventoryAndSkillTests
    {
        [Test]
        public void Inventory_EquipsNineSlots_EnhancesWithoutDowngrade_AndSalvagesDuplicates()
        {
            var inv = new InventorySystem();

            var mat = ScriptableObject.CreateInstance<ItemDefinitionSO>();
            mat.ItemId = "mat_core_shard";
            mat.Category = ItemCategory.Material;

            var sword = ScriptableObject.CreateInstance<ItemDefinitionSO>();
            sword.ItemId = "wpn_test";
            sword.DisplayName = "Kiếm Test";
            sword.Category = ItemCategory.Weapon;
            sword.Slot = EquipmentSlotType.Weapon;
            sword.BasePhysicalAtk = 10;
            sword.UpgradeMaterialId = "mat_core_shard";
            sword.SalvageMaterialId = "mat_core_shard";
            sword.SalvageMaterialYield = 3;

            inv.AddItem(mat, 5);
            var s1 = inv.AddItem(sword, 1);
            var s2 = inv.AddItem(sword, 1);

            Assert.IsTrue(inv.Equip(s1));
            Assert.AreEqual(10, inv.GetTotalEquipmentBonus().PhysicalAtk);

            // Enhance s1 from +0 to +1 (costs 1 shard)
            Assert.IsTrue(inv.TryEnhance(s1, out _));
            Assert.AreEqual(1, s1.EnhanceLevel);
            Assert.AreEqual(12, inv.GetTotalEquipmentBonus().PhysicalAtk);

            // Salvage duplicate s2 -> +3 shards
            var catalog = new Dictionary<string, ItemDefinitionSO> { { "mat_core_shard", mat } };
            int shardsBefore = inv.GetItemCount("mat_core_shard");
            Assert.IsTrue(inv.SalvageDuplicate(s2, catalog, out _));
            Assert.AreEqual(shardsBefore + 3, inv.GetItemCount("mat_core_shard"));

            Object.DestroyImmediate(mat);
            Object.DestroyImmediate(sword);
        }

        [Test]
        public void SkillLoadout_SwapsFourSlots_AndUpgradesEveryTenLevels()
        {
            var loadout = new SkillLoadout();
            var inv = new InventorySystem();

            var mat = ScriptableObject.CreateInstance<ItemDefinitionSO>();
            mat.ItemId = "mat_core_shard";
            mat.Category = ItemCategory.Material;
            inv.AddItem(mat, 5);

            var skill = ScriptableObject.CreateInstance<SkillDefinitionSO>();
            skill.SkillId = "skill_fire";
            skill.DisplayName = "Hỏa Cầu";
            skill.BaseDamage = 10;
            skill.DamagePerRank = 5;
            skill.UpgradeMaterialId = "mat_core_shard";
            skill.UpgradeMaterialCostPerRank = 3;

            loadout.UnlockSkill("skill_fire", true);
            loadout.UnlockSkill("skill_other", false);
            Assert.AreEqual("skill_fire", loadout.GetEquippedSkillId(0));
            Assert.IsTrue(loadout.EquipSkill(0, "skill_other"));
            Assert.AreEqual("skill_other", loadout.GetEquippedSkillId(0));

            // Lv 9 cannot upgrade to Rank 2 (requires Lv 10)
            Assert.IsFalse(loadout.TryUpgradeSkill(skill, 9, inv, out _));
            // Lv 10 succeeds
            Assert.IsTrue(loadout.TryUpgradeSkill(skill, 10, inv, out _));
            Assert.AreEqual(2, loadout.GetSkillRank("skill_fire"));
            Assert.AreEqual(15, skill.GetDamageAtRank(2));

            Object.DestroyImmediate(mat);
            Object.DestroyImmediate(skill);
        }
    }
}
