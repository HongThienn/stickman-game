using UnityEngine;

namespace StickmanRPG.Core
{
    public enum SkillVisualStyle
    {
        SlashFlurry = 0,
        DashShockwave = 1,
        ElementalBeam = 2,
        LightCirclePillar = 3,
        GravityVortex = 4,
        WaterHealDome = 5
    }

    public enum SkillRoleTag
    {
        Offensive = 0,
        Mobility = 1,
        Support = 2
    }

    [CreateAssetMenu(menuName = "StickmanRPG/Skill Definition", fileName = "Skill_")]
    public class SkillDefinitionSO : ScriptableObject
    {
        public string SkillId;
        public string DisplayName;
        public Sprite Icon;
        [TextArea(2, 4)]
        public string Description;

        public ElementType Element = ElementType.None;
        public SkillVisualStyle VisualStyle = SkillVisualStyle.SlashFlurry;
        public SkillRoleTag RoleTag = SkillRoleTag.Offensive;
        public bool IsPhysical = true;

        public int BaseDamage = 15;
        public int DamagePerRank = 6;
        public int ManaCost = 10;
        public float Cooldown = 4.0f;
        public float Range = 5.0f;
        public float Radius = 2.5f;

        public StatusEffectType StatusEffect = StatusEffectType.None;
        public int HealAmount = 0;
        public int ShieldAmount = 0;

        [Header("Nâng cấp mỗi 10 cấp nhân vật")]
        public string UpgradeMaterialId = "mat_core_shard";
        public int UpgradeMaterialCostPerRank = 3;
        public string Rank2BonusNote = "Tăng sát thương & mở rộng vùng ảnh hưởng";

        public int GetDamageAtRank(int rank)
        {
            int r = Mathf.Max(1, rank);
            return BaseDamage + (r - 1) * DamagePerRank;
        }

        public int GetHealAtRank(int rank)
        {
            if (HealAmount <= 0) return 0;
            int r = Mathf.Max(1, rank);
            return HealAmount + (r - 1) * 12;
        }

        public int GetShieldAtRank(int rank)
        {
            if (ShieldAmount <= 0) return 0;
            int r = Mathf.Max(1, rank);
            return ShieldAmount + (r - 1) * 15;
        }

        public int GetRequiredPlayerLevelForNextRank(int currentRank)
        {
            // Lv 10 -> Rank 2, Lv 20 -> Rank 3, ...
            return Mathf.Max(1, currentRank) * 10;
        }

        public int GetUpgradeMaterialCost(int currentRank)
        {
            return Mathf.Max(1, currentRank) * Mathf.Max(1, UpgradeMaterialCostPerRank);
        }
    }
}
