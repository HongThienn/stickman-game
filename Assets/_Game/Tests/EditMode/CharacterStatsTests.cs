using NUnit.Framework;
using StickmanRPG.Core;

namespace StickmanRPG.Tests
{
    public class CharacterStatsTests
    {
        [Test]
        public void LevelUp_GrantsThreePointsPerLevel_AndRestoresResources()
        {
            var stats = new CharacterStats();
            stats.CurrentHp = 10;
            stats.CurrentMana = 5;

            bool leveled = stats.AddExperience(stats.XpToNextLevel);
            Assert.IsTrue(leveled);
            Assert.AreEqual(2, stats.Level);
            Assert.AreEqual(CharacterStats.PointsPerLevel, stats.UnspentStatPoints);
            Assert.AreEqual(stats.GetDerived().MaxHp, stats.CurrentHp);
            Assert.AreEqual(stats.GetDerived().MaxMana, stats.CurrentMana);
        }

        [Test]
        public void CommitAllocation_IsPermanentAndRejectsOverspend()
        {
            var stats = new CharacterStats();
            stats.AddExperience(stats.XpToNextLevel); // 3 points

            var invalidPreview = stats.PreviewAllocation(4, 0, 0, 0, 0);
            Assert.IsFalse(invalidPreview.IsValid);
            Assert.IsFalse(stats.CommitAllocation(4, 0, 0, 0, 0));

            var validPreview = stats.PreviewAllocation(2, 0, 0, 1, 0);
            Assert.IsTrue(validPreview.IsValid);
            Assert.Greater(validPreview.After.PhysicalAtk, validPreview.Before.PhysicalAtk);
            Assert.Greater(validPreview.After.MaxHp, validPreview.Before.MaxHp);

            Assert.IsTrue(stats.CommitAllocation(2, 0, 0, 1, 0));
            Assert.AreEqual(0, stats.UnspentStatPoints);
            Assert.AreEqual(7, stats.Strength);
            Assert.AreEqual(6, stats.Vitality);
            // Negative / undo must always fail
            Assert.IsFalse(stats.CommitAllocation(-1, 0, 0, 0, 0));
        }

        [Test]
        public void BaseDodgeAndCrit_RespectCaps()
        {
            var stats = new CharacterStats();
            for (int i = 0; i < 95; i++) stats.AddExperience(stats.XpToNextLevel);
            Assert.IsTrue(stats.CommitAllocation(0, 0, 150, 0, 135));

            var d = stats.GetDerived();
            Assert.LessOrEqual(d.DodgeChance, CharacterStats.BaseMaxDodgeChance + 0.0001f);
            Assert.LessOrEqual(d.CritChance, CharacterStats.BaseMaxCritChance + 0.0001f);
        }

        [Test]
        public void SuggestedRole_ReflectsStatDistribution()
        {
            var tank = new CharacterStats();
            for (int i = 0; i < 4; i++) tank.AddExperience(tank.XpToNextLevel);
            tank.CommitAllocation(0, 0, 0, 12, 0);
            Assert.AreEqual(SuggestedRole.Tanker, tank.GetSuggestedRole(WeaponArchetype.Sword));

            var melee = new CharacterStats();
            for (int i = 0; i < 4; i++) melee.AddExperience(melee.XpToNextLevel);
            melee.CommitAllocation(12, 0, 0, 0, 0);
            Assert.AreEqual(SuggestedRole.MeleeDPS, melee.GetSuggestedRole(WeaponArchetype.Sword));
        }
    }
}
