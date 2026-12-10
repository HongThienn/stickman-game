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
            if (session != null)
            {
                session.TravelToScene(TargetSceneName, TargetSpawnTag);
            }
        }
    }
}
