using System.Collections;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Boss đầu tiên: Thủ Vệ Bãi Tập.
    /// 3 kiểu tấn công dễ đọc theo kịch bản:
    /// 1) Đòn quét rộng (báo đỏ -> né sang bên)
    /// 2) Đòn đập nặng báo trước (báo vàng -> né hoặc Perfect Parry phản công)
    /// 3) Khoảng hở hồi sức sau đòn nặng để người chơi tung combo & skill.
    /// Dưới 40% HP tăng nhịp độ (+25% tốc độ), giữ nguyên pattern để kiểm chứng kỹ năng.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class BossThuVeController : EnemyBase
    {
        public float ArenaRadius = 15f;
        private Vector3 _arenaCenter;
        private Transform _playerTransform;
        private bool _isExecutingPattern;
        private float _patternCooldown = 1.2f;
        private bool _phase2Enraged;
        private float _gravityVel;
        private int _patternIndex;

        public bool IsPlayerInArena => _playerTransform != null && Vector3.Distance(_arenaCenter, _playerTransform.position) <= ArenaRadius;

        protected override void Awake()
        {
            base.Awake();
            _arenaCenter = transform.position;
        }

        private void Start()
        {
            var p = FindFirstObjectByType<PlayerController>();
            if (p != null) _playerTransform = p.transform;
        }

        protected override void Update()
        {
            base.Update();
            if (_isDead) return;

            float dt = Time.deltaTime;
            if (_cc != null && _cc.enabled)
            {
                if (_cc.isGrounded && _gravityVel < 0f) _gravityVel = -2f;
                _gravityVel -= 20f * dt;
                _cc.Move(Vector3.up * _gravityVel * dt);
            }

            if (!_phase2Enraged && CurrentHp > 0 && CurrentHp <= MaxHp * 0.4f)
            {
                _phase2Enraged = true;
                GameAudioManager.EnsureInstance().PlayBossRoar();
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position + Vector3.up * 1.2f, "CUỒNG NỘ! (<40% HP)", new Color(1f, 0.3f, 0.1f), 28, 1.5f);
                SkillVFXFactory.SpawnSkillVfx(SkillVisualStyle.DashShockwave, ElementType.Kim, transform.position, transform.forward, 4.0f);
            }

            if (_staggerTimer > 0f || _isExecutingPattern || _playerTransform == null)
            {
                _rig?.UpdateProceduralAnimation(0f, dt);
                return;
            }

            if (!IsPlayerInArena)
            {
                _rig?.UpdateProceduralAnimation(0f, dt);
                return;
            }

            if (_patternCooldown > 0f) _patternCooldown -= dt;

            Vector3 dir = _playerTransform.position - transform.position;
            dir.y = 0f;
            float dist = dir.magnitude;
            if (dir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * dt);
            }

            float spd = (Definition != null ? Definition.MoveSpeed : 3.6f) * SlowMultiplier * (_phase2Enraged ? 1.25f : 1.0f);
            if (dist > 3.2f)
            {
                _cc.Move(dir.normalized * spd * dt);
                _rig?.UpdateProceduralAnimation(0.9f, dt);
            }
            else
            {
                _rig?.UpdateProceduralAnimation(0f, dt);
                if (_patternCooldown <= 0f)
                {
                    StartCoroutine(RunBossPatternCoroutine());
                }
            }
        }

        private IEnumerator RunBossPatternCoroutine()
        {
            _isExecutingPattern = true;
            float tempo = _phase2Enraged ? 0.78f : 1.0f;

            // Alternate: Sweep (Unparryable dodge) -> Heavy Slam (Parryable + Recovery Window)
            bool isSweep = (_patternIndex % 2 == 0);
            _patternIndex++;

            if (isSweep)
            {
                // Move 1: Đòn quét rộng (Đỏ - né sang bên)
                _rig?.TriggerFlash(Color.red, 0.55f * tempo);
                SkillVFXFactory.SpawnGroundTelegraph(transform.position, 4.3f, true, 0.58f * tempo);
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position + Vector3.up * 1.0f, "[NÉ!] QUÉT RỘNG", Color.red, 22, 0.7f);
                yield return new WaitForSeconds(0.58f * tempo);

                var session = GameSession.Instance;
                if (!_isDead && _staggerTimer <= 0f && (session == null || (!session.IsTransitioningScene && !session.IsPaused)))
                {
                    _rig?.SetWeaponTrailActive(true);
                    _rig?.TriggerPose(StickmanPoseState.Combo2, 0.4f);
                    SkillVFXFactory.SpawnMeleeSlashArc(transform.position + Vector3.up * 1.1f, transform.forward, Color.red, 3.8f, 5f);

                    var combat = _playerTransform != null ? _playerTransform.GetComponent<CombatController>() : null;
                    if (combat != null && combat.IsAlive && Vector3.Distance(transform.position, _playerTransform.position) <= 4.3f)
                    {
                        combat.ReceiveEnemyHit(AttackPower, AttackTelegraphType.UnparryableRed, this);
                    }
                }
                yield return new WaitForSeconds(0.35f);
                _rig?.SetWeaponTrailActive(false);
                _patternCooldown = 1.1f * tempo;
            }
            else
            {
                // Move 2: Đòn đập nặng báo trước (Vàng - có thể né hoặc Perfect Parry!)
                _rig?.TriggerFlash(new Color(1f, 0.85f, 0.1f), 0.72f * tempo);
                SkillVFXFactory.SpawnGroundTelegraph(transform.position, 4.6f, false, 0.74f * tempo);
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position + Vector3.up * 1.0f, "[PARRY / NÉ!] ĐẬP NẶNG", new Color(1f, 0.85f, 0.1f), 23, 0.85f);
                yield return new WaitForSeconds(0.74f * tempo);

                var session = GameSession.Instance;
                if (!_isDead && _staggerTimer <= 0f && (session == null || (!session.IsTransitioningScene && !session.IsPaused)))
                {
                    _rig?.SetWeaponTrailActive(true);
                    _rig?.TriggerPose(StickmanPoseState.HeavySlam, 0.5f);
                    SkillVFXFactory.SpawnSkillVfx(SkillVisualStyle.DashShockwave, ElementType.Tho, transform.position + transform.forward * 1.5f, transform.forward, 2.8f);
                    CombatFeelManager.EnsureInstance().TriggerCameraShake(0.24f, 0.25f);

                    var combat = _playerTransform != null ? _playerTransform.GetComponent<CombatController>() : null;
                    if (combat != null && combat.IsAlive && Vector3.Distance(transform.position, _playerTransform.position) <= 4.6f)
                    {
                        combat.ReceiveEnemyHit(Mathf.RoundToInt(AttackPower * 1.5f), AttackTelegraphType.ParryableYellow, this);
                    }
                }

                _rig?.SetWeaponTrailActive(false);

                // Move 3: Khoảng hở hồi sức rõ ràng cho người chơi tung combo & skill
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position + Vector3.up * 1.0f, "[CƠ HỘI PHẢN ĐÒN!]", new Color(0.4f, 1f, 0.6f), 20, 1.3f);
                yield return new WaitForSeconds(1.65f * tempo);
                _patternCooldown = 0.8f * tempo;
            }

            _isExecutingPattern = false;
        }

        protected override void Die()
        {
            if (_isDead) return;
            SkillVFXFactory.SpawnSkillVfx(SkillVisualStyle.LightCirclePillar, ElementType.Quang, transform.position, transform.forward, 3.6f);
            SkillVFXFactory.SpawnHitSparks(transform.position + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.25f), 28);
            GameAudioManager.EnsureInstance().PlayBossRoar();
            base.Die();
            GameSession.Instance?.RecordBossDefeated();
        }
    }
}
