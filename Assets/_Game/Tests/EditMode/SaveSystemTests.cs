using System.IO;
using NUnit.Framework;
using StickmanRPG.Core;
using StickmanRPG.Runtime;
using UnityEditor;
using UnityEngine;

namespace StickmanRPG.Tests
{
    public class SaveSystemTests
    {
        private string _tempDir;
        private GameObject _sessionGo;
        private GameObject _restoredGo;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "StickmanRPG_SaveTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (_sessionGo != null) Object.DestroyImmediate(_sessionGo);
            if (_restoredGo != null) Object.DestroyImmediate(_restoredGo);
            if (GameAudioManager.Instance != null) Object.DestroyImmediate(GameAudioManager.Instance.gameObject);
            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, true);
            }
        }

        private GameSession CreateTestSession(out GameDatabaseSO db)
        {
            db = AssetDatabase.LoadAssetAtPath<GameDatabaseSO>("Assets/_Game/Resources/GameDatabase.asset");
            Assert.IsNotNull(db, "GameDatabase.asset is required.");

            var go = new GameObject("TestSession");
            var s = go.AddComponent<GameSession>();
            s.Database = db;
            s.InitializeNewCharacter("Anh Hùng Thử Nghiệm", new Color(0.2f, 0.3f, 0.5f, 1f), new Color(1f, 0.4f, 0.1f, 1f), "wpn_starter_spear");
            return s;
        }

        [Test]
        public void SaveAndRestore_RoundTripsFullRuntimeState()
        {
            var src = CreateTestSession(out var db);
            _sessionGo = src.gameObject;

            // Progress stats, inventory, enhancement, skills, quests, life skills, chest, boss kills
            src.Stats.AddExperience(300);
            Assert.Greater(src.Stats.Level, 1);
            int pointsBefore = src.Stats.UnspentStatPoints;
            Assert.IsTrue(src.Stats.CommitAllocation(2, 1, 0, 0, 0));

            var fireSwordDef = db.GetItem("wpn_fire_sword");
            var fireSwordInst = src.Inventory.AddItem(fireSwordDef, 1);
            var shardDef = db.GetItem("mat_core_shard");
            src.Inventory.AddItem(shardDef, 4);
            Assert.IsTrue(src.Inventory.TryEnhance(fireSwordInst, out _));
            Assert.IsTrue(src.Inventory.Equip(fireSwordInst));

            src.Skills.UnlockSkill("skill_void_vortex", false);
            src.Skills.EquipSkill(2, "skill_void_vortex");

            src.Quests.ReportProgress(QuestObjectiveType.VisitHubPoints, "hub_mentor", 1, src.Stats, src.Inventory, src.Skills);
            src.LifeSkills.AddLifeSkillXp(LifeSkillType.Alchemy, 45);
            src.MarkChestOpened("field01_hidden_chest_1");
            src.RecordBossDefeated();

            string path = Path.Combine(_tempDir, "save_roundtrip.json");
            Assert.IsTrue(SaveSystem.SaveToPath(src, path, out string saveErr), saveErr);
            Assert.IsTrue(SaveSystem.TryLoadFromPath(path, out var loaded, out string loadErr), loadErr);

            // Destroy source session and apply into a fresh session instance
            int expectedLv = src.Stats.Level;
            int expectedStr = src.Stats.Strength;
            int expectedInt = src.Stats.Intelligence;
            int expectedUnspent = src.Stats.UnspentStatPoints;
            int expectedShards = src.Inventory.GetItemCount("mat_core_shard");
            int expectedAlchLv = src.LifeSkills.GetSkillLevel(LifeSkillType.Alchemy);
            string expectedActiveQuest = src.Quests.CurrentQuest.Definition.QuestId;

            Object.DestroyImmediate(_sessionGo);
            _sessionGo = null;

            _restoredGo = new GameObject("RestoredSession");
            var dst = _restoredGo.AddComponent<GameSession>();
            dst.Database = db;
            Assert.IsTrue(dst.ApplySaveData(loaded));

            Assert.AreEqual("Anh Hùng Thử Nghiệm", dst.PlayerName);
            Assert.AreEqual(expectedLv, dst.Stats.Level);
            Assert.AreEqual(expectedStr, dst.Stats.Strength);
            Assert.AreEqual(expectedInt, dst.Stats.Intelligence);
            Assert.AreEqual(expectedUnspent, dst.Stats.UnspentStatPoints);
            Assert.AreEqual(pointsBefore - 3, expectedUnspent);

            var eqWpn = dst.Inventory.GetEquipped(EquipmentSlotType.Weapon);
            Assert.IsNotNull(eqWpn);
            Assert.AreEqual("wpn_fire_sword", eqWpn.Definition.ItemId);
            Assert.AreEqual(1, eqWpn.EnhanceLevel);
            Assert.AreEqual(expectedShards, dst.Inventory.GetItemCount("mat_core_shard"));

            Assert.IsTrue(dst.Skills.OwnsSkill("skill_void_vortex"));
            Assert.AreEqual("skill_void_vortex", dst.Skills.GetEquippedSkillId(2));

            Assert.IsTrue(dst.Quests.IsQuestCompleted("quest_01_hub"));
            Assert.AreEqual(expectedActiveQuest, dst.Quests.CurrentQuest.Definition.QuestId);
            Assert.AreEqual(expectedAlchLv, dst.LifeSkills.GetSkillLevel(LifeSkillType.Alchemy));
            Assert.IsTrue(dst.IsChestOpened("field01_hidden_chest_1"));
            Assert.AreEqual(1, dst.BossDefeatedCount);
        }

        [Test]
        public void CorruptPrimarySave_FallsBackToBackupCleanly()
        {
            var src = CreateTestSession(out _);
            _sessionGo = src.gameObject;

            string path = Path.Combine(_tempDir, "save_backup_test.json");
            Assert.IsTrue(SaveSystem.SaveToPath(src, path, out _));
            src.Stats.AddExperience(150);
            Assert.IsTrue(SaveSystem.SaveToPath(src, path, out _)); // Creates .bak from first save

            // Corrupt main JSON
            File.WriteAllText(path, "{ broken json !!! ###");

            Assert.IsTrue(SaveSystem.TryLoadFromPath(path, out var recovered, out string err), err);
            Assert.IsNotNull(recovered);
            Assert.AreEqual("Anh Hùng Thử Nghiệm", recovered.PlayerName);
        }

        [Test]
        public void MissingOrInvalidVersionSave_FailsGracefullyWithoutThrowing()
        {
            string missingPath = Path.Combine(_tempDir, "does_not_exist.json");
            Assert.IsFalse(SaveSystem.TryLoadFromPath(missingPath, out _, out string missErr));
            Assert.IsFalse(string.IsNullOrEmpty(missErr));

            string futureVerPath = Path.Combine(_tempDir, "future_ver.json");
            File.WriteAllText(futureVerPath, "{\"SaveVersion\":999,\"Level\":5}");
            Assert.IsFalse(SaveSystem.TryLoadFromPath(futureVerPath, out _, out string verErr));
            Assert.IsFalse(string.IsNullOrEmpty(verErr));
        }
    }
}
