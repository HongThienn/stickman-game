using System;
using System.Collections.Generic;
using UnityEngine;

namespace StickmanRPG.Core
{
    [Serializable]
    public struct ElementRelation
    {
        public ElementType Attacker;
        public ElementType CounteredTarget;
    }

    /// <summary>
    /// Ma trận tương khắc 10 nguyên tố và hiệu ứng phụ mặc định.
    /// </summary>
    [CreateAssetMenu(menuName = "StickmanRPG/Element Matrix", fileName = "ElementMatrix")]
    public class ElementMatrixSO : ScriptableObject
    {
        public const float AdvantageMultiplier = 1.15f;
        public const float DisadvantageMultiplier = 0.90f;

        [SerializeField]
        private List<ElementRelation> relations = new List<ElementRelation>
        {
            new ElementRelation { Attacker = ElementType.Kim, CounteredTarget = ElementType.Moc },
            new ElementRelation { Attacker = ElementType.Moc, CounteredTarget = ElementType.Tho },
            new ElementRelation { Attacker = ElementType.Tho, CounteredTarget = ElementType.Thuy },
            new ElementRelation { Attacker = ElementType.Thuy, CounteredTarget = ElementType.Hoa },
            new ElementRelation { Attacker = ElementType.Hoa, CounteredTarget = ElementType.Kim },
            new ElementRelation { Attacker = ElementType.Phong, CounteredTarget = ElementType.Doc },
            new ElementRelation { Attacker = ElementType.Doc, CounteredTarget = ElementType.Moc },
            new ElementRelation { Attacker = ElementType.Bang, CounteredTarget = ElementType.Phong },
            new ElementRelation { Attacker = ElementType.Quang, CounteredTarget = ElementType.Am },
            new ElementRelation { Attacker = ElementType.Am, CounteredTarget = ElementType.Quang },
        };

        public static ElementMatrixSO CreateDefaultRuntimeInstance()
        {
            var matrix = CreateInstance<ElementMatrixSO>();
            return matrix;
        }

        public bool Counters(ElementType attacker, ElementType defender)
        {
            if (attacker == ElementType.None || defender == ElementType.None) return false;
            for (int i = 0; i < relations.Count; i++)
            {
                if (relations[i].Attacker == attacker && relations[i].CounteredTarget == defender)
                {
                    return true;
                }
            }
            return false;
        }

        public float GetElementMultiplier(ElementType attackElement, ElementType defenderElement)
        {
            if (attackElement == ElementType.None || defenderElement == ElementType.None)
                return 1.0f;

            bool attackHasAdvantage = Counters(attackElement, defenderElement);
            bool defenderCountersAttack = Counters(defenderElement, attackElement);

            // Quang <-> Am mutual counter gives slight offense edge to attacker
            if (attackHasAdvantage && defenderCountersAttack)
                return AdvantageMultiplier;
            if (attackHasAdvantage)
                return AdvantageMultiplier;
            if (defenderCountersAttack)
                return DisadvantageMultiplier;

            return 1.0f;
        }

        public static bool HasResonance(ElementType weaponElement, ElementType skillElement)
        {
            return weaponElement != ElementType.None && weaponElement == skillElement;
        }

        public StatusEffectType GetDefaultStatus(ElementType elem)
        {
            return elem switch
            {
                ElementType.Kim => StatusEffectType.ArmorPierce,
                ElementType.Moc => StatusEffectType.HealOverTime,
                ElementType.Thuy => StatusEffectType.Slow,
                ElementType.Hoa => StatusEffectType.Burn,
                ElementType.Tho => StatusEffectType.Stun,
                ElementType.Phong => StatusEffectType.Knockback,
                ElementType.Bang => StatusEffectType.Slow,
                ElementType.Quang => StatusEffectType.Shield,
                ElementType.Am => StatusEffectType.LifeSteal,
                ElementType.Doc => StatusEffectType.Poison,
                _ => StatusEffectType.None
            };
        }
    }
}
