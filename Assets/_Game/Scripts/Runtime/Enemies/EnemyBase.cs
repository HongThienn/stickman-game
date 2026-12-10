using System;
using System.Collections;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Lớp nền chung cho Bao tập, Quái thường, Quái tinh anh và Boss.
    /// Xử lý HP, hiệu ứng nguyên tố (Thiêu đốt/Độc/Làm chậm), choáng khi bị Parry và rơi đồ theo LootRoller.
    /// </summary>
    public class EnemyBase : MonoBehaviour, IDamageable
    {
        public EnemyDefinitionSO Definition;
        public string RuntimeEnemyId = "mob_slime";
        public string DisplayName = "Quái Tinh Thể";
        public EnemyTier Tier = EnemyTier.Normal;
        public ElementType EnemyElement = ElementType.Kim;
        public int MaxHp = 90;
        public int CurrentHp = 90;
        public int AttackPower = 12;
        public int EnemyDefense = 5;
        public int XpReward = 25;
        public LootTableSO LootTable;

        protected StickmanVisualRig _rig;
        protected CharacterController _cc;
        protected float _staggerTimer;
        protected float _slowTimer;
        protected float _burnTimer;
        protected float _burnTickAccum;
        protected Vector3 _knockbackVel;
        protected bool _isDead;

        public bool IsAlive => !_isDead && (Tier == EnemyTier.Dummy || CurrentHp > 0);
        public ElementType Element => Definition != null ? Definition.Element : EnemyElement;
        public int Defense => Definition != null ? Definition.Defense : EnemyDefense;
        public Transform Transform => transform;

        public float SlowMultiplier => _slowTimer > 0f ? 0.55f : 1.0f;

        public event Action<EnemyBase> OnDied;

        protected virtual void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _rig = GetComponent<StickmanVisualRig>();
            _rig?.BuildRig();
            ApplyDefinition();
        }

        public void ApplyDefinition()
        {
            if (Definition == null) return;
            RuntimeEnemyId = Definition.EnemyId;
            DisplayName = Definition.DisplayName;
            Tier = Definition.Tier;
            EnemyElement = Definition.Element;
            MaxHp = Definition.MaxHp;
            CurrentHp = MaxHp;
            AttackPower = Definition.AttackPower;
            EnemyDefense = Definition.Defense;
            XpReward = Definition.XpReward;
            LootTable = Definition.LootTable;

            transform.localScale = Vector3.one * Mathf.Max(0.75f, Definition.VisualScale);
            if (_rig != null)
            {
                _rig.SetColors(Definition.PrimaryColor, Definition.Element.GetElementColor());
                _rig.EquipWeaponVisual(Tier == EnemyTier.Boss ? WeaponArchetype.HeavyHammer : (Tier == EnemyTier.Elite ? WeaponArchetype.Spear : WeaponArchetype.Sword), Definition.Element);
            }
        }

        protected virtual void Update()
        {
            if (_isDead) return;
            float dt = Time.deltaTime;

            if (_staggerTimer > 0f) _staggerTimer -= dt;
            if (_slowTimer > 0f) _slowTimer -= dt;

            if (_burnTimer > 0f)
            {
                _burnTimer -= dt;
                _burnTickAccum += dt;
                if (_burnTickAccum >= 1.0f)
                {
                    _burnTickAccum = 0f;
                    int dotDmg = Mathf.Max(3, Mathf.RoundToInt(MaxHp * 0.03f));
                    ApplyRawHpLoss(dotDmg, new Color(1f, 0.45f, 0.15f), "DOT");
                }
            }

            if (_knockbackVel.sqrMagnitude > 0.05f && _cc != null && Tier != EnemyTier.Dummy)
            {
                _cc.Move(_knockbackVel * dt);
                _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, 9f * dt);
            }
        }

        public void ApplyStagger(float duration)
        {
            if (Tier == EnemyTier.Dummy) return;
            _staggerTimer = Mathf.Max(_staggerTimer, duration);
            if (_rig != null) _rig.TriggerPose(StickmanPoseState.HitReact, duration);
        }

        public virtual void ReceiveDamage(DamageBreakdown breakdown, ElementType attackElement, StatusEffectType statusEffect, Vector3 knockbackDir, float knockbackForce)
        {
            if (_isDead) return;

            CombatFeelManager.EnsureInstance().SpawnDamageNumber(transform.position, breakdown, attackElement);
            GameAudioManager.EnsureInstance().PlayHit(breakdown.IsCrit || breakdown.IsCounterAttack);
            if (_rig != null)
            {
                _rig.TriggerFlash(Color.white, 0.10f);
                if (Tier != EnemyTier.Boss) _rig.TriggerPose(StickmanPoseState.HitReact, 0.18f);
            }

            if (Tier != EnemyTier.Dummy && knockbackForce > 0.1f)
            {
                float resist = Tier == EnemyTier.Boss ? 0.25f : (Tier == EnemyTier.Elite ? 0.55f : 1.0f);
                _knockbackVel = knockbackDir.normalized * knockbackForce * resist;
            }

            // Status effects from elements
            if (statusEffect == StatusEffectType.Burn || statusEffect == StatusEffectType.Poison)
            {
                _burnTimer = 4.0f;
            }
            else if (statusEffect == StatusEffectType.Slow)
            {
                _slowTimer = 3.5f;
            }
            else if (statusEffect == StatusEffectType.Stun && Tier != EnemyTier.Boss)
            {
                ApplyStagger(0.8f);
            }

            if (Tier == EnemyTier.Dummy)
            {
                CurrentHp = MaxHp;
                return;
            }

            CurrentHp = Mathf.Max(0, CurrentHp - breakdown.FinalDamage);
            if (CurrentHp <= 0)
            {
                Die();
            }
        }

        protected void ApplyRawHpLoss(int amount, Color color, string tag)
        {
            if (_isDead || Tier == EnemyTier.Dummy) return;
            CurrentHp = Mathf.Max(0, CurrentHp - amount);
            CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position, $"{tag} -{amount}", color, 19);
            if (CurrentHp <= 0) Die();
        }

        protected virtual void Die()
        {
            if (_isDead) return;
            _isDead = true;

            if (_rig != null) _rig.TriggerPose(StickmanPoseState.Death, 1.0f);
            if (_cc != null) _cc.enabled = false;

            var session = GameSession.Instance;
            if (session != null && session.Stats != null)
            {
                session.Stats.AddExperience(XpReward);
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position + Vector3.up * 0.6f, $"+{XpReward} XP", new Color(0.75f, 0.55f, 1f), 22);

                // Roll loot using LootRoller (guaranteed 100% + Luck bonus + k cap)
                if (LootTable != null)
                {
                    var drops = LootRoller.Roll(LootTable, session.Stats.GetDerived().BonusDropChance);
                    for (int i = 0; i < drops.Count; i++)
                    {
                        Vector3 offset = new Vector3(Mathf.Cos(i * 2.1f) * 1.1f, 0.4f, Mathf.Sin(i * 2.1f) * 1.1f);
                        LootPickup.Spawn(transform.position + offset, drops[i].Item, drops[i].Quantity);
                    }
                }

                // Quest tracking
                if (Tier == EnemyTier.Normal)
                    session.Quests?.ReportProgress(QuestObjectiveType.KillEnemyType, RuntimeEnemyId, 1, session.Stats, session.Inventory, session.Skills);
                else if (Tier == EnemyTier.Elite)
                    session.Quests?.ReportProgress(QuestObjectiveType.KillElite, RuntimeEnemyId, 1, session.Stats, session.Inventory, session.Skills);
                else if (Tier == EnemyTier.Boss)
                    session.Quests?.ReportProgress(QuestObjectiveType.KillBoss, RuntimeEnemyId, 1, session.Stats, session.Inventory, session.Skills);
            }

            OnDied?.Invoke(this);
            StartCoroutine(DespawnCoroutine());
        }

        private IEnumerator DespawnCoroutine()
        {
            yield return new WaitForSeconds(1.1f);
            Destroy(gameObject);
        }
    }
}
