using StickmanRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// TASK 2 — Hộp thoại NPC ở mép dưới màn hình theo chuẩn TASK 0 (#111521, viền #3A4668).
    /// Hiển thị chân dung Stickman, tên NPC, vai trò, nội dung tiếng Việt, nút lựa chọn & Tiếp tục.
    /// </summary>
    public class DialoguePanelUI : MonoBehaviour
    {
        private GameObject _rootPanel;
        private Text _npcNameText;
        private Text _npcRoleText;
        private Text _bodyText;
        private Image _portraitIcon;
        private Image _questBadgeIcon;
        private Button _serviceBtn;
        private Text _serviceBtnLabel;

        private NpcRoleKind _currentRole;
        public bool IsOpen => _rootPanel != null && _rootPanel.activeSelf;

        private void Start()
        {
            BuildUI();
        }

        private void BuildUI()
        {
            var theme = UIHelpers.Theme;
            var canvas = UIHelpers.CreateOverlayCanvas("DialogueCanvas", 25);

            _rootPanel = UIHelpers.CreatePanel(canvas.transform, "DialogueBox",
                new Vector2(0.14f, 0.03f), new Vector2(0.86f, 0.25f), Vector2.zero, Vector2.zero,
                theme != null ? theme.PanelBase : new Color(0.067f, 0.082f, 0.129f, 0.95f));

            // Left portrait box
            var portraitBox = UIHelpers.CreatePanel(_rootPanel.transform, "PortraitFrame",
                new Vector2(0.02f, 0.10f), new Vector2(0.15f, 0.90f), Vector2.zero, Vector2.zero,
                theme != null ? theme.SlotBase : new Color(0.14f, 0.17f, 0.26f));

            var iconGo = new GameObject("PortraitSprite");
            iconGo.transform.SetParent(portraitBox.transform, false);
            var ir = iconGo.AddComponent<RectTransform>();
            ir.anchorMin = new Vector2(0.14f, 0.14f);
            ir.anchorMax = new Vector2(0.86f, 0.86f);
            ir.offsetMin = ir.offsetMax = Vector2.zero;
            _portraitIcon = iconGo.AddComponent<Image>();
            _portraitIcon.preserveAspect = true;

            var qGo = new GameObject("QuestBadge");
            qGo.transform.SetParent(portraitBox.transform, false);
            var qr = qGo.AddComponent<RectTransform>();
            qr.anchorMin = new Vector2(0.68f, 0.68f);
            qr.anchorMax = new Vector2(1.02f, 1.02f);
            qr.offsetMin = qr.offsetMax = Vector2.zero;
            _questBadgeIcon = qGo.AddComponent<Image>();
            _questBadgeIcon.preserveAspect = true;

            // Middle text area
            _npcNameText = UIHelpers.CreateText(_rootPanel.transform, "NpcName", "VÕ SƯ HƯỚNG DẪN", 20, TextAnchor.MiddleLeft,
                theme != null ? theme.ActionSelected : Color.yellow,
                new Vector2(0.17f, 0.70f), new Vector2(0.55f, 0.94f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _npcRoleText = UIHelpers.CreateText(_rootPanel.transform, "NpcRole", "Hướng Dẫn Tân Thủ", 14, TextAnchor.MiddleLeft,
                theme != null ? theme.ActionInteract : Color.cyan,
                new Vector2(0.55f, 0.70f), new Vector2(0.76f, 0.94f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _bodyText = UIHelpers.CreateText(_rootPanel.transform, "Body", "", 16, TextAnchor.UpperLeft,
                theme != null ? theme.TextPrimary : Color.white,
                new Vector2(0.17f, 0.10f), new Vector2(0.76f, 0.68f), Vector2.zero, Vector2.zero);

            // Right action buttons
            _serviceBtn = UIHelpers.CreateButton(_rootPanel.transform, "ServiceBtn", "Mở Dịch Vụ", 15,
                theme != null ? theme.SlotBase : new Color(0.14f, 0.17f, 0.26f), Color.white,
                new Vector2(0.78f, 0.52f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero, OnServiceClicked);
            _serviceBtnLabel = _serviceBtn.GetComponentInChildren<Text>();

            UIHelpers.CreateButton(_rootPanel.transform, "ContinueBtn", "Tiếp Tục", 16,
                theme != null ? theme.ActionConfirm : new Color(0.16f, 0.71f, 0.39f), Color.white,
                new Vector2(0.78f, 0.12f), new Vector2(0.98f, 0.46f), Vector2.zero, Vector2.zero, Close);

            _rootPanel.SetActive(false);
        }

        public void OpenDialogue(string npcName, NpcRoleKind role)
        {
            if (_rootPanel == null) BuildUI();
            _currentRole = role;

            var session = GameSession.Instance;
            var theme = UIHelpers.Theme;
            var q = session?.Quests?.CurrentQuest;

            _npcNameText.text = npcName.ToUpperInvariant();
            if (role == NpcRoleKind.Mentor)
            {
                _npcRoleText.text = "Hướng Dẫn Nhiệm Vụ";
                if (_portraitIcon != null && theme != null) _portraitIcon.sprite = theme.MapNpcDot;
                if (_questBadgeIcon != null && theme != null)
                {
                    _questBadgeIcon.gameObject.SetActive(true);
                    _questBadgeIcon.sprite = q == null ? theme.QuestCompleteBadge : (q.CurrentCount > 0 ? theme.QuestActiveBadge : theme.QuestAvailableBadge);
                }

                bool canOfferRematch = session != null && session.PrototypeCompleted && q == null;
                _bodyText.text = q != null && q.Definition != null
                    ? $"Nhiệm vụ hiện tại: [{q.Definition.Title}] ({q.CurrentCount}/{q.Definition.RequiredCount}).\n{q.Definition.Description}"
                    : (canOfferRematch
                        ? "Bạn đã hoàn tất chuỗi thử thách mở đầu! Có thể nhận nhiệm vụ phụ [Thử Thách Tái Đấu Thủ Vệ] (lặp lại) để kiếm thêm XP và Quặng Xanh."
                        : "Tuyệt vời! Bạn đã hoàn tất chuỗi thử thách mở đầu. Hãy tiếp tục săn Boss Thủ Vệ hoặc thử phối hợp bộ kỹ năng mới!");

                _serviceBtn.gameObject.SetActive(true);
                _serviceBtnLabel.text = canOfferRematch ? "Nhận Tái Đấu Boss" : "Xem Bảng Kỹ Năng [K]";
            }
            else if (role == NpcRoleKind.Blacksmith)
            {
                _npcRoleText.text = "Rèn Đúc & Nâng Cấp";
                if (_portraitIcon != null && theme != null) _portraitIcon.sprite = theme.IconAnvil;
                if (_questBadgeIcon != null) _questBadgeIcon.gameObject.SetActive(false);

                _bodyText.text = "Mang Mảnh Lõi Quái và Quặng Thô tới đây! Ta sẽ cường hóa vũ khí (không lo tụt cấp) hoặc rèn Kiếm Lửa, Búa Thủ Vệ cho ngươi.";
                _serviceBtn.gameObject.SetActive(true);
                _serviceBtnLabel.text = "Mở Lò Rèn";
            }
            else if (role == NpcRoleKind.Alchemist)
            {
                _npcRoleText.text = "Chế Dược & Hồi Phục";
                if (_portraitIcon != null && theme != null) _portraitIcon.sprite = theme.IconAlchemy;
                if (_questBadgeIcon != null) _questBadgeIcon.gameObject.SetActive(false);

                _bodyText.text = "Thu thập Thảo Dược Rạn Nứt ngoài Field 01 rồi quay lại đây để điều chế Thuốc Hồi Sinh Lực giúp trụ vững trước Boss!";
                _serviceBtn.gameObject.SetActive(true);
                _serviceBtnLabel.text = "Mở Bàn Chế Dược";
            }

            _rootPanel.SetActive(true);
            UIHelpers.AnimatePanelOpen(_rootPanel);
            PlayerInputReader.IsAnyMenuOpen = true;
            ThirdPersonCameraController.SetCursorLocked(false);
        }

        private void OnServiceClicked()
        {
            GameAudioManager.EnsureInstance().PlayUiClick();
            var role = _currentRole;
            var session = GameSession.Instance;
            if (role == NpcRoleKind.Mentor && session != null && session.PrototypeCompleted && session.Quests?.CurrentQuest == null)
            {
                session.Quests.StartQuestById("quest_09_boss_rematch");
                session.SaveProgressSilent();
                session.NotifyToast("Đã nhận nhiệm vụ phụ: Thử Thách Tái Đấu Thủ Vệ!");
                Close();
                return;
            }

            Close();
            var ui = FindFirstObjectByType<UIManager>();
            if (ui == null) return;

            if (role == NpcRoleKind.Blacksmith) ui.OpenForgeAlchemyPanel(0);
            else if (role == NpcRoleKind.Alchemist) ui.OpenForgeAlchemyPanel(1);
            else if (role == NpcRoleKind.Mentor) ui.OpenSkillBookFromExternal();
        }

        public void Close()
        {
            if (_rootPanel == null) return;
            if (_rootPanel.activeSelf) GameAudioManager.EnsureInstance().PlayUiClick();
            _rootPanel.SetActive(false);
            PlayerInputReader.IsAnyMenuOpen = false;
            ThirdPersonCameraController.SetCursorLocked(true);
        }
    }
}
