using System.Collections;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    public class GatheringNode : MonoBehaviour, IWorldInteractable
    {
        public LifeSkillType SkillType = LifeSkillType.SmithingMining;
        public string RewardItemId = "mat_raw_ore";
        public int RewardQuantity = 2;
        public float RespawnSeconds = 20f;

        private bool _available = true;
        private Renderer _renderer;

        public bool CanInteract => _available;
        public string InteractPrompt => SkillType == LifeSkillType.SmithingMining ? "[E] Khai Khoáng" : "[E] Hái Thảo Dược";

        private void Awake()
        {
            _renderer = GetComponentInChildren<Renderer>();
        }

        public void Interact(PlayerController player)
        {
            if (!_available) return;
            var session = GameSession.Instance;
            if (session == null || session.Database == null) return;

            var item = session.Database.GetItem(RewardItemId);
            if (item != null)
            {
                session.Inventory.AddItem(item, RewardQuantity);
                session.LifeSkills.AddLifeSkillXp(SkillType, 12);
                session.Quests?.ReportProgress(QuestObjectiveType.LifeSkillAction, SkillType.ToString(), 1, session.Stats, session.Inventory, session.Skills);
                session.NotifyToast($"{LifeSkillSystem.GetLabelVi(SkillType)}: +{item.DisplayName} x{RewardQuantity}");
                SkillVFXFactory.SpawnHitSparks(transform.position + Vector3.up * 0.5f, SkillType == LifeSkillType.SmithingMining ? Color.cyan : Color.green, 12);
            }

            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            _available = false;
            if (_renderer != null) _renderer.enabled = false;
            yield return new WaitForSeconds(RespawnSeconds);
            _available = true;
            if (_renderer != null) _renderer.enabled = true;
        }
    }
}
