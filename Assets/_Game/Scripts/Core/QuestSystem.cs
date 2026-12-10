using System;
using System.Collections.Generic;
using UnityEngine;

namespace StickmanRPG.Core
{
    [Serializable]
    public class ActiveQuestState
    {
        public QuestDefinitionSO Definition;
        public int CurrentCount;
        public bool IsCompleted => Definition != null && CurrentCount >= Definition.RequiredCount;
    }

    /// <summary>
    /// Quản lý chuỗi 8 nhiệm vụ mở đầu và nhiệm vụ phụ lặp lại.
    /// </summary>
    [Serializable]
    public class QuestManager
    {
        private readonly List<QuestDefinitionSO> _catalog = new List<QuestDefinitionSO>();
        private readonly HashSet<string> _completedQuestIds = new HashSet<string>();
        private ActiveQuestState _currentQuest;

        public ActiveQuestState CurrentQuest => _currentQuest;
        public IReadOnlyCollection<string> CompletedQuestIds => _completedQuestIds;

        public event Action<QuestDefinitionSO> OnQuestStarted;
        public event Action<QuestDefinitionSO> OnQuestCompleted;
        public event Action OnQuestProgressUpdated;

        public void RegisterCatalog(IEnumerable<QuestDefinitionSO> quests)
        {
            _catalog.Clear();
            if (quests == null) return;
            foreach (var q in quests)
            {
                if (q != null) _catalog.Add(q);
            }
        }

        public bool IsQuestCompleted(string questId) => !string.IsNullOrEmpty(questId) && _completedQuestIds.Contains(questId);

        public void StartQuestById(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return;
            for (int i = 0; i < _catalog.Count; i++)
            {
                if (_catalog[i].QuestId == questId)
                {
                    if (_completedQuestIds.Contains(questId) && !_catalog[i].IsRepeatable)
                        return;

                    _currentQuest = new ActiveQuestState
                    {
                        Definition = _catalog[i],
                        CurrentCount = 0
                    };
                    OnQuestStarted?.Invoke(_catalog[i]);
                    OnQuestProgressUpdated?.Invoke();
                    return;
                }
            }
        }

        public void ReportProgress(
            QuestObjectiveType type,
            string targetId,
            int amount,
            CharacterStats stats,
            InventorySystem inventory,
            SkillLoadout skills)
        {
            if (_currentQuest == null || _currentQuest.Definition == null || _currentQuest.IsCompleted)
                return;

            var def = _currentQuest.Definition;
            if (def.ObjectiveType != type) return;
            if (!string.IsNullOrEmpty(def.TargetId) && !string.Equals(def.TargetId, targetId, StringComparison.OrdinalIgnoreCase))
                return;

            _currentQuest.CurrentCount = Mathf.Min(def.RequiredCount, _currentQuest.CurrentCount + Mathf.Max(1, amount));
            OnQuestProgressUpdated?.Invoke();

            if (_currentQuest.IsCompleted)
            {
                CompleteCurrentQuest(stats, inventory, skills);
            }
        }

        private void CompleteCurrentQuest(CharacterStats stats, InventorySystem inventory, SkillLoadout skills)
        {
            var finished = _currentQuest.Definition;
            _completedQuestIds.Add(finished.QuestId);

            if (stats != null && finished.RewardXp > 0)
                stats.AddExperience(finished.RewardXp);

            if (inventory != null && finished.RewardItem != null)
                inventory.AddItem(finished.RewardItem, Mathf.Max(1, finished.RewardItemQuantity));

            if (skills != null && !string.IsNullOrEmpty(finished.RewardUnlockSkillId))
                skills.UnlockSkill(finished.RewardUnlockSkillId, true);

            OnQuestCompleted?.Invoke(finished);

            if (!string.IsNullOrEmpty(finished.NextQuestId))
            {
                StartQuestById(finished.NextQuestId);
            }
            else
            {
                _currentQuest = null;
                OnQuestProgressUpdated?.Invoke();
            }
        }

        public void ForceCompleteCurrentIfAlreadyMet(CharacterStats stats, InventorySystem inventory, SkillLoadout skills)
        {
            if (_currentQuest == null || _currentQuest.Definition == null) return;
            _currentQuest.CurrentCount = _currentQuest.Definition.RequiredCount;
            CompleteCurrentQuest(stats, inventory, skills);
        }

        public void RestoreState(IEnumerable<string> completedIds, string activeQuestId, int activeCount)
        {
            _completedQuestIds.Clear();
            if (completedIds != null)
            {
                foreach (var id in completedIds)
                {
                    if (!string.IsNullOrEmpty(id)) _completedQuestIds.Add(id);
                }
            }

            _currentQuest = null;
            if (!string.IsNullOrEmpty(activeQuestId) && !_completedQuestIds.Contains(activeQuestId))
            {
                for (int i = 0; i < _catalog.Count; i++)
                {
                    if (_catalog[i].QuestId == activeQuestId)
                    {
                        _currentQuest = new ActiveQuestState
                        {
                            Definition = _catalog[i],
                            CurrentCount = Mathf.Clamp(activeCount, 0, Mathf.Max(0, _catalog[i].RequiredCount - 1))
                        };
                        break;
                    }
                }
            }

            OnQuestProgressUpdated?.Invoke();
        }
    }
}
