using System;
using System.Collections.Generic;
using StickmanRPG.Core;

namespace StickmanRPG.Runtime
{
    [Serializable]
    public class SavedItemEntry
    {
        public string ItemId;
        public int Quantity;
        public int EnhanceLevel;
    }

    [Serializable]
    public class SavedEquippedEntry
    {
        public int SlotIndex;
        public string ItemId;
        public int EnhanceLevel;
    }

    [Serializable]
    public class SavedSkillEntry
    {
        public string SkillId;
        public int Rank;
    }

    [Serializable]
    public class SaveData
    {
        public int SaveVersion = 1;
        public string SavedAtUtc;

        // Identity
        public string PlayerName;
        public float[] BodyColorRgba = new float[4];
        public float[] AccentColorRgba = new float[4];
        public string StarterWeaponId;

        // World progress
        public string LastSceneName = "NewbieHub";
        public string LastSpawnTag = "Default";
        public float PlayTimeSeconds;
        public int BossDefeatedCount;
        public bool PrototypeCompleted;
        public List<string> OpenedChestIds = new List<string>();

        // Stats
        public int Level = 1;
        public int CurrentXp;
        public int UnspentStatPoints;
        public int Strength = 5;
        public int Intelligence = 5;
        public int Agility = 5;
        public int Vitality = 5;
        public int Luck = 5;
        public int CurrentHp = 160;
        public int CurrentMana = 85;

        // Inventory & Equipment
        public List<SavedItemEntry> BagItems = new List<SavedItemEntry>();
        public List<SavedEquippedEntry> EquippedItems = new List<SavedEquippedEntry>();

        // Skills
        public List<SavedSkillEntry> OwnedSkills = new List<SavedSkillEntry>();
        public string[] EquippedSkillSlots = new string[SkillLoadout.MaxEquippedSlots];

        // Quests
        public List<string> CompletedQuestIds = new List<string>();
        public string ActiveQuestId;
        public int ActiveQuestCount;

        // Life Skills
        public int SmithLv = 1;
        public int SmithXp;
        public int AlchLv = 1;
        public int AlchXp;
        public int ExpLv = 1;
        public int ExpXp;
    }

    public struct SaveSummary
    {
        public bool IsValid;
        public string PlayerName;
        public int Level;
        public string LastSceneName;
        public int BossDefeatedCount;
        public bool PrototypeCompleted;
        public string SavedAtUtc;
    }
}
