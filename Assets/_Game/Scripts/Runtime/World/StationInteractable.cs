using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    public class StationInteractable : MonoBehaviour, IWorldInteractable
    {
        public enum StationKind { Forge = 0, Alchemy = 1 }
        public StationKind Kind = StationKind.Forge;
        public string VisitPointId = "hub_forge";

        public bool CanInteract => true;
        public string InteractPrompt => Kind == StationKind.Forge ? "[E] Mở Lò Rèn & Nâng Cấp" : "[E] Mở Bàn Chế Dược";

        public void Interact(PlayerController player)
        {
            var session = GameSession.Instance;
            session?.Quests?.ReportProgress(QuestObjectiveType.VisitHubPoints, VisitPointId, 1, session.Stats, session.Inventory, session.Skills);

            var ui = FindFirstObjectByType<UIManager>();
            ui?.OpenForgeAlchemyPanel(Kind == StationKind.Forge ? 0 : 1);
        }
    }
}
