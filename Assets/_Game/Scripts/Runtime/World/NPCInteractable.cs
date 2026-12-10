using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    public enum NpcRoleKind
    {
        Mentor = 0,
        Blacksmith = 1,
        Alchemist = 2,
        Villager = 3
    }

    public class NPCInteractable : MonoBehaviour, IWorldInteractable
    {
        public string NpcName = "Võ Sư Hướng Dẫn";
        public string VisitPointId = "hub_mentor";
        public NpcRoleKind RoleKind = NpcRoleKind.Mentor;

        public bool CanInteract => RoleKind != NpcRoleKind.Villager;
        public string InteractPrompt => RoleKind == NpcRoleKind.Villager ? "" : $"[E] Nói chuyện với {NpcName}";

        public void Interact(PlayerController player)
        {
            if (RoleKind == NpcRoleKind.Villager) return;
            var session = GameSession.Instance;
            if (session == null) return;

            if (!string.IsNullOrEmpty(VisitPointId))
            {
                session.Quests?.ReportProgress(QuestObjectiveType.VisitHubPoints, VisitPointId, 1, session.Stats, session.Inventory, session.Skills);
            }

            var dlg = FindFirstObjectByType<DialoguePanelUI>();
            if (dlg != null)
            {
                dlg.OpenDialogue(NpcName, RoleKind);
                return;
            }

            var q = session.Quests?.CurrentQuest;
            if (q != null && q.Definition != null)
            {
                session.NotifyToast($"{NpcName}: Nhiệm vụ hiện tại — {q.Definition.Title}: {q.Definition.Description}");
            }
        }
    }
}
