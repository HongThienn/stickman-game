using UnityEngine;

namespace StickmanRPG.Runtime
{
    public class ScenePortal : MonoBehaviour, IWorldInteractable
    {
        public string TargetSceneName = "Field_01";
        public string TargetSpawnTag = "FromHub";
        public string DisplayLabel = "Vào Bãi Tập Tân Thủ (Field 01)";

        public bool CanInteract => true;
        public string InteractPrompt => $"[E] {DisplayLabel}";

        public void Interact(PlayerController player)
        {
            var session = GameSession.Instance;
            if (session == null || session.IsTransitioningScene) return;

            if (TargetSceneName == "Field_01" && session.Quests != null && !session.Quests.IsQuestCompleted("quest_01_hub"))
            {
                session.NotifyToast("Gợi ý: Bạn có thể quay về nói chuyện với Võ Sư để hoàn thành NV 1!");
            }

            GameAudioManager.EnsureInstance().PlayPortal();
            session.TravelToScene(TargetSceneName, TargetSpawnTag);
        }
    }
}
