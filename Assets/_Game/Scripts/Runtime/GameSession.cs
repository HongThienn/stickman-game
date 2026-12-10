using System;
using System.Collections.Generic;
using StickmanRPG.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Singleton giữ toàn bộ trạng thái người chơi xuyên suốt các scene (Bootstrap -> NewbieHub <-> Field_01),
    /// đồng bộ Save/Load, Pause, Victory/Defeat và tiến trình chuỗi nhiệm vụ.
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }

        [Header("Dữ liệu game")]
        public GameDatabaseSO Database;

        [Header("Tùy biến nhân vật")]
        public string PlayerName = "Võ Sĩ Tân Thủ";
        public Color BodyColor = new Color(0.14f, 0.16f, 0.21f);
        public Color AccentColor = new Color(0.24f, 0.88f, 0.98f);
        public string StarterWeaponId = "wpn_starter_sword";

        public CharacterStats Stats { get; private set; }
        public InventorySystem Inventory { get; private set; }
        public SkillLoadout Skills { get; private set; }
        public QuestManager Quests { get; private set; }
        public LifeSkillSystem LifeSkills { get; private set; }
        public Dictionary<string, ItemDefinitionSO> ItemCatalog { get; private set; }

        public string PendingSpawnTag = "Default";
        public string LastGameplayScene { get; private set; } = "NewbieHub";
        public bool IsCharacterInitialized { get; private set; }

        public float PlayTimeSeconds { get; private set; }
        public int BossDefeatedCount { get; private set; }
        public bool PrototypeCompleted { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsTransitioningScene { get; private set; }

        private readonly HashSet<string> _openedChestIds = new HashSet<string>();
        public IReadOnlyCollection<string> OpenedChestIds => _openedChestIds;

        public event Action<string> OnToastMessage;
        public event Action OnPrototypeVictory;
        public event Action OnPlayerDefeated;
        public event Action<bool> OnPauseChanged;

        public static GameSession EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<GameSession>();
            if (existing != null)
            {
                Instance = existing;
                DontDestroyOnLoad(existing.gameObject);
                existing.EnsureDatabaseLoaded();
                if (!existing.IsCharacterInitialized)
                    existing.InitializeNewCharacter(existing.PlayerName, existing.BodyColor, existing.AccentColor, existing.StarterWeaponId);
                return existing;
            }

            var go = new GameObject("GameSession");
            var session = go.AddComponent<GameSession>();
            if (Application.isPlaying) DontDestroyOnLoad(go);
            Instance = session;
            session.EnsureDatabaseLoaded();
            session.InitializeNewCharacter("Võ Sĩ Tân Thủ", session.BodyColor, session.AccentColor, "wpn_starter_sword");
            return session;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            EnsureDatabaseLoaded();
            SceneManager.sceneLoaded += HandleSceneLoaded;
            GameAudioManager.EnsureInstance();
        }

        private void OnApplicationQuit()
        {
            SaveProgressSilent();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveProgressSilent();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                if (Time.timeScale < 0.99f) Time.timeScale = 1f;
                Instance = null;
            }
        }

        private void Update()
        {
            if (!IsCharacterInitialized || IsPaused || IsTransitioningScene) return;
            string active = SceneManager.GetActiveScene().name;
            if (active == "NewbieHub" || active == "Field_01")
            {
                PlayTimeSeconds += Time.unscaledDeltaTime;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            IsTransitioningScene = false;
            SetPaused(false);
            if (scene.name == "NewbieHub" || scene.name == "Field_01")
            {
                LastGameplayScene = scene.name;
            }
            GameAudioManager.EnsureInstance();
        }

        public void EnsureDatabaseLoaded()
        {
            if (Database == null)
            {
                Database = Resources.Load<GameDatabaseSO>("GameDatabase");
            }
            if (Database != null)
            {
                ItemCatalog = Database.BuildItemDictionary();
            }
            else
            {
                ItemCatalog = new Dictionary<string, ItemDefinitionSO>();
            }
        }

        public void InitializeNewCharacter(string playerName, Color bodyColor, Color accentColor, string starterWeaponId)
        {
            EnsureDatabaseLoaded();

            PlayerName = string.IsNullOrWhiteSpace(playerName) ? "Võ Sĩ Tân Thủ" : playerName.Trim();
            BodyColor = bodyColor;
            AccentColor = accentColor;
            StarterWeaponId = string.IsNullOrEmpty(starterWeaponId) ? "wpn_starter_sword" : starterWeaponId;

            PlayTimeSeconds = 0f;
            BossDefeatedCount = 0;
            PrototypeCompleted = false;
            LastGameplayScene = "NewbieHub";
            _openedChestIds.Clear();
            SetPaused(false);

            Stats = new CharacterStats();
            Inventory = new InventorySystem();
            Skills = new SkillLoadout();
            Quests = new QuestManager();
            LifeSkills = new LifeSkillSystem();

            if (Database != null)
            {
                var starterWpn = Database.GetItem(StarterWeaponId) ?? Database.GetItem("wpn_starter_sword");
                if (starterWpn != null)
                {
                    var inst = Inventory.AddItem(starterWpn, 1);
                    Inventory.Equip(inst);
                }

                var potion = Database.GetItem("con_hp_small");
                if (potion != null) Inventory.AddItem(potion, 5);

                // 4 starter skills; Quest 5 unlocks Void Vortex & Quest 6 unlocks Water Dome
                Skills.UnlockSkill("skill_slash_flurry", true);
                Skills.UnlockSkill("skill_dash_wind", true);
                Skills.UnlockSkill("skill_fire_beam", true);
                Skills.UnlockSkill("skill_light_pillar", true);

                Quests.RegisterCatalog(Database.Quests);
                Quests.StartQuestById("quest_01_hub");
            }

            WireSessionEvents();
            SyncEquipmentToStats();
            IsCharacterInitialized = true;
        }

        public bool LoadFromSave(SaveData data)
        {
            if (!ApplySaveData(data)) return false;

            string spawnTag = LastGameplayScene == "NewbieHub"
                ? (data.LastSpawnTag == "FromField" ? "FromField" : "Default")
                : (string.IsNullOrEmpty(data.LastSpawnTag) ? "FromHub" : data.LastSpawnTag);
            TravelToScene(LastGameplayScene, spawnTag, saveBeforeTravel: false);
            return true;
        }

        public bool ApplySaveData(SaveData data)
        {
            if (data == null) return false;
            EnsureDatabaseLoaded();
            if (Database == null) return false;

            PlayerName = string.IsNullOrWhiteSpace(data.PlayerName) ? "Võ Sĩ Tân Thủ" : data.PlayerName.Trim();
            BodyColor = new Color(data.BodyColorRgba[0], data.BodyColorRgba[1], data.BodyColorRgba[2], data.BodyColorRgba[3]);
            AccentColor = new Color(data.AccentColorRgba[0], data.AccentColorRgba[1], data.AccentColorRgba[2], data.AccentColorRgba[3]);
            StarterWeaponId = string.IsNullOrEmpty(data.StarterWeaponId) ? "wpn_starter_sword" : data.StarterWeaponId;

            PlayTimeSeconds = Mathf.Max(0f, data.PlayTimeSeconds);
            BossDefeatedCount = Mathf.Max(0, data.BossDefeatedCount);
            PrototypeCompleted = data.PrototypeCompleted;
            LastGameplayScene = SaveSystem.NormalizeGameplayScene(data.LastSceneName);
            _openedChestIds.Clear();
            if (data.OpenedChestIds != null)
            {
                for (int i = 0; i < data.OpenedChestIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(data.OpenedChestIds[i]))
                        _openedChestIds.Add(data.OpenedChestIds[i]);
                }
            }

            Stats = new CharacterStats();
            Inventory = new InventorySystem();
            Skills = new SkillLoadout();
            Quests = new QuestManager();
            LifeSkills = new LifeSkillSystem();

            // Restore Inventory & Equipment
            if (data.BagItems != null)
            {
                for (int i = 0; i < data.BagItems.Count; i++)
                {
                    var entry = data.BagItems[i];
                    var def = Database.GetItem(entry?.ItemId);
                    if (def != null)
                        Inventory.AddRestoredItem(def, entry.Quantity, entry.EnhanceLevel);
                }
            }

            if (data.EquippedItems != null)
            {
                for (int i = 0; i < data.EquippedItems.Count; i++)
                {
                    var eq = data.EquippedItems[i];
                    var def = Database.GetItem(eq?.ItemId);
                    if (def != null && Enum.IsDefined(typeof(EquipmentSlotType), eq.SlotIndex))
                    {
                        var inst = Inventory.AddRestoredItem(def, 1, eq.EnhanceLevel);
                        Inventory.EquipRestored((EquipmentSlotType)eq.SlotIndex, inst);
                    }
                }
            }

            // Guarantee at least a fallback weapon if save had empty weapon slot
            if (Inventory.GetEquipped(EquipmentSlotType.Weapon) == null && Inventory.Items.Count == 0)
            {
                var fallback = Database.GetItem(StarterWeaponId) ?? Database.GetItem("wpn_starter_sword");
                if (fallback != null) Inventory.Equip(Inventory.AddItem(fallback, 1));
            }

            // Apply equipment bonuses BEFORE restoring HP/Mana clamp
            Stats.SetEquipmentBonus(Inventory.GetTotalEquipmentBonus());
            Stats.RestoreState(data.Level, data.CurrentXp, data.UnspentStatPoints,
                data.Strength, data.Intelligence, data.Agility, data.Vitality, data.Luck,
                data.CurrentHp, data.CurrentMana);

            // Restore Skills (fallback to 4 starter skills if empty)
            var ownedList = new List<(string skillId, int rank)>();
            if (data.OwnedSkills != null)
            {
                for (int i = 0; i < data.OwnedSkills.Count; i++)
                {
                    var sk = data.OwnedSkills[i];
                    if (sk != null && Database.GetSkill(sk.SkillId) != null)
                        ownedList.Add((sk.SkillId, sk.Rank));
                }
            }
            if (ownedList.Count == 0)
            {
                ownedList.Add(("skill_slash_flurry", 1));
                ownedList.Add(("skill_dash_wind", 1));
                ownedList.Add(("skill_fire_beam", 1));
                ownedList.Add(("skill_light_pillar", 1));
            }
            Skills.RestoreState(ownedList, data.EquippedSkillSlots);

            // Restore Quests & Life Skills
            Quests.RegisterCatalog(Database.Quests);
            Quests.RestoreState(data.CompletedQuestIds, data.ActiveQuestId, data.ActiveQuestCount);
            LifeSkills.RestoreState(data.SmithLv, data.SmithXp, data.AlchLv, data.AlchXp, data.ExpLv, data.ExpXp);

            WireSessionEvents();
            SyncEquipmentToStats();
            IsCharacterInitialized = true;
            return true;
        }

        private void WireSessionEvents()
        {
            Inventory.OnInventoryChanged += SyncEquipmentToStats;

            Stats.OnLevelUp += lv =>
            {
                GameAudioManager.EnsureInstance().PlayLevelUp();
                NotifyToast($"LÊN CẤP {lv}! (+{CharacterStats.PointsPerLevel} điểm chỉ số)");
                SaveProgressSilent();
            };

            Quests.OnQuestStarted += HandleQuestStarted;
            Quests.OnQuestCompleted += HandleQuestCompleted;
        }

        private void HandleQuestStarted(QuestDefinitionSO quest)
        {
            if (quest == null) return;
            if (quest.QuestId == "quest_05_stats" && Stats != null && Stats.UnspentStatPoints <= 0)
            {
                if (Stats.HasAllocatedAnyStats)
                {
                    NotifyToast("Nhiệm vụ [Tăng Sức Mạnh]: bạn đã phân bổ chỉ số trước đó!");
                    Quests.ForceCompleteCurrentIfAlreadyMet(Stats, Inventory, Skills);
                }
                else
                {
                    int needed = Mathf.Max(1, Stats.XpToNextLevel - Stats.CurrentXp);
                    Stats.AddExperience(needed);
                }
            }
        }

        private void HandleQuestCompleted(QuestDefinitionSO quest)
        {
            if (quest == null) return;
            GameAudioManager.EnsureInstance().PlayQuestComplete();

            string extra = string.IsNullOrEmpty(quest.RewardUnlockSkillId) ? "" : " • Mở khóa Kỹ năng mới!";
            NotifyToast($"Hoàn thành NV: {quest.Title} (+{quest.RewardXp} XP{extra})");

            if (quest.QuestId == "quest_08_boss" && !PrototypeCompleted)
            {
                PrototypeCompleted = true;
                GameAudioManager.EnsureInstance().PlayVictory();
                OnPrototypeVictory?.Invoke();
            }

            SaveProgressSilent();
        }

        public void SyncEquipmentToStats()
        {
            if (Stats == null || Inventory == null) return;
            Stats.SetEquipmentBonus(Inventory.GetTotalEquipmentBonus());
        }

        public void NotifyToast(string msg)
        {
            if (!string.IsNullOrEmpty(msg))
                OnToastMessage?.Invoke(msg);
        }

        public void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            OnPauseChanged?.Invoke(paused);
        }

        public void TriggerPlayerDefeated()
        {
            SetPaused(true);
            OnPlayerDefeated?.Invoke();
        }

        public void RespawnPlayer(string sceneName = "NewbieHub", string spawnTag = "Default")
        {
            if (Stats != null)
            {
                var d = Stats.GetDerived();
                Stats.CurrentHp = d.MaxHp;
                Stats.CurrentMana = d.MaxMana;
                Stats.CurrentStamina = Stats.MaxStamina;
            }
            TravelToScene(sceneName, spawnTag, saveBeforeTravel: true);
        }

        public void RecordBossDefeated()
        {
            BossDefeatedCount++;
            SaveProgressSilent();
        }

        public bool IsChestOpened(string chestId) => !string.IsNullOrEmpty(chestId) && _openedChestIds.Contains(chestId);

        public void MarkChestOpened(string chestId)
        {
            if (string.IsNullOrEmpty(chestId)) return;
            if (_openedChestIds.Add(chestId))
            {
                SaveProgressSilent();
            }
        }

        public bool SaveProgress(out string errorMessage)
        {
            return SaveSystem.Save(this, out errorMessage);
        }

        public void SaveProgressSilent()
        {
            if (IsCharacterInitialized && !IsTransitioningScene)
            {
                SaveSystem.Save(this, out _);
            }
        }

        public ItemInstance GetEquippedWeapon()
        {
            return Inventory?.GetEquipped(EquipmentSlotType.Weapon);
        }

        public WeaponArchetype GetEquippedWeaponArchetype()
        {
            var w = GetEquippedWeapon();
            return w != null && w.Definition != null ? w.Definition.WeaponArchetype : WeaponArchetype.Unarmed;
        }

        public ElementType GetEquippedWeaponElement()
        {
            var w = GetEquippedWeapon();
            return w != null && w.Definition != null ? w.Definition.Element : ElementType.None;
        }

        public int GetEquippedWeaponDamage()
        {
            var w = GetEquippedWeapon();
            if (w == null || w.Definition == null) return 4;
            return Mathf.Max(w.EffectivePhysicalAtk, w.EffectiveMagicAtk);
        }

        public int CountEquippedSupportSkills()
        {
            if (Database == null || Skills == null) return 0;
            int count = 0;
            for (int i = 0; i < SkillLoadout.MaxEquippedSlots; i++)
            {
                var id = Skills.GetEquippedSkillId(i);
                var s = Database.GetSkill(id);
                if (s != null && s.RoleTag == SkillRoleTag.Support) count++;
            }
            return count;
        }

        public void TravelToScene(string sceneName, string spawnTag = "Default", bool saveBeforeTravel = true)
        {
            if (IsTransitioningScene || string.IsNullOrEmpty(sceneName)) return;

            IsTransitioningScene = true;
            SetPaused(false);
            PendingSpawnTag = string.IsNullOrEmpty(spawnTag) ? "Default" : spawnTag;

            if (sceneName == "NewbieHub" || sceneName == "Field_01")
            {
                LastGameplayScene = sceneName;
            }

            if (saveBeforeTravel && IsCharacterInitialized)
            {
                SaveSystem.Save(this, out _);
            }

            SceneManager.LoadScene(sceneName);
        }
    }
}
