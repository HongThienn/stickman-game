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

        private InputField _nameInput;
        private Color _bodyColor = new Color(0.12f, 0.12f, 0.15f);
        private Color _accentColor = new Color(0.18f, 0.72f, 1.0f);
        private string _weaponId = "wpn_starter_sword";
        private Text _weaponInfoText;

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
            var canvas = UIHelpers.CreateOverlayCanvas("CharacterCreatorCanvas", 20);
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
            var startBtn = UIHelpers.CreateButton(panel.transform, "StartGameBtn", "BẮT ĐẦU HÀNH TRÌNH", 24, new Color(0.18f, 0.62f, 0.35f), Color.white, new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.12f), Vector2.zero, Vector2.zero, OnStartClicked);
            UIHelpers.ApplyShinyEffect(startBtn.gameObject, 0.75f, 0.28f);
            UIHelpers.AnimatePanelOpen(panel);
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
            var session = GameSession.EnsureInstance();
            string charName = _nameInput != null ? _nameInput.text : "Võ Sĩ Tân Thủ";
            session.InitializeNewCharacter(charName, _bodyColor, _accentColor, _weaponId);
            PlayerInputReader.IsAnyMenuOpen = false;
            session.TravelToScene("NewbieHub", "Default");
        }
    }
}
