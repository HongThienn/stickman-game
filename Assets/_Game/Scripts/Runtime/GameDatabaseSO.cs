using System.Collections.Generic;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    [CreateAssetMenu(menuName = "StickmanRPG/Game Database", fileName = "GameDatabase")]
    public class GameDatabaseSO : ScriptableObject
    {
        [Header("Material Templates (Chống shader stripping khi build)")]
        public Material TemplateUrpLit;
        public Material TemplateUrpUnlit;
        public Material TemplateUrpParticle;
        public Material TemplateToonOutline;
        public Material TemplateVfxAdditive;
        public Material TemplateWaterDome;

        [Header("VFX Textures (TASK 3 Upgrade)")]
        public Texture2D VfxSlashArcTex;
        public Texture2D VfxRuneCircleTex;
        public Texture2D VfxVortexSpiralTex;
        public Texture2D VfxWindRibbonTex;
        public Texture2D VfxImpactCrackTex;
        public Texture2D VfxWaterCausticTex;

        [Header("TASK 0 — UI Design System Theme")]
        public UIDesignThemeSO DesignTheme;

        public ElementMatrixSO ElementMatrix;
        public List<SkillDefinitionSO> Skills = new List<SkillDefinitionSO>();
        public List<ItemDefinitionSO> Items = new List<ItemDefinitionSO>();
        public List<QuestDefinitionSO> Quests = new List<QuestDefinitionSO>();
        public List<CraftingRecipeSO> Recipes = new List<CraftingRecipeSO>();
        public List<EnemyDefinitionSO> Enemies = new List<EnemyDefinitionSO>();

        public SkillDefinitionSO GetSkill(string skillId)
        {
            for (int i = 0; i < Skills.Count; i++)
                if (Skills[i] != null && Skills[i].SkillId == skillId) return Skills[i];
            return null;
        }

        public ItemDefinitionSO GetItem(string itemId)
        {
            for (int i = 0; i < Items.Count; i++)
                if (Items[i] != null && Items[i].ItemId == itemId) return Items[i];
            return null;
        }

        public Dictionary<string, ItemDefinitionSO> BuildItemDictionary()
        {
            var dict = new Dictionary<string, ItemDefinitionSO>();
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i] != null && !string.IsNullOrEmpty(Items[i].ItemId))
                    dict[Items[i].ItemId] = Items[i];
            }
            return dict;
        }
    }
}
