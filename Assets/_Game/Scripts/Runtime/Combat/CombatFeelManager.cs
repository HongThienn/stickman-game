using System.Collections;
using System.Collections.Generic;
using StickmanRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Quản lý Hitstop, Camera Shake và Số sát thương nổi theo nguyên tố (Game Feel kiểu Video 1 & 2).
    /// </summary>
    public class CombatFeelManager : MonoBehaviour
    {
        private static CombatFeelManager _instance;
        private Canvas _worldPopupCanvas;
        private Font _font;
        private Coroutine _hitstopRoutine;

        private class FloatingPopup
        {
            public RectTransform Rect;
            public Text Label;
            public Vector3 WorldPos;
            public float Age;
            public float Lifetime;
            public Vector3 Velocity;
        }

        private readonly List<FloatingPopup> _popups = new List<FloatingPopup>();

        public static CombatFeelManager EnsureInstance()
        {
            if (_instance != null) return _instance;
            _instance = FindFirstObjectByType<CombatFeelManager>();
            if (_instance != null) return _instance;

            var go = new GameObject("CombatFeelManager");
            _instance = go.AddComponent<CombatFeelManager>();
            return _instance;
        }

        private void Awake()
        {
            _instance = this;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureOverlayCanvas();
        }

        private void EnsureOverlayCanvas()
        {
            if (_worldPopupCanvas != null) return;
            var go = new GameObject("FloatingDamageCanvas");
            go.transform.SetParent(transform, false);
            _worldPopupCanvas = go.AddComponent<Canvas>();
            _worldPopupCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _worldPopupCanvas.sortingOrder = 50;
            go.AddComponent<CanvasScaler>();
        }

        public void TriggerHitstop(float duration)
        {
            if (duration <= 0.005f) return;
            if (_hitstopRoutine != null) StopCoroutine(_hitstopRoutine);
            _hitstopRoutine = StartCoroutine(HitstopCoroutine(duration));
        }

        private IEnumerator HitstopCoroutine(float duration)
        {
            float prev = Time.timeScale;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            bool paused = GameSession.Instance != null && GameSession.Instance.IsPaused;
            Time.timeScale = paused ? 0f : (prev > 0.1f ? prev : 1f);
            _hitstopRoutine = null;
        }

        public void TriggerCameraShake(float intensity, float duration)
        {
            var cam = FindFirstObjectByType<ThirdPersonCameraController>();
            if (cam != null) cam.AddShake(intensity, duration);
        }

        public void SpawnFloatingText(Vector3 worldPos, string text, Color color, int fontSize = 24, float lifetime = 0.95f)
        {
            EnsureOverlayCanvas();
            var go = new GameObject("DmgText");
            go.transform.SetParent(_worldPopupCanvas.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(280f, 50f);

            var lbl = go.AddComponent<Text>();
            lbl.font = _font;
            lbl.text = text;
            lbl.fontSize = fontSize;
            lbl.fontStyle = FontStyle.Bold;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = color;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            _popups.Add(new FloatingPopup
            {
                Rect = rect,
                Label = lbl,
                WorldPos = worldPos + new Vector3(Random.Range(-0.35f, 0.35f), 1.6f, Random.Range(-0.35f, 0.35f)),
                Age = 0f,
                Lifetime = lifetime,
                Velocity = new Vector3(Random.Range(-0.4f, 0.4f), 1.6f, 0f)
            });
        }

        public void SpawnDamageNumber(Vector3 worldPos, DamageBreakdown dmg, ElementType elem)
        {
            Color col = elem.GetElementColor();
            string prefix = dmg.IsCounterAttack ? "PHẢN ĐÒN! " : (dmg.IsCrit ? "BẠO KÍCH! " : "");
            int size = (dmg.IsCrit || dmg.IsCounterAttack) ? 30 : 23;
            if (dmg.IsCrit) col = Color.Lerp(col, Color.yellow, 0.45f);
            SpawnFloatingText(worldPos, $"{prefix}{dmg.FinalDamage}", col, size);
        }

        private void Update()
        {
            Camera cam = Camera.main;
            float dt = Time.unscaledDeltaTime;

            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                var p = _popups[i];
                p.Age += dt;
                if (p.Age >= p.Lifetime || p.Rect == null)
                {
                    if (p.Rect != null) Destroy(p.Rect.gameObject);
                    _popups.RemoveAt(i);
                    continue;
                }

                p.WorldPos += p.Velocity * dt;
                p.Velocity.y = Mathf.Lerp(p.Velocity.y, 0.25f, dt * 3f);

                if (cam != null)
                {
                    Vector3 screen = cam.WorldToScreenPoint(p.WorldPos);
                    p.Rect.gameObject.SetActive(screen.z > 0.1f);
                    p.Rect.position = screen;
                }

                float alpha = 1f - Mathf.Pow(p.Age / p.Lifetime, 2f);
                Color c = p.Label.color;
                c.a = alpha;
                p.Label.color = c;
            }
        }

        private void OnDisable()
        {
            bool paused = GameSession.Instance != null && GameSession.Instance.IsPaused;
            if (!paused && Time.timeScale < 0.99f) Time.timeScale = 1f;
        }
    }
}
