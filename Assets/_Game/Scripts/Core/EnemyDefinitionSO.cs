using UnityEngine;

namespace StickmanRPG.Core
{
    public enum EnemyTier
    {
        Dummy = 0,
        Normal = 1,
        Elite = 2,
        Boss = 3
    }

    [CreateAssetMenu(menuName = "StickmanRPG/Enemy Definition", fileName = "Enemy_")]
    public class EnemyDefinitionSO : ScriptableObject
    {
        public string EnemyId;
        public string DisplayName;
        public EnemyTier Tier = EnemyTier.Normal;
        public ElementType Element = ElementType.None;
        public int Level = 1;

        [Header("Chỉ số chiến đấu")]
        public int MaxHp = 80;
        public int AttackPower = 10;
        public int Defense = 4;
        public float MoveSpeed = 3.2f;
        public float AggroRange = 10f;
        public float AttackRange = 2.0f;
        public float AttackCooldown = 2.2f;

        [Header("Phần thưởng")]
        public int XpReward = 25;
        public LootTableSO LootTable;
        public Color PrimaryColor = Color.gray;
        public float VisualScale = 1.0f;
    }
}
