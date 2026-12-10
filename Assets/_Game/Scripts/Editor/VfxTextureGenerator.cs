using System;
using System.IO;
using StickmanRPG.Runtime;
using UnityEditor;
using UnityEngine;

namespace StickmanRPG.Editor
{
    /// <summary>
    /// Sinh bộ texture VFX 512x512 RGBA (Slash Arc, Rune Circle, Void Vortex, Wind Ribbon,
    /// Impact Crack, Water Caustic) và tile nền chiến đấu phong cách stylized grid (TASK 3 & 6).
    /// </summary>
    public static class VfxTextureGenerator
    {
        private const string VfxDir = "Assets/_Game/Art/VFX";
        private const string MaterialsDir = "Assets/_Game/Art/Materials";

        public static void GenerateAll(GameDatabaseSO db)
        {
            if (db == null) return;
            EnsureFolders();

            db.VfxSlashArcTex = WriteTexture($"{VfxDir}/vfx_slash_arc.png", 512, TextureWrapMode.Clamp, PaintSlashArc);
            db.VfxRuneCircleTex = WriteTexture($"{VfxDir}/vfx_rune_circle.png", 512, TextureWrapMode.Clamp, PaintRuneCircle);
            db.VfxVortexSpiralTex = WriteTexture($"{VfxDir}/vfx_vortex_spiral.png", 512, TextureWrapMode.Clamp, PaintVortexSpiral);
            db.VfxWindRibbonTex = WriteTexture($"{VfxDir}/vfx_wind_ribbon.png", 512, TextureWrapMode.Repeat, PaintWindRibbon);
            db.VfxImpactCrackTex = WriteTexture($"{VfxDir}/vfx_impact_crack.png", 512, TextureWrapMode.Clamp, PaintImpactCrack);
            db.VfxWaterCausticTex = WriteTexture($"{VfxDir}/vfx_water_caustic.png", 512, TextureWrapMode.Repeat, PaintWaterCaustic);

            WriteTexture($"{MaterialsDir}/floor_stylized_grid.png", 512, TextureWrapMode.Repeat, PaintFloorGridTile);

            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art")) AssetDatabase.CreateFolder("Assets/_Game", "Art");
            if (!AssetDatabase.IsValidFolder(VfxDir)) AssetDatabase.CreateFolder("Assets/_Game/Art", "VFX");
            if (!AssetDatabase.IsValidFolder(MaterialsDir)) AssetDatabase.CreateFolder("Assets/_Game/Art", "Materials");
        }

        private static Texture2D WriteTexture(string assetPath, int size, TextureWrapMode wrapMode, Action<Color[], int> painter)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            painter(pixels, size);
            tex.SetPixels(pixels);
            tex.Apply();

            string fullPath = Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.wrapMode = wrapMode;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = wrapMode == TextureWrapMode.Repeat;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static void PaintSlashArc(Color[] px, int n)
        {
            // UV space for CrescentArcMesh: u = along sweep [0..1], v = radial cross-section [0..1]
            // Bright razor core around v = 0.72, trailing streaks down to v = 0.10
            for (int y = 0; y < n; y++)
            {
                float v = (float)y / (n - 1);
                for (int x = 0; x < n; x++)
                {
                    float u = (float)x / (n - 1);
                    float endTaper = Mathf.Sin(u * Mathf.PI);
                    endTaper = Mathf.Pow(Mathf.Clamp01(endTaper), 0.45f);

                    float coreDist = Mathf.Abs(v - (0.74f - (1f - endTaper) * 0.14f));
                    float core = Mathf.Exp(-(coreDist * coreDist) / 0.0045f);

                    float trail = v < 0.78f ? Mathf.Pow(Mathf.Clamp01(v / 0.78f), 2.1f) : Mathf.Exp(-((v - 0.78f) * (v - 0.78f)) / 0.006f);
                    float ripple = 0.75f + 0.25f * Mathf.Sin(u * 26f + v * 14f);
                    float streakMask = 0.70f + 0.30f * Mathf.Sin(v * 38f + Mathf.Sin(u * 12f) * 2.5f);

                    float alpha = Mathf.Clamp01((core * 1.15f + trail * 0.65f * streakMask) * endTaper * ripple);
                    float bright = Mathf.Clamp01(0.65f + core * 0.55f);
                    px[y * n + x] = new Color(bright, bright, 1f, alpha);
                }
            }
        }

        private static void PaintRuneCircle(Color[] px, int n)
        {
            float half = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.0f) { px[y * n + x] = Color.clear; continue; }

                    float ang = Mathf.Atan2(ny, nx);
                    float alpha = 0f;

                    // Outer & inner concentric crisp rings
                    alpha = Mathf.Max(alpha, Ring(r, 0.90f, 0.016f) * 1.0f);
                    alpha = Mathf.Max(alpha, Ring(r, 0.80f, 0.010f) * 0.85f);
                    alpha = Mathf.Max(alpha, Ring(r, 0.54f, 0.014f) * 0.9f);
                    alpha = Mathf.Max(alpha, Ring(r, 0.24f, 0.012f) * 0.8f);

                    // 8-point double square star
                    for (int k = 0; k < 2; k++)
                    {
                        float rot = k * Mathf.PI * 0.25f;
                        float cx = nx * Mathf.Cos(rot) - ny * Mathf.Sin(rot);
                        float cy = nx * Mathf.Sin(rot) + ny * Mathf.Cos(rot);
                        float sqDist = Mathf.Abs(Mathf.Max(Mathf.Abs(cx), Mathf.Abs(cy)) - 0.56f);
                        alpha = Mathf.Max(alpha, Mathf.Exp(-(sqDist * sqDist) / 0.00025f) * 0.85f);
                    }

                    // Radial ticks + 8 outer glyph nodes
                    float tick = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 12f)), 18f);
                    if (r > 0.80f && r < 0.90f) alpha = Mathf.Max(alpha, tick * 0.9f);

                    for (int i = 0; i < 8; i++)
                    {
                        float ga = i * Mathf.PI * 0.25f;
                        float gx = Mathf.Cos(ga) * 0.72f;
                        float gy = Mathf.Sin(ga) * 0.72f;
                        float d = Vector2.Distance(new Vector2(nx, ny), new Vector2(gx, gy));
                        alpha = Mathf.Max(alpha, Ring(d, 0.06f, 0.012f));
                        if (d < 0.03f) alpha = Mathf.Max(alpha, 0.95f);
                    }

                    // Soft radial floor aura inside ring
                    float floorGlow = Mathf.SmoothStep(0.92f, 0.1f, r) * 0.16f;
                    alpha = Mathf.Clamp01(alpha + floorGlow);
                    px[y * n + x] = new Color(1f, 0.97f, 0.88f, alpha);
                }
            }
        }

        private static void PaintVortexSpiral(Color[] px, int n)
        {
            float half = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.0f) { px[y * n + x] = Color.clear; continue; }

                    float ang = Mathf.Atan2(ny, nx);
                    float spiral = Mathf.Sin(ang * 4f - Mathf.Log(Mathf.Max(r, 0.04f)) * 7.5f + r * 4f);
                    float tendrils = Mathf.Pow(Mathf.Clamp01(spiral * 0.5f + 0.5f), 2.2f);
                    float innerCut = Mathf.SmoothStep(0.14f, 0.34f, r);
                    float outerFade = Mathf.SmoothStep(1.0f, 0.35f, r);
                    float rimHighlight = Ring(r, 0.25f, 0.06f) * 0.9f;

                    float alpha = Mathf.Clamp01((tendrils * 0.92f + rimHighlight) * innerCut * outerFade);
                    float coreBright = Mathf.Clamp01(0.45f + tendrils * 0.55f + rimHighlight * 0.4f);
                    px[y * n + x] = new Color(coreBright, coreBright * 0.85f, 1f, alpha);
                }
            }
        }

        private static void PaintWindRibbon(Color[] px, int n)
        {
            // Horizontal tileable (u repeats cleanly via 2*PI*k), soft vertical fade (v=0..1)
            for (int y = 0; y < n; y++)
            {
                float v = (float)y / (n - 1);
                float edgeY = Mathf.Sin(v * Mathf.PI);
                for (int x = 0; x < n; x++)
                {
                    float u = (float)x / (n - 1);
                    float wave1 = Mathf.Sin(u * Mathf.PI * 4f + v * 6f);
                    float wave2 = Mathf.Sin(u * Mathf.PI * 8f - v * 9f);
                    float strand = Mathf.Pow(Mathf.Clamp01(0.5f + 0.32f * wave1 + 0.18f * wave2), 1.6f);
                    float coreBand = Mathf.Exp(-((v - 0.5f) * (v - 0.5f)) / 0.065f);
                    float alpha = Mathf.Clamp01((strand * 0.72f + coreBand * 0.55f) * Mathf.Pow(edgeY, 0.7f));
                    px[y * n + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
        }

        private static void PaintImpactCrack(Color[] px, int n)
        {
            float half = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.0f) { px[y * n + x] = Color.clear; continue; }

                    float ang = Mathf.Atan2(ny, nx);
                    float jag = Mathf.Abs(Mathf.Sin(ang * 7f + Mathf.Sin(r * 16f) * 0.9f)) * 0.55f
                              + Mathf.Abs(Mathf.Sin(ang * 13f - r * 8f)) * 0.45f;
                    float rayMask = Mathf.Pow(Mathf.Clamp01(1f - jag * 1.15f), 2.4f);
                    float shockRing = Ring(r, 0.78f + 0.04f * Mathf.Sin(ang * 10f), 0.055f);
                    float centerBurst = Mathf.SmoothStep(0.52f, 0.0f, r) * 0.75f;
                    float outerFade = Mathf.SmoothStep(1.0f, 0.72f, r);

                    float alpha = Mathf.Clamp01((shockRing * 0.95f + rayMask * Mathf.SmoothStep(0.95f, 0.18f, r) + centerBurst) * outerFade);
                    px[y * n + x] = new Color(1f, 0.95f, 0.85f, alpha);
                }
            }
        }

        private static void PaintWaterCaustic(Color[] px, int n)
        {
            // Seamless multi-wave caustic lattice using 2*PI*k periodic waves
            for (int y = 0; y < n; y++)
            {
                float v = (float)y / (n - 1);
                for (int x = 0; x < n; x++)
                {
                    float u = (float)x / (n - 1);
                    float a = Mathf.Sin(u * Mathf.PI * 6f + Mathf.Cos(v * Mathf.PI * 4f) * 1.3f);
                    float b = Mathf.Sin(v * Mathf.PI * 6f + Mathf.Sin(u * Mathf.PI * 4f) * 1.3f);
                    float c = Mathf.Cos((u + v) * Mathf.PI * 4f);
                    float net = Mathf.Abs(a + b * 0.85f + c * 0.45f);
                    float ridge = Mathf.Exp(-(net * net) / 0.14f);
                    float foam = Mathf.Pow(ridge, 1.3f);
                    px[y * n + x] = new Color(foam, foam, foam, foam);
                }
            }
        }

        private static void PaintFloorGridTile(Color[] px, int n)
        {
            // Stylized dark slate tactical tile inspired by TASK 3 VFX grid & fantasy stone courtyard
            Color baseDark = new Color(0.165f, 0.195f, 0.245f, 1f);
            Color baseTile = new Color(0.205f, 0.242f, 0.302f, 1f);
            Color groutLine = new Color(0.115f, 0.138f, 0.180f, 1f);
            Color bevelHighlight = new Color(0.275f, 0.325f, 0.405f, 1f);

            int subCells = 2; // 2x2 tiles per texture repeat
            int cellSize = n / subCells;

            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    int cx = x % cellSize;
                    int cy = y % cellSize;
                    int tileId = ((x / cellSize) + (y / cellSize)) & 1;

                    float grain = 0.96f + 0.04f * Mathf.Sin(x * 0.14f + Mathf.Cos(y * 0.11f) * 2.0f);
                    Color col = Color.Lerp(baseDark, baseTile, tileId == 0 ? 0.72f : 0.48f) * grain;
                    col.a = 1f;

                    bool isGrout = cx < 3 || cy < 3 || cx >= cellSize - 2 || cy >= cellSize - 2;
                    bool isInnerHighlight = !isGrout && (cx < 6 || cy >= cellSize - 5);

                    if (isGrout) col = groutLine;
                    else if (isInnerHighlight) col = Color.Lerp(col, bevelHighlight, 0.45f);

                    px[y * n + x] = col;
                }
            }
        }

        private static float Ring(float val, float radius, float thickness)
        {
            float d = Mathf.Abs(val - radius);
            return Mathf.Exp(-(d * d) / Mathf.Max(0.00001f, thickness * thickness));
        }
    }
}
