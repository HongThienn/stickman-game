using System;
using System.Collections.Generic;
using UnityEngine;

namespace StickmanRPG.Core
{
    /// <summary>
    /// Quản lý tối đa 4 kỹ năng chủ động trang bị, cho phép đổi tự do từ kho đã sở hữu và nâng cấp mỗi 10 cấp.
    /// </summary>
    [Serializable]
    public class SkillLoadout
    {
        public const int MaxEquippedSlots = 4;

        private readonly HashSet<string> _ownedSkillIds = new HashSet<string>();
        private readonly Dictionary<string, int> _skillRanks = new Dictionary<string, int>();
        private readonly string[] _equippedSlots = new string[MaxEquippedSlots];

        public IReadOnlyCollection<string> OwnedSkillIds => _ownedSkillIds;
        public event Action OnLoadoutChanged;

        public void UnlockSkill(string skillId, bool autoEquipIfEmpty = true)
        {
            if (string.IsNullOrEmpty(skillId)) return;
            bool isNew = _ownedSkillIds.Add(skillId);
            if (!_skillRanks.ContainsKey(skillId))
                _skillRanks[skillId] = 1;

            if (isNew && autoEquipIfEmpty)
            {
                for (int i = 0; i < MaxEquippedSlots; i++)
                {
                    if (string.IsNullOrEmpty(_equippedSlots[i]))
                    {
                        _equippedSlots[i] = skillId;
                        break;
                    }
                }
            }
            OnLoadoutChanged?.Invoke();
        }

        public bool OwnsSkill(string skillId) => !string.IsNullOrEmpty(skillId) && _ownedSkillIds.Contains(skillId);

        public int GetSkillRank(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return 1;
            return _skillRanks.TryGetValue(skillId, out int rank) ? rank : 1;
        }

        public string GetEquippedSkillId(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= MaxEquippedSlots) return null;
            return _equippedSlots[slotIndex];
        }

        public bool EquipSkill(int slotIndex, string skillId)
        {
            if (slotIndex < 0 || slotIndex >= MaxEquippedSlots) return false;
            if (!OwnsSkill(skillId)) return false;

            // Avoid duplicate in another slot by swapping
            int existingSlot = -1;
            for (int i = 0; i < MaxEquippedSlots; i++)
            {
                if (_equippedSlots[i] == skillId)
                {
                    existingSlot = i;
                    break;
                }
            }

            string prevInTarget = _equippedSlots[slotIndex];
            _equippedSlots[slotIndex] = skillId;
            if (existingSlot >= 0 && existingSlot != slotIndex)
            {
                _equippedSlots[existingSlot] = prevInTarget;
            }

            OnLoadoutChanged?.Invoke();
            return true;
        }

        public bool CanUpgradeSkill(SkillDefinitionSO skill, int playerLevel, InventorySystem inventory, out string failReason)
        {
            failReason = string.Empty;
            if (skill == null || !OwnsSkill(skill.SkillId))
            {
                failReason = "Chưa sở hữu kỹ năng này.";
                return false;
            }

            int rank = GetSkillRank(skill.SkillId);
            int reqLevel = skill.GetRequiredPlayerLevelForNextRank(rank);
            if (playerLevel < reqLevel)
            {
                failReason = $"Cần cấp {reqLevel} để nâng cấp (hiện tại Lv.{playerLevel}).";
                return false;
            }

            int matCost = skill.GetUpgradeMaterialCost(rank);
            if (!string.IsNullOrEmpty(skill.UpgradeMaterialId) && inventory != null)
            {
                int ownedMat = inventory.GetItemCount(skill.UpgradeMaterialId);
                if (ownedMat < matCost)
                {
                    failReason = $"Thiếu nguyên liệu nâng cấp ({ownedMat}/{matCost}).";
                    return false;
                }
            }

            return true;
        }

        public bool TryUpgradeSkill(SkillDefinitionSO skill, int playerLevel, InventorySystem inventory, out string message)
        {
            if (!CanUpgradeSkill(skill, playerLevel, inventory, out message))
                return false;

            int rank = GetSkillRank(skill.SkillId);
            int matCost = skill.GetUpgradeMaterialCost(rank);
            if (!string.IsNullOrEmpty(skill.UpgradeMaterialId) && inventory != null)
            {
                if (!inventory.RemoveMaterial(skill.UpgradeMaterialId, matCost))
                {
                    message = "Không thể trừ nguyên liệu.";
                    return false;
                }
            }

            _skillRanks[skill.SkillId] = rank + 1;
            message = $"Đã nâng {skill.DisplayName} lên Cấp {rank + 1}!";
            OnLoadoutChanged?.Invoke();
            return true;
        }

        public void RestoreState(IEnumerable<(string skillId, int rank)> owned, string[] equippedSlots)
        {
            _ownedSkillIds.Clear();
            _skillRanks.Clear();
            for (int i = 0; i < MaxEquippedSlots; i++) _equippedSlots[i] = null;

            if (owned != null)
            {
                foreach (var entry in owned)
                {
                    if (string.IsNullOrEmpty(entry.skillId)) continue;
                    _ownedSkillIds.Add(entry.skillId);
                    _skillRanks[entry.skillId] = Mathf.Max(1, entry.rank);
                }
            }

            if (equippedSlots != null)
            {
                for (int i = 0; i < MaxEquippedSlots && i < equippedSlots.Length; i++)
                {
                    string sid = equippedSlots[i];
                    if (!string.IsNullOrEmpty(sid) && _ownedSkillIds.Contains(sid))
                    {
                        _equippedSlots[i] = sid;
                    }
                }
            }

            OnLoadoutChanged?.Invoke();
        }
    }
}
