using StickmanRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Màn hình tạo nhân vật ở Bootstrap.unity: tên, màu stickman, màu hào quang, chọn vũ khí khởi đầu.
    /// </summary>
    public class CharacterCreatorUI : MonoBehaviour
    {
        public StickmanVisualRig PreviewRig;

        private Canvas _canvas;
        private InputField _nameInput;
        private Color _bodyColor = new Color(0.14f, 0.16f, 0.21f);
        private Color _accentColor = new Color(0.24f, 0.88f, 0.98f);
        private string _weaponId = "wpn_starter_sword";
        private Text _weaponInfoText;
        private GameObject _continuePanel;
        private SaveSummary _saveSummary;
        private string _saveLoadError;

        private void Start()
        {
            UIHelpers.EnsureDOTweenInitialized();
            GameSession.EnsureInstance();
            PlayerInputReader.IsAnyMenuOpen = true;
            ThirdPersonCameraController.SetCursorLocked(false);

            if (PreviewRig == null)
            {
                PreviewRig = FindFirstObjectByType<StickmanVisualRig>();
            }

            _saveSummary = SaveSystem.TryReadSummary(out _saveLoadError);
            BuildUI();
            RefreshPreview();
        }

        private void Update()
        {
            if (PreviewRig != null)
            {
                PreviewRig.transform.Rotate(0f, 28f * Time.deltaTime, 0f);
                PreviewRig.UpdateProceduralAnimation(0f, Time.deltaTime);
            }
        }

        private void BuildUI()
        {
            _canvas = UIHelpers.CreateOverlayCanvas("CharacterCreatorCanvas", 20);
            var canvas = _canvas;
            var panel = UIHelpers.CreatePanel(canvas.transform, "CreatorPanel", new Vector2(0.04f, 0.08f), new Vector2(0.46f, 0.92f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.09f, 0.14f, 0.92f));

            var title = UIHelpers.CreateText(panel.transform, "Title", "STICKMAN AWAKENING", 36, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.35f), new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.97f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UIHelpers.ApplyShinyEffect(title.gameObject, 0.55f, 0.22f);
            UIHelpers.CreateText(panel.transform, "SubTitle", "Action RPG 3D — Bản Thử Nghiệm PC", 19, TextAnchor.MiddleLeft, new Color(0.75f, 0.82f, 0.95f), new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.88f), Vector2.zero, Vector2.zero);

            // Name input
            UIHelpers.CreateText(panel.transform, "NameLabel", "Tên Nhân Vật:", 20, TextAnchor.MiddleLeft, Color.white, new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.79f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            var inputBg = UIHelpers.CreatePanel(panel.transform, "NameInputBg", new Vector2(0.06f, 0.67f), new Vector2(0.94f, 0.73f), Vector2.zero, Vector2.zero, new Color(0.14f, 0.16f, 0.23f));
            var inputText = UIHelpers.CreateText(inputBg.transform, "Text", "Võ Sĩ Tân Thủ", 22, TextAnchor.MiddleLeft, Color.white, Vector2.zero, Vector2.one, new Vector2(12, 4), new Vector2(-12, -4));
            _nameInput = inputBg.AddComponent<InputField>();
            _nameInput.textComponent = inputText;
            _nameInput.text = "Võ Sĩ Tân Thủ";

            // Body Color swatches
            UIHelpers.CreateText(panel.transform, "BodyLabel", "Màu Thân Stickman:", 19, TextAnchor.MiddleLeft, Color.white, new Vector2(0.06f, 0.59f), new Vector2(0.94f, 0.64f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            Color[] bodyPalette =
            {
                new Color(0.10f, 0.10f, 0.12f),
                new Color(0.88f, 0.88f, 0.92f),
                new Color(0.20f, 0.30f, 0.55f),
                new Color(0.52f, 0.16f, 0.18f),
                new Color(0.18f, 0.42f, 0.28f)
            };
            for (int i = 0; i < bodyPalette.Length; i++)
            {
                Color c = bodyPalette[i];
                float x0 = 0.06f + i * 0.175f;
                UIHelpers.CreateButton(panel.transform, $"BodyCol_{i}", "", 14, c, Color.white, new Vector2(x0, 0.52f), new Vector2(x0 + 0.15f, 0.58f), Vector2.zero, Vector2.zero, () =>
                {
                    _bodyColor = c;
                    RefreshPreview();
                });
            }

            // Accent / Aura Color swatches
            UIHelpers.CreateText(panel.transform, "AccentLabel", "Màu Hào Quang & Băng Đô:", 19, TextAnchor.MiddleLeft, Color.white, new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.49f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            Color[] accentPalette =
            {
                new Color(0.18f, 0.72f, 1.0f),
                new Color(1.0f, 0.38f, 0.15f),
                new Color(1.0f, 0.85f, 0.22f),
                new Color(0.68f, 0.28f, 1.0f),
                new Color(0.25f, 0.95f, 0.55f)
            };
            for (int i = 0; i < accentPalette.Length; i++)
            {
                Color c = accentPalette[i];
                float x0 = 0.06f + i * 0.175f;
                UIHelpers.CreateButton(panel.transform, $"AccCol_{i}", "", 14, c, Color.white, new Vector2(x0, 0.37f), new Vector2(x0 + 0.15f, 0.43f), Vector2.zero, Vector2.zero, () =>
                {
                    _accentColor = c;
                    RefreshPreview();
                });
            }

            // Starter Weapon choice
            UIHelpers.CreateText(panel.transform, "WpnLabel", "Vũ Khí Khởi Đầu (tự do đổi sau):", 19, TextAnchor.MiddleLeft, Color.white, new Vector2(0.06f, 0.29f), new Vector2(0.94f, 0.34f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            (string id, string label, WeaponArchetype arch)[] weapons =
            {
                ("wpn_starter_sword", "Kiếm", WeaponArchetype.Sword),
                ("wpn_starter_spear", "Thương", WeaponArchetype.Spear),
                ("wpn_starter_hammer", "Búa Nặng", WeaponArchetype.HeavyHammer),
                ("wpn_starter_staff", "Trượng", WeaponArchetype.Staff)
            };
            for (int i = 0; i < weapons.Length; i++)
            {
                var w = weapons[i];
                float x0 = 0.06f + i * 0.225f;
                UIHelpers.CreateButton(panel.transform, $"WpnBtn_{i}", w.label, 18, new Color(0.18f, 0.22f, 0.32f), Color.white, new Vector2(x0, 0.21f), new Vector2(x0 + 0.205f, 0.28f), Vector2.zero, Vector2.zero, () =>
                {
                    _weaponId = w.id;
                    RefreshPreview(w.arch);
                });
            }

            _weaponInfoText = UIHelpers.CreateText(panel.transform, "WpnInfo", "Kiếm Tập Sự: Cân bằng tốc độ và combo 3 đòn.", 17, TextAnchor.MiddleLeft, new Color(0.8f, 0.9f, 1f), new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.20f), Vector2.zero, Vector2.zero);

            // Start button
            var startBtn = UIHelpers.CreateButton(panel.transform, "StartGameBtn", _saveSummary.IsValid ? "TẠO NHÂN VẬT MỚI" : "BẮT ĐẦU HÀNH TRÌNH", 24, new Color(0.18f, 0.62f, 0.35f), Color.white, new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.12f), Vector2.zero, Vector2.zero, OnStartClicked);
            UIHelpers.ApplyShinyEffect(startBtn.gameObject, 0.75f, 0.28f);
            UIHelpers.AnimatePanelOpen(panel);

            // Right-side Continue Save Panel (TASK 2)
            BuildContinuePanel(canvas.transform);
        }

        private void BuildContinuePanel(Transform canvasRoot)
        {
            if (!_saveSummary.IsValid && !SaveSystem.HasSave()) return;

            _continuePanel = UIHelpers.CreatePanel(canvasRoot, "ContinuePanel", new Vector2(0.68f, 0.08f), new Vector2(0.96f, 0.42f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.16f, 0.94f));

            if (_saveSummary.IsValid)
            {
                string zoneLabel = _saveSummary.LastSceneName == "Field_01" ? "Đồng Cỏ Rạn Nứt (Field 01)" : "Trung Tâm Tân Thủ (Hub)";
                string statusTag = _saveSummary.PrototypeCompleted ? "Đã hoàn thành Boss Thủ Vệ" : $"Hạ Boss: {_saveSummary.BossDefeatedCount} lần";

                UIHelpers.CreateText(_continuePanel.transform, "Title", "TIẾP TỤC HÀNH TRÌNH", 20, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.35f), new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero, FontStyle.Bold);
                UIHelpers.CreateText(_continuePanel.transform, "Info",
                    $"Nhân vật: {_saveSummary.PlayerName}\nCấp độ: Lv.{_saveSummary.Level}\nKhu vực: {zoneLabel}\nTiến độ: {statusTag}",
                    16, TextAnchor.UpperLeft, Color.white, new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.78f), Vector2.zero, Vector2.zero);

                var contBtn = UIHelpers.CreateButton(_continuePanel.transform, "ContinueBtn", "TIẾP TỤC CHƠI", 20, new Color(0.16f, 0.62f, 0.82f), Color.white, new Vector2(0.06f, 0.20f), new Vector2(0.94f, 0.37f), Vector2.zero, Vector2.zero, OnContinueClicked);
                UIHelpers.ApplyShinyEffect(contBtn.gameObject, 0.7f, 0.25f);

                UIHelpers.CreateButton(_continuePanel.transform, "DeleteSaveBtn", "Xóa File Lưu Cũ", 14, new Color(0.45f, 0.18f, 0.20f), Color.white, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.16f), Vector2.zero, Vector2.zero, () =>
                {
                    GameAudioManager.EnsureInstance().PlayUiClick();
                    SaveSystem.DeleteSave();
                    _continuePanel.SetActive(false);
                });
            }
            else
            {
                UIHelpers.CreateText(_continuePanel.transform, "ErrTitle", "LỖI FILE LƯU", 19, TextAnchor.MiddleLeft, new Color(1f, 0.35f, 0.42f), new Vector2(0.06f, 0.76f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero, FontStyle.Bold);
                UIHelpers.CreateText(_continuePanel.transform, "ErrMsg", $"Không đọc được dữ liệu lưu:\n{_saveLoadError}\nHãy tạo nhân vật mới hoặc xóa file hỏng.", 14, TextAnchor.UpperLeft, new Color(0.9f, 0.85f, 0.85f), new Vector2(0.06f, 0.26f), new Vector2(0.94f, 0.74f), Vector2.zero, Vector2.zero);
                UIHelpers.CreateButton(_continuePanel.transform, "ClearCorruptBtn", "Xóa File Lưu Hỏng", 15, new Color(0.55f, 0.20f, 0.22f), Color.white, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.21f), Vector2.zero, Vector2.zero, () =>
                {
                    SaveSystem.DeleteSave();
                    _continuePanel.SetActive(false);
                });
            }

            UIHelpers.AnimatePanelOpen(_continuePanel);
        }

        private void OnContinueClicked()
        {
            GameAudioManager.EnsureInstance().PlayUiClick();
            if (!SaveSystem.TryLoad(out var data, out string err))
            {
                _saveLoadError = err;
                if (_continuePanel != null) Destroy(_continuePanel);
                BuildContinuePanel(_canvas != null ? _canvas.transform : null);
                return;
            }

            var session = GameSession.EnsureInstance();
            PlayerInputReader.IsAnyMenuOpen = false;
            if (!session.LoadFromSave(data))
            {
                OnStartClicked();
            }
        }

        private void RefreshPreview(WeaponArchetype? explicitArch = null)
        {
            if (PreviewRig != null)
            {
                PreviewRig.BuildRig();
                PreviewRig.SetColors(_bodyColor, _accentColor);

                WeaponArchetype arch = explicitArch ?? (_weaponId switch
                {
                    "wpn_starter_spear" => WeaponArchetype.Spear,
                    "wpn_starter_hammer" => WeaponArchetype.HeavyHammer,
                    "wpn_starter_staff" => WeaponArchetype.Staff,
                    _ => WeaponArchetype.Sword
                });
                PreviewRig.EquipWeaponVisual(arch, ElementType.None);
            }

            if (_weaponInfoText != null)
            {
                _weaponInfoText.text = _weaponId switch
                {
                    "wpn_starter_spear" => "Thương Tập Sự: Tầm đánh xa, quét & đâm chuẩn xác (Video 2).",
                    "wpn_starter_hammer" => "Búa Tập Sự: Đòn chậm nhưng sát thương & đẩy lùi cực mạnh.",
                    "wpn_starter_staff" => "Trượng Tập Sự: Thiên hướng Trí lực, hỗ trợ kỹ năng phép.",
                    _ => "Kiếm Tập Sự: Cân bằng tốc độ, dễ combo & phản công."
                };
            }
        }

        private void OnStartClicked()
        {
            GameAudioManager.EnsureInstance().PlayUiClick();
            var session = GameSession.EnsureInstance();
            string charName = _nameInput != null ? _nameInput.text : "Võ Sĩ Tân Thủ";
            session.InitializeNewCharacter(charName, _bodyColor, _accentColor, _weaponId);
            SaveSystem.Save(session, out _);
            PlayerInputReader.IsAnyMenuOpen = false;
            session.TravelToScene("NewbieHub", "Default", saveBeforeTravel: false);
        }
    }
}
