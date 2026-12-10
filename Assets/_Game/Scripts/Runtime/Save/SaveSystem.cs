using System;
using System.IO;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Lưu và khôi phục tiến trình người chơi ra JSON an toàn (atomic write + backup .bak + kiểm tra version/dữ liệu hỏng).
    /// Chỉ lưu ID ổn định và giá trị nguyên thủy, không lưu tham chiếu Unity runtime.
    /// </summary>
    public static class SaveSystem
    {
        public const int CurrentSaveVersion = 1;

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, "stickman_save_v1.json");

        public static bool HasSave() => HasSaveAtPath(SaveFilePath);

        public static bool HasSaveAtPath(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return false;
            return File.Exists(filePath) || File.Exists(filePath + ".bak");
        }

        public static bool Save(GameSession session, out string errorMessage)
            => SaveToPath(session, SaveFilePath, out errorMessage);

        public static bool SaveToPath(GameSession session, string filePath, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (string.IsNullOrEmpty(filePath))
            {
                errorMessage = "Đường dẫn lưu không hợp lệ.";
                return false;
            }
            if (session == null || !session.IsCharacterInitialized || session.Stats == null)
            {
                errorMessage = "Chưa có nhân vật để lưu.";
                return false;
            }

            try
            {
                var data = BuildSnapshot(session);
                string json = JsonUtility.ToJson(data, true);
                if (string.IsNullOrEmpty(json))
                {
                    errorMessage = "Không thể chuyển dữ liệu sang JSON.";
                    return false;
                }

                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string tmpPath = filePath + ".tmp";
                string bakPath = filePath + ".bak";
                File.WriteAllText(tmpPath, json);
                if (File.Exists(filePath))
                {
                    File.Copy(filePath, bakPath, true);
                    File.Delete(filePath);
                }
                File.Move(tmpPath, filePath);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = $"Lỗi ghi file lưu: {ex.Message}";
                Debug.LogWarning($"[SaveSystem] {errorMessage}");
                return false;
            }
        }

        public static bool TryLoad(out SaveData data, out string errorMessage)
            => TryLoadFromPath(SaveFilePath, out data, out errorMessage);

        public static bool TryLoadFromPath(string filePath, out SaveData data, out string errorMessage)
        {
            data = null;
            errorMessage = string.Empty;

            if (!HasSaveAtPath(filePath))
            {
                errorMessage = "Chưa có file lưu.";
                return false;
            }

            if (TryReadFile(filePath, out data, out string primaryErr))
            {
                MigrateAndNormalize(data);
                return true;
            }

            if (TryReadFile(filePath + ".bak", out data, out string backupErr))
            {
                MigrateAndNormalize(data);
                Debug.LogWarning($"[SaveSystem] File chính lỗi ({primaryErr}), đã khôi phục từ bản sao lưu.");
                return true;
            }

            errorMessage = $"File lưu bị hỏng hoặc không tương thích ({primaryErr ?? backupErr}).";
            return false;
        }

        public static SaveSummary TryReadSummary(out string errorMessage)
        {
            if (TryLoad(out var data, out errorMessage))
            {
                return new SaveSummary
                {
                    IsValid = true,
                    PlayerName = string.IsNullOrEmpty(data.PlayerName) ? "Võ Sĩ Tân Thủ" : data.PlayerName,
                    Level = Mathf.Max(1, data.Level),
                    LastSceneName = NormalizeGameplayScene(data.LastSceneName),
                    BossDefeatedCount = Mathf.Max(0, data.BossDefeatedCount),
                    PrototypeCompleted = data.PrototypeCompleted,
                    SavedAtUtc = data.SavedAtUtc
                };
            }
            return new SaveSummary { IsValid = false };
        }

        public static void DeleteSave()
        {
            try
            {
                if (File.Exists(SaveFilePath)) File.Delete(SaveFilePath);
                if (File.Exists(SaveFilePath + ".bak")) File.Delete(SaveFilePath + ".bak");
                if (File.Exists(SaveFilePath + ".tmp")) File.Delete(SaveFilePath + ".tmp");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Không thể xóa file lưu: {ex.Message}");
            }
        }

        private static void MigrateAndNormalize(SaveData data)
        {
            if (data == null) return;
            data.BagItems ??= new System.Collections.Generic.List<SavedItemEntry>();
            data.EquippedItems ??= new System.Collections.Generic.List<SavedEquippedEntry>();
            data.OwnedSkills ??= new System.Collections.Generic.List<SavedSkillEntry>();
            data.CompletedQuestIds ??= new System.Collections.Generic.List<string>();
            data.OpenedChestIds ??= new System.Collections.Generic.List<string>();
            if (data.EquippedSkillSlots == null || data.EquippedSkillSlots.Length != SkillLoadout.MaxEquippedSlots)
            {
                var fixedSlots = new string[SkillLoadout.MaxEquippedSlots];
                if (data.EquippedSkillSlots != null)
                {
                    Array.Copy(data.EquippedSkillSlots, fixedSlots, Mathf.Min(data.EquippedSkillSlots.Length, SkillLoadout.MaxEquippedSlots));
                }
                data.EquippedSkillSlots = fixedSlots;
            }
            data.LastSceneName = NormalizeGameplayScene(data.LastSceneName);
            data.SaveVersion = CurrentSaveVersion;
        }

        public static string NormalizeGameplayScene(string sceneName)
        {
            if (sceneName == "NewbieHub" || sceneName == "Field_01") return sceneName;
            return "NewbieHub";
        }

        private static bool TryReadFile(string path, out SaveData data, out string err)
        {
            data = null;
            err = null;
            if (!File.Exists(path))
            {
                err = "Không tồn tại";
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    err = "File rỗng";
                    return false;
                }

                data = JsonUtility.FromJson<SaveData>(json);
                if (data == null || data.SaveVersion <= 0 || data.SaveVersion > CurrentSaveVersion)
                {
                    err = $"Sai phiên bản ({data?.SaveVersion ?? -1})";
                    data = null;
                    return false;
                }
                if (data.Level < 1 || data.BodyColorRgba == null || data.BodyColorRgba.Length < 4 || data.AccentColorRgba == null || data.AccentColorRgba.Length < 4)
                {
                    err = "Thiếu cấu trúc dữ liệu nhân vật";
                    data = null;
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                err = ex.Message;
                data = null;
                return false;
            }
        }

        private static SaveData BuildSnapshot(GameSession session)
        {
            var s = session.Stats;
            var d = new SaveData
            {
                SaveVersion = CurrentSaveVersion,
                SavedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm"),
                PlayerName = session.PlayerName,
                BodyColorRgba = new[] { session.BodyColor.r, session.BodyColor.g, session.BodyColor.b, session.BodyColor.a },
                AccentColorRgba = new[] { session.AccentColor.r, session.AccentColor.g, session.AccentColor.b, session.AccentColor.a },
                StarterWeaponId = session.StarterWeaponId,

                LastSceneName = NormalizeGameplayScene(session.LastGameplayScene),
                LastSpawnTag = string.IsNullOrEmpty(session.PendingSpawnTag) ? "Default" : session.PendingSpawnTag,
                PlayTimeSeconds = session.PlayTimeSeconds,
                BossDefeatedCount = session.BossDefeatedCount,
                PrototypeCompleted = session.PrototypeCompleted,

                Level = s.Level,
                CurrentXp = s.CurrentXp,
                UnspentStatPoints = s.UnspentStatPoints,
                Strength = s.Strength,
                Intelligence = s.Intelligence,
                Agility = s.Agility,
                Vitality = s.Vitality,
                Luck = s.Luck,
                CurrentHp = s.CurrentHp,
                CurrentMana = s.CurrentMana,

                SmithLv = session.LifeSkills.GetSkillLevel(LifeSkillType.SmithingMining),
                SmithXp = session.LifeSkills.GetSkillXp(LifeSkillType.SmithingMining),
                AlchLv = session.LifeSkills.GetSkillLevel(LifeSkillType.Alchemy),
                AlchXp = session.LifeSkills.GetSkillXp(LifeSkillType.Alchemy),
                ExpLv = session.LifeSkills.GetSkillLevel(LifeSkillType.Exploration),
                ExpXp = session.LifeSkills.GetSkillXp(LifeSkillType.Exploration)
            };

            foreach (var chestId in session.OpenedChestIds)
            {
                d.OpenedChestIds.Add(chestId);
            }

            if (session.Inventory != null)
            {
                foreach (var item in session.Inventory.Items)
                {
                    if (item?.Definition == null) continue;
                    d.BagItems.Add(new SavedItemEntry
                    {
                        ItemId = item.Definition.ItemId,
                        Quantity = item.Quantity,
                        EnhanceLevel = item.EnhanceLevel
                    });
                }

                foreach (var kv in session.Inventory.Equipped)
                {
                    if (kv.Value?.Definition == null) continue;
                    d.EquippedItems.Add(new SavedEquippedEntry
                    {
                        SlotIndex = (int)kv.Key,
                        ItemId = kv.Value.Definition.ItemId,
                        EnhanceLevel = kv.Value.EnhanceLevel
                    });
                }
            }

            if (session.Skills != null)
            {
                foreach (var skillId in session.Skills.OwnedSkillIds)
                {
                    d.OwnedSkills.Add(new SavedSkillEntry
                    {
                        SkillId = skillId,
                        Rank = session.Skills.GetSkillRank(skillId)
                    });
                }

                for (int i = 0; i < SkillLoadout.MaxEquippedSlots; i++)
                {
                    d.EquippedSkillSlots[i] = session.Skills.GetEquippedSkillId(i);
                }
            }

            if (session.Quests != null)
            {
                foreach (var qid in session.Quests.CompletedQuestIds)
                {
                    d.CompletedQuestIds.Add(qid);
                }
                if (session.Quests.CurrentQuest?.Definition != null)
                {
                    d.ActiveQuestId = session.Quests.CurrentQuest.Definition.QuestId;
                    d.ActiveQuestCount = session.Quests.CurrentQuest.CurrentCount;
                }
            }

            return d;
        }
    }
}
