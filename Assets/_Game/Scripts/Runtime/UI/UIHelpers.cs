using Coffee.UIEffects;
using DG.Tweening;
using StickmanRPG.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace StickmanRPG.Runtime
{
    public struct SkillSlotUIHandles
    {
        public GameObject Root;
        public Image Background;
        public Image Frame;
        public Image Icon;
        public Image CooldownSweep;
        public Image LockOverlay;
        public Text Label;
        public UIEffect Effect;
    }

    public static class UIHelpers
    {
        private const string UiScalePrefKey = "StickmanRPG_UiScale";
        private static Font _cachedFont;
        private static bool _dotweenReady;

        public static float GetUiScale()
        {
            return Mathf.Clamp(PlayerPrefs.GetFloat(UiScalePrefKey, 1.0f), 0.85f, 1.15f);
        }

        public static void SetUiScale(float scale)
        {
            float clamped = Mathf.Clamp(scale, 0.85f, 1.15f);
            PlayerPrefs.SetFloat(UiScalePrefKey, clamped);
            PlayerPrefs.Save();
            ApplyUiScaleToAllCanvases();
        }

        public static void ApplyUiScaleToAllCanvases()
        {
            float scale = GetUiScale();
            var scalers = Object.FindObjectsByType<CanvasScaler>(FindObjectsSortMode.None);
            for (int i = 0; i < scalers.Length; i++)
            {
                if (scalers[i] != null && scalers[i].uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    scalers[i].referenceResolution = new Vector2(1920f / scale, 1080f / scale);
                }
            }
        }

        public static UIDesignThemeSO Theme =>
            GameSession.Instance != null && GameSession.Instance.Database != null
                ? GameSession.Instance.Database.DesignTheme
                : null;

        public static void EnsureDOTweenInitialized()
        {
            if (_dotweenReady) return;
            DOTween.Init(false, true, LogBehaviour.ErrorsOnly);
            _dotweenReady = true;
        }

        public static UIEffect ApplyShinyEffect(GameObject target, float autoPlaySpeed = 0.65f, float width = 0.25f)
        {
            if (target == null) return null;
            var fx = target.GetComponent<UIEffect>() ?? target.AddComponent<UIEffect>();
            fx.transitionFilter = TransitionFilter.Shiny;
            fx.transitionAutoPlaySpeed = autoPlaySpeed;
            fx.transitionWidth = width;
            fx.shadowMode = ShadowMode.Shadow;
            return fx;
        }

        public static UIEffect AddCooldownEffect(GameObject target)
        {
            if (target == null) return null;
            var fx = target.GetComponent<UIEffect>() ?? target.AddComponent<UIEffect>();
            fx.toneFilter = ToneFilter.Grayscale;
            fx.toneIntensity = 0f;
            return fx;
        }

        public static void AnimatePanelOpen(GameObject panel)
        {
            if (panel == null) return;
            EnsureDOTweenInitialized();
            panel.transform.DOKill();
            panel.transform.localScale = Vector3.one * 0.92f;
            panel.transform.DOScale(1f, 0.20f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(panel);
        }

        public static Font DefaultFont
        {
            get
            {
                if (_cachedFont == null)
                    _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _cachedFont;
            }
        }

        public static void EnsureEventSystem()
        {
            var existing = Object.FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                if (existing.GetComponent<InputSystemUIInputModule>() == null)
                    existing.gameObject.AddComponent<InputSystemUIInputModule>();
                return;
            }

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        public static Canvas CreateOverlayCanvas(string name, int sortingOrder = 10)
        {
            EnsureEventSystem();
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            float uiScale = GetUiScale();
            scaler.referenceResolution = new Vector2(1920f / uiScale, 1080f / uiScale);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var theme = Theme;
            if (theme != null && theme.PanelChamfer != null && bgColor.a > 0.05f)
            {
                img.sprite = theme.PanelChamfer;
                img.type = Image.Type.Sliced;
                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
                shadow.effectDistance = new Vector2(0f, -4f);
            }
            return go;
        }

        public static void AddTextOutline(Text txt, float alpha = 0.85f)
        {
            if (txt == null) return;
            var outline = txt.gameObject.GetComponent<Outline>() ?? txt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, alpha);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor align, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            var txt = go.AddComponent<Text>();
            txt.font = DefaultFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(txt, 0.72f);
            return txt;
        }

        public static Button CreateButton(Transform parent, string name, string label, int fontSize, Color bgColor, Color textColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, UnityEngine.Events.UnityAction onClick = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var theme = Theme;
            if (theme != null && theme.ButtonChamfer != null && bgColor.a > 0.05f)
            {
                img.sprite = theme.ButtonChamfer;
                img.type = Image.Type.Sliced;
            }

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = Color.Lerp(bgColor, Color.white, 0.22f);
            colors.pressedColor = Color.Lerp(bgColor, Color.black, 0.25f);
            colors.disabledColor = new Color(0.32f, 0.36f, 0.44f, 0.65f);
            btn.colors = colors;

            btn.onClick.AddListener(() =>
            {
                EnsureDOTweenInitialized();
                go.transform.DOKill(true);
                go.transform.localScale = Vector3.one;
                go.transform.DOPunchScale(Vector3.one * 0.06f, 0.14f, 6, 0.8f).SetUpdate(true).SetLink(go);
            });

            if (onClick != null) btn.onClick.AddListener(onClick);

            CreateText(go.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, textColor, Vector2.zero, Vector2.one, new Vector2(6, 2), new Vector2(-6, -2), FontStyle.Bold);
            return btn;
        }

        public static void ApplyButtonState(Button btn, UIInteractiveState state)
        {
            if (btn == null) return;
            var theme = Theme;
            var img = btn.GetComponent<Image>();
            var lbl = btn.GetComponentInChildren<Text>();

            switch (state)
            {
                case UIInteractiveState.Selected:
                    btn.interactable = true;
                    if (img != null && theme != null)
                        img.color = Color.Lerp(theme.SlotBase, theme.ActionSelected, 0.35f);
                    var outline = btn.gameObject.GetComponent<Outline>() ?? btn.gameObject.AddComponent<Outline>();
                    outline.effectColor = theme != null ? theme.ActionSelected : Color.yellow;
                    outline.effectDistance = new Vector2(2f, -2f);
                    break;
                case UIInteractiveState.Locked:
                    btn.interactable = false;
                    if (img != null) img.color = new Color(0.23f, 0.26f, 0.34f, 0.72f);
                    if (lbl != null) lbl.color = theme != null ? theme.TextMutedLocked : Color.gray;
                    break;
                case UIInteractiveState.Danger:
                    btn.interactable = true;
                    if (img != null && theme != null) img.color = theme.CombatDanger;
                    break;
                default:
                    btn.interactable = true;
                    var existingOutline = btn.gameObject.GetComponent<Outline>();
                    if (existingOutline != null) Object.Destroy(existingOutline);
                    break;
            }
        }

        public static (Image fill, Text label) CreateBar(Transform parent, string name, Color fillColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var theme = Theme;
            var bg = CreatePanel(parent, name, anchorMin, anchorMax, offsetMin, offsetMax, new Color(0.05f, 0.06f, 0.09f, 0.94f));
            var bgImg = bg.GetComponent<Image>();
            if (theme != null && theme.BarFrame != null)
            {
                bgImg.sprite = theme.BarFrame;
                bgImg.type = Image.Type.Sliced;
            }

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(bg.transform, false);
            var fillRect = fillGo.AddComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0, 0);
            fillRect.anchorMax = new Vector2(1, 1);
            fillRect.offsetMin = new Vector2(3, 3);
            fillRect.offsetMax = new Vector2(-3, -3);
            fillRect.pivot = new Vector2(0, 0.5f);

            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = fillColor;
            if (theme != null && theme.BarFill != null) fillImg.sprite = theme.BarFill;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1f;

            var lbl = CreateText(bg.transform, "Value", "", 15, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, FontStyle.Bold);
            return (fillImg, lbl);
        }

        public static GameObject CreateRaritySlot(Transform parent, string name, ItemRarity rarity, Vector2 anchorMin, Vector2 anchorMax, bool isEquipped = false, bool isLocked = false, bool isNew = false)
        {
            var theme = Theme;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var bg = go.AddComponent<Image>();
            bg.color = theme != null ? theme.SlotBase : new Color(0.14f, 0.17f, 0.26f, 1f);
            if (theme != null && theme.GetRarityFrame(rarity) != null)
            {
                bg.sprite = theme.GetRarityFrame(rarity);
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
            }

            if (isLocked && theme != null && theme.LockIcon != null)
            {
                var lk = new GameObject("Lock");
                lk.transform.SetParent(go.transform, false);
                var lr = lk.AddComponent<RectTransform>();
                lr.anchorMin = new Vector2(0.25f, 0.25f);
                lr.anchorMax = new Vector2(0.75f, 0.75f);
                lr.offsetMin = lr.offsetMax = Vector2.zero;
                var li = lk.AddComponent<Image>();
                li.sprite = theme.LockIcon;
                li.preserveAspect = true;
            }

            if (isEquipped && theme != null && theme.CheckmarkIcon != null)
            {
                var chk = new GameObject("EquippedCheck");
                chk.transform.SetParent(go.transform, false);
                var cr = chk.AddComponent<RectTransform>();
                cr.anchorMin = new Vector2(0.68f, 0.68f);
                cr.anchorMax = new Vector2(0.98f, 0.98f);
                cr.offsetMin = cr.offsetMax = Vector2.zero;
                var ci = chk.AddComponent<Image>();
                ci.sprite = theme.CheckmarkIcon;
                ci.preserveAspect = true;
            }

            if (isNew && theme != null && theme.NewSparkleIcon != null)
            {
                var spk = new GameObject("NewSparkle");
                spk.transform.SetParent(go.transform, false);
                var sr = spk.AddComponent<RectTransform>();
                sr.anchorMin = new Vector2(0.66f, 0.66f);
                sr.anchorMax = new Vector2(0.98f, 0.98f);
                sr.offsetMin = sr.offsetMax = Vector2.zero;
                var si = spk.AddComponent<Image>();
                si.sprite = theme.NewSparkleIcon;
                si.preserveAspect = true;
            }

            return go;
        }

        public static SkillSlotUIHandles CreateSkillSlot(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color accentColor, UIInteractiveState state, float cooldownFill, string centerLabel)
        {
            var theme = Theme;
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var rect = root.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var bg = root.AddComponent<Image>();
            bg.color = Color.Lerp(theme != null ? theme.SlotBase : new Color(0.14f, 0.17f, 0.26f), accentColor, 0.22f);
            if (theme != null && theme.SkillSlotFrame != null)
            {
                bg.sprite = theme.SkillSlotFrame;
                bg.type = Image.Type.Sliced;
            }

            var fx = AddCooldownEffect(root);
            if (state == UIInteractiveState.Cooldown || state == UIInteractiveState.Locked)
                fx.toneIntensity = 0.95f;

            var cdGo = new GameObject("CooldownSweep");
            cdGo.transform.SetParent(root.transform, false);
            var cdRect = cdGo.AddComponent<RectTransform>();
            cdRect.anchorMin = new Vector2(0.06f, 0.06f);
            cdRect.anchorMax = new Vector2(0.94f, 0.94f);
            cdRect.offsetMin = cdRect.offsetMax = Vector2.zero;
            var cdImg = cdGo.AddComponent<Image>();
            if (theme != null && theme.CooldownRadialMask != null) cdImg.sprite = theme.CooldownRadialMask;
            cdImg.color = new Color(0.04f, 0.05f, 0.08f, 0.72f);
            cdImg.type = Image.Type.Filled;
            cdImg.fillMethod = Image.FillMethod.Radial360;
            cdImg.fillAmount = state == UIInteractiveState.Cooldown ? Mathf.Clamp01(cooldownFill) : 0f;

            Image lockImg = null;
            if (state == UIInteractiveState.Locked && theme != null && theme.LockIcon != null)
            {
                var lk = new GameObject("LockOverlay");
                lk.transform.SetParent(root.transform, false);
                var lr = lk.AddComponent<RectTransform>();
                lr.anchorMin = new Vector2(0.58f, 0.06f);
                lr.anchorMax = new Vector2(0.94f, 0.42f);
                lr.offsetMin = lr.offsetMax = Vector2.zero;
                lockImg = lk.AddComponent<Image>();
                lockImg.sprite = theme.LockIcon;
                lockImg.preserveAspect = true;
            }

            var lbl = CreateText(root.transform, "Label", centerLabel, 13, TextAnchor.MiddleCenter, Color.white, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            return new SkillSlotUIHandles
            {
                Root = root,
                Background = bg,
                Frame = bg,
                Icon = null,
                CooldownSweep = cdImg,
                LockOverlay = lockImg,
                Label = lbl,
                Effect = fx
            };
        }
    }
}
