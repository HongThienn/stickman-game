using System.Collections;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// AI cho Quái thường và Quái tinh anh:
    /// - Tuần tra quanh điểm spawn, đuổi theo người chơi trong phạm vi Aggro.
    /// - Có tín hiệu báo trước (Cam/Vàng có thể Parry, Đỏ bắt buộc né).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class EnemyAIController : EnemyBase
    {
        private Vector3 _homePos;
        private Transform _playerTransform;
        private float _attackCooldownTimer;
        private bool _isAttacking;
        private float _gravityVel;

        protected override void Awake()
        {
            base.Awake();
            _homePos = transform.position;
        }

        private void Start()
        {
            var p = FindFirstObjectByType<PlayerController>();
            if (p != null) _playerTransform = p.transform;
        }

        protected override void Update()
        {
            base.Update();
            if (_isDead || Tier == EnemyTier.Dummy)
            {
                if (_rig != null && Tier == EnemyTier.Dummy) _rig.UpdateProceduralAnimation(0f, Time.deltaTime);
                return;
            }

            float dt = Time.deltaTime;
            if (_cc != null && _cc.enabled)
            {
                if (_cc.isGrounded && _gravityVel < 0f) _gravityVel = -2f;
                _gravityVel -= 20f * dt;
                _cc.Move(Vector3.up * _gravityVel * dt);
            }

            if (_attackCooldownTimer > 0f) _attackCooldownTimer -= dt;

            if (_staggerTimer > 0f || _isAttacking || _playerTransform == null)
            {
                _rig?.UpdateProceduralAnimation(0f, dt);
                return;
            }

            float aggro = Definition != null ? Definition.AggroRange : 10f;
            float atkRange = Definition != null ? Definition.AttackRange : 2.1f;
            float moveSpd = (Definition != null ? Definition.MoveSpeed : 3.2f) * SlowMultiplier;

            float distToPlayer = Vector3.Distance(transform.position, _playerTransform.position);
            float speedNorm = 0f;

            if (distToPlayer <= aggro)
            {
                Vector3 dir = _playerTransform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * dt);
                }

                if (distToPlayer > atkRange)
                {
                    _cc.Move(dir.normalized * moveSpd * dt);
                    speedNorm = 0.8f;
                }
                else if (_attackCooldownTimer <= 0f)
                {
                    StartCoroutine(ExecuteAttackCoroutine());
                }
            }
            else
            {
                Vector3 toHome = _homePos - transform.position;
                toHome.y = 0f;
                if (toHome.magnitude > 1.5f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toHome), 6f * dt);
                    _cc.Move(toHome.normalized * (moveSpd * 0.65f) * dt);
                    speedNorm = 0.5f;
                }
            }

            _rig?.UpdateProceduralAnimation(speedNorm, dt);
        }

        private IEnumerator ExecuteAttackCoroutine()
        {
            _isAttacking = true;
            bool isEliteRed = Tier == EnemyTier.Elite && Random.value < 0.45f;
            AttackTelegraphType telegraph = isEliteRed ? AttackTelegraphType.UnparryableRed : AttackTelegraphType.ParryableYellow;

            // Telegraph phase so player can read & react
            Color warnCol = isEliteRed ? Color.red : new Color(1f, 0.8f, 0.1f);
            float hitRange = (Definition != null ? Definition.AttackRange : 2.1f) + (isEliteRed ? 1.2f : 0.6f);
            _rig?.TriggerFlash(warnCol, 0.48f);
            if (Tier == EnemyTier.Elite || isEliteRed)
            {
                SkillVFXFactory.SpawnGroundTelegraph(transform.position, hitRange, isEliteRed, 0.50f);
            }
            CombatFeelManager.EnsureInstance().SpawnFloatingText(
                transform.position + Vector3.up * 0.6f,
                isEliteRed ? "[!] NÉ ĐÒN ĐỎ!" : "[PARRY]",
                warnCol,
                18,
                0.55f);

            yield return new WaitForSeconds(0.50f);

            var session = GameSession.Instance;
            if (!_isDead && _staggerTimer <= 0f && (session == null || (!session.IsTransitioningScene && !session.IsPaused)))
            {
                _rig?.SetWeaponTrailActive(true);
                _rig?.TriggerPose(isEliteRed ? StickmanPoseState.HeavySlam : StickmanPoseState.Combo1, 0.35f);
                SkillVFXFactory.SpawnMeleeSlashArc(transform.position + Vector3.up * 1.0f, transform.forward, warnCol, isEliteRed ? 2.2f : 1.5f, 15f);

                if (_playerTransform != null && Vector3.Distance(transform.position, _playerTransform.position) <= hitRange)
                {
                    var combat = _playerTransform.GetComponent<CombatController>();
                    if (combat != null && combat.IsAlive)
                    {
                        int dmg = isEliteRed ? Mathf.RoundToInt(AttackPower * 1.45f) : AttackPower;
                        combat.ReceiveEnemyHit(dmg, telegraph, this);
                    }
                }
            }

            yield return new WaitForSeconds(0.28f);
            _rig?.SetWeaponTrailActive(false);
            _attackCooldownTimer = Definition != null ? Definition.AttackCooldown : 2.1f;
            _isAttacking = false;
        }
    }
}
