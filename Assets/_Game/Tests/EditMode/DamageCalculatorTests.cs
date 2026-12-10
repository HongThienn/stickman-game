using NUnit.Framework;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Tests
{
    public class DamageCalculatorTests
    {
        [Test]
        public void ElementalResonance_AddsBonusWhenWeaponAndSkillMatch()
        {
            int fireRes = DamageCalculator.CalculateResonanceBonus(10, ElementType.Hoa, ElementType.Hoa);
            int mismatchRes = DamageCalculator.CalculateResonanceBonus(10, ElementType.Thuy, ElementType.Hoa);
            int noneRes = DamageCalculator.CalculateResonanceBonus(10, ElementType.None, ElementType.None);

            Assert.GreaterOrEqual(fireRes, 2);
            Assert.AreEqual(0, mismatchRes);
            Assert.AreEqual(0, noneRes);
        }

        [Test]
        public void ElementCounter_AppliesAdvantageAndDisadvantage()
        {
            var matrix = ElementMatrixSO.CreateDefaultRuntimeInstance();
            var rng = new System.Random(42);

            var advInput = new DamageInput
            {
                SkillBaseDamage = 20,
                WeaponDamage = 10,
                AttackerStatPower = 10,
                WeaponElement = ElementType.Thuy,
                SkillElement = ElementType.Thuy,
                TargetElement = ElementType.Hoa, // Thuy counters Hoa
                TargetDefense = 0,
                CritChance = 0f,
                IsPhysical = false
            };
            var advResult = DamageCalculator.Calculate(advInput, matrix, rng);

            var disadvInput = advInput;
            disadvInput.WeaponElement = ElementType.Kim;
            disadvInput.SkillElement = ElementType.Kim; // Hoa counters Kim
            var disadvResult = DamageCalculator.Calculate(disadvInput, matrix, rng);

            Assert.AreEqual(ElementMatrixSO.AdvantageMultiplier, advResult.ElementMultiplier, 0.001f);
            Assert.AreEqual(ElementMatrixSO.DisadvantageMultiplier, disadvResult.ElementMultiplier, 0.001f);
            Assert.Greater(advResult.FinalDamage, disadvResult.FinalDamage);

            Object.DestroyImmediate(matrix);
        }

        [Test]
        public void DefenseFormula_DiminishesSmoothlyAndNeverZero()
        {
            var matrix = ElementMatrixSO.CreateDefaultRuntimeInstance();
            var rng = new System.Random(7);

            var input = new DamageInput
            {
                SkillBaseDamage = 10,
                WeaponDamage = 10,
                AttackerStatPower = 10,
                WeaponElement = ElementType.None,
                SkillElement = ElementType.None,
                TargetElement = ElementType.None,
                TargetDefense = 99999,
                CritChance = 0f
            };
            var res = DamageCalculator.Calculate(input, matrix, rng);
            Assert.GreaterOrEqual(res.FinalDamage, 1);

            input.TargetDefense = 100;
            var res100Def = DamageCalculator.Calculate(input, matrix, rng);
            Assert.AreEqual(0.5f, res100Def.DefenseMultiplier, 0.001f);

            Object.DestroyImmediate(matrix);
        }
    }
}
