using System.Collections.Generic;
using StickmanRPG.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// TASK 5 — Minimap góc trên trái & Bản đồ Khu vực mở rộng [M] cho Newbie Hub và Field 01.
    /// Hiển thị đồng bộ biểu tượng NPC/Nhiệm vụ (TASK 2), cấp độ nguy hiểm không chỉ dựa vào màu (TASK 5/6),
    /// tài nguyên (Quặng/Thảo dược/Rương ẩn) và vị trí/hướng nhìn người chơi theo thời gian thực.
    /// </summary>
    public class MapSystemUI : MonoBehaviour
    {
        private Canvas _canvas;
        private RectTransform _miniMapContent;
        private RectTransform _miniPlayerArrow;
        private readonly List<RectTransform> _miniDynamicMarkers = new List<RectTransform>();

        private GameObject _expandedRoot;
        private RectTransform _expandedMapContent;
        private RectTransform _expandedPlayerArrow;
        private readonly List<RectTransform> _expandedDynamicMarkers = new List<RectTransform>();

        private bool _isField01;
        private Vector2 _worldMin;
        private Vector2 _worldMax;
        private PlayerController _player;
        private float _refreshTimer;

        public bool IsExpandedMapOpen => _expandedRoot != null && _expandedRoot.activeSelf;

        private void Start()
        {
            _player = FindFirstObjectByType<PlayerController>();
            string sceneName = SceneManager.GetActiveScene().name;
            _isField01 = sceneName == "Field_01";

            if (_isField01)
            {
                _worldMin = new Vector2(-30f, -15f);
                _worldMax = new Vector2(30f, 82f);
            }
            else
            {
                _worldMin = new Vector2(-24f, -24f);
                _worldMax = new Vector2(24f, 24f);
            }

            BuildUI();
            RefreshDynamicMarkers();
        }

        public void ToggleExpandedMap()
        {
            if (_expandedRoot == null) return;
            bool next = !_expandedRoot.activeSelf;
            if (next)
            {
                var ui = FindFirstObjectByType<UIManager>();
                ui?.CloseModalsFromExternal();
                _expandedRoot.SetActive(true);
                UIHelpers.AnimatePanelOpen(_expandedRoot);
                RefreshDynamicMarkers();
            }
            else
            {
                _expandedRoot.SetActive(false);
            }

            PlayerInputReader.IsAnyMenuOpen = next;
            ThirdPersonCameraController.SetCursorLocked(!next);
        }

        public void CloseExpandedMap()
        {
            if (_expandedRoot != null && _expandedRoot.activeSelf)
            {
                _expandedRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            UpdatePlayerArrows();

            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.45f;
                RefreshDynamicMarkers();
            }
        }

        private void BuildUI()
        {
            var theme = UIHelpers.Theme;
            _canvas = UIHelpers.CreateOverlayCanvas("MapSystemCanvas", 15);

            // A. Minimap HUD (top-left, unobstructed center)
            var miniRoot = UIHelpers.CreatePanel(_canvas.transform, "MinimapRoot",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -206f), new Vector2(186f, -18f),
                theme != null ? theme.PanelBase : new Color(0.067f, 0.082f, 0.129f, 0.92f));

            var miniInner = UIHelpers.CreatePanel(miniRoot.transform, "MinimapCanvas",
                new Vector2(0.05f, 0.16f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero,
                new Color(0.11f, 0.14f, 0.18f, 1f));
            miniInner.GetComponent<Image>().sprite = null;
            miniInner.AddComponent<RectMask2D>();
            _miniMapContent = miniInner.GetComponent<RectTransform>();
            DrawSchematicTerrain(_miniMapContent, false);

            _miniPlayerArrow = CreateMarkerRect(_miniMapContent, "PlayerMini", theme?.MapPlayerArrow, theme != null ? theme.ActionInteract : Color.cyan, 18f);

            string areaLabel = _isField01 ? "Field 01 [M]" : "Newbie Hub [M]";
            UIHelpers.CreateButton(miniRoot.transform, "MapToggleBtn", areaLabel, 12,
                theme != null ? theme.SlotBase : new Color(0.14f, 0.17f, 0.26f),
                theme != null ? theme.TextPrimary : Color.white,
                new Vector2(0.05f, 0.02f), new Vector2(0.95f, 0.14f), Vector2.zero, Vector2.zero, ToggleExpandedMap);

            // B. Expanded Regional Map Modal [M]
            _expandedRoot = UIHelpers.CreatePanel(_canvas.transform, "ExpandedMapModal",
                new Vector2(0.14f, 0.09f), new Vector2(0.86f, 0.91f), Vector2.zero, Vector2.zero,
                theme != null ? theme.PanelBase : new Color(0.067f, 0.082f, 0.129f, 0.96f));

            string title = _isField01 ? "BẢN ĐỒ KHU VỰC — FIELD 01 (THUNG LŨNG RẠN NỨT) [M]" : "BẢN ĐỒ KHU VỰC — NEWBIE HUB (SẢNH TÂN THỦ) [M]";
            UIHelpers.CreateText(_expandedRoot.transform, "Title", title, 22, TextAnchor.MiddleLeft,
                theme != null ? theme.ActionSelected : Color.yellow,
                new Vector2(0.03f, 0.90f), new Vector2(0.84f, 0.98f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            UIHelpers.CreateButton(_expandedRoot.transform, "CloseMapBtn", "Đóng [M]", 16,
                new Color(0.55f, 0.18f, 0.20f), Color.white,
                new Vector2(0.86f, 0.91f), new Vector2(0.97f, 0.97f), Vector2.zero, Vector2.zero, ToggleExpandedMap);

            var mapArea = UIHelpers.CreatePanel(_expandedRoot.transform, "ExpandedMapArea",
                new Vector2(0.03f, 0.16f), new Vector2(0.97f, 0.89f), Vector2.zero, Vector2.zero,
                new Color(0.10f, 0.13f, 0.17f, 1f));
            mapArea.GetComponent<Image>().sprite = null;
            _expandedMapContent = mapArea.GetComponent<RectTransform>();
            DrawSchematicTerrain(_expandedMapContent, true);
            _expandedPlayerArrow = CreateMarkerRect(_expandedMapContent, "PlayerExpanded", theme?.MapPlayerArrow, theme != null ? theme.ActionInteract : Color.cyan, 26f);

            // Legend Strip (TASK 5 & TASK 6 consistency)
            BuildLegendStrip(_expandedRoot.transform, theme);
            _expandedRoot.SetActive(false);
        }

        private void DrawSchematicTerrain(RectTransform parent, bool withLabels)
        {
            if (_isField01)
            {
                // Lower valley, main stone road, west Elite plateau, east hidden ridge, north Boss arena
                CreateMapZone(parent, "LowerField", new Vector3(0f, 0f, 15f), new Vector2(56f, 54f), new Color(0.18f, 0.27f, 0.20f));
                CreateMapZone(parent, "MainPath", new Vector3(0f, 0f, 25f), new Vector2(5.5f, 64f), new Color(0.36f, 0.35f, 0.32f));
                CreateMapZone(parent, "WestPlateau", new Vector3(-16f, 0f, 28f), new Vector2(22f, 22f), new Color(0.26f, 0.33f, 0.24f));
                CreateMapZone(parent, "EastRidge", new Vector3(20f, 0f, 18f), new Vector2(14f, 14f), new Color(0.28f, 0.30f, 0.35f));
                CreateMapZone(parent, "BossArena", new Vector3(0f, 0f, 62f), new Vector2(32f, 32f), new Color(0.26f, 0.17f, 0.21f));

                if (withLabels)
                {
                    CreateLandmarkLabel(parent, new Vector3(0f, 0f, -11f), "Cổng Về Sảnh", new Color(0.45f, 1f, 0.7f));
                    CreateLandmarkLabel(parent, new Vector3(0f, 0f, 12f), "Bãi Quái Thường", Color.white);
                    CreateLandmarkLabel(parent, new Vector3(-16f, 0f, 36f), "Cao Nguyên Tinh Anh (Dốc Tây)", new Color(1f, 0.62f, 0.28f));
                    CreateLandmarkLabel(parent, new Vector3(20f, 0f, 23f), "Bậc Cao Đông (Rương Ẩn)", new Color(1f, 0.85f, 0.35f));
                    CreateLandmarkLabel(parent, new Vector3(0f, 0f, 74f), "ĐẤU TRƯỜNG BOSS THỦ VỆ", new Color(1f, 0.38f, 0.42f));
                }
            }
            else
            {
                // Newbie Hub courtyard + center ring + paths
                CreateMapZone(parent, "Courtyard", Vector3.zero, new Vector2(44f, 44f), new Color(0.22f, 0.25f, 0.30f));
                CreateMapZone(parent, "CenterPlaza", Vector3.zero, new Vector2(12f, 12f), new Color(0.32f, 0.36f, 0.44f));
                CreateMapZone(parent, "NorthWalk", new Vector3(0f, 0f, 11f), new Vector2(5f, 18f), new Color(0.32f, 0.36f, 0.44f));

                if (withLabels)
                {
                    CreateLandmarkLabel(parent, new Vector3(0f, 0f, 0f), "Khu Trung Tâm", Color.white);
                    CreateLandmarkLabel(parent, new Vector3(-4.5f, 0f, -1f), "Võ Sư Hướng Dẫn", new Color(1f, 0.86f, 0.35f));
                    CreateLandmarkLabel(parent, new Vector3(-11f, 0f, 9f), "Lò Rèn", new Color(1f, 0.55f, 0.25f));
                    CreateLandmarkLabel(parent, new Vector3(-11f, 0f, -5f), "Trạm Giả Kim", new Color(0.38f, 0.92f, 0.58f));
                    CreateLandmarkLabel(parent, new Vector3(9f, 0f, -1f), "Bia Tập", Color.white);
                    CreateLandmarkLabel(parent, new Vector3(0f, 0f, 19.5f), "Cổng -> Field 01", new Color(0.35f, 0.88f, 1f));
                }
            }
        }

        private void BuildLegendStrip(Transform parent, UIDesignThemeSO theme)
        {
            var strip = UIHelpers.CreatePanel(parent, "LegendStrip",
                new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.14f), Vector2.zero, Vector2.zero,
                theme != null ? theme.SurfaceCard : new Color(0.10f, 0.12f, 0.20f));

            (Sprite sp, string lbl, Color col)[] items =
            {
                (theme?.MapPlayerArrow, "Người Chơi", Color.cyan),
                (theme?.QuestAvailableBadge, "NV / Võ Sư", Color.yellow),
                (theme?.MapPortal, "Cổng Dịch Chuyển", new Color(0.35f, 0.9f, 1f)),
                (theme?.MapEnemyNormal, "Quái Thường (Tròn)", new Color(0.9f, 0.25f, 0.3f)),
                (theme?.MapEnemyElite, "Tinh Anh (Sừng)", new Color(1f, 0.48f, 0.18f)),
                (theme?.MapEnemyBoss, "Boss (Vương Miện)", new Color(1f, 0.2f, 0.3f)),
                (theme?.MapOre, "Quặng / Dược / Rương", new Color(0.45f, 0.92f, 0.65f))
            };

            for (int i = 0; i < items.Length; i++)
            {
                float x0 = 0.01f + i * 0.14f;
                var iconGo = new GameObject($"LegIcon_{i}");
                iconGo.transform.SetParent(strip.transform, false);
                var ir = iconGo.AddComponent<RectTransform>();
                ir.anchorMin = new Vector2(x0, 0.22f);
                ir.anchorMax = new Vector2(x0 + 0.032f, 0.78f);
                ir.offsetMin = ir.offsetMax = Vector2.zero;
                var img = iconGo.AddComponent<Image>();
                img.sprite = items[i].sp;
                img.color = items[i].sp != null ? Color.white : items[i].col;
                img.preserveAspect = true;

                UIHelpers.CreateText(strip.transform, $"LegLbl_{i}", items[i].lbl, 12, TextAnchor.MiddleLeft, Color.white,
                    new Vector2(x0 + 0.035f, 0.10f), new Vector2(x0 + 0.138f, 0.90f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            }
        }

        private Vector2 WorldToNormalized(Vector3 worldPos)
        {
            float nx = Mathf.InverseLerp(_worldMin.x, _worldMax.x, worldPos.x);
            float ny = Mathf.InverseLerp(_worldMin.y, _worldMax.y, worldPos.z);
            return new Vector2(Mathf.Clamp01(nx), Mathf.Clamp01(ny));
        }

        private void CreateMapZone(RectTransform parent, string name, Vector3 centerWorld, Vector2 sizeWorld, Color color)
        {
            Vector2 c = WorldToNormalized(centerWorld);
            float wNorm = sizeWorld.x / (_worldMax.x - _worldMin.x);
            float hNorm = sizeWorld.y / (_worldMax.y - _worldMin.y);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<RectTransform>();
            r.anchorMin = new Vector2(c.x - wNorm * 0.5f, c.y - hNorm * 0.5f);
            r.anchorMax = new Vector2(c.x + wNorm * 0.5f, c.y + hNorm * 0.5f);
            r.offsetMin = r.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = color;
        }

        private void CreateLandmarkLabel(RectTransform parent, Vector3 worldPos, string label, Color color)
        {
            Vector2 n = WorldToNormalized(worldPos);
            UIHelpers.CreateText(parent, $"Lbl_{label}", label, 13, TextAnchor.MiddleCenter, color,
                new Vector2(n.x - 0.14f, n.y - 0.04f), new Vector2(n.x + 0.14f, n.y + 0.04f),
                Vector2.zero, Vector2.zero, FontStyle.Bold);
        }

        private static RectTransform CreateMarkerRect(RectTransform parent, string name, Sprite sprite, Color fallbackColor, float sizePx)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<RectTransform>();
            r.sizeDelta = new Vector2(sizePx, sizePx);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = sprite != null ? Color.white : fallbackColor;
            img.preserveAspect = true;
            return r;
        }

        private void UpdatePlayerArrows()
        {
            if (_player == null) return;
            Vector2 n = WorldToNormalized(_player.transform.position);
            float rotZ = -_player.transform.eulerAngles.y;

            if (_miniPlayerArrow != null)
            {
                _miniPlayerArrow.anchorMin = _miniPlayerArrow.anchorMax = n;
                _miniPlayerArrow.anchoredPosition = Vector2.zero;
                _miniPlayerArrow.localRotation = Quaternion.Euler(0, 0, rotZ);
                _miniPlayerArrow.SetAsLastSibling();
            }
            if (_expandedPlayerArrow != null && _expandedRoot != null && _expandedRoot.activeSelf)
            {
                _expandedPlayerArrow.anchorMin = _expandedPlayerArrow.anchorMax = n;
                _expandedPlayerArrow.anchoredPosition = Vector2.zero;
                _expandedPlayerArrow.localRotation = Quaternion.Euler(0, 0, rotZ);
                _expandedPlayerArrow.SetAsLastSibling();
            }
        }

        private void RefreshDynamicMarkers()
        {
            ClearMarkerList(_miniDynamicMarkers);
            ClearMarkerList(_expandedDynamicMarkers);

            var theme = UIHelpers.Theme;
            var q = GameSession.Instance?.Quests?.CurrentQuest;

            // NPCs
            var npcs = FindObjectsByType<NPCInteractable>(FindObjectsSortMode.None);
            for (int i = 0; i < npcs.Length; i++)
            {
                if (npcs[i].RoleKind == NpcRoleKind.Villager) continue;
                Sprite sp = theme?.MapNpcDot;
                if (npcs[i].RoleKind == NpcRoleKind.Mentor && theme != null)
                    sp = q == null ? theme.QuestCompleteBadge : (q.CurrentCount > 0 ? theme.QuestActiveBadge : theme.QuestAvailableBadge);
                else if (npcs[i].RoleKind == NpcRoleKind.Blacksmith && theme != null)
                    sp = theme.IconAnvil;
                else if (npcs[i].RoleKind == NpcRoleKind.Alchemist && theme != null)
                    sp = theme.IconAlchemy;

                AddDynamicMarkerPair(npcs[i].transform.position, sp, Color.yellow, 14f, 22f);
            }

            // Portals
            var portals = FindObjectsByType<ScenePortal>(FindObjectsSortMode.None);
            for (int i = 0; i < portals.Length; i++)
                AddDynamicMarkerPair(portals[i].transform.position, theme?.MapPortal, Color.cyan, 14f, 24f);

            // Living Enemies (Normal, Elite, Boss, Dummy)
            var enemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (!enemies[i].IsAlive) continue;
                if (enemies[i].Tier == EnemyTier.Dummy)
                    AddDynamicMarkerPair(enemies[i].transform.position, theme?.IconDummy, Color.white, 13f, 20f);
                else if (enemies[i].Tier == EnemyTier.Boss)
                    AddDynamicMarkerPair(enemies[i].transform.position, theme?.MapEnemyBoss, Color.red, 18f, 30f);
                else if (enemies[i].Tier == EnemyTier.Elite)
                    AddDynamicMarkerPair(enemies[i].transform.position, theme?.MapEnemyElite, new Color(1f, 0.48f, 0.18f), 15f, 25f);
                else
                    AddDynamicMarkerPair(enemies[i].transform.position, theme?.MapEnemyNormal, Color.red, 11f, 18f);
            }

            // Gathering nodes & unopened Chest
            var nodes = FindObjectsByType<GatheringNode>(FindObjectsSortMode.None);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (!nodes[i].CanInteract) continue;
                Sprite sp = nodes[i].SkillType == LifeSkillType.SmithingMining ? theme?.MapOre : theme?.MapHerb;
                AddDynamicMarkerPair(nodes[i].transform.position, sp, Color.green, 11f, 18f);
            }

            var chests = FindObjectsByType<HiddenChestInteractable>(FindObjectsSortMode.None);
            for (int i = 0; i < chests.Length; i++)
            {
                if (!chests[i].CanInteract) continue;
                AddDynamicMarkerPair(chests[i].transform.position, theme?.MapChest, Color.yellow, 13f, 22f);
            }
        }

        private void AddDynamicMarkerPair(Vector3 worldPos, Sprite sp, Color fallback, float miniSize, float expSize)
        {
            Vector2 n = WorldToNormalized(worldPos);
            if (_miniMapContent != null)
            {
                var mr = CreateMarkerRect(_miniMapContent, "DynMarker", sp, fallback, miniSize);
                mr.anchorMin = mr.anchorMax = n;
                mr.anchoredPosition = Vector2.zero;
                _miniDynamicMarkers.Add(mr);
            }
            if (_expandedMapContent != null)
            {
                var er = CreateMarkerRect(_expandedMapContent, "DynMarkerExp", sp, fallback, expSize);
                er.anchorMin = er.anchorMax = n;
                er.anchoredPosition = Vector2.zero;
                _expandedDynamicMarkers.Add(er);
            }
        }

        private static void ClearMarkerList(List<RectTransform> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null) Destroy(list[i].gameObject);
            }
            list.Clear();
        }
    }
}
