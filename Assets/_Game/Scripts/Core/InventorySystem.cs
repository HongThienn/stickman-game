using System;
using System.Collections.Generic;
using UnityEngine;

namespace StickmanRPG.Core
{
    [Serializable]
    public class ItemInstance
    {
        public string InstanceId;
        public ItemDefinitionSO Definition;
        public int Quantity;
        public int EnhanceLevel;

        public ItemInstance(ItemDefinitionSO def, int qty = 1, int enhanceLevel = 0)
        {
            InstanceId = Guid.NewGuid().ToString("N");
            Definition = def;
            Quantity = Mathf.Max(1, qty);
            EnhanceLevel = Mathf.Max(0, enhanceLevel);
        }

        public int EffectivePhysicalAtk => Definition == null ? 0 : Definition.BasePhysicalAtk + (Definition.BasePhysicalAtk > 0 ? EnhanceLevel * 2 : 0);
        public int EffectiveMagicAtk => Definition == null ? 0 : Definition.BaseMagicAtk + (Definition.BaseMagicAtk > 0 ? EnhanceLevel * 2 : 0);
        public int EffectiveMaxHp => Definition == null ? 0 : Definition.BaseMaxHp + (Definition.BaseMaxHp > 0 ? EnhanceLevel * 10 : 0);
        public int EffectiveDefense => Definition == null ? 0 : Definition.BaseDefense + (Definition.BaseDefense > 0 ? EnhanceLevel * 1 : 0);
        public float EffectiveMoveSpeedBonus => Definition == null ? 0f : Definition.BaseMoveSpeedBonus;
        public float EffectiveCritBonus => Definition == null ? 0f : Definition.BaseCritBonus;

        public string GetDisplayNameWithLevel()
        {
            if (Definition == null) return "Không xác định";
            return EnhanceLevel > 0 ? $"{Definition.DisplayName} +{EnhanceLevel}" : Definition.DisplayName;
        }
    }

    /// <summary>
    /// Kho đồ, 9 ô trang bị chính, nâng cấp trang bị (không tụt cấp) và phân giải đồ trùng.
    /// </summary>
    [Serializable]
    public class InventorySystem
    {
        public const int MaxEnhanceLevel = 10;

        private readonly List<ItemInstance> _items = new List<ItemInstance>();
        private readonly Dictionary<EquipmentSlotType, ItemInstance> _equipped = new Dictionary<EquipmentSlotType, ItemInstance>();
        private readonly Dictionary<SpecialGearSlotType, ItemInstance> _specialGear = new Dictionary<SpecialGearSlotType, ItemInstance>();

        public IReadOnlyList<ItemInstance> Items => _items;
        public IReadOnlyDictionary<EquipmentSlotType, ItemInstance> Equipped => _equipped;
        public IReadOnlyDictionary<SpecialGearSlotType, ItemInstance> SpecialGear => _specialGear;

        public event Action OnInventoryChanged;

        public ItemInstance AddItem(ItemDefinitionSO def, int qty = 1)
        {
            if (def == null || qty <= 0) return null;

            if (def.IsStackable)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    if (_items[i].Definition != null && _items[i].Definition.ItemId == def.ItemId)
                    {
                        _items[i].Quantity += qty;
                        OnInventoryChanged?.Invoke();
                        return _items[i];
                    }
                }
                var stacked = new ItemInstance(def, qty);
                _items.Add(stacked);
                OnInventoryChanged?.Invoke();
                return stacked;
            }
            else
            {
                ItemInstance last = null;
                for (int i = 0; i < qty; i++)
                {
                    last = new ItemInstance(def, 1);
                    _items.Add(last);
                }
                OnInventoryChanged?.Invoke();
                return last;
            }
        }

        public int GetItemCount(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;
            int total = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Definition != null && _items[i].Definition.ItemId == itemId)
                    total += _items[i].Quantity;
            }
            return total;
        }

        public ItemInstance FindFirstById(string itemId)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Definition != null && _items[i].Definition.ItemId == itemId)
                    return _items[i];
            }
            return null;
        }

        public bool RemoveMaterial(string itemId, int qty)
        {
            if (string.IsNullOrEmpty(itemId) || qty <= 0) return false;
            if (GetItemCount(itemId) < qty) return false;

            int remaining = qty;
            for (int i = _items.Count - 1; i >= 0 && remaining > 0; i--)
            {
                if (_items[i].Definition != null && _items[i].Definition.ItemId == itemId)
                {
                    int take = Mathf.Min(_items[i].Quantity, remaining);
                    _items[i].Quantity -= take;
                    remaining -= take;
                    if (_items[i].Quantity <= 0)
                        _items.RemoveAt(i);
                }
            }
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool Equip(ItemInstance item)
        {
            if (item == null || item.Definition == null || !item.Definition.IsEquippable)
                return false;

            EquipmentSlotType targetSlot = item.Definition.Slot;
            if (targetSlot == EquipmentSlotType.Ring1 && _equipped.ContainsKey(EquipmentSlotType.Ring1) && !_equipped.ContainsKey(EquipmentSlotType.Ring2))
            {
                targetSlot = EquipmentSlotType.Ring2;
            }

            if (_equipped.TryGetValue(targetSlot, out var previous) && previous != null)
            {
                if (!_items.Contains(previous))
                    _items.Add(previous);
            }

            _items.Remove(item);
            _equipped[targetSlot] = item;
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool Unequip(EquipmentSlotType slot)
        {
            if (!_equipped.TryGetValue(slot, out var item) || item == null)
                return false;

            _equipped.Remove(slot);
            _items.Add(item);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public ItemInstance GetEquipped(EquipmentSlotType slot)
        {
            return _equipped.TryGetValue(slot, out var item) ? item : null;
        }

        public bool IsEquipped(ItemInstance item)
        {
            foreach (var kv in _equipped)
            {
                if (kv.Value == item) return true;
            }
            return false;
        }

        /// <summary>
        /// Nâng cấp trang bị bằng nguyên liệu. Không giảm cấp khi thất bại (theo spec Vertical Slice).
        /// </summary>
        public bool TryEnhance(ItemInstance item, out string message, string extraOreId = "mat_raw_ore", int extraOreCost = 0)
        {
            message = string.Empty;
            if (item == null || item.Definition == null || !item.Definition.IsEquippable)
            {
                message = "Vật phẩm không thể nâng cấp.";
                return false;
            }

            if (item.EnhanceLevel >= MaxEnhanceLevel)
            {
                message = "Trang bị đã đạt cấp tối đa (+10).";
                return false;
            }

            string matId = string.IsNullOrEmpty(item.Definition.UpgradeMaterialId) ? "mat_core_shard" : item.Definition.UpgradeMaterialId;
            int matCost = 1 + item.EnhanceLevel;

            if (GetItemCount(matId) < matCost)
            {
                message = $"Cần {matCost} nguyên liệu lõi (hiện có {GetItemCount(matId)}).";
                return false;
            }

            if (extraOreCost > 0 && GetItemCount(extraOreId) < extraOreCost)
            {
                message = $"Cần {extraOreCost} Quặng Thô (hiện có {GetItemCount(extraOreId)}).";
                return false;
            }

            RemoveMaterial(matId, matCost);
            if (extraOreCost > 0) RemoveMaterial(extraOreId, extraOreCost);

            item.EnhanceLevel++;
            message = $"Cường hóa thành công: {item.GetDisplayNameWithLevel()}!";
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool SalvageDuplicate(ItemInstance item, Dictionary<string, ItemDefinitionSO> catalog, out string message)
        {
            message = string.Empty;
            if (item == null || item.Definition == null || !item.Definition.IsEquippable)
            {
                message = "Không thể phân giải vật phẩm này.";
                return false;
            }

            if (IsEquipped(item))
            {
                message = "Hãy tháo trang bị trước khi phân giải.";
                return false;
            }

            if (!_items.Remove(item))
            {
                message = "Không tìm thấy vật phẩm trong túi đồ.";
                return false;
            }

            string matId = string.IsNullOrEmpty(item.Definition.SalvageMaterialId) ? "mat_core_shard" : item.Definition.SalvageMaterialId;
            int yield = Mathf.Max(1, item.Definition.SalvageMaterialYield + item.EnhanceLevel);

            if (catalog != null && catalog.TryGetValue(matId, out var matDef))
            {
                AddItem(matDef, yield);
            }

            message = $"Đã phân giải {item.GetDisplayNameWithLevel()} → +{yield} nguyên liệu nâng cấp.";
            OnInventoryChanged?.Invoke();
            return true;
        }

        public EquipmentStatBonus GetTotalEquipmentBonus()
        {
            var total = new EquipmentStatBonus();
            foreach (var kv in _equipped)
            {
                var item = kv.Value;
                if (item == null || item.Definition == null) continue;
                total.PhysicalAtk += item.EffectivePhysicalAtk;
                total.MagicAtk += item.EffectiveMagicAtk;
                total.MaxHp += item.EffectiveMaxHp;
                total.Defense += item.EffectiveDefense;
                total.MoveSpeedBonus += item.EffectiveMoveSpeedBonus;
                total.CritBonus += item.EffectiveCritBonus;
            }
            return total;
        }

        public void ClearAll()
        {
            _items.Clear();
            _equipped.Clear();
            _specialGear.Clear();
            OnInventoryChanged?.Invoke();
        }

        public ItemInstance AddRestoredItem(ItemDefinitionSO def, int qty, int enhanceLevel)
        {
            if (def == null || qty <= 0) return null;
            var inst = new ItemInstance(def, qty, enhanceLevel);
            _items.Add(inst);
            OnInventoryChanged?.Invoke();
            return inst;
        }

        public bool EquipRestored(EquipmentSlotType slot, ItemInstance item)
        {
            if (item == null || item.Definition == null || !item.Definition.IsEquippable) return false;
            _items.Remove(item);
            _equipped[slot] = item;
            OnInventoryChanged?.Invoke();
            return true;
        }
    }
}
