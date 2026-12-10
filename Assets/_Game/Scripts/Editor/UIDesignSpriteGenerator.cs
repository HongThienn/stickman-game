using System.IO;
using StickmanRPG.Core;
using UnityEditor;
using UnityEngine;

namespace StickmanRPG.Editor
{
    /// <summary>
    /// Sinh bộ sprite 9-slice, 6 khung phẩm chất phân biệt bằng hình khối + màu,
    /// huy hiệu nhiệm vụ, icon trạng thái và 6 ngọc nguyên tố chuẩn TASK 0.
    /// </summary>
    public static class UIDesignSpriteGenerator
    {
        private const string OutputDir = "Assets/_Game/Art/UI/DesignSystem";

        public static void GenerateAll(UIDesignThemeSO theme)
        {
            if (theme == null) return;
            EnsureFolders();

            theme.PanelChamfer = CreateChamferPanelSprite("UI_Panel_Chamfer", 64, 64, 8, 2.5f, theme.BorderSlate, new Vector4(14, 14, 14, 14), true);
            theme.ButtonChamfer = CreateChamferPanelSprite("UI_Button_Chamfer", 64, 64, 6, 2.2f, theme.BorderSlate, new Vector4(12, 12, 12, 12), true);
            theme.BarFrame = CreateChamferBarFrameSprite("UI_Bar_Frame", 64, 32, 5, theme.BorderSlate, new Vector4(10, 6, 10, 6));
            theme.BarFill = CreateChamferBarFillSprite("UI_Bar_Fill", 32, 16, new Vector4(4, 2, 4, 2));
            theme.SkillSlotFrame = CreateSkillSlotFrameSprite("UI_SkillSlot_Frame", 64, 64, 7, theme.BorderSlate, new Vector4(12, 12, 12, 12));
            theme.CooldownRadialMask = CreateChamferMaskSprite("UI_Cooldown_Mask", 64, 64, 7);

            theme.RarityFrames = new Sprite[6];
            for (int i = 0; i < 6; i++)
            {
                var rarity = (ItemRarity)i;
                theme.RarityFrames[i] = CreateRarityFrameSprite($"UI_RarityFrame_{i}_{rarity}", rarity);
            }

            theme.QuestAvailableBadge = CreateQuestBadgeSprite("UI_Badge_QuestAvailable", theme.ActionSelected, true, true);
            theme.QuestActiveBadge = CreateQuestBadgeSprite("UI_Badge_QuestActive", theme.TextMutedLocked, false, false);
            theme.QuestCompleteBadge = CreateQuestBadgeSprite("UI_Badge_QuestComplete", theme.ActionSelected, false, true);

            theme.LockIcon = CreateLockIconSprite("UI_Icon_Lock");
            theme.CheckmarkIcon = CreateCheckmarkIconSprite("UI_Icon_Checkmark", theme.ActionConfirm);
            theme.NewSparkleIcon = CreateSparkleIconSprite("UI_Icon_NewSparkle", theme.ActionSelected);

            theme.ElementOrbs = new Sprite[6];
            ElementType[] skillElems = { ElementType.Phong, ElementType.Kim, ElementType.Hoa, ElementType.Quang, ElementType.Am, ElementType.Thuy };
            for (int i = 0; i < skillElems.Length; i++)
            {
                theme.ElementOrbs[i] = CreateElementOrbSprite($"UI_ElemOrb_{skillElems[i]}", skillElems[i]);
            }

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art"))
                AssetDatabase.CreateFolder("Assets/_Game", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art/UI"))
                AssetDatabase.CreateFolder("Assets/_Game/Art", "UI");
            if (!AssetDatabase.IsValidFolder(OutputDir))
                AssetDatabase.CreateFolder("Assets/_Game/Art/UI", "DesignSystem");
        }

        private static Sprite SaveAndImportSprite(string name, Texture2D tex, Vector4 border)
        {
            string assetPath = $"{OutputDir}/{name}.png";
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(Path.GetFullPath(assetPath), png);
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static float ChamferRectSdf(Vector2 p, Vector2 halfSize, float chamfer)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize;
            float box = Mathf.Max(d.x, d.y);
            float diag = (d.x + d.y + chamfer) * 0.70710678f;
            return Mathf.Max(box, diag);
        }

        private static Sprite CreateChamferPanelSprite(string name, int w, int h, float chamfer, float borderPx, Color borderColor, Vector4 sliceBorder, bool topHighlight)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1.5f, h * 0.5f - 1.5f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float sdf = ChamferRectSdf(new Vector2(x, y) - center, half, chamfer);
                    if (sdf > 1.0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float aa = Mathf.Clamp01(1.0f - sdf);
                    float grad = topHighlight ? Mathf.Lerp(0.92f, 1.0f, (float)y / h) : 1.0f;
                    Color fill = new Color(grad, grad, grad, 1f);

                    // Outer dark crisp outline + metallic slate border
                    Color c;
                    if (sdf > -1.0f)
                    {
                        c = new Color(0.04f, 0.05f, 0.08f, 1f);
                    }
                    else if (sdf > -1.0f - borderPx)
                    {
                        c = y > h * 0.5f ? Color.Lerp(borderColor, Color.white, 0.16f) : borderColor;
                    }
                    else
                    {
                        c = fill;
                    }
                    c.a *= aa;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return SaveAndImportSprite(name, tex, sliceBorder);
        }

        private static Sprite CreateChamferBarFrameSprite(string name, int w, int h, float chamfer, Color borderColor, Vector4 sliceBorder)
        {
            return CreateChamferPanelSprite(name, w, h, chamfer, 2.0f, borderColor, sliceBorder, false);
        }

        private static Sprite CreateChamferBarFillSprite(string name, int w, int h, Vector4 sliceBorder)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                float shade = v > 0.55f ? Mathf.Lerp(1.0f, 1.15f, (v - 0.55f) / 0.45f) : Mathf.Lerp(0.82f, 1.0f, v / 0.55f);
                Color c = new Color(Mathf.Min(1f, shade), Mathf.Min(1f, shade), Mathf.Min(1f, shade), 1f);
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return SaveAndImportSprite(name, tex, sliceBorder);
        }

        private static Sprite CreateSkillSlotFrameSprite(string name, int w, int h, float chamfer, Color borderColor, Vector4 sliceBorder)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1.5f, h * 0.5f - 1.5f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float sdf = ChamferRectSdf(new Vector2(x, y) - center, half, chamfer);
                    if (sdf > 1.0f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float aa = Mathf.Clamp01(1.0f - sdf);
                    Color c;
                    if (sdf > -1.0f) c = new Color(0.04f, 0.05f, 0.09f, 1f);
                    else if (sdf > -3.5f) c = borderColor;
                    else c = Color.white;

                    // Corner rivets
                    float rivetDist = Mathf.Min(
                        Mathf.Min(Vector2.Distance(new Vector2(x, y), new Vector2(7, 7)), Vector2.Distance(new Vector2(x, y), new Vector2(w - 8, 7))),
                        Mathf.Min(Vector2.Distance(new Vector2(x, y), new Vector2(7, h - 8)), Vector2.Distance(new Vector2(x, y), new Vector2(w - 8, h - 8)))
                    );
                    if (rivetDist < 2.1f) c = Color.Lerp(borderColor, Color.white, 0.45f);

                    c.a *= aa;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return SaveAndImportSprite(name, tex, sliceBorder);
        }

        private static Sprite CreateChamferMaskSprite(string name, int w, int h, float chamfer)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float sdf = ChamferRectSdf(new Vector2(x, y) - center, half, chamfer);
                    float a = Mathf.Clamp01(1.0f - sdf);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return SaveAndImportSprite(name, tex, Vector4.zero);
        }

        private static Sprite CreateRarityFrameSprite(string name, ItemRarity rarity)
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color rc = ItemDefinitionSO.GetRarityColor(rarity);
            Color bright = Color.Lerp(rc, Color.white, 0.40f);
            Color darkRim = new Color(0.04f, 0.05f, 0.08f, 1f);

            float borderThick = 3.0f + (int)rarity * 0.7f;
            Vector2 center = new Vector2(63.5f, 63.5f);
            Vector2 half = new Vector2(54f, 54f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float sdf = ChamferRectSdf(new Vector2(x, y) - center, half, 12f);
                    Color c = Color.clear;

                    if (sdf <= 1.0f)
                    {
                        float aa = Mathf.Clamp01(1.0f - sdf);
                        if (sdf > -1.4f) c = darkRim;
                        else if (sdf > -1.4f - borderThick) c = y > 64 ? bright : rc;
                        else if (sdf > -2.4f - borderThick) c = darkRim;
                        else c = new Color(0.08f, 0.10f, 0.16f, 0.85f);
                        c.a *= aa;
                    }
                    tex.SetPixel(x, y, c);
                }
            }

            // Non-color geometric rarity ornaments:
            int pips = (int)rarity + 1;
            if (rarity == ItemRarity.Common)
            {
                DrawDiamond(tex, 64, 118, 4, rc, darkRim);
            }
            else
            {
                // Side wings for Rare+
                if (rarity >= ItemRarity.Rare)
                {
                    DrawDiamond(tex, 9, 64, 6, rc, darkRim);
                    DrawDiamond(tex, 118, 64, 6, rc, darkRim);
                }
                // Top crest/crown for Epic+
                if (rarity >= ItemRarity.Epic)
                {
                    DrawDiamond(tex, 64, 119, 8, bright, darkRim);
                }
                if (rarity >= ItemRarity.Legendary)
                {
                    DrawDiamond(tex, 52, 118, 5, rc, darkRim);
                    DrawDiamond(tex, 76, 118, 5, rc, darkRim);
                }
                if (rarity == ItemRarity.Unique)
                {
                    DrawDiamond(tex, 12, 115, 6, bright, darkRim);
                    DrawDiamond(tex, 115, 115, 6, bright, darkRim);
                }

                // Bottom pips count (1..6) for colorblind clarity
                int totalPips = Mathf.Min(5, pips);
                float startX = 64f - (totalPips - 1) * 7f;
                for (int i = 0; i < totalPips; i++)
                {
                    DrawDiamond(tex, Mathf.RoundToInt(startX + i * 14f), 9, 4, bright, darkRim);
                }
            }

            tex.Apply();
            return SaveAndImportSprite(name, tex, new Vector4(24, 24, 24, 24));
        }

        private static Sprite CreateQuestBadgeSprite(string name, Color badgeColor, bool isExclamation, bool glowing)
        {
            int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(31.5f, 31.5f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d > 29f) { tex.SetPixel(x, y, Color.clear); continue; }
                    Color col;
                    if (d > 24f) col = glowing ? new Color(badgeColor.r, badgeColor.g, badgeColor.b, 0.35f) : Color.clear;
                    else if (d > 21.5f) col = new Color(0.05f, 0.06f, 0.09f, 1f);
                    else if (d > 18.5f) col = Color.Lerp(badgeColor, Color.white, 0.35f);
                    else col = new Color(0.09f, 0.11f, 0.17f, 1f);
                    tex.SetPixel(x, y, col);
                }
            }

            // Draw crisp ! or ?
            if (isExclamation)
            {
                FillRect(tex, 29, 26, 6, 18, badgeColor);
                FillRect(tex, 29, 18, 6, 5, badgeColor);
            }
            else
            {
                FillRect(tex, 25, 39, 14, 5, badgeColor);
                FillRect(tex, 34, 31, 5, 9, badgeColor);
                FillRect(tex, 29, 27, 8, 5, badgeColor);
                FillRect(tex, 29, 18, 6, 5, badgeColor);
            }

            tex.Apply();
            return SaveAndImportSprite(name, tex, Vector4.zero);
        }

        private static Sprite CreateLockIconSprite(string name)
        {
            int s = 48;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            ClearTex(tex);
            Color fg = new Color(0.75f, 0.80f, 0.90f, 1f);
            Color rim = new Color(0.06f, 0.08f, 0.12f, 1f);
            // Shackle arch
            for (int y = 24; y < 39; y++)
            {
                for (int x = 14; x < 34; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(23.5f, 25f));
                    if (d <= 10.5f && d >= 6.5f && y >= 25) tex.SetPixel(x, y, fg);
                }
            }
            FillRect(tex, 12, 9, 24, 17, rim);
            FillRect(tex, 14, 11, 20, 13, fg);
            FillRect(tex, 22, 15, 4, 5, rim);
            tex.Apply();
            return SaveAndImportSprite(name, tex, Vector4.zero);
        }

        private static Sprite CreateCheckmarkIconSprite(string name, Color green)
        {
            int s = 48;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(23.5f, 23.5f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d > 21f) tex.SetPixel(x, y, Color.clear);
                    else if (d > 18.5f) tex.SetPixel(x, y, new Color(0.05f, 0.07f, 0.1f, 1f));
                    else tex.SetPixel(x, y, green);
                }
            }
            DrawLine(tex, 13, 23, 21, 15, 3, Color.white);
            DrawLine(tex, 21, 15, 34, 31, 3, Color.white);
            tex.Apply();
            return SaveAndImportSprite(name, tex, Vector4.zero);
        }

        private static Sprite CreateSparkleIconSprite(string name, Color gold)
        {
            int s = 48;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(23.5f, 23.5f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x - c.x);
                    float dy = Mathf.Abs(y - c.y);
                    float star = Mathf.Pow(dx / 19f, 0.45f) + Mathf.Pow(dy / 19f, 0.45f);
                    if (star < 1.0f)
                        tex.SetPixel(x, y, Color.Lerp(Color.white, gold, star * 0.85f));
                    else
                        tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return SaveAndImportSprite(name, tex, Vector4.zero);
        }

        private static Sprite CreateElementOrbSprite(string name, ElementType elem)
        {
            int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color baseCol = elem.GetElementColor();
            Color core = Color.Lerp(baseCol, Color.white, 0.65f);
            Vector2 c = new Vector2(31.5f, 31.5f);
            Vector2 hl = new Vector2(25f, 38f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d > 28f) { tex.SetPixel(x, y, Color.clear); continue; }
                    if (d > 25.5f) { tex.SetPixel(x, y, new Color(0.05f, 0.06f, 0.1f, 1f)); continue; }
                    float edge = Mathf.Clamp01(d / 25.5f);
                    float spec = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), hl) / 14f);
                    Color col = Color.Lerp(baseCol, baseCol * 0.48f, edge * edge);
                    col = Color.Lerp(col, core, spec * 0.7f);
                    col.a = 1f;
                    tex.SetPixel(x, y, col);
                }
            }
            // Inner minimal emblem per element
            DrawDiamond(tex, 32, 32, 7, core, new Color(0.08f, 0.10f, 0.15f, 0.7f));
            tex.Apply();
            return SaveAndImportSprite(name, tex, Vector4.zero);
        }

        private static void ClearTex(Texture2D tex)
        {
            for (int y = 0; y < tex.height; y++)
                for (int x = 0; x < tex.width; x++)
                    tex.SetPixel(x, y, Color.clear);
        }

        private static void FillRect(Texture2D tex, int x0, int y0, int w, int h, Color col)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(tex.height, y0 + h); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(tex.width, x0 + w); x++)
                    tex.SetPixel(x, y, col);
        }

        private static void DrawDiamond(Texture2D tex, int cx, int cy, int r, Color fill, Color rim)
        {
            for (int y = Mathf.Max(0, cy - r - 1); y <= Mathf.Min(tex.height - 1, cy + r + 1); y++)
            {
                for (int x = Mathf.Max(0, cx - r - 1); x <= Mathf.Min(tex.width - 1, cx + r + 1); x++)
                {
                    int man = Mathf.Abs(x - cx) + Mathf.Abs(y - cy);
                    if (man <= r - 1) tex.SetPixel(x, y, fill);
                    else if (man <= r + 1) tex.SetPixel(x, y, rim);
                }
            }
        }

        private static void DrawLine(Texture2D tex, int x0, int y0, int x1, int y1, int thickness, Color col)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / Mathf.Max(1, steps);
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                FillRect(tex, px - thickness / 2, py - thickness / 2, thickness, thickness, col);
            }
        }
    }
}
