using NUnit.Framework;
using StickmanRPG.Core;
using StickmanRPG.Runtime;
using UnityEditor;
using UnityEngine;

namespace StickmanRPG.Tests
{
    public class DesignPackIntegrationTests
    {
        private static GameDatabaseSO LoadDatabase()
        {
            return AssetDatabase.LoadAssetAtPath<GameDatabaseSO>("Assets/_Game/Resources/GameDatabase.asset");
        }

        [Test]
        public void Database_ContainsThemeAndAllDesignPackSprites()
        {
            var db = LoadDatabase();
            Assert.IsNotNull(db, "GameDatabase.asset must exist after BuildAll.");
            Assert.IsNotNull(db.DesignTheme, "DesignTheme must be linked on GameDatabase.");

            var t = db.DesignTheme;
            // TASK 0 core sprites
            Assert.IsNotNull(t.PanelChamfer, "PanelChamfer missing");
            Assert.IsNotNull(t.ButtonChamfer, "ButtonChamfer missing");
            Assert.IsNotNull(t.BarFrame, "BarFrame missing");
            Assert.IsNotNull(t.BarFill, "BarFill missing");
            Assert.IsNotNull(t.SkillSlotFrame, "SkillSlotFrame missing");
            Assert.IsNotNull(t.CooldownRadialMask, "CooldownRadialMask missing");
            Assert.IsNotNull(t.QuestAvailableBadge, "QuestAvailableBadge missing");
            Assert.IsNotNull(t.QuestActiveBadge, "QuestActiveBadge missing");
            Assert.IsNotNull(t.QuestCompleteBadge, "QuestCompleteBadge missing");
            Assert.IsNotNull(t.LockIcon, "LockIcon missing");
            Assert.IsNotNull(t.CheckmarkIcon, "CheckmarkIcon missing");
            Assert.IsNotNull(t.NewSparkleIcon, "NewSparkleIcon missing");

            // TASK 2 & 4 & 5 sprites
            Assert.IsNotNull(t.IconAnvil, "IconAnvil missing");
            Assert.IsNotNull(t.IconAlchemy, "IconAlchemy missing");
            Assert.IsNotNull(t.IconDummy, "IconDummy missing");
            Assert.IsNotNull(t.IconArrowUp, "IconArrowUp missing");
            Assert.IsNotNull(t.IconArrowDown, "IconArrowDown missing");
            Assert.IsNotNull(t.MapPlayerArrow, "MapPlayerArrow missing");
            Assert.IsNotNull(t.MapPortal, "MapPortal missing");
            Assert.IsNotNull(t.MapEnemyNormal, "MapEnemyNormal missing");
            Assert.IsNotNull(t.MapEnemyElite, "MapEnemyElite missing");
            Assert.IsNotNull(t.MapEnemyBoss, "MapEnemyBoss missing");
            Assert.IsNotNull(t.MapOre, "MapOre missing");
            Assert.IsNotNull(t.MapHerb, "MapHerb missing");
            Assert.IsNotNull(t.MapChest, "MapChest missing");
            Assert.IsNotNull(t.MapNpcDot, "MapNpcDot missing");
        }

        [Test]
        public void AllSixSkills_HaveAssignedIcons()
        {
            var db = LoadDatabase();
            Assert.IsNotNull(db);
            Assert.AreEqual(6, db.Skills.Count, "Expected 6 core skills.");
            foreach (var sk in db.Skills)
            {
                Assert.IsNotNull(sk.Icon, $"Skill {sk.SkillId} ({sk.DisplayName}) has null Icon.");
            }
        }

        [Test]
        public void AllTwentyOneItems_HaveAssignedIconsAndValidLevels()
        {
            var db = LoadDatabase();
            Assert.IsNotNull(db);
            Assert.AreEqual(21, db.Items.Count, "Expected 21 items in database.");
            foreach (var item in db.Items)
            {
                Assert.IsNotNull(item.Icon, $"Item {item.ItemId} ({item.DisplayName}) has null Icon.");
                Assert.GreaterOrEqual(item.RequiredLevel, 1, $"Item {item.ItemId} RequiredLevel invalid.");
            }
        }

        [Test]
        public void CustomShadersAndVfxTextures_AreAssignedOnDatabase()
        {
            var db = LoadDatabase();
            Assert.IsNotNull(db);
            Assert.IsNotNull(db.TemplateToonOutline, "TemplateToonOutline missing");
            Assert.IsNotNull(db.TemplateVfxAdditive, "TemplateVfxAdditive missing");
            Assert.IsNotNull(db.TemplateWaterDome, "TemplateWaterDome missing");
            Assert.AreEqual("Custom/StickmanToonOutline", db.TemplateToonOutline.shader.name);
            Assert.AreEqual("Custom/StickmanVfxAdditive", db.TemplateVfxAdditive.shader.name);
            Assert.AreEqual("Custom/StickmanWaterDome", db.TemplateWaterDome.shader.name);

            Assert.IsNotNull(db.VfxSlashArcTex, "VfxSlashArcTex missing");
            Assert.IsNotNull(db.VfxRuneCircleTex, "VfxRuneCircleTex missing");
            Assert.IsNotNull(db.VfxVortexSpiralTex, "VfxVortexSpiralTex missing");
            Assert.IsNotNull(db.VfxWindRibbonTex, "VfxWindRibbonTex missing");
            Assert.IsNotNull(db.VfxImpactCrackTex, "VfxImpactCrackTex missing");
            Assert.IsNotNull(db.VfxWaterCausticTex, "VfxWaterCausticTex missing");
        }
    }
}
