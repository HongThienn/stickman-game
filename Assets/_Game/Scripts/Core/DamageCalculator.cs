using System;
using UnityEngine;

namespace StickmanRPG.Core
{
    public struct DamageInput
    {
        public int SkillBaseDamage;
        public int WeaponDamage;
        public int AttackerStatPower;
        public ElementType WeaponElement;
        public ElementType SkillElement;
        public ElementType TargetElement;
        public int TargetDefense;
        public float CritChance;
        public float CritMultiplier;
        public bool IsCounterAttack;
        public bool IsPhysical;
    }

    public struct DamageBreakdown
    {
        public int SkillContribution;
        public int WeaponContribution;
        public int StatContribution;
        public int ResonanceBonus;
        public float ElementMultiplier;
        public float DefenseMultiplier;
        public bool IsCrit;
        public bool IsCounterAttack;
        public int FinalDamage;

        public string FormatTooltip()
        {
            string res = ResonanceBonus > 0 ? $" + Cộng hưởng {ResonanceBonus}" : "";
            string elem = Mathf.Abs(ElementMultiplier - 1f) > 0.01f
                ? $" × Hệ {ElementMultiplier:0.00}"
                : "";
            string crit = IsCrit ? " [BẠO KÍCH]" : "";
            string parry = IsCounterAttack ? " [PHẢN ĐÒN]" : "";
            return $"Kỹ năng {SkillContribution} + Vũ khí {WeaponContribution} + Chỉ số {StatContribution}{res}{elem} → {FinalDamage}{crit}{parry}";
        }
    }

    /// <summary>
    /// Tính sát thương minh bạch:
    /// Raw = Skill + Weapon + Stat + Cộng hưởng nguyên tố -> Khắc chế / Phản công / Chí mạng -> Giảm dần theo Phòng thủ.
    /// </summary>
    public static class DamageCalculator
    {
        public static int CalculateResonanceBonus(int weaponDamage, ElementType weaponElement, ElementType skillElement)
        {
            if (weaponDamage <= 0) return 0;
            if (!ElementMatrixSO.HasResonance(weaponElement, skillElement)) return 0;

            // Ví dụ: Kiếm Hỏa 10 dmg + kỹ năng Hỏa -> +3 (hoặc tối thiểu +2)
            return Mathf.Max(2, Mathf.RoundToInt(weaponDamage * 0.20f));
        }

        public static DamageBreakdown Calculate(DamageInput input, ElementMatrixSO matrix, System.Random rng = null)
        {
            int resonance = CalculateResonanceBonus(input.WeaponDamage, input.WeaponElement, input.SkillElement);
            int raw = Mathf.Max(0, input.SkillBaseDamage)
                    + Mathf.Max(0, input.WeaponDamage)
                    + Mathf.Max(0, input.AttackerStatPower)
                    + resonance;

            ElementType effectiveAttackElem = input.SkillElement != ElementType.None
                ? input.SkillElement
                : input.WeaponElement;

            float elemMult = matrix != null
                ? matrix.GetElementMultiplier(effectiveAttackElem, input.TargetElement)
                : 1.0f;

            float roll = rng != null ? (float)rng.NextDouble() : UnityEngine.Random.value;
            bool isCrit = roll < Mathf.Clamp01(input.CritChance);
            float critMult = isCrit ? Mathf.Max(1.25f, input.CritMultiplier <= 0f ? 1.5f : input.CritMultiplier) : 1.0f;
            float counterMult = input.IsCounterAttack ? 1.5f : 1.0f;

            float postMultipliers = raw * elemMult * critMult * counterMult;
            float defMult = 100f / (100f + Mathf.Max(0f, input.TargetDefense));
            int finalDamage = Mathf.Max(1, Mathf.RoundToInt(postMultipliers * defMult));

            return new DamageBreakdown
            {
                SkillContribution = input.SkillBaseDamage,
                WeaponContribution = input.WeaponDamage,
                StatContribution = input.AttackerStatPower,
                ResonanceBonus = resonance,
                ElementMultiplier = elemMult,
                DefenseMultiplier = defMult,
                IsCrit = isCrit,
                IsCounterAttack = input.IsCounterAttack,
                FinalDamage = finalDamage
            };
        }
    }
}
