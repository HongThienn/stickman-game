using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    public class HiddenChestInteractable : MonoBehaviour, IWorldInteractable
    {
        public string ChestId = "field01_hidden_chest_1";
        public string[] RewardItemIds = { "acc_lucky_ring", "mat_core_shard", "mat_green_ore" };
        public int[] RewardQuantities = { 1, 3, 2 };
        private bool _opened;

        public bool CanInteract => !_opened;
        public string InteractPrompt => _opened ? "Rương đã mở" : "[E] Mở Rương Kho Báu Ẩn";

        private void Start()
        {
            var session = GameSession.Instance;
            if (session != null && session.IsChestOpened(ChestId))
            {
                _opened = true;
                transform.localScale = new Vector3(1.2f, 0.4f, 0.9f);
            }
        }

        public void Interact(PlayerController player)
        {
            if (_opened) return;
            _opened = true;

            var session = GameSession.Instance;
            if (session != null && session.Database != null)
            {
                for (int i = 0; i < RewardItemIds.Length; i++)
                {
                    var item = session.Database.GetItem(RewardItemIds[i]);
                    if (item != null)
                    {
                        int q = i < RewardQuantities.Length ? RewardQuantities[i] : 1;
                        session.Inventory.AddItem(item, q);
                    }
                }
                session.LifeSkills.AddLifeSkillXp(LifeSkillType.Exploration, 35);
                session.Quests?.ReportProgress(QuestObjectiveType.LifeSkillAction, LifeSkillType.Exploration.ToString(), 1, session.Stats, session.Inventory, session.Skills);
                session.MarkChestOpened(ChestId);
                session.NotifyToast("Thám hiểm thành công! Mở rương nhận Nhẫn & Nguyên liệu hiếm!");
                GameAudioManager.EnsureInstance().PlayPickup();
                SkillVFXFactory.SpawnSkillVfx(SkillVisualStyle.LightCirclePillar, ElementType.Quang, transform.position, Vector3.forward, 2.2f);
            }

            transform.localScale = new Vector3(1.2f, 0.4f, 0.9f);
        }
    }
}
