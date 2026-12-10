using System.Collections.Generic;
using System.IO;
using StickmanRPG.Core;
using StickmanRPG.Runtime;
using UnityEditor;
using UnityEngine;

namespace StickmanRPG.Editor
{
    /// <summary>
    /// Tạo bộ Icon Kỹ năng (TASK 3), Vũ khí & Trang bị (TASK 4), Nghề nghiệp & Bản đồ (TASK 2, 5)
    /// dưới dạng PNG nền trong suốt chuẩn sprite Unity và gán vào GameDatabaseSO / UIDesignThemeSO.
    /// </summary>
    public static class GameAssetIconGenerator
    {
        private const string SkillsDir = "Assets/_Game/Art/UI/Skills";
        private const string ItemsDir = "Assets/_Game/Art/UI/Items";
        private const string MapDir = "Assets/_Game/Art/UI/Map";

        public static void GenerateAll(GameDatabaseSO db)
        {
            if (db == null) return;
            EnsureDirs();

            var skillSprites = GenerateSkillIcons();
            var itemSprites = GenerateItemIcons();
            GenerateMapAndUiIcons(db.DesignTheme);

            foreach (var s in db.Skills)
            {
                if (s == null) continue;
                if (skillSprites.TryGetValue(s.SkillId, out var sp))
                {
                    s.Icon = sp;
                    EditorUtility.SetDirty(s);
                }
            }

            foreach (var item in db.Items)
            {
                if (item == null) continue;
                if (itemSprites.TryGetValue(item.ItemId, out var sp))
                {
                    item.Icon = sp;
                    EditorUtility.SetDirty(item);
                }
            }

            if (db.DesignTheme != null) EditorUtility.SetDirty(db.DesignTheme);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureDirs()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art")) AssetDatabase.CreateFolder("Assets/_Game", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art/UI")) AssetDatabase.CreateFolder("Assets/_Game/Art", "UI");
            if (!AssetDatabase.IsValidFolder(SkillsDir)) AssetDatabase.CreateFolder("Assets/_Game/Art/UI", "Skills");
            if (!AssetDatabase.IsValidFolder(ItemsDir)) AssetDatabase.CreateFolder("Assets/_Game/Art/UI", "Items");
            if (!AssetDatabase.IsValidFolder(MapDir)) AssetDatabase.CreateFolder("Assets/_Game/Art/UI", "Map");
        }

        private static Sprite SaveSprite(string dir, string name, Texture2D tex)
        {
            string path = $"{dir}/{name}.png";
            string fullPath = Path.GetFullPath(path);
            bool preservePaintedConcept = File.Exists(fullPath) &&
                (dir == SkillsDir || (dir == ItemsDir && (name.StartsWith("Icon_Wpn_") || name.StartsWith("Icon_Gear_"))));
            if (!preservePaintedConcept)
            {
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            }
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ==================== TASK 3: SKILL ICONS ====================

        private static Dictionary<string, Sprite> GenerateSkillIcons()
        {
            var dict = new Dictionary<string, Sprite>();
            dict["skill_dash_wind"] = MakeWindDashIcon();
            dict["skill_slash_flurry"] = MakeSlashFlurryIcon();
            dict["skill_fire_beam"] = MakeFireBeamIcon();
            dict["skill_light_pillar"] = MakeLightPillarIcon();
            dict["skill_void_vortex"] = MakeVoidVortexIcon();
            dict["skill_water_dome"] = MakeWaterDomeIcon();
            return dict;
        }

        private static Texture2D NewTex(int s)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var clear = new Color32[s * s];
            t.SetPixels32(clear);
            return t;
        }

        private static Sprite MakeWindDashIcon()
        {
            var t = NewTex(128);
            Color mint = ElementType.Phong.GetElementColor();
            Color core = new Color(0.72f, 1f, 0.94f, 1f);
            // Sweeping arrow ribbons
            DrawThickArc(t, 20, 48, 92, 64, 14f, 10, mint);
            DrawThickArc(t, 16, 78, 86, 72, -10f, 8, core);
            DrawThickArc(t, 26, 28, 84, 52, 16f, 7, mint * 0.9f);
            DrawTriangle(t, new Vector2(106, 64), new Vector2(76, 88), new Vector2(82, 64), core);
            DrawTriangle(t, new Vector2(106, 64), new Vector2(82, 64), new Vector2(76, 40), mint);
            t.Apply();
            return SaveSprite(SkillsDir, "Icon_Skill_DashWind", t);
        }

        private static Sprite MakeSlashFlurryIcon()
        {
            var t = NewTex(128);
            Color gold = ElementType.Kim.GetElementColor();
            Color edge = new Color(0.97f, 0.98f, 1f, 1f);
            DrawThickArc(t, 22, 92, 98, 72, 22f, 11, gold);
            DrawThickArc(t, 26, 94, 98, 75, 22f, 4, edge);
            DrawThickArc(t, 18, 66, 104, 48, 20f, 12, gold);
            DrawThickArc(t, 22, 68, 104, 51, 20f, 5, edge);
            DrawThickArc(t, 28, 38, 96, 22, 18f, 10, gold * 0.9f);
            t.Apply();
            return SaveSprite(SkillsDir, "Icon_Skill_SlashFlurry", t);
        }

        private static Sprite MakeFireBeamIcon()
        {
            var t = NewTex(128);
            Color fire = ElementType.Hoa.GetElementColor();
            Color core = new Color(1f, 0.88f, 0.40f, 1f);
            DrawDisc(t, 88, 64, 24, fire);
            DrawThickLine(t, 16, 64, 88, 64, 22, fire);
            DrawThickLine(t, 16, 64, 94, 64, 11, core);
            DrawThickLine(t, 30, 86, 78, 74, 6, fire);
            DrawThickLine(t, 30, 42, 78, 54, 6, fire);
            DrawDisc(t, 92, 64, 13, Color.white);
            t.Apply();
            return SaveSprite(SkillsDir, "Icon_Skill_FireBeam", t);
        }

        private static Sprite MakeLightPillarIcon()
        {
            var t = NewTex(128);
            Color gold = ElementType.Quang.GetElementColor();
            Color beam = new Color(1f, 0.99f, 0.94f, 1f);
            // Ground magic ellipse ring
            DrawEllipseRing(t, 64, 28, 46, 14, 4, gold);
            DrawEllipseRing(t, 64, 28, 30, 9, 3, beam);
            // Vertical beam
            FillRect(t, 42, 28, 44, 92, new Color(gold.r, gold.g, gold.b, 0.82f));
            FillRect(t, 52, 28, 24, 92, beam);
            t.Apply();
            return SaveSprite(SkillsDir, "Icon_Skill_LightPillar", t);
        }

        private static Sprite MakeVoidVortexIcon()
        {
            var t = NewTex(128);
            Color purple = ElementType.Am.GetElementColor();
            Color dark = new Color(0.10f, 0.04f, 0.17f, 1f);
            DrawDisc(t, 64, 64, 44, new Color(purple.r, purple.g, purple.b, 0.55f));
            DrawDisc(t, 64, 64, 32, purple);
            DrawThickArc(t, 26, 88, 96, 88, 16f, 6, new Color(0.86f, 0.65f, 1f, 1f));
            DrawThickArc(t, 30, 40, 100, 40, -16f, 6, new Color(0.86f, 0.65f, 1f, 1f));
            DrawDisc(t, 64, 64, 17, dark);
            t.Apply();
            return SaveSprite(SkillsDir, "Icon_Skill_VoidVortex", t);
        }

        private static Sprite MakeWaterDomeIcon()
        {
            var t = NewTex(128);
            Color water = ElementType.Thuy.GetElementColor();
            Color foam = new Color(0.78f, 0.95f, 1f, 1f);
            DrawDisc(t, 64, 54, 42, new Color(water.r, water.g, water.b, 0.55f));
            DrawCircleOutline(t, 64, 54, 42, 5, foam);
            DrawEllipseRing(t, 64, 26, 46, 12, 5, foam);
            // Center droplet
            DrawDisc(t, 64, 60, 12, foam);
            DrawTriangle(t, new Vector2(64, 86), new Vector2(53, 62), new Vector2(75, 62), foam);
            t.Apply();
            return SaveSprite(SkillsDir, "Icon_Skill_WaterDome", t);
        }

        // ==================== TASK 4: WEAPON & ITEM ICONS ====================

        private static Dictionary<string, Sprite> GenerateItemIcons()
        {
            var dict = new Dictionary<string, Sprite>();

            // 7 Representative Weapons
            dict["wpn_starter_sword"] = MakeSwordIcon("Icon_Wpn_StarterSword", new Color(0.84f, 0.88f, 0.94f), new Color(0.36f, 0.42f, 0.52f), false);
            dict["wpn_fire_sword"] = MakeSwordIcon("Icon_Wpn_FireSword", ElementType.Hoa.GetElementColor(), new Color(1f, 0.86f, 0.28f), true);
            dict["wpn_starter_spear"] = MakeSpearIcon("Icon_Wpn_StarterSpear");
            dict["wpn_starter_staff"] = MakeStaffIcon("Icon_Wpn_StarterStaff", new Color(0.45f, 0.30f, 0.18f), new Color(0.45f, 0.78f, 0.98f), false);
            dict["wpn_light_staff"] = MakeStaffIcon("Icon_Wpn_LightStaff", new Color(0.92f, 0.78f, 0.35f), ElementType.Quang.GetElementColor(), true);
            dict["wpn_starter_hammer"] = MakeHammerIcon("Icon_Wpn_StarterHammer", new Color(0.62f, 0.68f, 0.76f), new Color(0.45f, 0.30f, 0.18f), false);
            dict["wpn_boss_hammer"] = MakeHammerIcon("Icon_Wpn_BossHammer", new Color(0.24f, 0.20f, 0.28f), new Color(1f, 0.55f, 0.14f), true);

            // Gear & Loot
            dict["eq_helm_apprentice"] = MakeGearIcon("Icon_Gear_Helmet", new Color(0.70f, 0.76f, 0.86f), 0);
            dict["eq_armor_apprentice"] = MakeGearIcon("Icon_Gear_Armor", new Color(0.35f, 0.78f, 0.52f), 1);
            dict["eq_gloves_apprentice"] = MakeGearIcon("Icon_Gear_Gloves", new Color(0.95f, 0.48f, 0.28f), 2);
            dict["eq_boots_swift"] = MakeGearIcon("Icon_Gear_Boots", new Color(0.35f, 0.88f, 0.76f), 3);
            dict["acc_pendant_epic"] = MakeAccessoryIcon("Icon_Gear_Necklace", new Color(0.75f, 0.42f, 1f), 0);
            dict["acc_lucky_ring"] = MakeAccessoryIcon("Icon_Gear_Ring", new Color(0.38f, 0.88f, 0.52f), 1);
            dict["acc_charm_vital"] = MakeAccessoryIcon("Icon_Gear_Charm", new Color(0.32f, 0.68f, 1f), 2);

            // Materials & Consumables
            dict["mat_core_shard"] = MakeCrystalIcon("Icon_Mat_Core", new Color(0.75f, 0.82f, 0.94f));
            dict["mat_guardian_core"] = MakeCrystalIcon("Icon_Mat_GuardianCore", new Color(0.82f, 0.38f, 1f));
            dict["mat_raw_ore"] = MakeCrystalIcon("Icon_Mat_RawOre", new Color(0.42f, 0.78f, 0.95f));
            dict["mat_green_ore"] = MakeCrystalIcon("Icon_Mat_GreenOre", new Color(0.28f, 0.88f, 0.52f));
            dict["mat_herb_leaf"] = MakeLeafIcon("Icon_Mat_Herb", new Color(0.26f, 0.88f, 0.45f));
            dict["con_hp_small"] = MakePotionIcon("Icon_Con_HpSmall", new Color(0.92f, 0.26f, 0.30f));
            dict["con_hp_alchemy"] = MakePotionIcon("Icon_Con_HpAlchemy", new Color(0.24f, 0.86f, 0.48f));

            return dict;
        }

        private static Sprite MakeSwordIcon(string name, Color bladeCol, Color guardCol, bool emberGlow)
        {
            var t = NewTex(128);
            if (emberGlow) DrawThickLine(t, 44, 44, 104, 104, 24, new Color(bladeCol.r, bladeCol.g, bladeCol.b, 0.35f));
            DrawThickLine(t, 22, 22, 44, 44, 7, new Color(0.25f, 0.20f, 0.18f, 1f));
            DrawThickLine(t, 32, 56, 56, 32, 9, guardCol);
            DrawThickLine(t, 42, 42, 102, 102, 13, bladeCol);
            DrawThickLine(t, 46, 46, 104, 104, 4, Color.white);
            t.Apply();
            return SaveSprite(ItemsDir, name, t);
        }

        private static Sprite MakeSpearIcon(string name)
        {
            var t = NewTex(128);
            DrawThickLine(t, 18, 18, 86, 86, 7, new Color(0.55f, 0.36f, 0.20f, 1f));
            DrawTriangle(t, new Vector2(108, 108), new Vector2(78, 92), new Vector2(92, 78), new Color(0.86f, 0.90f, 0.96f, 1f));
            t.Apply();
            return SaveSprite(ItemsDir, name, t);
        }

        private static Sprite MakeStaffIcon(string name, Color shaftCol, Color orbCol, bool halo)
        {
            var t = NewTex(128);
            DrawThickLine(t, 20, 20, 86, 86, 8, shaftCol);
            if (halo) DrawCircleOutline(t, 92, 92, 22, 4, new Color(orbCol.r, orbCol.g, orbCol.b, 0.7f));
            DrawDisc(t, 92, 92, 15, orbCol);
            DrawDisc(t, 95, 95, 6, Color.white);
            t.Apply();
            return SaveSprite(ItemsDir, name, t);
        }

        private static Sprite MakeHammerIcon(string name, Color headCol, Color trimCol, bool cracked)
        {
            var t = NewTex(128);
            DrawThickLine(t, 22, 22, 78, 78, 8, new Color(0.42f, 0.28f, 0.18f, 1f));
            DrawThickLine(t, 64, 98, 98, 64, 28, headCol);
            if (cracked)
            {
                DrawThickLine(t, 68, 92, 92, 68, 5, trimCol);
                DrawThickLine(t, 76, 76, 94, 88, 4, trimCol);
            }
            else
            {
                DrawThickLine(t, 64, 98, 98, 64, 6, Color.Lerp(headCol, Color.white, 0.3f));
            }
            t.Apply();
            return SaveSprite(ItemsDir, name, t);
        }

        private static Sprite MakeGearIcon(string name, Color col, int kind)
        {
            var t = NewTex(128);
            if (kind == 0) // Helmet
            {
                DrawDisc(t, 64, 66, 34, col);
                FillRect(t, 44, 38, 40, 22, new Color(0.10f, 0.12f, 0.18f, 1f));
            }
            else if (kind == 1) // Armor
            {
                FillRect(t, 36, 28, 56, 68, col);
                FillRect(t, 22, 68, 84, 24, Color.Lerp(col, Color.white, 0.2f));
                FillRect(t, 52, 78, 24, 18, Color.clear);
            }
            else if (kind == 2) // Gloves
            {
                FillRect(t, 38, 28, 44, 52, col);
                FillRect(t, 36, 76, 12, 24, col);
                FillRect(t, 52, 78, 12, 26, col);
                FillRect(t, 68, 76, 12, 24, col);
            }
            else // Boots
            {
                FillRect(t, 42, 30, 28, 66, col);
                FillRect(t, 42, 28, 54, 24, col);
            }
            t.Apply();
            return SaveSprite(ItemsDir, name, t);
        }

        private static Sprite MakeAccessoryIcon(string name, Color col, int kind)
        {
            var t = NewTex(128);
            if (kind == 0) // Necklace
            {
                DrawCircleOutline(t, 64, 72, 32, 4, new Color(0.85f, 0.88f, 0.94f, 1f));
                DrawDiamondTex(t, 64, 34, 16, col);
            }
            else if (kind == 1) // Ring
            {
                DrawCircleOutline(t, 64, 58, 28, 9, new Color(0.88f, 0.84f, 0.62f, 1f));
                DrawDiamondTex(t, 64, 88, 12, col);
            }
            else // Charm
            {
                DrawDiamondTex(t, 64, 60, 28, col);
                DrawCircleOutline(t, 64, 60, 14, 3, Color.white);
            }
            t.Apply();
            return SaveSprite(ItemsDir, name, t);
        }

        private static Sprite MakeCrystalIcon(string name, Color col)
        {
            var t = NewTex(128);
            DrawDiamondTex(t, 64, 64, 36, col);
            DrawDiamondTex(t, 42, 52, 20, Color.Lerp(col, Color.white, 0.35f));
            DrawDiamondTex(t, 86, 56, 18, Color.Lerp(col, Color.white, 0.25f));
            t.Apply();
            return SaveSprite(ItemsDir, name, t);
        }

        private static Sprite MakeLeafIcon(string name, Color col)
        {
            var t = NewTex(128);
            DrawThickArc(t, 30, 32, 98, 96, 22f, 24, col);
            DrawThickLine(t, 28, 30, 92, 92, 4, new Color(0.80f, 1f, 0.85f, 1f));
            t.Apply();
            return SaveSprite(ItemsDir, name, t);
        }

        private static Sprite MakePotionIcon(string name, Color liquidCol)
        {
            var t = NewTex(128);
            FillRect(t, 54, 84, 20, 20, new Color(0.75f, 0.82f, 0.90f, 1f));
            FillRect(t, 56, 102, 16, 10, new Color(0.60f, 0.40f, 0.22f, 1f));
            DrawDisc(t, 64, 52, 32, new Color(0.82f, 0.90f, 0.98f, 0.9f));
            DrawDisc(t, 64, 48, 25, liquidCol);
            t.Apply();
            return SaveSprite(ItemsDir, name, t);
        }

        // ==================== TASK 2, 4, 5: PROFESSION & MAP ICONS ====================

        private static void GenerateMapAndUiIcons(UIDesignThemeSO theme)
        {
            if (theme == null) return;

            theme.IconAnvil = MakeAnvilIcon();
            theme.IconAlchemy = MakePotionIconSmall();
            theme.IconDummy = MakeDummyTargetIcon();
            theme.IconArrowUp = MakeArrowIcon("UI_Icon_ArrowUp", true, theme.CombatSafeHeal);
            theme.IconArrowDown = MakeArrowIcon("UI_Icon_ArrowDown", false, theme.ResourceHp);

            theme.MapPlayerArrow = MakePlayerArrowIcon();
            theme.MapPortal = MakePortalIcon();
            theme.MapEnemyNormal = MakeNormalEnemyMapIcon(theme.ResourceHp);
            theme.MapEnemyElite = MakeEliteEnemyMapIcon(); // Locked #FF7A2E horned diamond (TASK 5 & 6)
            theme.MapEnemyBoss = MakeBossMapIcon(theme.CombatDanger);
            theme.MapOre = MakeSmallCrystalMapIcon(theme.ActionInteract);
            theme.MapHerb = MakeSmallLeafMapIcon(theme.CombatSafeHeal);
            theme.MapChest = MakeChestMapIcon(theme.ActionSelected);
            theme.MapNpcDot = MakeNpcMapDot(theme.ActionSelected);
        }

        private static Sprite MakeAnvilIcon()
        {
            var t = NewTex(64);
            Color orange = new Color(1f, 0.48f, 0.18f, 1f);
            FillRect(t, 10, 34, 44, 14, orange);
            FillRect(t, 20, 18, 24, 18, orange);
            FillRect(t, 12, 10, 40, 10, orange);
            t.Apply();
            return SaveSprite(MapDir, "UI_Icon_Anvil", t);
        }

        private static Sprite MakePotionIconSmall()
        {
            var t = NewTex(64);
            Color green = new Color(0.22f, 0.85f, 0.46f, 1f);
            FillRect(t, 26, 40, 12, 12, Color.white);
            DrawDisc(t, 32, 24, 16, green);
            t.Apply();
            return SaveSprite(MapDir, "UI_Icon_Alchemy", t);
        }

        private static Sprite MakeDummyTargetIcon()
        {
            var t = NewTex(64);
            DrawDisc(t, 32, 32, 24, new Color(0.90f, 0.25f, 0.25f, 1f));
            DrawDisc(t, 32, 32, 16, Color.white);
            DrawDisc(t, 32, 32, 8, new Color(0.90f, 0.25f, 0.25f, 1f));
            t.Apply();
            return SaveSprite(MapDir, "UI_Icon_Dummy", t);
        }

        private static Sprite MakeArrowIcon(string name, bool up, Color col)
        {
            var t = NewTex(48);
            if (up) DrawTriangle(t, new Vector2(24, 40), new Vector2(8, 12), new Vector2(40, 12), col);
            else DrawTriangle(t, new Vector2(24, 8), new Vector2(8, 36), new Vector2(40, 36), col);
            t.Apply();
            return SaveSprite(MapDir, name, t);
        }

        private static Sprite MakePlayerArrowIcon()
        {
            var t = NewTex(64);
            Color cyan = new Color(0.21f, 0.82f, 0.86f, 1f);
            Color rim = new Color(0.05f, 0.07f, 0.11f, 1f);
            DrawTriangle(t, new Vector2(32, 58), new Vector2(10, 8), new Vector2(54, 8), rim);
            DrawTriangle(t, new Vector2(32, 52), new Vector2(16, 14), new Vector2(48, 14), cyan);
            DrawTriangle(t, new Vector2(32, 22), new Vector2(16, 14), new Vector2(48, 14), Color.white);
            t.Apply();
            return SaveSprite(MapDir, "Map_PlayerArrow", t);
        }

        private static Sprite MakePortalIcon()
        {
            var t = NewTex(64);
            Color cyan = new Color(0.21f, 0.82f, 0.86f, 1f);
            DrawCircleOutline(t, 32, 32, 22, 6, cyan);
            DrawCircleOutline(t, 32, 32, 13, 4, Color.white);
            DrawDisc(t, 32, 32, 6, cyan);
            t.Apply();
            return SaveSprite(MapDir, "Map_Portal", t);
        }

        private static Sprite MakeNormalEnemyMapIcon(Color red)
        {
            var t = NewTex(64);
            DrawDisc(t, 32, 32, 20, new Color(0.05f, 0.06f, 0.09f, 1f));
            DrawDisc(t, 32, 32, 16, red);
            DrawDisc(t, 32, 32, 6, new Color(0.15f, 0.04f, 0.06f, 1f));
            t.Apply();
            return SaveSprite(MapDir, "Map_EnemyNormal", t);
        }

        private static Sprite MakeEliteEnemyMapIcon()
        {
            var t = NewTex(64);
            Color eliteOrange = new Color(1f, 0.48f, 0.18f, 1f);
            DrawDiamondTex(t, 32, 32, 24, new Color(0.05f, 0.06f, 0.09f, 1f));
            DrawDiamondTex(t, 32, 32, 20, eliteOrange);
            // Horned spikes on corners
            DrawTriangle(t, new Vector2(10, 54), new Vector2(20, 44), new Vector2(24, 38), eliteOrange);
            DrawTriangle(t, new Vector2(54, 54), new Vector2(44, 44), new Vector2(40, 38), eliteOrange);
            DrawDiamondTex(t, 32, 32, 8, Color.white);
            t.Apply();
            return SaveSprite(MapDir, "Map_EnemyElite", t);
        }

        private static Sprite MakeBossMapIcon(Color crimson)
        {
            var t = NewTex(64);
            DrawDisc(t, 32, 26, 20, crimson);
            // Crown spikes at top
            DrawTriangle(t, new Vector2(16, 56), new Vector2(14, 38), new Vector2(26, 38), Color.yellow);
            DrawTriangle(t, new Vector2(32, 60), new Vector2(24, 38), new Vector2(40, 38), Color.yellow);
            DrawTriangle(t, new Vector2(48, 56), new Vector2(38, 38), new Vector2(50, 38), Color.yellow);
            // Eyes
            DrawDisc(t, 24, 28, 4, Color.black);
            DrawDisc(t, 40, 28, 4, Color.black);
            FillRect(t, 24, 12, 16, 6, Color.black);
            t.Apply();
            return SaveSprite(MapDir, "Map_EnemyBoss", t);
        }

        private static Sprite MakeSmallCrystalMapIcon(Color cyan)
        {
            var t = NewTex(64);
            DrawDiamondTex(t, 32, 32, 20, cyan);
            DrawDiamondTex(t, 32, 34, 9, Color.white);
            t.Apply();
            return SaveSprite(MapDir, "Map_Ore", t);
        }

        private static Sprite MakeSmallLeafMapIcon(Color green)
        {
            var t = NewTex(64);
            DrawThickArc(t, 14, 14, 50, 50, 12f, 14, green);
            DrawThickLine(t, 14, 14, 46, 46, 3, Color.white);
            t.Apply();
            return SaveSprite(MapDir, "Map_Herb", t);
        }

        private static Sprite MakeChestMapIcon(Color gold)
        {
            var t = NewTex(64);
            FillRect(t, 12, 14, 40, 32, new Color(0.45f, 0.26f, 0.10f, 1f));
            FillRect(t, 12, 32, 40, 6, gold);
            FillRect(t, 28, 26, 8, 10, gold);
            t.Apply();
            return SaveSprite(MapDir, "Map_Chest", t);
        }

        private static Sprite MakeNpcMapDot(Color gold)
        {
            var t = NewTex(64);
            DrawDisc(t, 32, 32, 18, new Color(0.05f, 0.06f, 0.09f, 1f));
            DrawDisc(t, 32, 32, 14, gold);
            t.Apply();
            return SaveSprite(MapDir, "Map_NpcDot", t);
        }

        // ==================== PRIMITIVE RASTER HELPERS ====================

        private static void FillRect(Texture2D t, int x0, int y0, int w, int h, Color c)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(t.height, y0 + h); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(t.width, x0 + w); x++)
                    BlendPixel(t, x, y, c);
        }

        private static void DrawDisc(Texture2D t, int cx, int cy, float r, Color c)
        {
            int ir = Mathf.CeilToInt(r + 1);
            for (int y = Mathf.Max(0, cy - ir); y <= Mathf.Min(t.height - 1, cy + ir); y++)
            {
                for (int x = Mathf.Max(0, cx - ir); x <= Mathf.Min(t.width - 1, cx + ir); x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (d <= r) BlendPixel(t, x, y, c);
                }
            }
        }

        private static void DrawCircleOutline(Texture2D t, int cx, int cy, float r, float thick, Color c)
        {
            int ir = Mathf.CeilToInt(r + thick + 1);
            for (int y = Mathf.Max(0, cy - ir); y <= Mathf.Min(t.height - 1, cy + ir); y++)
            {
                for (int x = Mathf.Max(0, cx - ir); x <= Mathf.Min(t.width - 1, cx + ir); x++)
                {
                    float d = Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) - r);
                    if (d <= thick * 0.5f) BlendPixel(t, x, y, c);
                }
            }
        }

        private static void DrawEllipseRing(Texture2D t, int cx, int cy, float rx, float ry, float thick, Color c)
        {
            int mx = Mathf.CeilToInt(rx + thick + 2);
            int my = Mathf.CeilToInt(ry + thick + 2);
            for (int y = Mathf.Max(0, cy - my); y <= Mathf.Min(t.height - 1, cy + my); y++)
            {
                for (int x = Mathf.Max(0, cx - mx); x <= Mathf.Min(t.width - 1, cx + mx); x++)
                {
                    float nx = (x - cx) / rx;
                    float ny = (y - cy) / ry;
                    float val = Mathf.Sqrt(nx * nx + ny * ny);
                    if (Mathf.Abs(val - 1f) * Mathf.Min(rx, ry) <= thick * 0.5f)
                        BlendPixel(t, x, y, c);
                }
            }
        }

        private static void DrawDiamondTex(Texture2D t, int cx, int cy, int r, Color c)
        {
            for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(t.height - 1, cy + r); y++)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(t.width - 1, cx + r); x++)
                    if (Mathf.Abs(x - cx) + Mathf.Abs(y - cy) <= r)
                        BlendPixel(t, x, y, c);
        }

        private static void DrawThickLine(Texture2D t, int x0, int y0, int x1, int y1, int thick, Color c)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2;
            float r = thick * 0.5f;
            for (int i = 0; i <= steps; i++)
            {
                float u = (float)i / Mathf.Max(1, steps);
                DrawDisc(t, Mathf.RoundToInt(Mathf.Lerp(x0, x1, u)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, u)), r, c);
            }
        }

        private static void DrawThickArc(Texture2D t, int x0, int y0, int x1, int y1, float bend, int thick, Color c)
        {
            Vector2 p0 = new Vector2(x0, y0);
            Vector2 p2 = new Vector2(x1, y1);
            Vector2 mid = (p0 + p2) * 0.5f;
            Vector2 perp = Vector2.Perpendicular((p2 - p0).normalized);
            Vector2 p1 = mid + perp * bend;
            float r = thick * 0.5f;
            int steps = 64;
            for (int i = 0; i <= steps; i++)
            {
                float u = (float)i / steps;
                Vector2 pt = (1 - u) * (1 - u) * p0 + 2 * (1 - u) * u * p1 + u * u * p2;
                DrawDisc(t, Mathf.RoundToInt(pt.x), Mathf.RoundToInt(pt.y), r, c);
            }
        }

        private static void DrawTriangle(Texture2D t, Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int maxX = Mathf.Min(t.width - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int maxY = Mathf.Min(t.height - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (PointInTri(new Vector2(x, y), a, b, c))
                        BlendPixel(t, x, y, col);
                }
            }
        }

        private static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b), d2 = Sign(p, b, c), d3 = Sign(p, c, a);
            bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
            bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);
            return !(hasNeg && hasPos);
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3) =>
            (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);

        private static void BlendPixel(Texture2D t, int x, int y, Color src)
        {
            if (src.a >= 0.99f) { t.SetPixel(x, y, src); return; }
            Color dst = t.GetPixel(x, y);
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return;
            Color res = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
            res.a = outA;
            t.SetPixel(x, y, res);
        }
    }
}
