using StickmanRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Huy hiệu & thanh máu 3D (World-space billboard) trên đầu NPC và Kẻ địch:
    /// - NPC: hiển thị huy hiệu Nhiệm vụ (! / ?) hoặc Nghề (Đe rèn / Bình thuốc), luôn đồng bộ với QuestManager.
    /// - Kẻ địch: hiển thị thanh HP gọn, màu nguyên tố và ký hiệu Thường / Tinh anh.
    /// </summary>
    public class WorldOverheadBadge : MonoBehaviour
    {
        public bool IsNpcBadge = false;
        public NpcRoleKind NpcRole = NpcRoleKind.Mentor;
        public string DisplayLabel = "";

        private Canvas _worldCanvas;
        private Image _badgeIcon;
        private Image _hpFill;
        private Text _nameLabel;
        private EnemyBase _enemy;

        private void Start()
        {
            _enemy = GetComponent<EnemyBase>();
            BuildWorldUI();
        }

        private void BuildWorldUI()
        {
            var go = new GameObject("OverheadCanvas");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, IsNpcBadge ? 2.45f : 2.35f, 0f);
            go.transform.localScale = Vector3.one * 0.012f;

            _worldCanvas = go.AddComponent<Canvas>();
            _worldCanvas.renderMode = RenderMode.WorldSpace;
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(180f, 68f);

            var theme = UIHelpers.Theme;
            if (IsNpcBadge)
            {
                if (NpcRole == NpcRoleKind.Villager)
                {
                    go.SetActive(false);
                    return;
                }

                var iconGo = new GameObject("QuestOrRoleBadge");
                iconGo.transform.SetParent(go.transform, false);
                var ir = iconGo.AddComponent<RectTransform>();
                ir.anchorMin = new Vector2(0.32f, 0.38f);
                ir.anchorMax = new Vector2(0.68f, 0.96f);
                ir.offsetMin = ir.offsetMax = Vector2.zero;
                _badgeIcon = iconGo.AddComponent<Image>();
                _badgeIcon.preserveAspect = true;

                _nameLabel = UIHelpers.CreateText(go.transform, "NpcName", DisplayLabel, 17, TextAnchor.LowerCenter,
                    theme != null ? theme.ActionSelected : Color.yellow,
                    new Vector2(0f, 0f), new Vector2(1f, 0.38f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            }
            else if (_enemy != null)
            {
                string tierPrefix = _enemy.Tier == EnemyTier.Elite ? "[TINH ANH] " : (_enemy.Tier == EnemyTier.Dummy ? "[BIA TẬP] " : "");
                Color titleCol = _enemy.Tier == EnemyTier.Elite ? new Color(1f, 0.48f, 0.18f) : _enemy.Element.GetElementColor();
                _nameLabel = UIHelpers.CreateText(go.transform, "EnemyName", $"{tierPrefix}{_enemy.DisplayName}", 16, TextAnchor.UpperCenter, titleCol,
                    new Vector2(0f, 0.48f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero, FontStyle.Bold);

                var (fill, _) = UIHelpers.CreateBar(go.transform, "EnemyHp", theme != null ? theme.ResourceHp : Color.red,
                    new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.42f), Vector2.zero, Vector2.zero);
                _hpFill = fill;
            }
        }

        private void LateUpdate()
        {
            if (_worldCanvas == null || !_worldCanvas.gameObject.activeSelf) return;

            Camera cam = Camera.main;
            if (cam != null)
            {
                _worldCanvas.transform.rotation = Quaternion.LookRotation(_worldCanvas.transform.position - cam.transform.position);
            }

            var theme = UIHelpers.Theme;
            if (IsNpcBadge && _badgeIcon != null && theme != null)
            {
                if (NpcRole == NpcRoleKind.Mentor)
                {
                    var q = GameSession.Instance?.Quests?.CurrentQuest;
                    if (q == null)
                        _badgeIcon.sprite = theme.QuestCompleteBadge;
                    else if (q.CurrentCount > 0)
                        _badgeIcon.sprite = theme.QuestActiveBadge;
                    else
                        _badgeIcon.sprite = theme.QuestAvailableBadge;
                }
                else if (NpcRole == NpcRoleKind.Blacksmith)
                {
                    _badgeIcon.sprite = theme.IconAnvil;
                }
                else if (NpcRole == NpcRoleKind.Alchemist)
                {
                    _badgeIcon.sprite = theme.IconAlchemy;
                }
            }
            else if (_enemy != null && _hpFill != null)
            {
                if (!_enemy.IsAlive)
                {
                    _worldCanvas.gameObject.SetActive(false);
                    return;
                }
                _hpFill.fillAmount = Mathf.Clamp01((float)_enemy.CurrentHp / Mathf.Max(1, _enemy.MaxHp));
            }
        }
    }
}
