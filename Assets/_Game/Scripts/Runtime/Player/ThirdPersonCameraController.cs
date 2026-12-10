using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Camera góc nhìn thứ 3 kiểu Genshin Impact: xoay chuột, zoom con lăn, tránh xuyên tường, hỗ trợ Lock-on.
    /// </summary>
    public class ThirdPersonCameraController : MonoBehaviour
    {
        public Transform Target;
        public Vector3 PivotOffset = new Vector3(0f, 1.45f, 0f);
        public float Distance = 6.2f;
        public float MinDistance = 3.2f;
        public float MaxDistance = 12.0f;
        public float Sensitivity = 0.22f;
        public float MinPitch = -20f;
        public float MaxPitch = 65f;
        public LayerMask CollisionMask = ~0;

        private const string CamSensPrefKey = "StickmanRPG_CamSens";
        private float _yaw = 0f;
        private float _pitch = 18f;
        private Vector3 _shakeOffset;
        private float _shakeTimer;
        private float _shakeIntensity;
        private LockOnSystem _lockOn;

        public static float GetSavedSensitivityMultiplier() => Mathf.Clamp(PlayerPrefs.GetFloat(CamSensPrefKey, 1.0f), 0.5f, 2.0f);

        public static void SetSavedSensitivityMultiplier(float mult)
        {
            PlayerPrefs.SetFloat(CamSensPrefKey, Mathf.Clamp(mult, 0.5f, 2.0f));
            PlayerPrefs.Save();
            var cam = FindFirstObjectByType<ThirdPersonCameraController>();
            if (cam != null) cam.ApplySavedSensitivity();
        }

        public void ApplySavedSensitivity()
        {
            Sensitivity = 0.22f * GetSavedSensitivityMultiplier();
        }

        private void Start()
        {
            ApplySavedSensitivity();
            if (Target == null)
            {
                var p = FindFirstObjectByType<PlayerController>();
                if (p != null) Target = p.transform;
            }
            if (Target != null) _lockOn = Target.GetComponent<LockOnSystem>();
            SetCursorLocked(true);
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void AddShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (Target == null) return;

            bool freeCursor = PlayerInputReader.IsAnyMenuOpen || PlayerInputReader.IsCursorAltHeld();
            if (freeCursor)
            {
                if (Cursor.lockState == CursorLockMode.Locked) SetCursorLocked(false);
            }
            else
            {
                if (Cursor.lockState != CursorLockMode.Locked) SetCursorLocked(true);
                Vector2 delta = PlayerInputReader.GetCameraDelta();
                _yaw += delta.x * Sensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * Sensitivity, MinPitch, MaxPitch);

                float scroll = PlayerInputReader.GetCameraZoomDelta();
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    Distance = Mathf.Clamp(Distance - scroll * 0.01f, MinDistance, MaxDistance);
                }
            }

            // Softly orient camera toward locked target when unpaused
            bool isPaused = GameSession.Instance != null && GameSession.Instance.IsPaused;
            if (!isPaused && _lockOn != null && _lockOn.CurrentTarget != null)
            {
                Vector3 toEnemy = _lockOn.CurrentTarget.position - Target.position;
                toEnemy.y = 0f;
                if (toEnemy.sqrMagnitude > 0.2f)
                {
                    float desiredYaw = Quaternion.LookRotation(toEnemy).eulerAngles.y;
                    _yaw = Mathf.LerpAngle(_yaw, desiredYaw, Time.deltaTime * 5.0f);
                }
            }

            Vector3 pivot = Target.position + PivotOffset;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desiredPos = pivot - rot * Vector3.forward * Distance;

            // Wall collision check (ignore Player, triggers, and Enemy characters)
            Vector3 dir = desiredPos - pivot;
            float dist = dir.magnitude;
            if (dist > 0.1f)
            {
                var hits = Physics.SphereCastAll(pivot, 0.25f, dir.normalized, dist, CollisionMask, QueryTriggerInteraction.Ignore);
                float nearest = dist;
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i].transform.IsChildOf(Target)) continue;
                    if (hits[i].collider.isTrigger) continue;
                    if (hits[i].collider.GetComponentInParent<EnemyBase>() != null) continue;
                    if (hits[i].distance < nearest) nearest = hits[i].distance;
                }
                desiredPos = pivot + dir.normalized * Mathf.Max(1.0f, nearest - 0.15f);
            }

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                _shakeOffset = Random.insideUnitSphere * _shakeIntensity;
                if (_shakeTimer <= 0f)
                {
                    _shakeIntensity = 0f;
                    _shakeOffset = Vector3.zero;
                }
            }

            transform.position = desiredPos + _shakeOffset;
            transform.LookAt(pivot);
        }

        public Vector3 GetCameraForwardFlat()
        {
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            return fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;
        }

        public Vector3 GetCameraRightFlat()
        {
            Vector3 right = transform.right;
            right.y = 0f;
            return right.sqrMagnitude > 0.001f ? right.normalized : Vector3.right;
        }
    }
}
