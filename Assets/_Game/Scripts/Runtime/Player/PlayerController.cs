using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float BaseMoveSpeed = 6.2f;
        public float SprintMultiplier = 1.42f;
        public float DodgeDistance = 5.4f;
        public float DodgeDuration = 0.28f;
        public float DodgeStaminaCost = 22f;
        public float Gravity = -22f;

        private CharacterController _cc;
        private StickmanVisualRig _rig;
        private ThirdPersonCameraController _cam;
        private CombatController _combat;
        private LockOnSystem _lockOn;

        private Vector3 _velocity;
        private bool _isDodging;
        private float _dodgeTimer;
        private Vector3 _dodgeDir;
        private float _dodgeCooldown;

        public static PlayerController ActivePlayer { get; private set; }

        public bool IsDodging => _isDodging;
        public bool IsInvulnerable => _isDodging && _dodgeTimer > 0.03f;

        private void Awake()
        {
            ActivePlayer = this;
            _cc = GetComponent<CharacterController>();
            _rig = GetComponent<StickmanVisualRig>() ?? gameObject.AddComponent<StickmanVisualRig>();
            _combat = GetComponent<CombatController>();
            _lockOn = GetComponent<LockOnSystem>() ?? gameObject.AddComponent<LockOnSystem>();
        }

        private void Start()
        {
            var session = GameSession.EnsureInstance();
            _rig.SetColors(session.BodyColor, session.AccentColor);
            _rig.SyncEquipmentVisuals(session.Inventory);
            if (session.Inventory != null)
            {
                session.Inventory.OnInventoryChanged += HandleInventoryChanged;
            }

            _cam = FindFirstObjectByType<ThirdPersonCameraController>();
            if (_cam != null) _cam.Target = transform;

            // Place at requested spawn point if any
            if (!string.IsNullOrEmpty(session.PendingSpawnTag))
            {
                var spawns = FindObjectsByType<SpawnPointMarker>(FindObjectsSortMode.None);
                for (int i = 0; i < spawns.Length; i++)
                {
                    if (spawns[i].SpawnTag == session.PendingSpawnTag)
                    {
                        _cc.enabled = false;
                        transform.position = spawns[i].transform.position;
                        transform.rotation = spawns[i].transform.rotation;
                        _cc.enabled = true;
                        break;
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (ActivePlayer == this) ActivePlayer = null;
            var session = GameSession.Instance;
            if (session != null && session.Inventory != null)
            {
                session.Inventory.OnInventoryChanged -= HandleInventoryChanged;
            }
        }

        private void HandleInventoryChanged()
        {
            var session = GameSession.Instance;
            if (_rig != null && session != null && session.Inventory != null)
            {
                _rig.SyncEquipmentVisuals(session.Inventory);
            }
        }

        private void Update()
        {
            var session = GameSession.Instance;
            if (session == null || session.Stats == null || session.IsPaused || session.IsTransitioningScene) return;
            if (_combat != null && !_combat.IsAlive) return;

            float dt = Time.deltaTime;
            var derived = session.Stats.GetDerived();

            // Passive Stamina & Mana regen
            if (!_isDodging)
                session.Stats.CurrentStamina = Mathf.Min(session.Stats.MaxStamina, session.Stats.CurrentStamina + 18f * dt);

            if (Time.frameCount % 15 == 0 && session.Stats.CurrentMana < derived.MaxMana)
                session.Stats.CurrentMana = Mathf.Min(derived.MaxMana, session.Stats.CurrentMana + 1);

            if (_dodgeCooldown > 0f) _dodgeCooldown -= dt;

            // Check Dodge trigger
            if (!_isDodging && _dodgeCooldown <= 0f && PlayerInputReader.GetDodgePressed())
            {
                if (session.Stats.CurrentStamina >= DodgeStaminaCost)
                {
                    StartDodge();
                }
                else
                {
                    session.NotifyToast("Không đủ Thể lực (Stamina) để né!");
                }
            }

            float speedNorm = 0f;

            if (_isDodging)
            {
                _dodgeTimer -= dt;
                float speed = DodgeDistance / DodgeDuration;
                _cc.Move((_dodgeDir * speed + Vector3.up * _velocity.y) * dt);
                speedNorm = 1.2f;
                if (_dodgeTimer <= 0f) _isDodging = false;
            }
            else
            {
                Vector2 moveInput = PlayerInputReader.GetMoveInput();
                Vector3 fwd = _cam != null ? _cam.GetCameraForwardFlat() : Vector3.forward;
                Vector3 right = _cam != null ? _cam.GetCameraRightFlat() : Vector3.right;
                Vector3 moveDir = (fwd * moveInput.y + right * moveInput.x);

                bool canMove = _combat == null || !_combat.IsMovementLocked;
                if (canMove && moveDir.sqrMagnitude > 0.01f)
                {
                    moveDir.Normalize();
                    bool sprinting = PlayerInputReader.IsSprintHeld() && session.Stats.CurrentStamina > 5f;
                    if (sprinting) session.Stats.CurrentStamina = Mathf.Max(0f, session.Stats.CurrentStamina - 10f * dt);

                    float speed = BaseMoveSpeed * derived.MoveSpeedMultiplier * (sprinting ? SprintMultiplier : 1f);
                    if (_combat != null && _combat.IsBlocking) speed *= 0.45f;

                    _cc.Move(moveDir * speed * dt);

                    if (_lockOn != null && _lockOn.CurrentTarget != null && _combat != null && _combat.IsBlocking)
                    {
                        FaceTarget(_lockOn.CurrentTarget.position, dt * 15f);
                    }
                    else
                    {
                        Quaternion targetRot = Quaternion.LookRotation(moveDir);
                        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 14f * dt);
                    }
                    speedNorm = sprinting ? 1.0f : 0.65f;
                }
                else if (_lockOn != null && _lockOn.CurrentTarget != null && (_combat != null && _combat.IsBlocking))
                {
                    FaceTarget(_lockOn.CurrentTarget.position, dt * 15f);
                }
            }

            if (_cc.isGrounded && _velocity.y < 0f)
                _velocity.y = -2f;
            _velocity.y += Gravity * dt;
            _cc.Move(Vector3.up * _velocity.y * dt);

            _rig.UpdateProceduralAnimation(speedNorm, dt);

            // Interact trigger (E)
            if (PlayerInputReader.GetInteractPressed())
            {
                TryInteractNearest();
            }
        }

        public void TriggerDodgeFromUI()
        {
            var session = GameSession.Instance;
            if (session == null || session.Stats == null || _isDodging || _dodgeCooldown > 0f) return;
            if (session.Stats.CurrentStamina >= DodgeStaminaCost) StartDodge();
            else session.NotifyToast("Không đủ Thể lực (Stamina) để né!");
        }

        private void StartDodge()
        {
            var session = GameSession.Instance;
            session.Stats.CurrentStamina -= DodgeStaminaCost;
            _isDodging = true;
            _dodgeTimer = DodgeDuration;
            _dodgeCooldown = 0.45f;

            Vector2 moveInput = PlayerInputReader.GetMoveInput();
            Vector3 fwd = _cam != null ? _cam.GetCameraForwardFlat() : transform.forward;
            Vector3 right = _cam != null ? _cam.GetCameraRightFlat() : transform.right;
            Vector3 inputDir = fwd * moveInput.y + right * moveInput.x;
            _dodgeDir = inputDir.sqrMagnitude > 0.01f ? inputDir.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(_dodgeDir);

            _rig.TriggerPose(StickmanPoseState.Dodge, DodgeDuration);
            GameAudioManager.EnsureInstance().PlayDodge();
            SkillVFXFactory.SpawnDashAfterimage(transform.position + Vector3.up * 0.9f, _dodgeDir, session.AccentColor);
            session.Quests?.ReportProgress(QuestObjectiveType.PerformDefenseMoves, "dodge", 1, session.Stats, session.Inventory, session.Skills);
        }

        public void FaceTarget(Vector3 worldPos, float lerpFactor)
        {
            Vector3 dir = worldPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), lerpFactor);
            }
        }

        private void TryInteractNearest()
        {
            var interactables = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            IWorldInteractable nearest = null;
            float bestDist = 3.6f;

            for (int i = 0; i < interactables.Length; i++)
            {
                if (!(interactables[i] is IWorldInteractable item) || !item.CanInteract) continue;
                float d = Vector3.Distance(transform.position, interactables[i].transform.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    nearest = item;
                }
            }

            nearest?.Interact(this);
        }
    }
}
