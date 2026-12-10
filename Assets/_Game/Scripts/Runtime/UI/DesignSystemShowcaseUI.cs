using StickmanRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Scene mẫu TASK 0: minh họa toàn bộ hệ thống UI (panel, nút 4 trạng thái, thanh tài nguyên,
    /// ô kỹ năng 3 trạng thái, 6 khung phẩm chất không chỉ dựa vào màu, 3 huy hiệu NV & 6 ngọc nguyên tố)
    /// đối chiếu song song trên nền Tối (#0D111A) và nền Sáng (#E8ECF4).
    /// </summary>
    public class DesignSystemShowcaseUI : MonoBehaviour
    {
        private void Start()
        {
            UIHelpers.EnsureDOTweenInitialized();
            GameSession.EnsureInstance();
            PlayerInputReader.IsAnyMenuOpen = true;
            ThirdPersonCameraController.SetCursorLocked(false);

            BuildShowcase();
        }

        private void BuildShowcase()
        {
            var theme = UIHelpers.Theme;
            var canvas = UIHelpers.CreateOverlayCanvas("Task0DesignShowcaseCanvas", 20);

            // Split Dark (#0D111A) left vs Light (#E8ECF4) right
            var darkHalf = UIHelpers.CreatePanel(canvas.transform, "DarkBackdrop", new Vector2(0f, 0f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero, new Color(0.051f, 0.067f, 0.102f, 1f));
            var lightHalf = UIHelpers.CreatePanel(canvas.transform, "LightBackdrop", new Vector2(0.5f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, theme != null ? theme.LightShowcaseBg : new Color(0.91f, 0.925f, 0.957f, 1f));

            // Remove chamfered sprite from full-bleed background halves
            darkHalf.GetComponent<Image>().sprite = null;
            lightHalf.GetComponent<Image>().sprite = null;

            BuildHalfColumn(darkHalf.transform, "NỀN TỐI (#0D111A)", Color.white, theme);
            BuildHalfColumn(lightHalf.transform, "NỀN SÁNG (#E8ECF4)", new Color(0.10f, 0.13f, 0.20f), theme);
        }

        private void BuildHalfColumn(Transform root, string header, Color headerColor, UIDesignThemeSO theme)
        {
            UIHelpers.CreateText(root, "Hdr", $"TASK 0 DESIGN SYSTEM — {header}", 20, TextAnchor.MiddleCenter, headerColor, new Vector2(0.04f, 0.93f), new Vector2(0.96f, 0.99f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Row 1: Panels & 4 Button States
            var card = UIHelpers.CreatePanel(root, "SamplePanel", new Vector2(0.04f, 0.72f), new Vector2(0.42f, 0.90f), Vector2.zero, Vector2.zero, theme != null ? theme.PanelBase : new Color(0.067f, 0.082f, 0.129f, 0.94f));
            UIHelpers.CreateText(card.transform, "PTitle", "KHUNG PANEL CHUẨN", 15, TextAnchor.UpperLeft, theme != null ? theme.ActionSelected : Color.yellow, new Vector2(0.08f, 0.62f), new Vector2(0.92f, 0.90f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.CreateText(card.transform, "PBody", "Viền #3A4668 · Bo vát 8px\nĐộ đệm 16px · Bóng đổ", 13, TextAnchor.UpperLeft, theme != null ? theme.TextSecondary : Color.gray, new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.60f), Vector2.zero, Vector2.zero);

            var btnNormal = UIHelpers.CreateButton(root, "BtnNormal", "Xác Nhận", 14, theme != null ? theme.ActionConfirm : Color.green, Color.white, new Vector2(0.45f, 0.82f), new Vector2(0.69f, 0.90f), Vector2.zero, Vector2.zero);
            UIHelpers.ApplyButtonState(btnNormal, UIInteractiveState.Normal);

            var btnSelected = UIHelpers.CreateButton(root, "BtnSelected", "Đang Chọn", 14, theme != null ? theme.SlotBase : Color.blue, Color.white, new Vector2(0.71f, 0.82f), new Vector2(0.96f, 0.90f), Vector2.zero, Vector2.zero);
            UIHelpers.ApplyButtonState(btnSelected, UIInteractiveState.Selected);

            var btnInteract = UIHelpers.CreateButton(root, "BtnInteract", "Tương Tác [E]", 14, theme != null ? theme.ActionInteract : Color.cyan, new Color(0.05f, 0.08f, 0.12f), new Vector2(0.45f, 0.72f), new Vector2(0.69f, 0.80f), Vector2.zero, Vector2.zero);
            var btnLocked = UIHelpers.CreateButton(root, "BtnLocked", "Bị Khóa", 14, Color.gray, Color.white, new Vector2(0.71f, 0.72f), new Vector2(0.96f, 0.80f), Vector2.zero, Vector2.zero);
            UIHelpers.ApplyButtonState(btnLocked, UIInteractiveState.Locked);

            // Row 2: 4 Resource Bars + 3 Skill Slot States
            var (hpF, hpT) = UIHelpers.CreateBar(root, "HPBar", theme != null ? theme.ResourceHp : Color.red, new Vector2(0.04f, 0.63f), new Vector2(0.46f, 0.68f), Vector2.zero, Vector2.zero);
            hpF.fillAmount = 0.82f; hpT.text = "Máu 160 / 195";

            var (mpF, mpT) = UIHelpers.CreateBar(root, "MPBar", theme != null ? theme.ResourceMana : Color.blue, new Vector2(0.04f, 0.56f), new Vector2(0.46f, 0.61f), Vector2.zero, Vector2.zero);
            mpF.fillAmount = 0.68f; mpT.text = "Mana 58 / 85";

            var (stF, stT) = UIHelpers.CreateBar(root, "StamBar", theme != null ? theme.ResourceStamina : Color.yellow, new Vector2(0.04f, 0.49f), new Vector2(0.46f, 0.54f), Vector2.zero, Vector2.zero);
            stF.fillAmount = 0.55f; stT.text = "Thể Lực 55%";

            var (xpF, xpT) = UIHelpers.CreateBar(root, "XPBar", theme != null ? theme.ResourceXp : Color.magenta, new Vector2(0.04f, 0.42f), new Vector2(0.46f, 0.47f), Vector2.zero, Vector2.zero);
            xpF.fillAmount = 0.45f; xpT.text = "Kinh Nghiệm 45%";

            var sReady = UIHelpers.CreateSkillSlot(root, "SlotReady", new Vector2(0.50f, 0.46f), new Vector2(0.64f, 0.66f), ElementType.Phong.GetElementColor(), UIInteractiveState.Normal, 0f, "Sẵn Sàng");
            var sCd = UIHelpers.CreateSkillSlot(root, "SlotCooldown", new Vector2(0.66f, 0.46f), new Vector2(0.80f, 0.66f), ElementType.Hoa.GetElementColor(), UIInteractiveState.Cooldown, 0.55f, "3.2s");
            var sLock = UIHelpers.CreateSkillSlot(root, "SlotLocked", new Vector2(0.82f, 0.46f), new Vector2(0.96f, 0.66f), ElementType.Am.GetElementColor(), UIInteractiveState.Locked, 0f, "Lv.10");

            // Row 3: 6 Rarity Frames (Non-color visual differences)
            UIHelpers.CreateText(root, "RarHdr", "6 BẬC PHẨM CHẤT (VIỀN + BIỂU TƯỢNG RIÊNG):", 14, TextAnchor.MiddleLeft, headerColor, new Vector2(0.04f, 0.35f), new Vector2(0.96f, 0.40f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            for (int i = 0; i < 6; i++)
            {
                var r = (ItemRarity)i;
                float x0 = 0.04f + i * 0.155f;
                UIHelpers.CreateRaritySlot(root, $"Rar_{r}", r, new Vector2(x0, 0.21f), new Vector2(x0 + 0.14f, 0.34f), i == 2, i == 5, i == 4);
                UIHelpers.CreateText(root, $"RLbl_{i}", ItemDefinitionSO.GetRarityLabelVi(r), 11, TextAnchor.UpperCenter, ItemDefinitionSO.GetRarityColor(r), new Vector2(x0, 0.16f), new Vector2(x0 + 0.14f, 0.21f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            }

            // Row 4: 3 Quest Badges + 6 Elemental Orbs
            if (theme != null)
            {
                CreateBadgeIcon(root, "QAvail", theme.QuestAvailableBadge, new Vector2(0.05f, 0.04f), new Vector2(0.14f, 0.14f));
                CreateBadgeIcon(root, "QAct", theme.QuestActiveBadge, new Vector2(0.15f, 0.04f), new Vector2(0.24f, 0.14f));
                CreateBadgeIcon(root, "QComp", theme.QuestCompleteBadge, new Vector2(0.25f, 0.04f), new Vector2(0.34f, 0.14f));

                ElementType[] elems = { ElementType.Phong, ElementType.Kim, ElementType.Hoa, ElementType.Quang, ElementType.Am, ElementType.Thuy };
                for (int i = 0; i < elems.Length; i++)
                {
                    float x0 = 0.38f + i * 0.098f;
                    CreateBadgeIcon(root, $"Orb_{elems[i]}", theme.GetElementOrb(elems[i]), new Vector2(x0, 0.04f), new Vector2(x0 + 0.088f, 0.14f));
                }
            }
        }

        private static void CreateBadgeIcon(Transform parent, string name, Sprite sprite, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
        }
    }
}
