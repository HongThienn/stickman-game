using System;
using UnityEngine;

namespace StickmanRPG.Core
{
    public enum StatType
    {
        Strength = 0,
        Intelligence = 1,
        Agility = 2,
        Vitality = 3,
        Luck = 4
    }

    public enum SuggestedRole
    {
        Balanced = 0,
        Tanker = 1,
        MeleeDPS = 2,
        RangedDPS = 3,
        SupportHealer = 4
    }

    public struct EquipmentStatBonus
    {
        public int PhysicalAtk;
        public int MagicAtk;
        public int MaxHp;
        public int Defense;
        public float MoveSpeedBonus;
        public float CritBonus;
    }

    public struct DerivedStatSnapshot
    {
        public int MaxHp;
        public int MaxMana;
        public int PhysicalAtk;
        public int MagicAtk;
        public int Defense;
        public float AttackSpeedMultiplier;
        public float MoveSpeedMultiplier;
        public float DodgeChance;
        public float CritChance;
        public float BonusDropChance;
    }

    public struct StatPreview
    {
        public DerivedStatSnapshot Before;
        public DerivedStatSnapshot After;
        public int PointsCost;
        public bool IsValid;
    }

    /// <summary>
    /// Hệ thống 5 chỉ số nhân vật, tăng 3 điểm/cấp và cộng vĩnh viễn không hoàn tác.
    /// </summary>
    [Serializable]
    public class CharacterStats
    {
        public const int PointsPerLevel = 3;
        public const int MaxLevel = 100;
        public const float BaseMaxDodgeChance = 0.25f;
        public const float BaseMaxCritChance = 0.25f;
        public const float TotalMaxCritChance = 0.60f;

        public int Level { get; private set; } = 1;
        public int CurrentXp { get; private set; }
        public int UnspentStatPoints { get; private set; }

        public int Strength { get; private set; } = 5;
        public int Intelligence { get; private set; } = 5;
        public int Agility { get; private set; } = 5;
        public int Vitality { get; private set; } = 5;
        public int Luck { get; private set; } = 5;

        public int CurrentHp { get; set; }
        public int CurrentMana { get; set; }
        public float CurrentStamina { get; set; } = 100f;
        public float MaxStamina => 100f;

        private EquipmentStatBonus _gearBonus;

        public event Action<int> OnLevelUp;
        public event Action OnStatsChanged;

        public CharacterStats()
        {
            var d = ComputeDerived(Strength, Intelligence, Agility, Vitality, Luck, _gearBonus);
            CurrentHp = d.MaxHp;
            CurrentMana = d.MaxMana;
            CurrentStamina = MaxStamina;
        }

        public int XpToNextLevel => 80 + (Level - 1) * 45 + (Level - 1) * (Level - 1) * 2;
        public bool HasAllocatedAnyStats => (Strength + Intelligence + Agility + Vitality + Luck) > 25;

        public void RestoreState(
            int level, int currentXp, int unspentPoints,
            int str, int intel, int agi, int vit, int luk,
            int currentHp, int currentMana)
        {
            Level = Mathf.Clamp(level, 1, MaxLevel);
            CurrentXp = Mathf.Max(0, currentXp);
            UnspentStatPoints = Mathf.Max(0, unspentPoints);
            Strength = Mathf.Max(1, str);
            Intelligence = Mathf.Max(1, intel);
            Agility = Mathf.Max(1, agi);
            Vitality = Mathf.Max(1, vit);
            Luck = Mathf.Max(1, luk);

            var d = GetDerived();
            CurrentHp = Mathf.Clamp(currentHp, 1, d.MaxHp);
            CurrentMana = Mathf.Clamp(currentMana, 0, d.MaxMana);
            CurrentStamina = MaxStamina;
            OnStatsChanged?.Invoke();
        }

        public void SetEquipmentBonus(EquipmentStatBonus bonus)
        {
            _gearBonus = bonus;
            var d = GetDerived();
            CurrentHp = Mathf.Min(CurrentHp, d.MaxHp);
            CurrentMana = Mathf.Min(CurrentMana, d.MaxMana);
            OnStatsChanged?.Invoke();
        }

        public DerivedStatSnapshot GetDerived()
        {
            return ComputeDerived(Strength, Intelligence, Agility, Vitality, Luck, _gearBonus);
        }

        public StatPreview PreviewAllocation(int addStr, int addInt, int addAgi, int addVit, int addLuk)
        {
            int cost = addStr + addInt + addAgi + addVit + addLuk;
            bool valid = addStr >= 0 && addInt >= 0 && addAgi >= 0 && addVit >= 0 && addLuk >= 0
                         && cost > 0 && cost <= UnspentStatPoints;

            var before = ComputeDerived(Strength, Intelligence, Agility, Vitality, Luck, _gearBonus);
            var after = valid
                ? ComputeDerived(Strength + addStr, Intelligence + addInt, Agility + addAgi, Vitality + addVit, Luck + addLuk, _gearBonus)
                : before;

            return new StatPreview
            {
                Before = before,
                After = after,
                PointsCost = cost,
                IsValid = valid
            };
        }

        /// <summary>
        /// Cộng điểm vĩnh viễn. Không hỗ trợ hoàn tác theo kịch bản đã chốt.
        /// </summary>
        public bool CommitAllocation(int addStr, int addInt, int addAgi, int addVit, int addLuk)
        {
            var preview = PreviewAllocation(addStr, addInt, addAgi, addVit, addLuk);
            if (!preview.IsValid) return false;

            Strength += addStr;
            Intelligence += addInt;
            Agility += addAgi;
            Vitality += addVit;
            Luck += addLuk;
            UnspentStatPoints -= preview.PointsCost;

            int hpGain = Mathf.Max(0, preview.After.MaxHp - preview.Before.MaxHp);
            int mpGain = Mathf.Max(0, preview.After.MaxMana - preview.Before.MaxMana);
            CurrentHp = Mathf.Min(preview.After.MaxHp, CurrentHp + hpGain);
            CurrentMana = Mathf.Min(preview.After.MaxMana, CurrentMana + mpGain);

            OnStatsChanged?.Invoke();
            return true;
        }

        public bool AddExperience(int amount)
        {
            if (amount <= 0 || Level >= MaxLevel) return false;

            CurrentXp += amount;
            bool leveledUp = false;

            while (Level < MaxLevel && CurrentXp >= XpToNextLevel)
            {
                CurrentXp -= XpToNextLevel;
                Level++;
                UnspentStatPoints += PointsPerLevel;
                leveledUp = true;

                var d = GetDerived();
                CurrentHp = d.MaxHp;
                CurrentMana = d.MaxMana;
                CurrentStamina = MaxStamina;
                OnLevelUp?.Invoke(Level);
            }

            if (Level >= MaxLevel)
            {
                CurrentXp = 0;
            }

            OnStatsChanged?.Invoke();
            return leveledUp;
        }

        public SuggestedRole GetSuggestedRole(WeaponArchetype equippedWeapon, int supportSkillsEquipped = 0)
        {
            if (Vitality >= Strength + 4 && Vitality >= Intelligence + 4)
                return SuggestedRole.Tanker;

            if (Intelligence >= Strength + 3 && (supportSkillsEquipped >= 1 || equippedWeapon == WeaponArchetype.Staff))
            {
                if (supportSkillsEquipped >= 2 || Vitality >= Agility + 2)
                    return SuggestedRole.SupportHealer;
                return SuggestedRole.RangedDPS;
            }

            if (equippedWeapon == WeaponArchetype.Bow || (Agility >= Strength + 4 && equippedWeapon != WeaponArchetype.HeavyHammer))
                return SuggestedRole.RangedDPS;

            if (Strength >= Intelligence + 2 || equippedWeapon == WeaponArchetype.Sword ||
                equippedWeapon == WeaponArchetype.Spear || equippedWeapon == WeaponArchetype.HeavyHammer)
                return SuggestedRole.MeleeDPS;

            return SuggestedRole.Balanced;
        }

        public static string GetRoleLabelVi(SuggestedRole role)
        {
            return role switch
            {
                SuggestedRole.Tanker => "Đỡ Đòn (Tanker)",
                SuggestedRole.MeleeDPS => "Đấu Sĩ Cận Chiến",
                SuggestedRole.RangedDPS => "Xạ Thủ / Pháp Sư",
                SuggestedRole.SupportHealer => "Hỗ Trợ / Trị Liệu",
                _ => "Cân Bằng (Tân Thủ)"
            };
        }

        private static DerivedStatSnapshot ComputeDerived(
            int str, int intel, int agi, int vit, int luk, EquipmentStatBonus gear)
        {
            int maxHp = 100 + vit * 12 + gear.MaxHp;
            int maxMana = 60 + intel * 5;
            int physAtk = 8 + str * 2 + gear.PhysicalAtk;
            int magAtk = 6 + intel * 2 + gear.MagicAtk;
            int def = 5 + vit * 1 + gear.Defense;

            float atkSpeed = 1.0f + Mathf.Min(0.65f, agi * 0.003f);
            float moveSpeed = 1.0f + Mathf.Min(0.45f, agi * 0.0015f) + gear.MoveSpeedBonus;
            float dodge = Mathf.Min(BaseMaxDodgeChance, agi * 0.001f);
            float baseCrit = Mathf.Min(BaseMaxCritChance, 0.05f + luk * 0.0015f);
            float crit = Mathf.Min(TotalMaxCritChance, baseCrit + gear.CritBonus);
            float bonusDrop = Mathf.Min(0.50f, luk * 0.001f);

            return new DerivedStatSnapshot
            {
                MaxHp = maxHp,
                MaxMana = maxMana,
                PhysicalAtk = physAtk,
                MagicAtk = magAtk,
                Defense = def,
                AttackSpeedMultiplier = atkSpeed,
                MoveSpeedMultiplier = moveSpeed,
                DodgeChance = dodge,
                CritChance = crit,
                BonusDropChance = bonusDrop
            };
        }
    }
}
