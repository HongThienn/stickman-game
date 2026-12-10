using System;
using System.Collections.Generic;
using StickmanRPG.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Singleton giữ toàn bộ trạng thái người chơi xuyên suốt các scene (Bootstrap -> NewbieHub <-> Field_01).
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }

        [Header("Dữ liệu game")]
        public GameDatabaseSO Database;

        [Header("Tùy biến nhân vật")]
        public string PlayerName = "Võ Sĩ Tân Thủ";
        public Color BodyColor = new Color(0.12f, 0.12f, 0.15f);
        public Color AccentColor = new Color(0.18f, 0.72f, 1.0f);
        public string StarterWeaponId = "wpn_starter_sword";

        public CharacterStats Stats { get; private set; }
        public InventorySystem Inventory { get; private set; }
        public SkillLoadout Skills { get; private set; }
        public QuestManager Quests { get; private set; }
        public LifeSkillSystem LifeSkills { get; private set; }
        public Dictionary<string, ItemDefinitionSO> ItemCatalog { get; private set; }

        public string PendingSpawnTag = "Default";
        public bool IsCharacterInitialized { get; private set; }

        public event Action<string> OnToastMessage;

        public static GameSession EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<GameSession>();
            if (existing != null)
            {
                Instance = existing;
                DontDestroyOnLoad(existing.gameObject);
                existing.EnsureDatabaseLoaded();
                return existing;
            }

            var go = new GameObject("GameSession");
            var session = go.AddComponent<GameSession>();
            DontDestroyOnLoad(go);
            Instance = session;
            session.EnsureDatabaseLoaded();
            session.InitializeNewCharacter("Võ Sĩ Tân Thủ", session.BodyColor, session.AccentColor, "wpn_starter_sword");
            return session;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureDatabaseLoaded();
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

            Stats = new CharacterStats();
            Inventory = new InventorySystem();
            Skills = new SkillLoadout();
            Quests = new QuestManager();
            LifeSkills = new LifeSkillSystem();

            // Sync equipment bonus whenever inventory changes
            Inventory.OnInventoryChanged += SyncEquipmentToStats;

            // Starter items & skills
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

                // Unlock starter skills (slot 1 from start, others unlocked cleanly for testing or via quest)
                Skills.UnlockSkill("skill_slash_flurry", true);
                Skills.UnlockSkill("skill_dash_wind", true);
                Skills.UnlockSkill("skill_fire_beam", true);
                Skills.UnlockSkill("skill_light_pillar", true);

                // Also give extra owned skills so player can freely test 4-skill swapping
                Skills.UnlockSkill("skill_void_vortex", false);
                Skills.UnlockSkill("skill_water_dome", false);

                Quests.RegisterCatalog(Database.Quests);
                Quests.StartQuestById("quest_01_hub");
            }

            Stats.OnLevelUp += lv =>
            {
                NotifyToast($"LÊN CẤP {lv}! (+{CharacterStats.PointsPerLevel} điểm chỉ số)");
            };
            Quests.OnQuestCompleted += q =>
            {
                NotifyToast($"Hoàn thành NV: {q.Title} (+{q.RewardXp} XP)");
            };

            SyncEquipmentToStats();
            IsCharacterInitialized = true;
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

        public void TravelToScene(string sceneName, string spawnTag = "Default")
        {
            PendingSpawnTag = spawnTag;
            SceneManager.LoadScene(sceneName);
        }
    }
}
