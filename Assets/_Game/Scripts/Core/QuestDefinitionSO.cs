using UnityEngine;

namespace StickmanRPG.Core
{
    public enum QuestObjectiveType
    {
        VisitHubPoints = 0,
        HitDummyCombo = 1,
        PerformDefenseMoves = 2,
        KillEnemyType = 3,
        AllocateStatPoints = 4,
        EquipAndUpgrade = 5,
        KillElite = 6,
        KillBoss = 7,
        LifeSkillAction = 8
    }

    [CreateAssetMenu(menuName = "StickmanRPG/Quest Definition", fileName = "Quest_")]
    public class QuestDefinitionSO : ScriptableObject
    {
        public string QuestId;
        public string Title;
        [TextArea(2, 4)]
        public string Description;
        public QuestObjectiveType ObjectiveType;
        public string TargetId;
        public int RequiredCount = 1;

        [Header("Phần thưởng")]
        public int RewardXp = 50;
        public ItemDefinitionSO RewardItem;
        public int RewardItemQuantity = 1;
        public string RewardUnlockSkillId;
        public string NextQuestId;
        public bool IsRepeatable = false;
    }
}
