using System;
using UnityEngine;

namespace StickmanRPG.Core
{
    public enum UIInteractiveState
    {
        Normal = 0,
        Selected = 1,
        Locked = 2,
        Cooldown = 3,
        Danger = 4
    }

    /// <summary>
    /// TASK 0 — Art Direction & Design System chuẩn cho toàn bộ UI & Visual Assets của Stickman RPG.
    /// Lưu bảng màu, thông số typography, kích thước layout và bộ sprite 9-slice / huy hiệu / phẩm chất.
    /// </summary>
    [CreateAssetMenu(menuName = "StickmanRPG/UI Design Theme", fileName = "UIDesignTheme")]
    public class UIDesignThemeSO : ScriptableObject
    {
        [Header("1. Màu Nền, Khung & Chữ")]
        public Color BgBackdrop = new Color(0.051f, 0.067f, 0.102f, 0.72f);      // #0D111A
        public Color PanelBase = new Color(0.067f, 0.082f, 0.129f, 0.92f);       // #111521
        public Color SurfaceCard = new Color(0.102f, 0.125f, 0.200f, 0.96f);     // #1A2033
        public Color SlotBase = new Color(0.137f, 0.169f, 0.259f, 1.00f);        // #232B42
        public Color BorderSlate = new Color(0.227f, 0.275f, 0.408f, 1.00f);     // #3A4668
        public Color Divider = new Color(0.165f, 0.200f, 0.302f, 1.00f);         // #2A334D
        public Color LightShowcaseBg = new Color(0.910f, 0.925f, 0.957f, 1.00f); // #E8ECF4

        public Color TextPrimary = new Color(0.957f, 0.969f, 1.000f, 1.00f);     // #F4F7FF
        public Color TextSecondary = new Color(0.651f, 0.706f, 0.816f, 1.00f);   // #A6B4D0
        public Color TextMutedLocked = new Color(0.369f, 0.420f, 0.541f, 1.00f); // #5E6B8A

        [Header("2. Màu Tương Tác, Tài Nguyên & Cảnh Báo")]
        public Color ActionConfirm = new Color(0.157f, 0.706f, 0.388f, 1.00f);   // #28B463
        public Color ActionSelected = new Color(0.961f, 0.773f, 0.259f, 1.00f);  // #F5C542
        public Color ActionInteract = new Color(0.212f, 0.820f, 0.863f, 1.00f);  // #36D1DC

        public Color ResourceHp = new Color(0.902f, 0.224f, 0.275f, 1.00f);      // #E63946
        public Color ResourceMana = new Color(0.200f, 0.522f, 1.000f, 1.00f);    // #3385FF
        public Color ResourceStamina = new Color(0.957f, 0.635f, 0.212f, 1.00f); // #F4A236
        public Color ResourceXp = new Color(0.608f, 0.318f, 0.878f, 1.00f);      // #9B51E0

        public Color CombatDanger = new Color(1.000f, 0.180f, 0.298f, 1.00f);    // #FF2E4C
        public Color CombatParryGold = new Color(1.000f, 0.820f, 0.231f, 1.00f); // #FFD13B
        public Color CombatSafeHeal = new Color(0.220f, 0.851f, 0.459f, 1.00f);  // #38D975

        [Header("3. Typography & Layout Metrics (1920x1080)")]
        public int FontH1 = 28;
        public int FontH2 = 19;
        public int FontBody = 16;
        public int FontNumeric = 18;
        public int FontCaption = 13;
        public int PanelPadding = 16;
        public int CardGap = 12;
        public int BorderThickness = 2;
        public int ChamferRadius = 8;

        [Header("4. Bộ Sprite UI 9-Slice & Trạng Thái")]
        public Sprite PanelChamfer;
        public Sprite ButtonChamfer;
        public Sprite BarFrame;
        public Sprite BarFill;
        public Sprite SkillSlotFrame;
        public Sprite CooldownRadialMask;

        [Header("5. Khung Phẩm Chất (6 bậc: Phổ Thông -> Độc Nhất)")]
        public Sprite[] RarityFrames = new Sprite[6];

        [Header("6. Huy Hiệu Nhiệm Vụ & Biểu Tượng Trạng Thái")]
        public Sprite QuestAvailableBadge;
        public Sprite QuestActiveBadge;
        public Sprite QuestCompleteBadge;
        public Sprite LockIcon;
        public Sprite CheckmarkIcon;
        public Sprite NewSparkleIcon;

        [Header("7. Ngọc Nguyên Tố (Phong, Kim, Hỏa, Quang, Ám, Thủy)")]
        public Sprite[] ElementOrbs = new Sprite[6];

        [Header("8. Biểu Tượng Nghề, So Sánh & Bản Đồ (TASK 2, 4, 5)")]
        public Sprite IconAnvil;
        public Sprite IconAlchemy;
        public Sprite IconDummy;
        public Sprite IconArrowUp;
        public Sprite IconArrowDown;
        public Sprite MapPlayerArrow;
        public Sprite MapPortal;
        public Sprite MapEnemyNormal;
        public Sprite MapEnemyElite;
        public Sprite MapEnemyBoss;
        public Sprite MapOre;
        public Sprite MapHerb;
        public Sprite MapChest;
        public Sprite MapNpcDot;

        public Sprite GetRarityFrame(ItemRarity rarity)
        {
            int idx = (int)rarity;
            if (RarityFrames != null && idx >= 0 && idx < RarityFrames.Length)
                return RarityFrames[idx];
            return null;
        }

        public Color GetRarityColor(ItemRarity rarity) => ItemDefinitionSO.GetRarityColor(rarity);

        public Color GetElementColor(ElementType element) => element.GetElementColor();

        public Sprite GetElementOrb(ElementType element)
        {
            int idx = element switch
            {
                ElementType.Phong => 0,
                ElementType.Kim => 1,
                ElementType.Hoa => 2,
                ElementType.Quang => 3,
                ElementType.Am => 4,
                ElementType.Thuy => 5,
                _ => -1
            };
            if (idx >= 0 && ElementOrbs != null && idx < ElementOrbs.Length)
                return ElementOrbs[idx];
            return null;
        }

        public Color GetStateTint(UIInteractiveState state)
        {
            return state switch
            {
                UIInteractiveState.Selected => ActionSelected,
                UIInteractiveState.Locked => TextMutedLocked,
                UIInteractiveState.Cooldown => new Color(0.45f, 0.48f, 0.56f, 0.85f),
                UIInteractiveState.Danger => CombatDanger,
                _ => SlotBase
            };
        }
    }
}
