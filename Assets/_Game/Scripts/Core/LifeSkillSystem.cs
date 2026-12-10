using System;
using System.Collections.Generic;
using UnityEngine;

namespace StickmanRPG.Core
{
    /// <summary>
    /// 3 Nghề phụ đã chốt: Rèn đúc & Khai khoáng, Chế dược, Thám hiểm.
    /// Bản đầy đủ mở ở cấp 50; bản thử nghiệm hỗ trợ mở sớm để kiểm chứng vòng lặp.
    /// </summary>
    [Serializable]
    public class LifeSkillSystem
    {
        public const int FullGameUnlockLevel = 50;
        public bool PrototypeEarlyUnlock = true;

        private readonly Dictionary<LifeSkillType, int> _skillLevels = new Dictionary<LifeSkillType, int>
        {
            { LifeSkillType.SmithingMining, 1 },
            { LifeSkillType.Alchemy, 1 },
            { LifeSkillType.Exploration, 1 }
        };

        private readonly Dictionary<LifeSkillType, int> _skillXp = new Dictionary<LifeSkillType, int>
        {
            { LifeSkillType.SmithingMining, 0 },
            { LifeSkillType.Alchemy, 0 },
            { LifeSkillType.Exploration, 0 }
        };

        public event Action OnLifeSkillChanged;

        public bool IsUnlocked(int playerLevel) => PrototypeEarlyUnlock || playerLevel >= FullGameUnlockLevel;

        public int GetSkillLevel(LifeSkillType type) => _skillLevels.TryGetValue(type, out int lv) ? lv : 1;
        public int GetSkillXp(LifeSkillType type) => _skillXp.TryGetValue(type, out int xp) ? xp : 0;

        public void RestoreState(int smithLv, int smithXp, int alchLv, int alchXp, int expLv, int expXp)
        {
            _skillLevels[LifeSkillType.SmithingMining] = Mathf.Max(1, smithLv);
            _skillXp[LifeSkillType.SmithingMining] = Mathf.Max(0, smithXp);
            _skillLevels[LifeSkillType.Alchemy] = Mathf.Max(1, alchLv);
            _skillXp[LifeSkillType.Alchemy] = Mathf.Max(0, alchXp);
            _skillLevels[LifeSkillType.Exploration] = Mathf.Max(1, expLv);
            _skillXp[LifeSkillType.Exploration] = Mathf.Max(0, expXp);
            OnLifeSkillChanged?.Invoke();
        }

        public void AddLifeSkillXp(LifeSkillType type, int xp)
        {
            if (xp <= 0) return;
            int current = _skillXp.TryGetValue(type, out int val) ? val : 0;
            current += xp;
            int lv = GetSkillLevel(type);
            while (current >= lv * 30)
            {
                current -= lv * 30;
                lv++;
            }
            _skillXp[type] = current;
            _skillLevels[type] = lv;
            OnLifeSkillChanged?.Invoke();
        }

        public bool CanCraft(CraftingRecipeSO recipe, int playerLevel, InventorySystem inventory, out string reason)
        {
            reason = string.Empty;
            if (recipe == null || recipe.OutputItem == null)
            {
                reason = "Công thức không hợp lệ.";
                return false;
            }
            if (!IsUnlocked(playerLevel))
            {
                reason = $"Nghề phụ mở khóa ở cấp {FullGameUnlockLevel}.";
                return false;
            }
            if (inventory == null)
            {
                reason = "Không có túi đồ.";
                return false;
            }
            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                var ing = recipe.Ingredients[i];
                int have = inventory.GetItemCount(ing.ItemId);
                if (have < ing.Quantity)
                {
                    reason = $"Thiếu {ing.DisplayName} ({have}/{ing.Quantity}).";
                    return false;
                }
            }
            return true;
        }

        public bool TryCraft(CraftingRecipeSO recipe, int playerLevel, InventorySystem inventory, out string message)
        {
            if (!CanCraft(recipe, playerLevel, inventory, out message))
                return false;

            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                var ing = recipe.Ingredients[i];
                inventory.RemoveMaterial(ing.ItemId, ing.Quantity);
            }

            inventory.AddItem(recipe.OutputItem, Mathf.Max(1, recipe.OutputQuantity));
            AddLifeSkillXp(recipe.RequiredLifeSkill, 15);
            message = $"Chế tạo thành công: {recipe.OutputItem.DisplayName} x{recipe.OutputQuantity}!";
            return true;
        }

        public static string GetLabelVi(LifeSkillType type)
        {
            return type switch
            {
                LifeSkillType.SmithingMining => "Rèn Đúc & Khai Khoáng",
                LifeSkillType.Alchemy => "Chế Dược",
                LifeSkillType.Exploration => "Thám Hiểm",
                _ => type.ToString()
            };
        }
    }
}
