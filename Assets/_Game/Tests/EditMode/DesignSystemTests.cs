using System.Collections.Generic;
using NUnit.Framework;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Tests
{
    public class DesignSystemTests
    {
        [Test]
        public void DesignTheme_DefaultTokensMatchCanonicalPalette()
        {
            var theme = ScriptableObject.CreateInstance<UIDesignThemeSO>();

            Assert.AreEqual("#111521", "#" + ColorUtility.ToHtmlStringRGB(theme.PanelBase));
            Assert.AreEqual("#3A4668", "#" + ColorUtility.ToHtmlStringRGB(theme.BorderSlate));
            Assert.AreEqual("#28B463", "#" + ColorUtility.ToHtmlStringRGB(theme.ActionConfirm));
            Assert.AreEqual("#F5C542", "#" + ColorUtility.ToHtmlStringRGB(theme.ActionSelected));
            Assert.AreEqual("#36D1DC", "#" + ColorUtility.ToHtmlStringRGB(theme.ActionInteract));
            Assert.AreEqual("#E63946", "#" + ColorUtility.ToHtmlStringRGB(theme.ResourceHp));
            Assert.AreEqual("#3385FF", "#" + ColorUtility.ToHtmlStringRGB(theme.ResourceMana));
            Assert.AreEqual("#F4A236", "#" + ColorUtility.ToHtmlStringRGB(theme.ResourceStamina));
            Assert.AreEqual("#9B51E0", "#" + ColorUtility.ToHtmlStringRGB(theme.ResourceXp));

            Object.DestroyImmediate(theme);
        }

        [Test]
        public void SixSkillElements_HaveCanonicalHexColors()
        {
            Assert.AreEqual("#4EE8B8", "#" + ColorUtility.ToHtmlStringRGB(ElementType.Phong.GetElementColor()));
            Assert.AreEqual("#F2C94C", "#" + ColorUtility.ToHtmlStringRGB(ElementType.Kim.GetElementColor()));
            Assert.AreEqual("#FF5B2E", "#" + ColorUtility.ToHtmlStringRGB(ElementType.Hoa.GetElementColor()));
            Assert.AreEqual("#FFE46B", "#" + ColorUtility.ToHtmlStringRGB(ElementType.Quang.GetElementColor()));
            Assert.AreEqual("#9B51E0", "#" + ColorUtility.ToHtmlStringRGB(ElementType.Am.GetElementColor()));
            Assert.AreEqual("#2DA8FF", "#" + ColorUtility.ToHtmlStringRGB(ElementType.Thuy.GetElementColor()));
        }

        [Test]
        public void AllSixRarities_HaveDistinctColors()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < 6; i++)
            {
                string hex = ColorUtility.ToHtmlStringRGB(ItemDefinitionSO.GetRarityColor((ItemRarity)i));
                Assert.IsTrue(seen.Add(hex), $"Duplicate rarity color for {(ItemRarity)i}");
            }
            Assert.AreEqual(6, seen.Count);
        }
    }
}
