using UnityEngine;

namespace StickmanRPG.Core
{
    public enum ItemCategory
    {
        Weapon = 0,
        Equipment = 1,
        Consumable = 2,
        Material = 3,
        QuestItem = 4
    }

    public enum ItemRarity
    {
        Common = 0,     // Trắng
        Uncommon = 1,   // Xanh lá
        Rare = 2,       // Xanh lam
        Epic = 3,       // Tím
        Legendary = 4,  // Cam / Vàng kim
        Unique = 5      // Đỏ / Thất thải
    }

    /// <summary>
    /// 9 ô trang bị chính theo thiết kế.
    /// </summary>
    public enum EquipmentSlotType
    {
        Weapon = 0,
        Helmet = 1,
        Armor = 2,
        Gloves = 3,
        Boots = 4,
        Necklace = 5,
        Ring1 = 6,
        Ring2 = 7,
        Charm = 8
    }

    /// <summary>
    /// Khu vực trang bị đặc thù tách riêng cho mở rộng (Thú cưỡi, Sủng vật, Pháp bảo).
    /// </summary>
    public enum SpecialGearSlotType
    {
        Mount = 0,
        Pet = 1,
        Artifact = 2
    }

    public enum WeaponArchetype
    {
        Unarmed = 0,
        Sword = 1,
        Spear = 2,
        HeavyHammer = 3,
        Staff = 4,
        Bow = 5
    }

    [CreateAssetMenu(menuName = "StickmanRPG/Item Definition", fileName = "Item_")]
    public class ItemDefinitionSO : ScriptableObject
    {
        public string ItemId;
        public string DisplayName;
        public Sprite Icon;
        public int RequiredLevel = 1;
        [TextArea(2, 4)]
        public string Description;

        public ItemCategory Category = ItemCategory.Material;
        public ItemRarity Rarity = ItemRarity.Common;
        public EquipmentSlotType Slot = EquipmentSlotType.Weapon;
        public WeaponArchetype WeaponArchetype = WeaponArchetype.Sword;
        public ElementType Element = ElementType.None;

        [Header("Chỉ số cơ bản (gọn, rõ vai trò)")]
        public int BasePhysicalAtk;
        public int BaseMagicAtk;
        public int BaseMaxHp;
        public int BaseDefense;
        public float BaseMoveSpeedBonus;
        public float BaseCritBonus;

        [Header("Hiệu ứng & Lai lịch")]
        public string SpecialEffectDescription;
        public string SourceLabel = "Rơi từ quái / Chế tạo";
        public bool IsTradable = true;
        public bool IsCharacterBound = false;

        [Header("Vật phẩm tiêu hao")]
        public int HealHpAmount;
        public int HealMpAmount;

        [Header("Nâng cấp & Phân giải")]
        public string UpgradeMaterialId = "mat_core_shard";
        public string SalvageMaterialId = "mat_core_shard";
        public int SalvageMaterialYield = 2;

        public bool IsEquippable => Category == ItemCategory.Weapon || Category == ItemCategory.Equipment;
        public bool IsStackable => !IsEquippable;

        public static Color GetRarityColor(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Common => new Color(0.863f, 0.890f, 0.933f),     // #DCE3EE
                ItemRarity.Uncommon => new Color(0.235f, 0.839f, 0.443f),   // #3CD671
                ItemRarity.Rare => new Color(0.239f, 0.647f, 1.000f),       // #3DA5FF
                ItemRarity.Epic => new Color(0.710f, 0.361f, 1.000f),       // #B55CFF
                ItemRarity.Legendary => new Color(1.000f, 0.655f, 0.149f),  // #FFA726
                ItemRarity.Unique => new Color(1.000f, 0.231f, 0.306f),     // #FF3B4E
                _ => Color.white
            };
        }

        public static string GetRarityLabelVi(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Common => "Phổ Thông",
                ItemRarity.Uncommon => "Không Phổ Thông",
                ItemRarity.Rare => "Hiếm",
                ItemRarity.Epic => "Sử Thi",
                ItemRarity.Legendary => "Truyền Thuyết",
                ItemRarity.Unique => "Độc Nhất",
                _ => "Phổ Thông"
            };
        }

        public static string GetSlotLabelVi(EquipmentSlotType slot)
        {
            return slot switch
            {
                EquipmentSlotType.Weapon => "Vũ Khí",
                EquipmentSlotType.Helmet => "Mũ",
                EquipmentSlotType.Armor => "Áo Giáp",
                EquipmentSlotType.Gloves => "Găng Tay",
                EquipmentSlotType.Boots => "Giày",
                EquipmentSlotType.Necklace => "Dây Chuyền",
                EquipmentSlotType.Ring1 => "Nhẫn 1",
                EquipmentSlotType.Ring2 => "Nhẫn 2",
                EquipmentSlotType.Charm => "Ngọc Bội",
                _ => slot.ToString()
            };
        }
    }
}
