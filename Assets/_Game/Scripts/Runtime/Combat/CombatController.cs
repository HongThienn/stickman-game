using System.Collections.Generic;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Xử lý toàn bộ Combat người chơi:
    /// - Combo 3 đòn (LMB), Đòn nặng (RMB)
    /// - Đỡ đòn (giữ F) & Perfect Parry phản công (nhấn F trong 0.22s trước khi trúng đòn -> Hitstop + 1.5x sát thương)
    /// - 4 Ô Kỹ năng chủ động (1-4) + Cộng hưởng nguyên tố
    /// - Uống thuốc hồi phục (Q)
    /// </summary>
    public class CombatController : MonoBehaviour, IDamageable
    {
        public float PerfectParryWindow = 0.22f;
        public float CounterWindowDuration = 1.6f;

        private StickmanVisualRig _rig;
        private PlayerController _player;
        private LockOnSystem _lockOn;

        private int _comboStep = 0;
        private float _comboResetTimer = 0f;
        private float _attackCooldown = 0f;
        private float _movementLockTimer = 0f;

        private bool _isBlocking = false;
        private bool _uiBlockHeld = false;
        private float _blockStartTime = -10f;
        private float _counterReadyTimer = 0f;
        private int _activeShieldAmount = 0;
        private float _shieldTimer = 0f;

        private readonly float[] _skillCooldowns = new float[SkillLoadout.MaxEquippedSlots];

        public bool IsMovementLocked => _movementLockTimer > 0f;
        public bool IsBlocking => _isBlocking;
        public bool IsCounterReady => _counterReadyTimer > 0f;
        public int ActiveShield => _activeShieldAmount;

        // IDamageable
        public bool IsAlive
        {
            get
            {
                var s = GameSession.Instance?.Stats;
                return s != null && s.CurrentHp > 0;
            }
        }
        public ElementType Element => GameSession.Instance != null ? GameSession.Instance.GetEquippedWeaponElement() : ElementType.None;
        public int Defense => GameSession.Instance?.Stats != null ? GameSession.Instance.Stats.GetDerived().Defense : 5;
        public Transform Transform => transform;

        private void Awake()
        {
            _rig = GetComponent<StickmanVisualRig>();
            _player = GetComponent<PlayerController>();
            _lockOn = GetComponent<LockOnSystem>();
        }

        private void Update()
        {
            var session = GameSession.Instance;
            if (session == null || session.Stats == null || !IsAlive || session.IsPaused || session.IsTransitioningScene) return;

            float dt = Time.deltaTime;
            if (_attackCooldown > 0f) _attackCooldown -= dt;
            if (_movementLockTimer > 0f) _movementLockTimer -= dt;
            if (_counterReadyTimer > 0f) _counterReadyTimer -= dt;
            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= dt;
                if (_comboResetTimer <= 0f) _comboStep = 0;
            }
            if (_shieldTimer > 0f)
            {
                _shieldTimer -= dt;
                if (_shieldTimer <= 0f) _activeShieldAmount = 0;
            }

            for (int i = 0; i < _skillCooldowns.Length; i++)
            {
                if (_skillCooldowns[i] > 0f) _skillCooldowns[i] = Mathf.Max(0f, _skillCooldowns[i] - dt);
            }

            // Block / Parry input (F)
            if (PlayerInputReader.GetBlockPressed())
            {
                _blockStartTime = Time.time;
            }
            _isBlocking = (PlayerInputReader.GetBlockHeld() || _uiBlockHeld) && _attackCooldown <= 0.05f;
            if (_isBlocking)
            {
                _rig.TriggerPose(StickmanPoseState.Block, 0.15f);
            }

            // Light Attack / Combo (LMB)
            if (PlayerInputReader.GetLightAttackPressed() && _attackCooldown <= 0f && !_isBlocking)
            {
                PerformLightAttack();
            }

            // Heavy Attack (RMB)
            if (PlayerInputReader.GetHeavyAttackPressed() && _attackCooldown <= 0f && !_isBlocking)
            {
                PerformHeavyAttack();
            }

            // Active Skills (1-4)
            int skillSlot = PlayerInputReader.GetSkillSlotPressed();
            if (skillSlot >= 0 && _attackCooldown <= 0.1f)
            {
                TryCastSkillSlot(skillSlot);
            }

            // Quick Potion (Q)
            if (PlayerInputReader.GetPotionPressed())
            {
                TryUseHealingPotion();
            }
        }

        public float GetSkillRemainingCooldown(int slot)
        {
            if (slot < 0 || slot >= _skillCooldowns.Length) return 0f;
            return _skillCooldowns[slot];
        }

        public void TriggerLightAttackFromUI()
        {
            if (_attackCooldown <= 0f && !_isBlocking && IsAlive) PerformLightAttack();
        }

        public void TriggerHeavyAttackFromUI()
        {
            if (_attackCooldown <= 0f && !_isBlocking && IsAlive) PerformHeavyAttack();
        }

        public void TriggerBlockFromUI(bool active)
        {
            if (active && !_uiBlockHeld) _blockStartTime = Time.time;
            _uiBlockHeld = active;
        }

        private void OrientTowardLockOn()
        {
            if (_lockOn != null && _lockOn.CurrentTarget != null)
            {
                _player.FaceTarget(_lockOn.CurrentTarget.position, 1.0f);
            }
        }

        private void PerformLightAttack()
        {
            var session = GameSession.Instance;
            var derived = session.Stats.GetDerived();
            var wpnType = session.GetEquippedWeaponArchetype();
            var wpnElem = session.GetEquippedWeaponElement();

            OrientTowardLockOn();

            bool isCounter = _counterReadyTimer > 0f;
            if (isCounter) _counterReadyTimer = 0f;

            _comboStep = (_comboStep % 3) + 1;
            _comboResetTimer = 1.15f;

            float baseSwingCd = wpnType == WeaponArchetype.HeavyHammer ? 0.48f : (wpnType == WeaponArchetype.Spear ? 0.34f : 0.30f);
            _attackCooldown = baseSwingCd / derived.AttackSpeedMultiplier;
            _movementLockTimer = _attackCooldown * 0.55f;

            StickmanPoseState pose = isCounter
                ? StickmanPoseState.ParryCounter
                : (_comboStep == 1 ? StickmanPoseState.Combo1 : (_comboStep == 2 ? StickmanPoseState.Combo2 : StickmanPoseState.Combo3));

            _rig.SetWeaponTrailActive(true);
            _rig.TriggerPose(pose, _attackCooldown + 0.08f);
            GameAudioManager.EnsureInstance().PlaySwing(false);

            float reach = wpnType == WeaponArchetype.Spear ? 3.6f : (wpnType == WeaponArchetype.HeavyHammer ? 3.2f : 2.7f);
            float radius = _comboStep == 3 ? 2.4f : 1.9f;
            int baseSkillDmg = _comboStep == 3 ? 14 : 9;
            float tilt = _comboStep == 1 ? 22f : (_comboStep == 2 ? -24f : 0f);

            Color vfxCol = wpnElem == ElementType.None ? session.AccentColor : wpnElem.GetElementColor();
            SkillVFXFactory.SpawnMeleeSlashArc(transform.position + Vector3.up * 1.1f, transform.forward, vfxCol, radius * 0.9f, tilt);

            int hitCount = DealMeleeConeDamage(baseSkillDmg, wpnElem, reach, radius, isCounter, _comboStep == 3 ? 5.5f : 2.5f);
            if (hitCount > 0)
            {
                session.Quests?.ReportProgress(QuestObjectiveType.HitDummyCombo, "dummy", 1, session.Stats, session.Inventory, session.Skills);
                if (isCounter)
                {
                    CombatFeelManager.EnsureInstance().TriggerHitstop(0.06f);
                    CombatFeelManager.EnsureInstance().TriggerCameraShake(0.18f, 0.16f);
                }
                else if (_comboStep == 3)
                {
                    CombatFeelManager.EnsureInstance().TriggerHitstop(0.04f);
                }
            }
        }

        private void PerformHeavyAttack()
        {
            var session = GameSession.Instance;
            if (session.Stats.CurrentStamina < 15f)
            {
                session.NotifyToast("Không đủ Thể lực cho đòn nặng!");
                return;
            }
            session.Stats.CurrentStamina -= 15f;
            OrientTowardLockOn();

            bool isCounter = _counterReadyTimer > 0f;
            if (isCounter) _counterReadyTimer = 0f;

            var derived = session.Stats.GetDerived();
            var wpnElem = session.GetEquippedWeaponElement();

            _attackCooldown = 0.62f / derived.AttackSpeedMultiplier;
            _movementLockTimer = 0.38f;
            _comboStep = 0;

            _rig.SetWeaponTrailActive(true);
            _rig.TriggerPose(StickmanPoseState.HeavySlam, 0.5f);
            GameAudioManager.EnsureInstance().PlaySwing(true);

            Color vfxCol = wpnElem == ElementType.None ? new Color(1f, 0.65f, 0.2f) : wpnElem.GetElementColor();
            SkillVFXFactory.SpawnMeleeSlashArc(transform.position + Vector3.up * 0.8f, transform.forward, vfxCol, 2.5f, 0f);

            int hitCount = DealMeleeConeDamage(22, wpnElem, 3.3f, 2.6f, isCounter, 8.0f);
            if (hitCount > 0)
            {
                CombatFeelManager.EnsureInstance().TriggerHitstop(0.065f);
                CombatFeelManager.EnsureInstance().TriggerCameraShake(0.22f, 0.22f);
                session.Quests?.ReportProgress(QuestObjectiveType.HitDummyCombo, "dummy", 1, session.Stats, session.Inventory, session.Skills);
            }
        }

        private int DealMeleeConeDamage(int baseSkillDamage, ElementType skillElem, float range, float radius, bool isCounter, float knockback)
        {
            var session = GameSession.Instance;
            var derived = session.Stats.GetDerived();
            var wpnElem = session.GetEquippedWeaponElement();
            int wpnDmg = session.GetEquippedWeaponDamage();
            bool isMagicWeapon = session.GetEquippedWeaponArchetype() == WeaponArchetype.Staff;

            Vector3 hitCenter = transform.position + transform.forward * (range * 0.55f) + Vector3.up * 1.0f;
            var targets = FindDamageablesInRadius(hitCenter, radius);

            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                var input = new DamageInput
                {
                    SkillBaseDamage = baseSkillDamage,
                    WeaponDamage = wpnDmg,
                    AttackerStatPower = isMagicWeapon ? derived.MagicAtk : derived.PhysicalAtk,
                    WeaponElement = wpnElem,
                    SkillElement = skillElem,
                    TargetElement = t.Element,
                    TargetDefense = t.Defense,
                    CritChance = derived.CritChance,
                    CritMultiplier = 1.6f,
                    IsCounterAttack = isCounter,
                    IsPhysical = !isMagicWeapon
                };

                var dmg = DamageCalculator.Calculate(input, session.Database != null ? session.Database.ElementMatrix : null);
                Vector3 kbDir = (t.Transform.position - transform.position).normalized;
                kbDir.y = 0f;
                t.ReceiveDamage(dmg, skillElem != ElementType.None ? skillElem : wpnElem, StatusEffectType.None, kbDir, knockback);
                SkillVFXFactory.SpawnHitSparks(t.Transform.position + Vector3.up * 1.1f, (wpnElem == ElementType.None ? Color.white : wpnElem.GetElementColor()), 10);
            }
            return targets.Count;
        }

        public bool TryCastSkillSlot(int slotIndex)
        {
            var session = GameSession.Instance;
            if (session == null || session.Database == null || session.Skills == null) return false;
            if (slotIndex < 0 || slotIndex >= SkillLoadout.MaxEquippedSlots) return false;

            if (_skillCooldowns[slotIndex] > 0f)
            {
                GameAudioManager.EnsureInstance().PlayUiDenied();
                session.NotifyToast($"Kỹ năng đang hồi ({_skillCooldowns[slotIndex]:0.1f}s)");
                return false;
            }

            string skillId = session.Skills.GetEquippedSkillId(slotIndex);
            var skill = session.Database.GetSkill(skillId);
            if (skill == null) return false;

            if (session.Stats.CurrentMana < skill.ManaCost)
            {
                GameAudioManager.EnsureInstance().PlayUiDenied();
                session.NotifyToast($"Không đủ Mana ({session.Stats.CurrentMana}/{skill.ManaCost})");
                return false;
            }

            session.Stats.CurrentMana -= skill.ManaCost;
            _skillCooldowns[slotIndex] = skill.Cooldown;
            _attackCooldown = 0.35f;
            _movementLockTimer = 0.22f;

            OrientTowardLockOn();
            _rig.TriggerPose(StickmanPoseState.CastSkill, 0.42f);
            GameAudioManager.EnsureInstance().PlaySkill(skill.Element);

            int rank = session.Skills.GetSkillRank(skillId);
            var derived = session.Stats.GetDerived();

            // Mobility dash for DashShockwave
            if (skill.VisualStyle == SkillVisualStyle.DashShockwave && TryGetComponent<CharacterController>(out var cc))
            {
                cc.Move(transform.forward * 4.5f);
            }

            // Heal & Shield
            int heal = skill.GetHealAtRank(rank);
            if (heal > 0)
            {
                session.Stats.CurrentHp = Mathf.Min(derived.MaxHp, session.Stats.CurrentHp + heal);
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position, $"+{heal} HP", new Color(0.35f, 1f, 0.55f), 26);
            }
            int shield = skill.GetShieldAtRank(rank);
            if (shield > 0)
            {
                _activeShieldAmount = shield;
                _shieldTimer = 6.0f;
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position, $"+{shield} Khiên", new Color(1f, 0.92f, 0.4f), 24);
            }

            // Spawn 3D VFX
            SkillVFXFactory.SpawnSkillVfx(skill.VisualStyle, skill.Element, transform.position, transform.forward, skill.Radius);

            // Damage enemies
            int skillDmg = skill.GetDamageAtRank(rank);
            if (skillDmg > 0)
            {
                Vector3 center = skill.VisualStyle == SkillVisualStyle.ElementalBeam
                    ? transform.position + transform.forward * (skill.Range * 0.55f)
                    : (skill.VisualStyle == SkillVisualStyle.GravityVortex ? transform.position + transform.forward * 4.5f : transform.position + transform.forward * 1.4f);

                float hitRad = skill.VisualStyle == SkillVisualStyle.ElementalBeam ? Mathf.Max(skill.Radius, 4.2f) : skill.Radius + 0.8f;
                var targets = FindDamageablesInRadius(center, hitRad);

                var wpnElem = session.GetEquippedWeaponElement();
                int wpnDmg = session.GetEquippedWeaponDamage();

                for (int i = 0; i < targets.Count; i++)
                {
                    var t = targets[i];
                    var input = new DamageInput
                    {
                        SkillBaseDamage = skillDmg,
                        WeaponDamage = wpnDmg,
                        AttackerStatPower = skill.IsPhysical ? derived.PhysicalAtk : derived.MagicAtk,
                        WeaponElement = wpnElem,
                        SkillElement = skill.Element,
                        TargetElement = t.Element,
                        TargetDefense = t.Defense,
                        CritChance = derived.CritChance,
                        CritMultiplier = 1.65f,
                        IsCounterAttack = false,
                        IsPhysical = skill.IsPhysical
                    };

                    var dmg = DamageCalculator.Calculate(input, session.Database.ElementMatrix);
                    Vector3 kbDir = skill.VisualStyle == SkillVisualStyle.GravityVortex
                        ? (center - t.Transform.position).normalized
                        : (t.Transform.position - transform.position).normalized;
                    kbDir.y = 0f;
                    t.ReceiveDamage(dmg, skill.Element, skill.StatusEffect, kbDir, 5.5f);
                }

                if (targets.Count > 0)
                {
                    CombatFeelManager.EnsureInstance().TriggerHitstop(0.05f);
                }
            }

            return true;
        }

        public bool TryUseHealingPotion()
        {
            var session = GameSession.Instance;
            if (session == null || session.Inventory == null) return false;

            var potion = session.Inventory.FindFirstById("con_hp_alchemy") ?? session.Inventory.FindFirstById("con_hp_small");
            if (potion == null || potion.Definition == null)
            {
                session.NotifyToast("Hết thuốc hồi phục trong túi!");
                return false;
            }

            var derived = session.Stats.GetDerived();
            session.Inventory.RemoveMaterial(potion.Definition.ItemId, 1);
            int healHp = Mathf.Max(40, potion.Definition.HealHpAmount);
            int healMp = potion.Definition.HealMpAmount;
            session.Stats.CurrentHp = Mathf.Min(derived.MaxHp, session.Stats.CurrentHp + healHp);
            session.Stats.CurrentMana = Mathf.Min(derived.MaxMana, session.Stats.CurrentMana + healMp);

            CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position, $"+{healHp} HP", new Color(0.35f, 1f, 0.5f), 25);
            GameAudioManager.EnsureInstance().PlaySkill(ElementType.Thuy);
            SkillVFXFactory.SpawnHitSparks(transform.position + Vector3.up * 1.0f, new Color(0.35f, 1f, 0.55f), 12);
            return true;
        }

        private List<IDamageable> FindDamageablesInRadius(Vector3 center, float radius)
        {
            var results = new List<IDamageable>();
            var cols = Physics.OverlapSphere(center, radius);
            var seen = new HashSet<IDamageable>();

            for (int i = 0; i < cols.Length; i++)
            {
                var d = cols[i].GetComponentInParent<IDamageable>();
                if (d == null || !d.IsAlive || ReferenceEquals(d, this) || !seen.Add(d)) continue;
                results.Add(d);
            }
            return results;
        }

        public void ReceiveDamage(DamageBreakdown breakdown, ElementType attackElement, StatusEffectType statusEffect, Vector3 knockbackDir, float knockbackForce)
        {
            ReceiveEnemyHit(breakdown.FinalDamage, AttackTelegraphType.Normal, null);
        }

        public void ReceiveEnemyHit(int rawEnemyDamage, AttackTelegraphType telegraphType, EnemyBase attacker)
        {
            var session = GameSession.Instance;
            if (session == null || session.Stats == null || !IsAlive || session.IsTransitioningScene || session.IsPaused) return;

            // 1) Active dodge i-frame
            if (_player != null && _player.IsInvulnerable)
            {
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position, "NÉ ĐÒN!", new Color(0.45f, 0.92f, 1f), 24);
                session.Quests?.ReportProgress(QuestObjectiveType.PerformDefenseMoves, "dodge", 1, session.Stats, session.Inventory, session.Skills);
                return;
            }

            // 2) Perfect Parry (F pressed within 0.22s on parryable/normal hit)
            if (_isBlocking && telegraphType != AttackTelegraphType.UnparryableRed && (Time.time - _blockStartTime) <= PerfectParryWindow)
            {
                _counterReadyTimer = CounterWindowDuration;
                GameAudioManager.EnsureInstance().PlayParry();
                CombatFeelManager.EnsureInstance().TriggerHitstop(0.08f);
                CombatFeelManager.EnsureInstance().TriggerCameraShake(0.20f, 0.20f);
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position, "PHẢN CÔNG HOÀN HẢO!", new Color(1f, 0.88f, 0.2f), 28);
                SkillVFXFactory.SpawnHitSparks(transform.position + Vector3.up * 1.1f, new Color(1f, 0.88f, 0.2f), 18);
                _rig.TriggerFlash(Color.yellow, 0.16f);

                if (attacker != null) attacker.ApplyStagger(1.8f);
                session.Quests?.ReportProgress(QuestObjectiveType.PerformDefenseMoves, "parry", 1, session.Stats, session.Inventory, session.Skills);
                return;
            }

            // 3) Passive Agility dodge roll
            var derived = session.Stats.GetDerived();
            if (Random.value < derived.DodgeChance)
            {
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position, "NÉ TRÁNH!", new Color(0.6f, 1f, 0.9f), 22);
                return;
            }

            // 4) Block mitigation
            float dmgFloat = rawEnemyDamage * (100f / (100f + derived.Defense));
            if (_isBlocking && telegraphType != AttackTelegraphType.UnparryableRed)
            {
                dmgFloat *= 0.35f;
                session.Quests?.ReportProgress(QuestObjectiveType.PerformDefenseMoves, "block", 1, session.Stats, session.Inventory, session.Skills);
            }

            int dmg = Mathf.Max(1, Mathf.RoundToInt(dmgFloat));

            // Absorb with shield first
            if (_activeShieldAmount > 0)
            {
                int absorbed = Mathf.Min(_activeShieldAmount, dmg);
                _activeShieldAmount -= absorbed;
                dmg -= absorbed;
            }

            if (dmg > 0)
            {
                session.Stats.CurrentHp = Mathf.Max(0, session.Stats.CurrentHp - dmg);
                GameAudioManager.EnsureInstance().PlayPlayerHurt();
                _rig.TriggerFlash(Color.red, 0.14f);
                _rig.TriggerPose(StickmanPoseState.HitReact, 0.2f);
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position, $"-{dmg}", new Color(1f, 0.3f, 0.3f), 24);
            }
            else
            {
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position, "ĐỠ KHIÊN!", new Color(1f, 0.92f, 0.45f), 22);
            }

            if (session.Stats.CurrentHp <= 0)
            {
                _rig.TriggerPose(StickmanPoseState.Death, 1.0f);
                GameAudioManager.EnsureInstance().PlayDefeat();
                session.TriggerPlayerDefeated();
            }
        }
    }
}
