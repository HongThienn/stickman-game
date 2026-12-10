using System.Collections.Generic;
using Coffee.UIEffects;
using DG.Tweening;
using StickmanRPG.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Quản lý toàn bộ HUD chiến đấu (PC 16:9 + Biến thể Cảm ứng [F9]) và 4 bảng menu RPG chuẩn TASK 0–6:
    /// [C] Chỉ số nhân vật (Xem trước + Cộng vĩnh viễn)
    /// [I] Kho đồ, 9 ô trang bị & Thẻ So sánh trang bị (TASK 4)
    /// [K] Sách Kỹ năng (Icon TASK 3, Đổi 4 ô + Nâng cấp mỗi 10 cấp)
    /// [B] Lò Rèn & Bàn Chế Dược (Tái sử dụng thẻ TASK 4 cho TASK 2)
    /// [M] Bản đồ khu vực mở rộng (MapSystemUI - TASK 5)
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        private Canvas _canvas;

        // HUD elements
        private Text _playerHeaderText;
        private Text _roleBadgeText;
        private Image _hpFill, _mpFill, _stamFill, _xpFill;
        private Text _hpText, _mpText, _stamText, _xpText;

        private readonly Image[] _skillSlotBg = new Image[4];
        private readonly Image[] _skillSlotIcon = new Image[4];
        private readonly Image[] _skillSlotCdSweep = new Image[4];
        private readonly GameObject[] _skillSlotLock = new GameObject[4];
        private readonly UIEffect[] _skillSlotFx = new UIEffect[4];
        private readonly Text[] _skillSlotTitle = new Text[4];
        private readonly Text[] _skillSlotCd = new Text[4];
        private Text _potionCountText;

        private GameObject _bossBarRoot;
        private Image _bossHpFill;
        private Text _bossNameText, _bossHpText;

        private Text _questTitleText, _questDescText, _questProgText;
        private Text _interactPromptText;
        private Text _toastText;
        private float _toastTimer;

        // Touch / Narrow-screen HUD Variant (TASK 1)
        private GameObject _touchHudRoot;
        private Button _touchToggleBtn;
        private Text _touchToggleLabel;
        private bool _touchHudEnabled = false;
        private readonly Image[] _touchSkillIcons = new Image[4];

        // Modals
        private GameObject _statsPanel;
        private GameObject _inventoryPanel;
        private GameObject _skillPanel;
        private GameObject _forgePanel;
        private GameObject _pausePanel;
        private GameObject _settingsPanel;
        private GameObject _guidePanel;
        private GameObject _defeatPanel;
        private GameObject _victoryPanel;
        private Text _pauseAudioLabel;
        private Text _settingsMasterText;
        private Text _settingsSfxText;
        private Text _settingsMusicText;
        private Text _settingsMuteText;
        private Text _settingsUiScaleText;
        private Text _settingsCamSensText;
        private Text _victoryBodyText;
        private float _interactCheckTimer;
        private float _bossLookupTimer;

        private int _stagedStr, _stagedInt, _stagedAgi, _stagedVit, _stagedLuk;
        private Transform _statsBodyContainer;
        private Transform _invSlotsContainer;
        private Transform _invBagContainer;
        private Transform _invCompareContainer;
        private ItemInstance _selectedBagItem;
        private readonly HashSet<string> _seenItemInstanceIds = new HashSet<string>();

        private Transform _skillListContainer;
        private Transform _forgeListContainer;
        private int _forgeTab = 0;

        private PlayerController _player;
        private CombatController _combat;
        private LockOnSystem _lockOn;
        private BossThuVeController _boss;
        private MapSystemUI _mapUi;
        private DialoguePanelUI _dialogueUi;

        // TASK 4: Live 3D Character Preview in Equipment Modal
        private GameObject _invPreviewRoot;
        private Camera _invPreviewCam;
        private RenderTexture _invPreviewRt;
        private StickmanVisualRig _invPreviewRig;
        private RawImage _invPreviewRawImg;

        private void Start()
        {
            UIHelpers.EnsureDOTweenInitialized();
            var session = GameSession.EnsureInstance();
            _player = FindFirstObjectByType<PlayerController>();
            _combat = FindFirstObjectByType<CombatController>();
            _lockOn = FindFirstObjectByType<LockOnSystem>();
            _boss = FindFirstObjectByType<BossThuVeController>();
            _mapUi = FindFirstObjectByType<MapSystemUI>();
            _dialogueUi = FindFirstObjectByType<DialoguePanelUI>();

            // Seed existing starter items as seen so newly looted gear gets NewSparkle
            if (session.Inventory != null)
            {
                for (int i = 0; i < session.Inventory.Items.Count; i++)
                    _seenItemInstanceIds.Add(session.Inventory.Items[i].InstanceId);
            }

            BuildHUD();
            BuildTouchHUD();
            BuildPanels();

            session.OnToastMessage += ShowToast;
            session.Stats.OnStatsChanged += RefreshAll;
            session.Inventory.OnInventoryChanged += RefreshAll;
            session.Skills.OnLoadoutChanged += RefreshAll;
            session.Quests.OnQuestProgressUpdated += RefreshAll;
            session.OnPrototypeVictory += OpenVictoryPanel;
            session.OnPlayerDefeated += OpenDefeatPanel;
            session.OnPauseChanged += HandlePauseChanged;

            RefreshAll();
        }

        private void OnDestroy()
        {
            PlayerInputReader.TouchMoveOverride = Vector2.zero;
            if (_invPreviewRt != null)
            {
                _invPreviewRt.Release();
                Destroy(_invPreviewRt);
                _invPreviewRt = null;
            }
            if (_invPreviewRoot != null) Destroy(_invPreviewRoot);

            var session = GameSession.Instance;
            if (session == null) return;
            session.OnToastMessage -= ShowToast;
            if (session.Stats != null) session.Stats.OnStatsChanged -= RefreshAll;
            if (session.Inventory != null) session.Inventory.OnInventoryChanged -= RefreshAll;
            if (session.Skills != null) session.Skills.OnLoadoutChanged -= RefreshAll;
            if (session.Quests != null) session.Quests.OnQuestProgressUpdated -= RefreshAll;
            session.OnPrototypeVictory -= OpenVictoryPanel;
            session.OnPlayerDefeated -= OpenDefeatPanel;
            session.OnPauseChanged -= HandlePauseChanged;
        }

        private void Update()
        {
            bool blockingModal = (_defeatPanel != null && _defeatPanel.activeSelf) || (_victoryPanel != null && _victoryPanel.activeSelf);
            if (!blockingModal)
            {
                if (PlayerInputReader.WasKeyPressed(Key.C)) TogglePanel(_statsPanel);
                else if (PlayerInputReader.WasKeyPressed(Key.I)) TogglePanel(_inventoryPanel);
                else if (PlayerInputReader.WasKeyPressed(Key.K)) TogglePanel(_skillPanel);
                else if (PlayerInputReader.WasKeyPressed(Key.B)) TogglePanel(_forgePanel);
                else if (PlayerInputReader.WasKeyPressed(Key.H)) TogglePanel(_guidePanel);
                else if (PlayerInputReader.WasKeyPressed(Key.M)) _mapUi?.ToggleExpandedMap();
                else if (PlayerInputReader.WasKeyPressed(Key.F9)) ToggleTouchHud();
                else if (PlayerInputReader.WasKeyPressed(Key.P)) TogglePauseMenu();
                else if (PlayerInputReader.WasKeyPressed(Key.Escape))
                {
                    if (HasAnySubModalOpen()) CloseAllEverywhere();
                    else TogglePauseMenu();
                }
            }

            if (_inventoryPanel != null && _inventoryPanel.activeSelf && _invPreviewRig != null && _invPreviewCam != null)
            {
                _invPreviewRig.UpdateProceduralAnimation(0f, Time.unscaledDeltaTime);
                _invPreviewRig.transform.Rotate(0f, 24f * Time.unscaledDeltaTime, 0f);
                _invPreviewCam.Render();
            }

            UpdateLiveHUD();
        }

        public void OpenForgeAlchemyPanel(int tab)
        {
            _forgeTab = tab;
            CloseAllEverywhere();
            _forgePanel.SetActive(true);
            UIHelpers.AnimatePanelOpen(_forgePanel);
            SyncCursorState();
            RefreshForgePanel();
        }

        public void OpenSkillBookFromExternal()
        {
            CloseAllEverywhere();
            _skillPanel.SetActive(true);
            UIHelpers.AnimatePanelOpen(_skillPanel);
            SyncCursorState();
            RefreshSkillPanel();
        }

        private bool HasAnySubModalOpen()
        {
            return _statsPanel.activeSelf || _inventoryPanel.activeSelf || _skillPanel.activeSelf || _forgePanel.activeSelf
                   || (_guidePanel != null && _guidePanel.activeSelf)
                   || (_settingsPanel != null && _settingsPanel.activeSelf)
                   || (_mapUi != null && _mapUi.IsExpandedMapOpen)
                   || (_dialogueUi != null && _dialogueUi.IsOpen);
        }

        public void CloseModalsFromExternal()
        {
            _statsPanel.SetActive(false);
            _inventoryPanel.SetActive(false);
            _skillPanel.SetActive(false);
            _forgePanel.SetActive(false);
            if (_guidePanel != null) _guidePanel.SetActive(false);
            if (_settingsPanel != null) _settingsPanel.SetActive(false);
            if (_pausePanel != null) _pausePanel.SetActive(false);
            _dialogueUi?.Close();
            _stagedStr = _stagedInt = _stagedAgi = _stagedVit = _stagedLuk = 0;
        }

        private void CloseAllEverywhere()
        {
            CloseModalsFromExternal();
            _mapUi?.CloseExpandedMap();
            GameSession.Instance?.SetPaused(false);
            SyncCursorState();
        }

        private void TogglePanel(GameObject panel)
        {
            if (panel == null) return;
            GameAudioManager.EnsureInstance().PlayUiClick();
            bool next = !panel.activeSelf;
            CloseAllEverywhere();
            panel.SetActive(next);
            if (next) UIHelpers.AnimatePanelOpen(panel);
            SyncCursorState();
            if (next) RefreshAll();
        }

        private void TogglePauseMenu()
        {
            if (_pausePanel == null) return;
            GameAudioManager.EnsureInstance().PlayUiClick();
            bool next = !_pausePanel.activeSelf;
            CloseAllEverywhere();
            _pausePanel.SetActive(next);
            if (next)
            {
                RefreshPauseAudioLabel();
                UIHelpers.AnimatePanelOpen(_pausePanel);
                GameSession.Instance?.SetPaused(true);
            }
            else
            {
                GameSession.Instance?.SetPaused(false);
            }
            SyncCursorState();
        }

        private void HandlePauseChanged(bool paused)
        {
            SyncCursorState();
        }

        private void RefreshPauseAudioLabel()
        {
            if (_pauseAudioLabel == null) return;
            bool muted = GameAudioManager.EnsureInstance().IsMuted;
            _pauseAudioLabel.text = muted ? "Âm Thanh: Đã Tắt (Bấm Bật)" : "Âm Thanh: Đang Bật (Bấm Tắt)";
        }

        private void OpenDefeatPanel()
        {
            if (_defeatPanel == null) return;
            CloseModalsFromExternal();
            _mapUi?.CloseExpandedMap();
            _defeatPanel.SetActive(true);
            UIHelpers.AnimatePanelOpen(_defeatPanel);
            SyncCursorState();
        }

        private void OpenVictoryPanel()
        {
            if (_victoryPanel == null) return;
            var session = GameSession.Instance;
            if (session != null && session.Stats != null && _victoryBodyText != null)
            {
                int sec = Mathf.RoundToInt(session.PlayTimeSeconds);
                var role = session.Stats.GetSuggestedRole(session.GetEquippedWeaponArchetype(), session.CountEquippedSupportSkills());
                _victoryBodyText.text =
                    $"Chúc mừng {session.PlayerName} đã đánh bại Boss Thủ Vệ Bãi Tập và hoàn thành chuỗi thử thách Vertical Slice!\n\n" +
                    $"• Cấp độ hiện tại: Lv.{session.Stats.Level} ({CharacterStats.GetRoleLabelVi(role)})\n" +
                    $"• Số lần hạ Boss: {Mathf.Max(1, session.BossDefeatedCount)}\n" +
                    $"• Thời gian chơi: {sec / 60:00}:{sec % 60:00}\n" +
                    "• Phần thưởng mở khóa: Dây Chuyền Nhật Thực (Sử Thi) + mở tự do toàn bản đồ!\n\n" +
                    "Bạn có thể tiếp tục chơi tự do (farm tinh anh/Boss, chế đồ nghề phụ, thử bộ kỹ năng) hoặc quay về Sảnh Tân Thủ.";
            }

            CloseModalsFromExternal();
            _mapUi?.CloseExpandedMap();
            _victoryPanel.SetActive(true);
            UIHelpers.AnimatePanelOpen(_victoryPanel);
            SyncCursorState();
        }

        private void SyncCursorState()
        {
            bool anyOpen = HasAnySubModalOpen()
                           || (_pausePanel != null && _pausePanel.activeSelf)
                           || (_defeatPanel != null && _defeatPanel.activeSelf)
                           || (_victoryPanel != null && _victoryPanel.activeSelf);
            PlayerInputReader.IsAnyMenuOpen = anyOpen;
            ThirdPersonCameraController.SetCursorLocked(!anyOpen);
        }

        private void OpenSettingsPanel()
        {
            if (_settingsPanel == null) return;
            GameAudioManager.EnsureInstance().PlayUiClick();
            CloseModalsFromExternal();
            _mapUi?.CloseExpandedMap();
            _settingsPanel.SetActive(true);
            RefreshSettingsLabels();
            UIHelpers.AnimatePanelOpen(_settingsPanel);
            GameSession.Instance?.SetPaused(true);
            SyncCursorState();
        }

        private void RefreshSettingsLabels()
        {
            var audio = GameAudioManager.EnsureInstance();
            if (_settingsMasterText != null) _settingsMasterText.text = $"Âm lượng tổng (Master): {Mathf.RoundToInt(audio.MasterVolume * 100)}%";
            if (_settingsSfxText != null) _settingsSfxText.text = $"Hiệu ứng chiến đấu (SFX): {Mathf.RoundToInt(audio.SfxVolume * 100)}%";
            if (_settingsMusicText != null) _settingsMusicText.text = $"Nhạc nền ({(audio.HasMusicClip ? "Đang dùng" : "Chưa có asset nhạc")}): {Mathf.RoundToInt(audio.MusicVolume * 100)}%";
            if (_settingsMuteText != null) _settingsMuteText.text = audio.IsMuted ? "Trạng thái: ĐÃ TẮT TIẾNG" : "Trạng thái: ĐANG BẬT ÂM";
            if (_settingsUiScaleText != null) _settingsUiScaleText.text = $"Tỷ lệ Giao Diện (UI): {Mathf.RoundToInt(UIHelpers.GetUiScale() * 100)}%";
            if (_settingsCamSensText != null)
            {
                float s = ThirdPersonCameraController.GetSavedSensitivityMultiplier();
                string lbl = s < 0.8f ? "Thấp" : (s > 1.2f ? "Cao" : "Vừa");
                _settingsCamSensText.text = $"Độ nhạy Camera: {lbl} ({s:0.0}x)";
            }
        }

        private void ToggleTouchHud()
        {
            GameAudioManager.EnsureInstance().PlayUiClick();
            _touchHudEnabled = !_touchHudEnabled;
            if (_touchHudRoot != null) _touchHudRoot.SetActive(_touchHudEnabled);
            if (_touchToggleLabel != null)
                _touchToggleLabel.text = _touchHudEnabled ? "HUD: Cảm Ứng [F9]" : "HUD: PC [F9]";
            if (!_touchHudEnabled) PlayerInputReader.TouchMoveOverride = Vector2.zero;
        }

        private void ShowToast(string msg)
        {
            if (_toastText == null) return;
            _toastText.text = msg;
            _toastText.gameObject.SetActive(true);
            _toastText.transform.DOKill(true);
            _toastText.transform.localScale = Vector3.one;
            _toastText.transform.DOPunchScale(Vector3.one * 0.12f, 0.28f, 6, 0.7f).SetUpdate(true).SetLink(_toastText.gameObject);
            _toastTimer = 3.6f;
        }

        private void BuildHUD()
        {
            var theme = UIHelpers.Theme;
            _canvas = UIHelpers.CreateOverlayCanvas("GameHUDCanvas", 10);

            Color panelBg = theme != null ? theme.PanelBase : new Color(0.067f, 0.082f, 0.129f, 0.92f);

            // Bottom-left Status Card
            var statusCard = UIHelpers.CreatePanel(_canvas.transform, "StatusCard", new Vector2(0.012f, 0.02f), new Vector2(0.26f, 0.24f), Vector2.zero, Vector2.zero, panelBg);
            _playerHeaderText = UIHelpers.CreateText(statusCard.transform, "Header", "Lv.1 Võ Sĩ", 19, TextAnchor.MiddleLeft, Color.white, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _roleBadgeText = UIHelpers.CreateText(statusCard.transform, "Role", "Vai trò: Cân Bằng", 14, TextAnchor.MiddleLeft, theme != null ? theme.ActionInteract : Color.cyan, new Vector2(0.05f, 0.67f), new Vector2(0.95f, 0.80f), Vector2.zero, Vector2.zero);

            (_hpFill, _hpText) = UIHelpers.CreateBar(statusCard.transform, "HPBar", theme != null ? theme.ResourceHp : Color.red, new Vector2(0.05f, 0.48f), new Vector2(0.95f, 0.64f), Vector2.zero, Vector2.zero);
            (_mpFill, _mpText) = UIHelpers.CreateBar(statusCard.transform, "MPBar", theme != null ? theme.ResourceMana : Color.blue, new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.45f), Vector2.zero, Vector2.zero);
            (_stamFill, _stamText) = UIHelpers.CreateBar(statusCard.transform, "StamBar", theme != null ? theme.ResourceStamina : Color.yellow, new Vector2(0.05f, 0.15f), new Vector2(0.95f, 0.27f), Vector2.zero, Vector2.zero);
            (_xpFill, _xpText) = UIHelpers.CreateBar(statusCard.transform, "XPBar", theme != null ? theme.ResourceXp : Color.magenta, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.12f), Vector2.zero, Vector2.zero);

            // Bottom-center 4 Skill Slots (TASK 1 + TASK 3 Icons) + Q Potion
            var skillBar = UIHelpers.CreatePanel(_canvas.transform, "SkillBar", new Vector2(0.32f, 0.02f), new Vector2(0.68f, 0.15f), Vector2.zero, Vector2.zero, panelBg);
            for (int i = 0; i < 4; i++)
            {
                float x0 = 0.02f + i * 0.195f;
                var slotGo = UIHelpers.CreatePanel(skillBar.transform, $"SkillSlot_{i}", new Vector2(x0, 0.08f), new Vector2(x0 + 0.18f, 0.92f), Vector2.zero, Vector2.zero, theme != null ? theme.SlotBase : new Color(0.14f, 0.17f, 0.26f));
                var bgImg = slotGo.GetComponent<Image>();
                if (theme != null && theme.SkillSlotFrame != null) bgImg.sprite = theme.SkillSlotFrame;
                _skillSlotBg[i] = bgImg;
                _skillSlotFx[i] = UIHelpers.AddCooldownEffect(slotGo);

                // Inner Icon (TASK 3 Sprite)
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(slotGo.transform, false);
                var ir = iconGo.AddComponent<RectTransform>();
                ir.anchorMin = new Vector2(0.10f, 0.14f);
                ir.anchorMax = new Vector2(0.90f, 0.88f);
                ir.offsetMin = ir.offsetMax = Vector2.zero;
                _skillSlotIcon[i] = iconGo.AddComponent<Image>();
                _skillSlotIcon[i].preserveAspect = true;

                // Cooldown radial sweep
                var cdGo = new GameObject("CdSweep");
                cdGo.transform.SetParent(slotGo.transform, false);
                var cr = cdGo.AddComponent<RectTransform>();
                cr.anchorMin = new Vector2(0.06f, 0.06f);
                cr.anchorMax = new Vector2(0.94f, 0.94f);
                cr.offsetMin = cr.offsetMax = Vector2.zero;
                var cdImg = cdGo.AddComponent<Image>();
                if (theme != null && theme.CooldownRadialMask != null) cdImg.sprite = theme.CooldownRadialMask;
                cdImg.color = new Color(0.04f, 0.05f, 0.08f, 0.72f);
                cdImg.type = Image.Type.Filled;
                cdImg.fillMethod = Image.FillMethod.Radial360;
                cdImg.fillAmount = 0f;
                _skillSlotCdSweep[i] = cdImg;

                // Insufficient MP / Lock overlay
                var lkGo = new GameObject("LockHint");
                lkGo.transform.SetParent(slotGo.transform, false);
                var lr = lkGo.AddComponent<RectTransform>();
                lr.anchorMin = new Vector2(0.62f, 0.06f);
                lr.anchorMax = new Vector2(0.94f, 0.38f);
                lr.offsetMin = lr.offsetMax = Vector2.zero;
                var lImg = lkGo.AddComponent<Image>();
                if (theme != null && theme.LockIcon != null) lImg.sprite = theme.LockIcon;
                lImg.preserveAspect = true;
                lkGo.SetActive(false);
                _skillSlotLock[i] = lkGo;

                UIHelpers.CreateText(slotGo.transform, "Key", $"[{i + 1}]", 13, TextAnchor.UpperLeft, Color.yellow, new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.98f), Vector2.zero, Vector2.zero, FontStyle.Bold);
                _skillSlotTitle[i] = UIHelpers.CreateText(slotGo.transform, "Title", "", 11, TextAnchor.LowerCenter, Color.white, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.32f), Vector2.zero, Vector2.zero, FontStyle.Bold);
                _skillSlotCd[i] = UIHelpers.CreateText(slotGo.transform, "CD", "", 22, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.3f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, FontStyle.Bold);
            }

            var potGo = UIHelpers.CreatePanel(skillBar.transform, "PotionSlot", new Vector2(0.81f, 0.08f), new Vector2(0.98f, 0.92f), Vector2.zero, Vector2.zero, new Color(0.14f, 0.28f, 0.18f, 0.95f));
            UIHelpers.CreateText(potGo.transform, "Key", "[Q] Thuốc", 13, TextAnchor.UpperCenter, new Color(0.6f, 1f, 0.65f), new Vector2(0.04f, 0.55f), new Vector2(0.96f, 0.95f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _potionCountText = UIHelpers.CreateText(potGo.transform, "Count", "x0", 18, TextAnchor.LowerCenter, Color.white, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.55f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Top-right Quest Tracker & Touch/PC Switch
            var questBox = UIHelpers.CreatePanel(_canvas.transform, "QuestBox", new Vector2(0.73f, 0.69f), new Vector2(0.988f, 0.98f), Vector2.zero, Vector2.zero, panelBg);
            _questTitleText = UIHelpers.CreateText(questBox.transform, "QTitle", "NHIỆM VỤ", 17, TextAnchor.UpperLeft, theme != null ? theme.ActionSelected : Color.yellow, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _questDescText = UIHelpers.CreateText(questBox.transform, "QDesc", "", 14, TextAnchor.UpperLeft, Color.white, new Vector2(0.05f, 0.44f), new Vector2(0.95f, 0.77f), Vector2.zero, Vector2.zero);
            _questProgText = UIHelpers.CreateText(questBox.transform, "QProg", "", 15, TextAnchor.MiddleLeft, new Color(0.45f, 1f, 0.65f), new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.43f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.CreateText(questBox.transform, "KeysHint", "LMB/RMB: Đánh | Space: Né | F: Đỡ/Parry | Tab: Khóa\nE: Tương tác | C/I/K/B/M: Menu | H: Hướng dẫn | P/Esc: Tạm dừng", 12, TextAnchor.LowerLeft, new Color(0.75f, 0.82f, 0.92f), new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.29f), Vector2.zero, Vector2.zero);

            _touchToggleBtn = UIHelpers.CreateButton(_canvas.transform, "HudModeToggle", "HUD: PC [F9]", 12,
                theme != null ? theme.SlotBase : new Color(0.14f, 0.17f, 0.26f), Color.white,
                new Vector2(0.87f, 0.635f), new Vector2(0.988f, 0.68f), Vector2.zero, Vector2.zero, ToggleTouchHud);
            _touchToggleLabel = _touchToggleBtn.GetComponentInChildren<Text>();

            // Top-center Target / Boss Bar (TASK 1)
            _bossBarRoot = UIHelpers.CreatePanel(_canvas.transform, "BossBar", new Vector2(0.28f, 0.89f), new Vector2(0.72f, 0.97f), Vector2.zero, Vector2.zero, new Color(0.10f, 0.04f, 0.06f, 0.92f));
            _bossNameText = UIHelpers.CreateText(_bossBarRoot.transform, "BossName", "MỤC TIÊU", 17, TextAnchor.UpperCenter, new Color(1f, 0.45f, 0.35f), new Vector2(0.04f, 0.52f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.ApplyShinyEffect(_bossNameText.gameObject, 0.50f, 0.20f);
            (_bossHpFill, _bossHpText) = UIHelpers.CreateBar(_bossBarRoot.transform, "BossHp", theme != null ? theme.ResourceHp : Color.red, new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.50f), Vector2.zero, Vector2.zero);
            _bossBarRoot.SetActive(false);

            _toastText = UIHelpers.CreateText(_canvas.transform, "Toast", "", 22, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.45f), new Vector2(0.22f, 0.78f), new Vector2(0.78f, 0.86f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.ApplyShinyEffect(_toastText.gameObject, 0.85f, 0.30f);
            _toastText.gameObject.SetActive(false);

            _interactPromptText = UIHelpers.CreateText(_canvas.transform, "InteractPrompt", "", 20, TextAnchor.MiddleCenter, theme != null ? theme.ActionInteract : Color.cyan, new Vector2(0.32f, 0.17f), new Vector2(0.68f, 0.23f), Vector2.zero, Vector2.zero, FontStyle.Bold);
        }

        private void BuildTouchHUD()
        {
            var theme = UIHelpers.Theme;
            _touchHudRoot = new GameObject("TouchHUDVariant");
            _touchHudRoot.transform.SetParent(_canvas.transform, false);
            var rootRect = _touchHudRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;

            // Left thumbstick pad (ergonomic touch D-pad for narrow screens)
            var dpadBg = UIHelpers.CreatePanel(_touchHudRoot.transform, "VirtualThumbstick",
                new Vector2(0.03f, 0.26f), new Vector2(0.16f, 0.48f), Vector2.zero, Vector2.zero,
                new Color(0.07f, 0.08f, 0.13f, 0.70f));

            AddHoldButton(dpadBg.transform, "Up", "▲", new Vector2(0.33f, 0.66f), new Vector2(0.67f, 0.98f), () => PlayerInputReader.TouchMoveOverride = Vector2.up, () => PlayerInputReader.TouchMoveOverride = Vector2.zero);
            AddHoldButton(dpadBg.transform, "Down", "▼", new Vector2(0.33f, 0.02f), new Vector2(0.67f, 0.34f), () => PlayerInputReader.TouchMoveOverride = Vector2.down, () => PlayerInputReader.TouchMoveOverride = Vector2.zero);
            AddHoldButton(dpadBg.transform, "Left", "◄", new Vector2(0.02f, 0.34f), new Vector2(0.34f, 0.66f), () => PlayerInputReader.TouchMoveOverride = Vector2.left, () => PlayerInputReader.TouchMoveOverride = Vector2.zero);
            AddHoldButton(dpadBg.transform, "Right", "►", new Vector2(0.66f, 0.34f), new Vector2(0.98f, 0.66f), () => PlayerInputReader.TouchMoveOverride = Vector2.right, () => PlayerInputReader.TouchMoveOverride = Vector2.zero);

            // Right ergonomic arc (Attack, Heavy, Dodge, Block/Parry, 4 Skills)
            UIHelpers.CreateButton(_touchHudRoot.transform, "TouchAttack", "ĐÁNH", 20,
                theme != null ? theme.ActionConfirm : Color.green, Color.white,
                new Vector2(0.87f, 0.04f), new Vector2(0.97f, 0.21f), Vector2.zero, Vector2.zero, () => _combat?.TriggerLightAttackFromUI());

            UIHelpers.CreateButton(_touchHudRoot.transform, "TouchHeavy", "NẶNG", 14,
                theme != null ? theme.ResourceStamina : Color.yellow, Color.black,
                new Vector2(0.89f, 0.23f), new Vector2(0.97f, 0.34f), Vector2.zero, Vector2.zero, () => _combat?.TriggerHeavyAttackFromUI());

            UIHelpers.CreateButton(_touchHudRoot.transform, "TouchDodge", "NÉ", 15,
                theme != null ? theme.ActionInteract : Color.cyan, Color.black,
                new Vector2(0.78f, 0.04f), new Vector2(0.86f, 0.16f), Vector2.zero, Vector2.zero, () => _player?.TriggerDodgeFromUI());

            var blkBtn = UIHelpers.CreateButton(_touchHudRoot.transform, "TouchBlock", "ĐỠ", 15,
                theme != null ? theme.CombatParryGold : Color.yellow, Color.black,
                new Vector2(0.78f, 0.18f), new Vector2(0.86f, 0.30f), Vector2.zero, Vector2.zero, () => _combat?.TriggerBlockFromUI(true));
            var blkTrigger = blkBtn.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var upEntry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp };
            upEntry.callback.AddListener(_ => _combat?.TriggerBlockFromUI(false));
            blkTrigger.triggers.Add(upEntry);

            for (int i = 0; i < 4; i++)
            {
                int slot = i;
                float x = 0.72f + (i < 2 ? 0f : 0.08f);
                float y = 0.32f + (i % 2) * 0.12f;
                var sBtn = UIHelpers.CreateButton(_touchHudRoot.transform, $"TouchSkill_{i}", $"S{i + 1}", 13,
                    theme != null ? theme.SlotBase : Color.gray, Color.white,
                    new Vector2(x, y), new Vector2(x + 0.065f, y + 0.105f), Vector2.zero, Vector2.zero, () => _combat?.TryCastSkillSlot(slot));
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(sBtn.transform, false);
                var ir = iconGo.AddComponent<RectTransform>();
                ir.anchorMin = new Vector2(0.15f, 0.15f);
                ir.anchorMax = new Vector2(0.85f, 0.85f);
                ir.offsetMin = ir.offsetMax = Vector2.zero;
                _touchSkillIcons[i] = iconGo.AddComponent<Image>();
                _touchSkillIcons[i].preserveAspect = true;
            }

            UIHelpers.CreateButton(_touchHudRoot.transform, "TouchPotion", "Thuốc [Q]", 12,
                new Color(0.16f, 0.45f, 0.28f), Color.white,
                new Vector2(0.89f, 0.36f), new Vector2(0.97f, 0.45f), Vector2.zero, Vector2.zero, () => _combat?.TryUseHealingPotion());

            UIHelpers.CreateButton(_touchHudRoot.transform, "TouchPause", "Tạm Dừng", 12,
                theme != null ? theme.SlotBase : Color.gray, Color.white,
                new Vector2(0.012f, 0.62f), new Vector2(0.105f, 0.67f), Vector2.zero, Vector2.zero, TogglePauseMenu);

            _touchHudRoot.SetActive(false);
        }

        private static void AddHoldButton(Transform parent, string name, string label, Vector2 aMin, Vector2 aMax, System.Action onDown, System.Action onUp)
        {
            var btn = UIHelpers.CreateButton(parent, name, label, 16, new Color(0.18f, 0.22f, 0.32f, 0.9f), Color.white, aMin, aMax, Vector2.zero, Vector2.zero);
            var trig = btn.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var down = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown };
            down.callback.AddListener(_ => onDown?.Invoke());
            var up = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp };
            up.callback.AddListener(_ => onUp?.Invoke());
            trig.triggers.Add(down);
            trig.triggers.Add(up);
        }

        private void BuildPanels()
        {
            // 1. Character Stats Panel [C]
            _statsPanel = CreateModalWindow("StatsPanel", "CHỈ SỐ NHÂN VẬT [C]", CloseAllEverywhere);
            _statsBodyContainer = UIHelpers.CreatePanel(_statsPanel.transform, "Body", new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.88f), Vector2.zero, Vector2.zero, Color.clear).transform;
            _statsPanel.SetActive(false);

            // 2. Inventory & 9-Slot Equipment + Live 3D Stickman Paperdoll + Comparison Panel [I]
            _inventoryPanel = CreateModalWindow("InventoryPanel", "TÚI ĐỒ, TRANG BỊ 3D & SO SÁNH [I]", CloseAllEverywhere);
            _invSlotsContainer = UIHelpers.CreatePanel(_inventoryPanel.transform, "LeftSlots", new Vector2(0.02f, 0.04f), new Vector2(0.40f, 0.88f), Vector2.zero, Vector2.zero, new Color(0.10f, 0.12f, 0.18f, 0.94f)).transform;
            _invBagContainer = UIHelpers.CreatePanel(_inventoryPanel.transform, "MidBag", new Vector2(0.41f, 0.04f), new Vector2(0.69f, 0.88f), Vector2.zero, Vector2.zero, new Color(0.10f, 0.12f, 0.18f, 0.94f)).transform;
            _invCompareContainer = UIHelpers.CreatePanel(_inventoryPanel.transform, "RightCompare", new Vector2(0.70f, 0.04f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero, new Color(0.10f, 0.12f, 0.18f, 0.94f)).transform;
            _inventoryPanel.SetActive(false);

            // 3. Skill Book Panel [K]
            _skillPanel = CreateModalWindow("SkillPanel", "KỸ NĂNG & NÂNG CẤP MỐC 10 CẤP [K]", CloseAllEverywhere);
            _skillListContainer = UIHelpers.CreatePanel(_skillPanel.transform, "SkillBody", new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero, Color.clear).transform;
            _skillPanel.SetActive(false);

            // 4. Forge & Alchemy Panel [B]
            _forgePanel = CreateModalWindow("ForgePanel", "LÒ RÈN & BÀN CHẾ DƯỢC [B]", CloseAllEverywhere);
            UIHelpers.CreateButton(_forgePanel.transform, "TabForge", "Rèn Đúc & Nâng Cấp", 17, new Color(0.32f, 0.22f, 0.14f), Color.white, new Vector2(0.03f, 0.81f), new Vector2(0.30f, 0.88f), Vector2.zero, Vector2.zero, () => { _forgeTab = 0; RefreshForgePanel(); });
            UIHelpers.CreateButton(_forgePanel.transform, "TabAlchemy", "Chế Dược (Thuốc)", 17, new Color(0.14f, 0.30f, 0.22f), Color.white, new Vector2(0.32f, 0.81f), new Vector2(0.59f, 0.88f), Vector2.zero, Vector2.zero, () => { _forgeTab = 1; RefreshForgePanel(); });
            _forgeListContainer = UIHelpers.CreatePanel(_forgePanel.transform, "ForgeBody", new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.79f), Vector2.zero, Vector2.zero, new Color(0.10f, 0.12f, 0.18f, 0.92f)).transform;
            _forgePanel.SetActive(false);

            BuildExtraLoopModals();
        }

        private void BuildExtraLoopModals()
        {
            var theme = UIHelpers.Theme;
            Color panelBg = theme != null ? theme.PanelBase : new Color(0.067f, 0.082f, 0.129f, 0.96f);

            // 5. Controls & Combat Guide [H]
            _guidePanel = CreateModalWindow("GuidePanel", "HƯỚNG DẪN CHIẾN ĐẤU & HỆ THỐNG [H]", CloseAllEverywhere);
            string guideText =
                "1. ĐIỀU KHIỂN CƠ BẢN:\n" +
                "• W A S D + Ctrl: Di chuyển / Chạy nhanh   |   Chuột + Tab: Xoay camera & Khóa mục tiêu\n" +
                "• Chuột Trái (LMB) / Phải (RMB): Combo 3 đòn / Đòn Nặng\n" +
                "• Space hoặc Shift: Né tránh (i-frame miễn sát thương)   |   F: Đỡ đòn & Perfect Parry\n" +
                "• 1 2 3 4: Tung 4 Kỹ năng   |   Q: Uống thuốc hồi HP/MP   |   E: Tương tác NPC / Đồ vật / Cổng\n\n" +
                "2. ĐỌC ĐÒN KẺ ĐỊCH & BOSS (TELEGRAPH):\n" +
                "• Vòng VÀNG [PARRY]: Bấm F ngay trước lúc trúng đòn (0.22s) để Phản Công 1.5x & làm choáng Boss!\n" +
                "• Vòng ĐỎ [NÉ!]: Đòn phá giáp không thể đỡ — hãy bấm Space/Shift né sang bên.\n\n" +
                "3. TIẾN TRIỂN & MENU NHANH:\n" +
                "• [C] Cộng điểm chỉ số (xem trước -> xác nhận vĩnh viễn)   |   [I] Mặc & So sánh 9 ô đồ\n" +
                "• [K] Đổi 4 kỹ năng & Nâng cấp mốc 10 cấp   |   [B] Lò Rèn & Chế Dược   |   [M] Bản đồ khu vực\n" +
                "• [F9] Bật/tắt HUD Cảm Ứng   |   [P] / [Esc] Tạm dừng & Lưu game";
            UIHelpers.CreateText(_guidePanel.transform, "GuideBody", guideText, 16, TextAnchor.UpperLeft, Color.white, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.86f), Vector2.zero, Vector2.zero);
            _guidePanel.SetActive(false);

            // 6. Pause Menu [P / Esc]
            _pausePanel = UIHelpers.CreatePanel(_canvas.transform, "PausePanel", new Vector2(0.34f, 0.16f), new Vector2(0.66f, 0.86f), Vector2.zero, Vector2.zero, panelBg);
            UIHelpers.CreateText(_pausePanel.transform, "Title", "TẠM DỪNG [P / Esc]", 24, TextAnchor.MiddleCenter, theme != null ? theme.ActionSelected : Color.yellow, new Vector2(0.06f, 0.85f), new Vector2(0.94f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            UIHelpers.CreateButton(_pausePanel.transform, "ResumeBtn", "Tiếp Tục Chiến Đấu", 17, theme != null ? theme.ActionConfirm : new Color(0.18f, 0.62f, 0.35f), Color.white, new Vector2(0.10f, 0.72f), new Vector2(0.90f, 0.82f), Vector2.zero, Vector2.zero, CloseAllEverywhere);
            UIHelpers.CreateButton(_pausePanel.transform, "SaveBtn", "Lưu Tiến Trình Ngay", 17, new Color(0.18f, 0.45f, 0.70f), Color.white, new Vector2(0.10f, 0.59f), new Vector2(0.90f, 0.69f), Vector2.zero, Vector2.zero, () =>
            {
                GameAudioManager.EnsureInstance().PlayUiClick();
                var s = GameSession.Instance;
                string err = "Chưa có session";
                if (s != null && s.SaveProgress(out err)) s.NotifyToast("Đã lưu tiến trình thành công!");
                else s?.NotifyToast($"Không thể lưu: {err}");
            });
            UIHelpers.CreateButton(_pausePanel.transform, "SettingsBtn", "Cài Đặt (Âm Thanh / UI / Camera)", 16, new Color(0.22f, 0.32f, 0.45f), Color.white, new Vector2(0.10f, 0.46f), new Vector2(0.90f, 0.56f), Vector2.zero, Vector2.zero, OpenSettingsPanel);
            UIHelpers.CreateButton(_pausePanel.transform, "GuideBtn", "Hướng Dẫn Điều Khiển [H]", 16, new Color(0.22f, 0.26f, 0.36f), Color.white, new Vector2(0.10f, 0.34f), new Vector2(0.90f, 0.43f), Vector2.zero, Vector2.zero, () => TogglePanel(_guidePanel));

            var audioBtn = UIHelpers.CreateButton(_pausePanel.transform, "MuteBtn", "Âm Thanh: Đang Bật", 15, new Color(0.22f, 0.26f, 0.36f), Color.white, new Vector2(0.10f, 0.23f), new Vector2(0.90f, 0.32f), Vector2.zero, Vector2.zero, () =>
            {
                GameAudioManager.EnsureInstance().ToggleMute();
                RefreshPauseAudioLabel();
            });
            _pauseAudioLabel = audioBtn.GetComponentInChildren<Text>();

            UIHelpers.CreateButton(_pausePanel.transform, "HubBtn", "Về Trung Tâm Tân Thủ", 15, new Color(0.32f, 0.26f, 0.18f), Color.white, new Vector2(0.10f, 0.13f), new Vector2(0.90f, 0.21f), Vector2.zero, Vector2.zero, () =>
            {
                GameAudioManager.EnsureInstance().PlayUiClick();
                GameSession.Instance?.TravelToScene("NewbieHub", "Default");
            });
            UIHelpers.CreateButton(_pausePanel.transform, "TitleBtn", "Về Màn Hình Tạo Nhân Vật", 15, new Color(0.45f, 0.18f, 0.20f), Color.white, new Vector2(0.10f, 0.03f), new Vector2(0.90f, 0.11f), Vector2.zero, Vector2.zero, () =>
            {
                GameAudioManager.EnsureInstance().PlayUiClick();
                GameSession.Instance?.TravelToScene("Bootstrap", "Default");
            });
            _pausePanel.SetActive(false);

            // 6B. Settings Modal (Master / SFX / Music Config / Mute / UI Scale / Camera Sensitivity)
            _settingsPanel = UIHelpers.CreatePanel(_canvas.transform, "SettingsPanel", new Vector2(0.24f, 0.14f), new Vector2(0.76f, 0.86f), Vector2.zero, Vector2.zero, panelBg);
            UIHelpers.CreateText(_settingsPanel.transform, "Title", "CÀI ĐẶT ÂM THANH & TRẢI NGHIỆM", 22, TextAnchor.MiddleCenter, theme != null ? theme.ActionSelected : Color.yellow, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _settingsMasterText = CreateVolumeControlRow(_settingsPanel.transform, "MasterRow", 0.75f,
                () => { var a = GameAudioManager.EnsureInstance(); a.SetMasterVolume(a.MasterVolume - 0.1f); a.PlayUiClick(); RefreshSettingsLabels(); },
                () => { var a = GameAudioManager.EnsureInstance(); a.SetMasterVolume(a.MasterVolume + 0.1f); a.PlayUiClick(); RefreshSettingsLabels(); });

            _settingsSfxText = CreateVolumeControlRow(_settingsPanel.transform, "SfxRow", 0.64f,
                () => { var a = GameAudioManager.EnsureInstance(); a.SetSfxVolume(a.SfxVolume - 0.1f); a.PlayUiClick(); RefreshSettingsLabels(); },
                () => { var a = GameAudioManager.EnsureInstance(); a.SetSfxVolume(a.SfxVolume + 0.1f); a.PlayUiClick(); RefreshSettingsLabels(); });

            _settingsMusicText = CreateVolumeControlRow(_settingsPanel.transform, "MusicRow", 0.53f,
                () => { var a = GameAudioManager.EnsureInstance(); a.SetMusicVolume(a.MusicVolume - 0.1f); RefreshSettingsLabels(); },
                () => { var a = GameAudioManager.EnsureInstance(); a.SetMusicVolume(a.MusicVolume + 0.1f); RefreshSettingsLabels(); });

            var muteRowBtn = UIHelpers.CreateButton(_settingsPanel.transform, "MuteSettingBtn", "Trạng thái âm thanh", 16, new Color(0.20f, 0.25f, 0.36f), Color.white, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.50f), Vector2.zero, Vector2.zero, () =>
            {
                GameAudioManager.EnsureInstance().ToggleMute();
                RefreshSettingsLabels();
            });
            _settingsMuteText = muteRowBtn.GetComponentInChildren<Text>();

            _settingsUiScaleText = UIHelpers.CreateText(_settingsPanel.transform, "UiScaleLbl", "Tỷ lệ Giao Diện (UI): 100%", 15, TextAnchor.MiddleLeft, Color.white, new Vector2(0.08f, 0.31f), new Vector2(0.48f, 0.39f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.CreateButton(_settingsPanel.transform, "Ui85", "85%", 14, new Color(0.18f, 0.22f, 0.32f), Color.white, new Vector2(0.50f, 0.31f), new Vector2(0.63f, 0.39f), Vector2.zero, Vector2.zero, () => { UIHelpers.SetUiScale(0.85f); RefreshSettingsLabels(); });
            UIHelpers.CreateButton(_settingsPanel.transform, "Ui100", "100%", 14, new Color(0.18f, 0.22f, 0.32f), Color.white, new Vector2(0.64f, 0.31f), new Vector2(0.77f, 0.39f), Vector2.zero, Vector2.zero, () => { UIHelpers.SetUiScale(1.00f); RefreshSettingsLabels(); });
            UIHelpers.CreateButton(_settingsPanel.transform, "Ui115", "115%", 14, new Color(0.18f, 0.22f, 0.32f), Color.white, new Vector2(0.78f, 0.31f), new Vector2(0.92f, 0.39f), Vector2.zero, Vector2.zero, () => { UIHelpers.SetUiScale(1.15f); RefreshSettingsLabels(); });

            _settingsCamSensText = UIHelpers.CreateText(_settingsPanel.transform, "CamSensLbl", "Độ nhạy Camera: Vừa", 15, TextAnchor.MiddleLeft, Color.white, new Vector2(0.08f, 0.20f), new Vector2(0.48f, 0.28f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.CreateButton(_settingsPanel.transform, "CamLow", "Thấp", 14, new Color(0.18f, 0.22f, 0.32f), Color.white, new Vector2(0.50f, 0.20f), new Vector2(0.63f, 0.28f), Vector2.zero, Vector2.zero, () => { ThirdPersonCameraController.SetSavedSensitivityMultiplier(0.65f); RefreshSettingsLabels(); });
            UIHelpers.CreateButton(_settingsPanel.transform, "CamMid", "Vừa", 14, new Color(0.18f, 0.22f, 0.32f), Color.white, new Vector2(0.64f, 0.20f), new Vector2(0.77f, 0.28f), Vector2.zero, Vector2.zero, () => { ThirdPersonCameraController.SetSavedSensitivityMultiplier(1.00f); RefreshSettingsLabels(); });
            UIHelpers.CreateButton(_settingsPanel.transform, "CamHigh", "Cao", 14, new Color(0.18f, 0.22f, 0.32f), Color.white, new Vector2(0.78f, 0.20f), new Vector2(0.92f, 0.28f), Vector2.zero, Vector2.zero, () => { ThirdPersonCameraController.SetSavedSensitivityMultiplier(1.45f); RefreshSettingsLabels(); });

            UIHelpers.CreateButton(_settingsPanel.transform, "BackPauseBtn", "Quay Lại Tạm Dừng", 16, theme != null ? theme.ActionConfirm : new Color(0.18f, 0.62f, 0.35f), Color.white, new Vector2(0.18f, 0.05f), new Vector2(0.82f, 0.14f), Vector2.zero, Vector2.zero, () =>
            {
                _settingsPanel.SetActive(false);
                TogglePauseMenu();
            });
            _settingsPanel.SetActive(false);

            // 7. Defeat Modal
            _defeatPanel = UIHelpers.CreatePanel(_canvas.transform, "DefeatPanel", new Vector2(0.29f, 0.22f), new Vector2(0.71f, 0.78f), Vector2.zero, Vector2.zero, new Color(0.12f, 0.05f, 0.07f, 0.97f));
            UIHelpers.CreateText(_defeatPanel.transform, "Title", "BẠN ĐÃ KIỆT SỨC!", 28, TextAnchor.MiddleCenter, theme != null ? theme.CombatDanger : Color.red, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.CreateText(_defeatPanel.transform, "Tips",
                "Đừng lo — toàn bộ trang bị, cấp độ và tiến trình nhiệm vụ đều được giữ nguyên.\n\n" +
                "Mẹo chiến đấu:\n" +
                "• Vòng ĐỎ [NÉ!]: Nhấn Space/Shift để né tránh.\n" +
                "• Vòng VÀNG [PARRY]: Nhấn F đúng lúc để làm choáng Boss.\n" +
                "• Nhấn Q để uống thuốc hồi HP ngay trong trận.",
                16, TextAnchor.UpperCenter, Color.white, new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.75f), Vector2.zero, Vector2.zero);

            UIHelpers.CreateButton(_defeatPanel.transform, "RespawnHub", "Hồi Sinh Tại Sảnh Tân Thủ", 17, new Color(0.18f, 0.56f, 0.34f), Color.white, new Vector2(0.08f, 0.08f), new Vector2(0.48f, 0.24f), Vector2.zero, Vector2.zero, () =>
            {
                GameAudioManager.EnsureInstance().PlayUiClick();
                GameSession.Instance?.RespawnPlayer("NewbieHub", "Default");
            });
            UIHelpers.CreateButton(_defeatPanel.transform, "RetryField", "Thử Lại Ở Field 01", 17, new Color(0.22f, 0.44f, 0.72f), Color.white, new Vector2(0.52f, 0.08f), new Vector2(0.92f, 0.24f), Vector2.zero, Vector2.zero, () =>
            {
                GameAudioManager.EnsureInstance().PlayUiClick();
                GameSession.Instance?.RespawnPlayer("Field_01", "FromHub");
            });
            _defeatPanel.SetActive(false);

            // 8. Prototype Victory Modal
            _victoryPanel = UIHelpers.CreatePanel(_canvas.transform, "VictoryPanel", new Vector2(0.25f, 0.18f), new Vector2(0.75f, 0.84f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.09f, 0.15f, 0.97f));
            var vTitle = UIHelpers.CreateText(_victoryPanel.transform, "Title", "CHIẾN THẮNG! HOÀN THÀNH THỬ THÁCH", 26, TextAnchor.MiddleCenter, theme != null ? theme.ActionSelected : Color.yellow, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.ApplyShinyEffect(vTitle.gameObject, 0.75f, 0.25f);
            _victoryBodyText = UIHelpers.CreateText(_victoryPanel.transform, "Body", "", 16, TextAnchor.UpperLeft, Color.white, new Vector2(0.08f, 0.26f), new Vector2(0.92f, 0.79f), Vector2.zero, Vector2.zero);

            UIHelpers.CreateButton(_victoryPanel.transform, "FreePlayBtn", "Chơi Tiếp (Free Play)", 15, theme != null ? theme.ActionConfirm : new Color(0.18f, 0.62f, 0.35f), Color.white, new Vector2(0.06f, 0.07f), new Vector2(0.35f, 0.21f), Vector2.zero, Vector2.zero, () =>
            {
                GameAudioManager.EnsureInstance().PlayUiClick();
                _victoryPanel.SetActive(false);
                SyncCursorState();
            });
            UIHelpers.CreateButton(_victoryPanel.transform, "BackHubBtn", "Lưu & Về Sảnh Hub", 15, new Color(0.20f, 0.45f, 0.72f), Color.white, new Vector2(0.37f, 0.07f), new Vector2(0.64f, 0.21f), Vector2.zero, Vector2.zero, () =>
            {
                GameAudioManager.EnsureInstance().PlayUiClick();
                _victoryPanel.SetActive(false);
                GameSession.Instance?.TravelToScene("NewbieHub", "Default");
            });
            UIHelpers.CreateButton(_victoryPanel.transform, "NewRunBtn", "Chơi Lại Từ Đầu", 15, new Color(0.45f, 0.24f, 0.20f), Color.white, new Vector2(0.66f, 0.07f), new Vector2(0.94f, 0.21f), Vector2.zero, Vector2.zero, () =>
            {
                GameAudioManager.EnsureInstance().PlayUiClick();
                _victoryPanel.SetActive(false);
                GameSession.Instance?.TravelToScene("Bootstrap", "Default");
            });
            _victoryPanel.SetActive(false);
        }

        private static Text CreateVolumeControlRow(Transform parent, string name, float yMin, UnityEngine.Events.UnityAction onDec, UnityEngine.Events.UnityAction onInc)
        {
            var row = UIHelpers.CreatePanel(parent, name, new Vector2(0.08f, yMin), new Vector2(0.92f, yMin + 0.09f), Vector2.zero, Vector2.zero, new Color(0.11f, 0.13f, 0.19f));
            var txt = UIHelpers.CreateText(row.transform, "Lbl", "", 15, TextAnchor.MiddleLeft, Color.white, new Vector2(0.03f, 0.05f), new Vector2(0.68f, 0.95f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.CreateButton(row.transform, "Dec", "-10%", 14, new Color(0.26f, 0.20f, 0.24f), Color.white, new Vector2(0.70f, 0.12f), new Vector2(0.83f, 0.88f), Vector2.zero, Vector2.zero, onDec);
            UIHelpers.CreateButton(row.transform, "Inc", "+10%", 14, new Color(0.18f, 0.34f, 0.26f), Color.white, new Vector2(0.85f, 0.12f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero, onInc);
            return txt;
        }

        private GameObject CreateModalWindow(string name, string title, UnityEngine.Events.UnityAction onClose)
        {
            var theme = UIHelpers.Theme;
            var win = UIHelpers.CreatePanel(_canvas.transform, name, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), Vector2.zero, Vector2.zero, theme != null ? theme.PanelBase : new Color(0.06f, 0.07f, 0.12f, 0.96f));
            UIHelpers.CreateText(win.transform, "WinTitle", title, 22, TextAnchor.MiddleLeft, theme != null ? theme.ActionSelected : Color.yellow, new Vector2(0.03f, 0.90f), new Vector2(0.84f, 0.98f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.CreateButton(win.transform, "CloseBtn", "Đóng [Esc]", 16, new Color(0.55f, 0.18f, 0.20f), Color.white, new Vector2(0.86f, 0.91f), new Vector2(0.97f, 0.97f), Vector2.zero, Vector2.zero, onClose);
            return win;
        }

        private void UpdateLiveHUD()
        {
            var session = GameSession.Instance;
            if (session == null || session.Stats == null) return;

            var d = session.Stats.GetDerived();
            _hpFill.fillAmount = Mathf.Clamp01((float)session.Stats.CurrentHp / Mathf.Max(1, d.MaxHp));
            _hpText.text = $"HP: {session.Stats.CurrentHp} / {d.MaxHp}" + (_combat != null && _combat.ActiveShield > 0 ? $" (+{_combat.ActiveShield} Khiên)" : "");

            _mpFill.fillAmount = Mathf.Clamp01((float)session.Stats.CurrentMana / Mathf.Max(1, d.MaxMana));
            _mpText.text = $"MP: {session.Stats.CurrentMana} / {d.MaxMana}";

            _stamFill.fillAmount = Mathf.Clamp01(session.Stats.CurrentStamina / session.Stats.MaxStamina);
            _stamText.text = $"Thể lực: {Mathf.RoundToInt(session.Stats.CurrentStamina)}%";

            int nextXp = session.Stats.XpToNextLevel;
            _xpFill.fillAmount = Mathf.Clamp01((float)session.Stats.CurrentXp / Mathf.Max(1, nextXp));
            _xpText.text = $"XP: {session.Stats.CurrentXp}/{nextXp}";

            if (_combat != null && session.Database != null && session.Skills != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    var skill = session.Database.GetSkill(session.Skills.GetEquippedSkillId(i));
                    float cd = _combat.GetSkillRemainingCooldown(i);
                    bool onCd = cd > 0.05f;
                    bool lowMana = skill != null && session.Stats.CurrentMana < skill.ManaCost;

                    _skillSlotCd[i].text = onCd ? $"{cd:0.0}s" : "";
                    if (_skillSlotCdSweep[i] != null && skill != null && skill.Cooldown > 0f)
                        _skillSlotCdSweep[i].fillAmount = onCd ? Mathf.Clamp01(cd / skill.Cooldown) : 0f;

                    if (_skillSlotLock[i] != null)
                        _skillSlotLock[i].SetActive(skill == null || lowMana);

                    if (_skillSlotBg[i] != null)
                    {
                        if (skill == null) _skillSlotBg[i].color = new Color(0.10f, 0.10f, 0.14f, 0.95f);
                        else if (lowMana && !onCd) _skillSlotBg[i].color = new Color(0.45f, 0.12f, 0.15f, 0.95f);
                        else _skillSlotBg[i].color = Color.Lerp(new Color(0.14f, 0.17f, 0.26f), skill.Element.GetElementColor(), onCd ? 0.10f : 0.28f);
                    }

                    if (_skillSlotFx[i] != null)
                        _skillSlotFx[i].toneIntensity = (onCd || lowMana) ? 0.95f : 0f;
                }
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f) _toastText.gameObject.SetActive(false);
            }

            // Re-acquire Boss after respawn + Target / Boss HP Bar (TASK 1 + Stability fix)
            _bossLookupTimer -= Time.unscaledDeltaTime;
            if ((_boss == null || !_boss.IsAlive) && _bossLookupTimer <= 0f)
            {
                _bossLookupTimer = 1.0f;
                var candidate = FindFirstObjectByType<BossThuVeController>();
                if (candidate != null) _boss = candidate;
            }

            EnemyBase targetEnemy = null;
            if (_boss != null && _boss.IsAlive && _boss.IsPlayerInArena)
            {
                targetEnemy = _boss;
            }
            else if (_lockOn != null && _lockOn.CurrentTarget != null)
            {
                targetEnemy = _lockOn.CurrentTarget.GetComponent<EnemyBase>();
            }

            if (targetEnemy != null && targetEnemy.IsAlive)
            {
                _bossBarRoot.SetActive(true);
                string tierPrefix = targetEnemy.Tier == EnemyTier.Boss ? "BOSS: " : (targetEnemy.Tier == EnemyTier.Elite ? "TINH ANH: " : "");
                _bossNameText.text = $"{tierPrefix}{targetEnemy.DisplayName} ({targetEnemy.Element.GetDisplayNameVi()})";
                _bossHpFill.fillAmount = Mathf.Clamp01((float)targetEnemy.CurrentHp / Mathf.Max(1, targetEnemy.MaxHp));
                _bossHpText.text = $"{targetEnemy.CurrentHp} / {targetEnemy.MaxHp}";
            }
            else if (_bossBarRoot.activeSelf)
            {
                _bossBarRoot.SetActive(false);
            }

            // Nearest interact prompt (throttled to ~7 Hz instead of every frame)
            _interactCheckTimer -= Time.unscaledDeltaTime;
            if (_player != null && _interactCheckTimer <= 0f)
            {
                _interactCheckTimer = 0.15f;
                string prompt = "";
                float bestDist = 3.6f;
                var interactables = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
                for (int i = 0; i < interactables.Length; i++)
                {
                    if (!(interactables[i] is IWorldInteractable item) || !item.CanInteract) continue;
                    float dist = Vector3.Distance(_player.transform.position, interactables[i].transform.position);
                    if (dist <= bestDist)
                    {
                        bestDist = dist;
                        prompt = item.InteractPrompt;
                    }
                }
                _interactPromptText.text = prompt;
            }
        }

        private void RefreshAll()
        {
            var session = GameSession.Instance;
            if (session == null || session.Stats == null) return;

            var role = session.Stats.GetSuggestedRole(session.GetEquippedWeaponArchetype(), session.CountEquippedSupportSkills());
            _playerHeaderText.text = $"Lv.{session.Stats.Level} {session.PlayerName}" + (session.Stats.UnspentStatPoints > 0 ? $"  [+{session.Stats.UnspentStatPoints} điểm!]" : "");
            _roleBadgeText.text = $"Gợi ý: {CharacterStats.GetRoleLabelVi(role)}";

            if (session.Database != null && session.Skills != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    string sid = session.Skills.GetEquippedSkillId(i);
                    var s = session.Database.GetSkill(sid);
                    _skillSlotTitle[i].text = s != null ? $"{s.DisplayName} ({s.ManaCost})" : "Trống";
                    if (_skillSlotIcon[i] != null)
                    {
                        _skillSlotIcon[i].sprite = s != null ? s.Icon : null;
                        _skillSlotIcon[i].color = s != null ? Color.white : new Color(1, 1, 1, 0.08f);
                    }
                    if (_touchSkillIcons[i] != null)
                    {
                        _touchSkillIcons[i].sprite = s != null ? s.Icon : null;
                        _touchSkillIcons[i].color = s != null ? Color.white : Color.clear;
                    }
                }
            }

            int pots = session.Inventory.GetItemCount("con_hp_small") + session.Inventory.GetItemCount("con_hp_alchemy");
            _potionCountText.text = $"x{pots}";

            string zoneTag = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Field_01" ? "[Field 01]" : "[Sảnh Tân Thủ]";
            var q = session.Quests?.CurrentQuest;
            if (q != null && q.Definition != null)
            {
                _questTitleText.text = $"{zoneTag} {q.Definition.Title}";
                _questDescText.text = q.Definition.Description;
                _questProgText.text = $"Tiến độ: {q.CurrentCount} / {q.Definition.RequiredCount}";
            }
            else
            {
                _questTitleText.text = $"{zoneTag} HOÀN THÀNH CHUỖI TÂN THỦ";
                _questDescText.text = "Gặp Võ Sư để nhận Thử Thách Tái Đấu Boss, hoặc tự do farm/chế đồ!";
                _questProgText.text = "Mở khóa: Tự do khám phá";
            }

            if (_statsPanel.activeSelf) RefreshStatsPanel();
            if (_inventoryPanel.activeSelf) RefreshInventoryPanel();
            if (_skillPanel.activeSelf) RefreshSkillPanel();
            if (_forgePanel.activeSelf) RefreshForgePanel();
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        private void RefreshStatsPanel()
        {
            ClearChildren(_statsBodyContainer);
            var session = GameSession.Instance;
            var stats = session.Stats;
            int totalStaged = _stagedStr + _stagedInt + _stagedAgi + _stagedVit + _stagedLuk;
            int remaining = stats.UnspentStatPoints - totalStaged;

            UIHelpers.CreateText(_statsBodyContainer, "Points", $"Điểm Chưa Cộng: {remaining} (Tổng hiện có: {stats.UnspentStatPoints})", 20, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.35f), new Vector2(0.02f, 0.90f), new Vector2(0.60f, 0.99f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.CreateText(_statsBodyContainer, "Warn", "LƯU Ý: Điểm đã cộng là VĨNH VIỄN, không thể hoàn tác!", 16, TextAnchor.MiddleRight, new Color(1f, 0.45f, 0.4f), new Vector2(0.48f, 0.90f), new Vector2(0.98f, 0.99f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            (string label, string desc, int baseVal, int staged, System.Action<int> mod)[] rows =
            {
                ("Sức Mạnh", "+2 Tấn công vật lý", stats.Strength, _stagedStr, d => _stagedStr = Mathf.Max(0, _stagedStr + d)),
                ("Trí Lực / Tinh Thần", "+2 Sát thương phép, +5 Mana", stats.Intelligence, _stagedInt, d => _stagedInt = Mathf.Max(0, _stagedInt + d)),
                ("Nhanh Nhẹn / Tốc Độ", "+0.3% Tốc đánh, +0.15% Chạy, +0.1% Né", stats.Agility, _stagedAgi, d => _stagedAgi = Mathf.Max(0, _stagedAgi + d)),
                ("Thể Lực / Sinh Lực", "+12 HP tối đa, +1 Phòng thủ", stats.Vitality, _stagedVit, d => _stagedVit = Mathf.Max(0, _stagedVit + d)),
                ("May Mắn", "+0.15% Bạo kích, +0.1% Cơ hội rơi thêm", stats.Luck, _stagedLuk, d => _stagedLuk = Mathf.Max(0, _stagedLuk + d))
            };

            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                float y1 = 0.86f - i * 0.125f;
                float y0 = y1 - 0.11f;
                var rowGo = UIHelpers.CreatePanel(_statsBodyContainer, $"Row_{i}", new Vector2(0.02f, y0), new Vector2(0.55f, y1), Vector2.zero, Vector2.zero, new Color(0.12f, 0.14f, 0.21f));
                UIHelpers.CreateText(rowGo.transform, "Name", $"{r.label}: {r.baseVal}" + (r.staged > 0 ? $" (+{r.staged})" : ""), 18, TextAnchor.UpperLeft, Color.white, new Vector2(0.03f, 0.46f), new Vector2(0.70f, 0.95f), Vector2.zero, Vector2.zero, FontStyle.Bold);
                UIHelpers.CreateText(rowGo.transform, "Desc", r.desc, 14, TextAnchor.LowerLeft, new Color(0.75f, 0.82f, 0.92f), new Vector2(0.03f, 0.05f), new Vector2(0.70f, 0.46f), Vector2.zero, Vector2.zero);

                UIHelpers.CreateButton(rowGo.transform, "Minus", "-", 20, new Color(0.35f, 0.18f, 0.18f), Color.white, new Vector2(0.73f, 0.15f), new Vector2(0.84f, 0.85f), Vector2.zero, Vector2.zero, () => { r.mod(-1); RefreshStatsPanel(); });
                UIHelpers.CreateButton(rowGo.transform, "Plus", "+", 20, new Color(0.18f, 0.42f, 0.26f), Color.white, new Vector2(0.86f, 0.15f), new Vector2(0.97f, 0.85f), Vector2.zero, Vector2.zero, () =>
                {
                    if (remaining > 0) { r.mod(1); RefreshStatsPanel(); }
                });
            }

            var previewBox = UIHelpers.CreatePanel(_statsBodyContainer, "PreviewBox", new Vector2(0.57f, 0.24f), new Vector2(0.98f, 0.86f), Vector2.zero, Vector2.zero, new Color(0.10f, 0.12f, 0.19f));
            var preview = stats.PreviewAllocation(_stagedStr, _stagedInt, _stagedAgi, _stagedVit, _stagedLuk);
            var b = preview.Before;
            var a = preview.After;
            string previewText =
                "XEM TRƯỚC CHỈ SỐ:\n" +
                $"• Máu tối đa: {b.MaxHp}" + (a.MaxHp > b.MaxHp ? $" → {a.MaxHp}" : "") + "\n" +
                $"• Mana tối đa: {b.MaxMana}" + (a.MaxMana > b.MaxMana ? $" → {a.MaxMana}" : "") + "\n" +
                $"• Công Vật Lý: {b.PhysicalAtk}" + (a.PhysicalAtk > b.PhysicalAtk ? $" → {a.PhysicalAtk}" : "") + "\n" +
                $"• Công Phép: {b.MagicAtk}" + (a.MagicAtk > b.MagicAtk ? $" → {a.MagicAtk}" : "") + "\n" +
                $"• Phòng Thủ: {b.Defense}" + (a.Defense > b.Defense ? $" → {a.Defense}" : "") + "\n" +
                $"• Tốc Đánh: {b.AttackSpeedMultiplier:0.00}x → {a.AttackSpeedMultiplier:0.00}x\n" +
                $"• Né Tránh: {b.DodgeChance * 100f:0.0}% → {a.DodgeChance * 100f:0.0}% (Trần 25%)\n" +
                $"• Bạo Kích: {b.CritChance * 100f:0.0}% → {a.CritChance * 100f:0.0}%\n" +
                $"• Rơi Thêm Đồ (May mắn): +{b.BonusDropChance * 100f:0.0}% → +{a.BonusDropChance * 100f:0.0}%\n\n" +
                "NGHỀ PHỤ (Mở Lv50 bản chính / Mở test bản thử):\n" +
                $"• Rèn đúc & Khai khoáng: Lv.{session.LifeSkills.GetSkillLevel(LifeSkillType.SmithingMining)}\n" +
                $"• Chế dược: Lv.{session.LifeSkills.GetSkillLevel(LifeSkillType.Alchemy)}\n" +
                $"• Thám hiểm: Lv.{session.LifeSkills.GetSkillLevel(LifeSkillType.Exploration)}";

            UIHelpers.CreateText(previewBox.transform, "Text", previewText, 16, TextAnchor.UpperLeft, Color.white, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);

            var commitBtn = UIHelpers.CreateButton(_statsBodyContainer, "CommitBtn", "XÁC NHẬN CỘNG ĐIỂM (VĨNH VIỄN)", 18,
                preview.IsValid ? new Color(0.18f, 0.62f, 0.34f) : new Color(0.25f, 0.25f, 0.28f),
                Color.white, new Vector2(0.57f, 0.06f), new Vector2(0.98f, 0.20f), Vector2.zero, Vector2.zero, () =>
                {
                    if (stats.CommitAllocation(_stagedStr, _stagedInt, _stagedAgi, _stagedVit, _stagedLuk))
                    {
                        session.Quests?.ReportProgress(QuestObjectiveType.AllocateStatPoints, "stats", 1, session.Stats, session.Inventory, session.Skills);
                        _stagedStr = _stagedInt = _stagedAgi = _stagedVit = _stagedLuk = 0;
                        session.NotifyToast("Đã phân bổ chỉ số vĩnh viễn!");
                        RefreshStatsPanel();
                    }
                });
            if (!preview.IsValid) UIHelpers.ApplyButtonState(commitBtn, UIInteractiveState.Locked);
        }

        private void EnsureInventoryPreviewRig()
        {
            if (_invPreviewRoot != null) return;
            _invPreviewRoot = new GameObject("InventoryPreviewStage");
            _invPreviewRoot.transform.position = new Vector3(0f, -200f, 0f);

            var rigGo = new GameObject("PreviewHero");
            rigGo.transform.SetParent(_invPreviewRoot.transform, false);
            rigGo.transform.localPosition = Vector3.zero;
            rigGo.transform.localRotation = Quaternion.Euler(0f, 162f, 0f);
            _invPreviewRig = rigGo.AddComponent<StickmanVisualRig>();

            var playerRig = _player != null ? _player.GetComponent<StickmanVisualRig>() : null;
            if (playerRig != null)
            {
                _invPreviewRig.SetColors(playerRig.BodyColor, playerRig.AccentColor);
            }

            // Dedicated point fill light on preview stage so cel-shading pops cleanly
            var lightGo = new GameObject("PreviewFillLight");
            lightGo.transform.SetParent(_invPreviewRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(1.6f, 2.5f, -2.4f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.range = 12f;
            pt.intensity = 22f;
            pt.color = new Color(0.96f, 0.98f, 1.0f);

            _invPreviewRt = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            _invPreviewRt.Create();

            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(_invPreviewRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.15f, -3.7f);
            camGo.transform.LookAt(_invPreviewRoot.transform.position + new Vector3(0f, 1.05f, 0f));
            _invPreviewCam = camGo.AddComponent<Camera>();
            _invPreviewCam.clearFlags = CameraClearFlags.SolidColor;
            _invPreviewCam.backgroundColor = new Color(0.075f, 0.095f, 0.145f, 1f);
            _invPreviewCam.fieldOfView = 32f;
            _invPreviewCam.targetTexture = _invPreviewRt;
            _invPreviewCam.enabled = false;
        }

        private void RefreshInventoryPanel()
        {
            ClearChildren(_invSlotsContainer);
            ClearChildren(_invBagContainer);
            var session = GameSession.Instance;
            var inv = session.Inventory;

            EnsureInventoryPreviewRig();
            _invPreviewRig.SyncEquipmentVisuals(inv);

            // Left: Live 3D Paperdoll Stage + 9 Main Slots arranged like TASK 4 reference sheet
            UIHelpers.CreateText(_invSlotsContainer, "Title", "TRANG BỊ NHÂN VẬT", 16, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f), new Vector2(0.03f, 0.91f), new Vector2(0.97f, 0.98f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Center 3D Stickman Viewport
            var stagePanel = UIHelpers.CreatePanel(_invSlotsContainer, "PreviewStage", new Vector2(0.24f, 0.34f), new Vector2(0.76f, 0.89f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.09f, 0.14f, 1f));
            var rawGo = new GameObject("PreviewRaw");
            rawGo.transform.SetParent(stagePanel.transform, false);
            var rawRect = rawGo.AddComponent<RectTransform>();
            rawRect.anchorMin = new Vector2(0.03f, 0.03f);
            rawRect.anchorMax = new Vector2(0.97f, 0.97f);
            rawRect.offsetMin = rawRect.offsetMax = Vector2.zero;
            _invPreviewRawImg = rawGo.AddComponent<RawImage>();
            _invPreviewRawImg.texture = _invPreviewRt;
            if (_invPreviewCam != null) _invPreviewCam.Render();

            var slotRects = new (EquipmentSlotType slot, Vector2 min, Vector2 max)[]
            {
                // Left Column: Weapon, Helmet, Armor
                (EquipmentSlotType.Weapon,   new Vector2(0.03f, 0.72f), new Vector2(0.21f, 0.89f)),
                (EquipmentSlotType.Helmet,   new Vector2(0.03f, 0.52f), new Vector2(0.21f, 0.69f)),
                (EquipmentSlotType.Armor,    new Vector2(0.03f, 0.32f), new Vector2(0.21f, 0.49f)),
                // Bottom Row: Gloves, Boots, Charm
                (EquipmentSlotType.Gloves,   new Vector2(0.24f, 0.14f), new Vector2(0.40f, 0.31f)),
                (EquipmentSlotType.Boots,    new Vector2(0.42f, 0.14f), new Vector2(0.58f, 0.31f)),
                (EquipmentSlotType.Charm,    new Vector2(0.60f, 0.14f), new Vector2(0.76f, 0.31f)),
                // Right Column: Necklace, Ring1, Ring2
                (EquipmentSlotType.Necklace, new Vector2(0.79f, 0.72f), new Vector2(0.97f, 0.89f)),
                (EquipmentSlotType.Ring1,    new Vector2(0.79f, 0.52f), new Vector2(0.97f, 0.69f)),
                (EquipmentSlotType.Ring2,    new Vector2(0.79f, 0.32f), new Vector2(0.97f, 0.49f)),
            };

            foreach (var entry in slotRects)
            {
                var eq = inv.GetEquipped(entry.slot);
                var rarity = eq != null ? eq.Definition.Rarity : ItemRarity.Common;
                bool isSel = eq != null && eq == _selectedBagItem;

                var frame = UIHelpers.CreateRaritySlot(_invSlotsContainer, $"PaperSlot_{entry.slot}", rarity, entry.min, entry.max, eq != null, false, isSel);
                if (eq != null && eq.Definition.Icon != null)
                {
                    AddSlotItemIcon(frame.transform, eq.Definition.Icon);
                }
                else
                {
                    UIHelpers.CreateText(frame.transform, "EmptyLbl", ItemDefinitionSO.GetSlotLabelVi(entry.slot), 10, TextAnchor.MiddleCenter, new Color(0.55f, 0.62f, 0.74f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                }

                var btn = frame.AddComponent<Button>();
                var captured = eq;
                btn.onClick.AddListener(() =>
                {
                    if (captured != null)
                    {
                        _selectedBagItem = captured;
                        RefreshInventoryPanel();
                    }
                    else
                    {
                        session.NotifyToast($"Ô {ItemDefinitionSO.GetSlotLabelVi(entry.slot)} đang trống.");
                    }
                });
            }

            // Bottom Equipped Inspection & Quick Unequip Strip
            bool selectedIsEquipped = _selectedBagItem != null && _selectedBagItem.Definition.IsEquippable && inv.GetEquipped(_selectedBagItem.Definition.Slot) == _selectedBagItem;
            string footInfo = selectedIsEquipped
                ? $"Đang chọn: {_selectedBagItem.GetDisplayNameWithLevel()}"
                : "Đạo cụ đặc thù: Thú cưỡi / Sủng vật / Pháp bảo";
            UIHelpers.CreateText(_invSlotsContainer, "Special", footInfo, 12, TextAnchor.MiddleLeft, new Color(0.74f, 0.82f, 0.94f), new Vector2(0.03f, 0.02f), new Vector2(0.72f, 0.11f), Vector2.zero, Vector2.zero);
            if (selectedIsEquipped)
            {
                var unequipSlot = _selectedBagItem.Definition.Slot;
                UIHelpers.CreateButton(_invSlotsContainer, "QuickUnequip", "Tháo Món", 12, new Color(0.52f, 0.20f, 0.22f), Color.white, new Vector2(0.74f, 0.02f), new Vector2(0.97f, 0.11f), Vector2.zero, Vector2.zero, () =>
                {
                    inv.Unequip(unequipSlot);
                    RefreshInventoryPanel();
                });
            }

            // Middle: Bag items with Rarity Frame + NewSparkle / Lock state
            UIHelpers.CreateText(_invBagContainer, "BagTitle", $"TÚI ĐỒ ({inv.Items.Count} mục)", 16, TextAnchor.MiddleCenter, new Color(0.6f, 0.9f, 1f), new Vector2(0.03f, 0.92f), new Vector2(0.97f, 0.99f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            int maxRows = Mathf.Min(10, inv.Items.Count);
            for (int i = 0; i < maxRows; i++)
            {
                var item = inv.Items[i];
                float y1 = 0.90f - i * 0.088f;
                float y0 = y1 - 0.080f;
                bool isNew = !_seenItemInstanceIds.Contains(item.InstanceId);
                bool isLocked = session.Stats.Level < item.Definition.RequiredLevel;
                Color rCol = ItemDefinitionSO.GetRarityColor(item.Definition.Rarity);
                string qtyTag = item.Definition.IsStackable ? $" x{item.Quantity}" : "";

                var row = UIHelpers.CreatePanel(_invBagContainer, $"Bag_{i}", new Vector2(0.02f, y0), new Vector2(0.98f, y1), Vector2.zero, Vector2.zero,
                    item == _selectedBagItem ? Color.Lerp(new Color(0.16f, 0.20f, 0.30f), rCol, 0.35f) : new Color(0.12f, 0.14f, 0.20f));

                var iconFrame = UIHelpers.CreateRaritySlot(row.transform, "IconFrame", item.Definition.Rarity, new Vector2(0.02f, 0.06f), new Vector2(0.19f, 0.94f), false, isLocked, isNew);
                if (item.Definition.Icon != null) AddSlotItemIcon(iconFrame.transform, item.Definition.Icon);

                UIHelpers.CreateButton(row.transform, "Select", $"{item.GetDisplayNameWithLevel()}{qtyTag}", 13, Color.clear, rCol, new Vector2(0.20f, 0.05f), new Vector2(0.68f, 0.95f), Vector2.zero, Vector2.zero, () =>
                {
                    _seenItemInstanceIds.Add(item.InstanceId);
                    _selectedBagItem = item;
                    RefreshInventoryPanel();
                });

                if (item.Definition.IsEquippable)
                {
                    var eqBtn = UIHelpers.CreateButton(row.transform, "Equip", isLocked ? $"Lv.{item.Definition.RequiredLevel}" : "Mặc", 12,
                        new Color(0.18f, 0.45f, 0.28f), Color.white, new Vector2(0.69f, 0.12f), new Vector2(0.83f, 0.88f), Vector2.zero, Vector2.zero, () =>
                        {
                            if (session.Stats.Level < item.Definition.RequiredLevel)
                            {
                                session.NotifyToast($"Cần cấp {item.Definition.RequiredLevel} để trang bị!");
                                return;
                            }
                            _seenItemInstanceIds.Add(item.InstanceId);
                            inv.Equip(item);
                            session.Quests?.ReportProgress(QuestObjectiveType.EquipAndUpgrade, "equip", 1, session.Stats, session.Inventory, session.Skills);
                            _selectedBagItem = item;
                        });
                    if (isLocked) UIHelpers.ApplyButtonState(eqBtn, UIInteractiveState.Locked);

                    UIHelpers.CreateButton(row.transform, "Salvage", "Rã", 12, new Color(0.45f, 0.24f, 0.16f), Color.white, new Vector2(0.84f, 0.12f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero, () =>
                    {
                        if (inv.SalvageDuplicate(item, session.ItemCatalog, out string msg))
                        {
                            if (_selectedBagItem == item) _selectedBagItem = null;
                            session.NotifyToast(msg);
                        }
                    });
                }
                else if (item.Definition.Category == ItemCategory.Consumable)
                {
                    UIHelpers.CreateButton(row.transform, "Use", "Dùng", 12, new Color(0.20f, 0.42f, 0.55f), Color.white, new Vector2(0.72f, 0.12f), new Vector2(0.97f, 0.88f), Vector2.zero, Vector2.zero, () =>
                    {
                        _combat?.TryUseHealingPotion();
                    });
                }
            }

            RefreshComparisonCards();
        }

        private void RefreshComparisonCards()
        {
            ClearChildren(_invCompareContainer);
            var session = GameSession.Instance;
            var inv = session.Inventory;

            UIHelpers.CreateText(_invCompareContainer, "CmpTitle", "SO SÁNH TRANG BỊ (TASK 4)", 16, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f), new Vector2(0.03f, 0.92f), new Vector2(0.97f, 0.99f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            if (_selectedBagItem == null || _selectedBagItem.Definition == null)
            {
                UIHelpers.CreateText(_invCompareContainer, "Empty", "Chọn một món trong Túi Đồ hoặc 9 Ô Trang Bị để xem chỉ số chi tiết và so sánh.", 15, TextAnchor.MiddleCenter, new Color(0.75f, 0.82f, 0.92f), new Vector2(0.08f, 0.20f), new Vector2(0.92f, 0.80f), Vector2.zero, Vector2.zero);
                return;
            }

            var inspected = _selectedBagItem;
            ItemInstance current = inspected.Definition.IsEquippable ? inv.GetEquipped(inspected.Definition.Slot) : null;

            if (inspected.Definition.IsEquippable && current != null && current != inspected)
            {
                RenderItemCard(_invCompareContainer, current, null, "ĐANG TRANG BỊ", new Vector2(0.03f, 0.49f), new Vector2(0.97f, 0.90f));
                RenderItemCard(_invCompareContainer, inspected, current, "VẬT PHẨM ĐANG XEM", new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.47f));
            }
            else
            {
                string tag = inv.IsEquipped(inspected) ? "ĐANG TRANG BỊ" : "CHI TIẾT VẬT PHẨM";
                RenderItemCard(_invCompareContainer, inspected, null, tag, new Vector2(0.03f, 0.16f), new Vector2(0.97f, 0.90f));
            }
        }

        private static void RenderItemCard(Transform parent, ItemInstance item, ItemInstance baseline, string headerTag, Vector2 aMin, Vector2 aMax)
        {
            var theme = UIHelpers.Theme;
            var d = item.Definition;
            Color rc = ItemDefinitionSO.GetRarityColor(d.Rarity);
            var card = UIHelpers.CreatePanel(parent, $"Card_{headerTag}", aMin, aMax, Vector2.zero, Vector2.zero, Color.Lerp(new Color(0.11f, 0.13f, 0.20f), rc, 0.14f));

            UIHelpers.CreateText(card.transform, "Tag", headerTag, 11, TextAnchor.UpperLeft, theme != null ? theme.ActionInteract : Color.cyan, new Vector2(0.04f, 0.86f), new Vector2(0.65f, 0.97f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.CreateText(card.transform, "Req", $"Yêu cầu: Lv.{d.RequiredLevel}", 11, TextAnchor.UpperRight, Color.white, new Vector2(0.65f, 0.86f), new Vector2(0.96f, 0.97f), Vector2.zero, Vector2.zero);

            var frame = UIHelpers.CreateRaritySlot(card.transform, "CardFrame", d.Rarity, new Vector2(0.04f, 0.56f), new Vector2(0.24f, 0.84f), GameSession.Instance.Inventory.IsEquipped(item), false, false);
            if (d.Icon != null) AddSlotItemIcon(frame.transform, d.Icon);

            // Element Orb
            if (d.Element != ElementType.None && theme != null && theme.GetElementOrb(d.Element) != null)
            {
                var orbGo = new GameObject("ElemOrb");
                orbGo.transform.SetParent(card.transform, false);
                var or = orbGo.AddComponent<RectTransform>();
                or.anchorMin = new Vector2(0.84f, 0.62f);
                or.anchorMax = new Vector2(0.96f, 0.82f);
                or.offsetMin = or.offsetMax = Vector2.zero;
                var oi = orbGo.AddComponent<Image>();
                oi.sprite = theme.GetElementOrb(d.Element);
                oi.preserveAspect = true;
            }

            UIHelpers.CreateText(card.transform, "Name", $"{item.GetDisplayNameWithLevel()} [{ItemDefinitionSO.GetRarityLabelVi(d.Rarity)}]", 15, TextAnchor.UpperLeft, rc, new Vector2(0.27f, 0.68f), new Vector2(0.84f, 0.85f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.CreateText(card.transform, "Sub", $"{(d.Category == ItemCategory.Weapon ? d.WeaponArchetype.ToString() : ItemDefinitionSO.GetSlotLabelVi(d.Slot))} · Hệ {d.Element.GetDisplayNameVi()}", 12, TextAnchor.LowerLeft, new Color(0.76f, 0.84f, 0.94f), new Vector2(0.27f, 0.56f), new Vector2(0.84f, 0.69f), Vector2.zero, Vector2.zero);

            string FormatDelta(string label, int val, int baseVal)
            {
                if (baseline == null) return val != 0 ? $"• {label}: +{val}" : "";
                int diff = val - baseVal;
                if (val == 0 && diff == 0) return "";
                string dStr = diff > 0 ? $"  (▲ +{diff})" : (diff < 0 ? $"  (▼ {diff})" : "");
                return $"• {label}: {val}{dStr}";
            }

            var lines = new List<string>();
            void TryAdd(string s) { if (!string.IsNullOrEmpty(s)) lines.Add(s); }
            TryAdd(FormatDelta("Công Vật Lý", item.EffectivePhysicalAtk, baseline?.EffectivePhysicalAtk ?? 0));
            TryAdd(FormatDelta("Công Phép", item.EffectiveMagicAtk, baseline?.EffectiveMagicAtk ?? 0));
            TryAdd(FormatDelta("Máu Tối Đa", item.EffectiveMaxHp, baseline?.EffectiveMaxHp ?? 0));
            TryAdd(FormatDelta("Phòng Thủ", item.EffectiveDefense, baseline?.EffectiveDefense ?? 0));
            if (item.EffectiveCritBonus > 0) lines.Add($"• Bạo Kích: +{item.EffectiveCritBonus * 100f:0}%");

            if (d.Category == ItemCategory.Weapon && d.Element != ElementType.None)
            {
                int wDmg = Mathf.Max(item.EffectivePhysicalAtk, item.EffectiveMagicAtk);
                int res = DamageCalculator.CalculateResonanceBonus(wDmg, d.Element, d.Element);
                lines.Add($"Cộng hưởng {d.Element.GetDisplayNameVi()}: {wDmg} + {res} = {wDmg + res} ST");
            }
            lines.Add($"Nguồn: {d.SourceLabel}");

            Color statCol = Color.white;
            if (baseline != null)
            {
                int scoreCur = item.EffectivePhysicalAtk + item.EffectiveMagicAtk + item.EffectiveDefense;
                int scoreBase = baseline.EffectivePhysicalAtk + baseline.EffectiveMagicAtk + baseline.EffectiveDefense;
                if (scoreCur > scoreBase) statCol = new Color(0.42f, 0.96f, 0.60f);
                else if (scoreCur < scoreBase) statCol = new Color(1f, 0.52f, 0.52f);
            }

            UIHelpers.CreateText(card.transform, "Stats", string.Join("\n", lines), 13, TextAnchor.UpperLeft, statCol, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.54f), Vector2.zero, Vector2.zero);
        }

        private static void AddSlotItemIcon(Transform frameTransform, Sprite icon)
        {
            var go = new GameObject("ItemIcon");
            go.transform.SetParent(frameTransform, false);
            var r = go.AddComponent<RectTransform>();
            r.anchorMin = new Vector2(0.14f, 0.14f);
            r.anchorMax = new Vector2(0.86f, 0.86f);
            r.offsetMin = r.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = icon;
            img.preserveAspect = true;
            // Ensure overlay corner badges stay above item icon
            var chk = frameTransform.Find("EquippedCheck");
            if (chk != null) chk.SetAsLastSibling();
            var lk = frameTransform.Find("Lock");
            if (lk != null) lk.SetAsLastSibling();
            var spk = frameTransform.Find("NewSparkle");
            if (spk != null) spk.SetAsLastSibling();
        }

        private void RefreshSkillPanel()
        {
            ClearChildren(_skillListContainer);
            var session = GameSession.Instance;
            if (session.Database == null) return;

            UIHelpers.CreateText(_skillListContainer, "Hdr", "Chọn 4 kỹ năng chủ động (đổi tự do) hoặc Nâng cấp mỗi 10 cấp nhân vật:", 16, TextAnchor.MiddleLeft, Color.white, new Vector2(0.02f, 0.91f), new Vector2(0.98f, 0.99f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            int idx = 0;
            foreach (var skill in session.Database.Skills)
            {
                if (skill == null || !session.Skills.OwnsSkill(skill.SkillId)) continue;
                float y1 = 0.88f - idx * 0.145f;
                float y0 = y1 - 0.132f;
                idx++;

                int rank = session.Skills.GetSkillRank(skill.SkillId);
                int dmg = skill.GetDamageAtRank(rank);
                Color ec = skill.Element.GetElementColor();
                var row = UIHelpers.CreatePanel(_skillListContainer, $"SkillRow_{skill.SkillId}", new Vector2(0.02f, y0), new Vector2(0.98f, y1), Vector2.zero, Vector2.zero, Color.Lerp(new Color(0.11f, 0.13f, 0.20f), ec, 0.18f));

                // Skill Icon (TASK 3 Sprite)
                var iconBox = UIHelpers.CreatePanel(row.transform, "IconFrame", new Vector2(0.015f, 0.10f), new Vector2(0.085f, 0.90f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.16f));
                if (skill.Icon != null) AddSlotItemIcon(iconBox.transform, skill.Icon);

                string info = $"{skill.DisplayName} (Cấp {rank}) — Hệ {skill.Element.GetDisplayNameVi()} | Sát thương: {dmg} | {skill.ManaCost} MP | CD {skill.Cooldown:0.0}s\n{skill.Description}";
                UIHelpers.CreateText(row.transform, "Info", info, 13, TextAnchor.MiddleLeft, Color.white, new Vector2(0.10f, 0.05f), new Vector2(0.56f, 0.95f), Vector2.zero, Vector2.zero);

                for (int s = 0; s < 4; s++)
                {
                    int slotIdx = s;
                    bool isHere = session.Skills.GetEquippedSkillId(slotIdx) == skill.SkillId;
                    float x0 = 0.57f + s * 0.062f;
                    var slotBtn = UIHelpers.CreateButton(row.transform, $"Slot_{s}", $"Ô {s + 1}", 13,
                        isHere ? new Color(0.22f, 0.62f, 0.35f) : new Color(0.20f, 0.24f, 0.34f),
                        Color.white, new Vector2(x0, 0.15f), new Vector2(x0 + 0.058f, 0.85f), Vector2.zero, Vector2.zero, () =>
                        {
                            session.Skills.EquipSkill(slotIdx, skill.SkillId);
                            RefreshSkillPanel();
                        });
                    if (isHere) UIHelpers.ApplyButtonState(slotBtn, UIInteractiveState.Selected);
                }

                bool canUp = session.Skills.CanUpgradeSkill(skill, session.Stats.Level, session.Inventory, out _);
                string upLabel = canUp ? $"Nâng Cấp {rank + 1}" : $"Lv.{skill.GetRequiredPlayerLevelForNextRank(rank)} ({skill.GetUpgradeMaterialCost(rank)} Lõi)";
                var upBtn = UIHelpers.CreateButton(row.transform, "Upgrade", upLabel, 13,
                    canUp ? new Color(0.75f, 0.50f, 0.15f) : new Color(0.22f, 0.22f, 0.25f),
                    Color.white, new Vector2(0.83f, 0.15f), new Vector2(0.985f, 0.85f), Vector2.zero, Vector2.zero, () =>
                    {
                        if (session.Skills.TryUpgradeSkill(skill, session.Stats.Level, session.Inventory, out string msg))
                        {
                            session.NotifyToast(msg);
                            RefreshSkillPanel();
                        }
                        else session.NotifyToast(msg);
                    });
                if (!canUp) UIHelpers.ApplyButtonState(upBtn, UIInteractiveState.Locked);
            }
        }

        private void RefreshForgePanel()
        {
            ClearChildren(_forgeListContainer);
            var session = GameSession.Instance;
            if (session == null) return;

            if (_forgeTab == 0)
            {
                UIHelpers.CreateText(_forgeListContainer, "Hdr", "CƯỜNG HÓA TRANG BỊ ĐANG MẶC (Không tụt cấp) & RÈN VŨ KHÍ (TASK 2 + TASK 4):", 15, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.35f), new Vector2(0.02f, 0.90f), new Vector2(0.98f, 0.99f), Vector2.zero, Vector2.zero, FontStyle.Bold);

                int rowIdx = 0;
                foreach (var kv in session.Inventory.Equipped)
                {
                    var item = kv.Value;
                    if (item == null || rowIdx >= 4) continue;
                    float y1 = 0.88f - rowIdx * 0.125f;
                    float y0 = y1 - 0.115f;
                    rowIdx++;

                    int cost = 1 + item.EnhanceLevel;
                    var row = UIHelpers.CreatePanel(_forgeListContainer, $"Enh_{rowIdx}", new Vector2(0.02f, y0), new Vector2(0.98f, y1), Vector2.zero, Vector2.zero, new Color(0.14f, 0.16f, 0.24f));
                    var frame = UIHelpers.CreateRaritySlot(row.transform, "Frame", item.Definition.Rarity, new Vector2(0.015f, 0.08f), new Vector2(0.085f, 0.92f), true, false, false);
                    if (item.Definition.Icon != null) AddSlotItemIcon(frame.transform, item.Definition.Icon);

                    UIHelpers.CreateText(row.transform, "Info", $"{item.GetDisplayNameWithLevel()} ({ItemDefinitionSO.GetSlotLabelVi(kv.Key)}) — Cần {cost} Mảnh Lõi Quái", 14, TextAnchor.MiddleLeft, ItemDefinitionSO.GetRarityColor(item.Definition.Rarity), new Vector2(0.10f, 0.05f), new Vector2(0.72f, 0.95f), Vector2.zero, Vector2.zero);
                    UIHelpers.CreateButton(row.transform, "EnhBtn", $"Cường Hóa +{item.EnhanceLevel + 1}", 14, new Color(0.72f, 0.42f, 0.14f), Color.white, new Vector2(0.74f, 0.12f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero, () =>
                    {
                        if (session.Inventory.TryEnhance(item, out string msg))
                        {
                            session.Quests?.ReportProgress(QuestObjectiveType.EquipAndUpgrade, "upgrade", 1, session.Stats, session.Inventory, session.Skills);
                            session.NotifyToast(msg);
                            RefreshForgePanel();
                        }
                        else session.NotifyToast(msg);
                    });
                }

                RenderRecipesSection(LifeSkillType.SmithingMining, 0.36f);
            }
            else
            {
                UIHelpers.CreateText(_forgeListContainer, "Hdr", "BÀN CHẾ DƯỢC (Thuốc hồi HP / MP từ Thảo Dược Rạn Nứt):", 15, TextAnchor.MiddleLeft, new Color(0.45f, 1f, 0.65f), new Vector2(0.02f, 0.90f), new Vector2(0.98f, 0.99f), Vector2.zero, Vector2.zero, FontStyle.Bold);
                RenderRecipesSection(LifeSkillType.Alchemy, 0.86f);
            }
        }

        private void RenderRecipesSection(LifeSkillType filter, float startY)
        {
            var session = GameSession.Instance;
            if (session.Database == null) return;

            int idx = 0;
            foreach (var r in session.Database.Recipes)
            {
                if (r == null || r.RequiredLifeSkill != filter) continue;
                float y1 = startY - idx * 0.135f;
                float y0 = y1 - 0.120f;
                idx++;

                string ingText = "";
                for (int i = 0; i < r.Ingredients.Count; i++)
                {
                    var ing = r.Ingredients[i];
                    int have = session.Inventory.GetItemCount(ing.ItemId);
                    ingText += $"{ing.DisplayName} ({have}/{ing.Quantity})  ";
                }

                bool canCraft = session.LifeSkills.CanCraft(r, session.Stats.Level, session.Inventory, out _);
                var row = UIHelpers.CreatePanel(_forgeListContainer, $"Rec_{r.RecipeId}", new Vector2(0.02f, y0), new Vector2(0.98f, y1), Vector2.zero, Vector2.zero, new Color(0.12f, 0.15f, 0.21f));
                if (r.OutputItem != null)
                {
                    var outFrame = UIHelpers.CreateRaritySlot(row.transform, "OutFrame", r.OutputItem.Rarity, new Vector2(0.015f, 0.08f), new Vector2(0.085f, 0.92f));
                    if (r.OutputItem.Icon != null) AddSlotItemIcon(outFrame.transform, r.OutputItem.Icon);
                }

                UIHelpers.CreateText(row.transform, "Info", $"Chế Tạo: {r.DisplayName} — Nguyên liệu: {ingText}", 14, TextAnchor.MiddleLeft, Color.white, new Vector2(0.10f, 0.05f), new Vector2(0.74f, 0.95f), Vector2.zero, Vector2.zero);
                var craftBtn = UIHelpers.CreateButton(row.transform, "CraftBtn", "Chế Tạo", 14,
                    canCraft ? new Color(0.20f, 0.56f, 0.34f) : new Color(0.25f, 0.25f, 0.28f),
                    Color.white, new Vector2(0.76f, 0.12f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero, () =>
                    {
                        if (session.LifeSkills.TryCraft(r, session.Stats.Level, session.Inventory, out string msg))
                        {
                            session.Quests?.ReportProgress(QuestObjectiveType.LifeSkillAction, filter.ToString(), 1, session.Stats, session.Inventory, session.Skills);
                            session.NotifyToast(msg);
                            RefreshForgePanel();
                        }
                        else session.NotifyToast(msg);
                    });
                if (!canCraft) UIHelpers.ApplyButtonState(craftBtn, UIInteractiveState.Locked);
            }
        }
    }
}
