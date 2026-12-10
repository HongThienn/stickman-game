using System;
using System.Collections.Generic;
using UnityEngine;

namespace StickmanRPG.Core
{
    public enum LifeSkillType
    {
        SmithingMining = 0, // Rèn đúc & Khai khoáng
        Alchemy = 1,        // Chế dược
        Exploration = 2     // Thám hiểm tìm kho báu
    }

    [Serializable]
    public struct RecipeIngredient
    {
        public string ItemId;
        public string DisplayName;
        public int Quantity;
    }

    [CreateAssetMenu(menuName = "StickmanRPG/Crafting Recipe", fileName = "Recipe_")]
    public class CraftingRecipeSO : ScriptableObject
    {
        public string RecipeId;
        public string DisplayName;
        public LifeSkillType RequiredLifeSkill = LifeSkillType.SmithingMining;
        public ItemDefinitionSO OutputItem;
        public int OutputQuantity = 1;
        public List<RecipeIngredient> Ingredients = new List<RecipeIngredient>();
    }
}
