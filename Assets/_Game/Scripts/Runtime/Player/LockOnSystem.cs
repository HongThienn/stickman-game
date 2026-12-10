using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Khóa mục tiêu bằng Tab hoặc Chuột giữa, vẽ vòng khóa 3D trên kẻ địch.
    /// </summary>
    public class LockOnSystem : MonoBehaviour
    {
        public float MaxLockDistance = 20f;
        public Transform CurrentTarget { get; private set; }

        private GameObject _indicatorRing;

        private void Awake()
        {
            BuildIndicator();
        }

        private void BuildIndicator()
        {
            _indicatorRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _indicatorRing.name = "LockOnRing";
            var col = _indicatorRing.GetComponent<Collider>();
            if (col != null) Destroy(col);
            _indicatorRing.transform.localScale = new Vector3(1.25f, 0.03f, 1.25f);
            var r = _indicatorRing.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = StickmanVisualRig.CreateUrpMaterial(new Color(1f, 0.8f, 0.2f), 0.7f, 0.2f, new Color(1f, 0.7f, 0.1f) * 2.5f);
            }
            _indicatorRing.SetActive(false);
        }

        private void Update()
        {
            if (PlayerInputReader.GetLockOnPressed())
            {
                if (CurrentTarget != null)
                {
                    ClearTarget();
                }
                else
                {
                    AcquireNearestTarget();
                }
            }

            if (CurrentTarget != null)
            {
                var dmg = CurrentTarget.GetComponent<IDamageable>();
                if (dmg == null || !dmg.IsAlive || Vector3.Distance(transform.position, CurrentTarget.position) > MaxLockDistance * 1.25f)
                {
                    ClearTarget();
                }
                else
                {
                    _indicatorRing.SetActive(true);
                    _indicatorRing.transform.position = CurrentTarget.position + Vector3.up * 0.08f;
                    _indicatorRing.transform.Rotate(0f, 140f * Time.deltaTime, 0f);
                }
            }
        }

        public void AcquireNearestTarget()
        {
            var all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            float bestScore = float.MaxValue;
            Transform best = null;
            Camera cam = Camera.main;

            for (int i = 0; i < all.Length; i++)
            {
                if (!(all[i] is IDamageable target)) continue;
                if (!target.IsAlive || all[i].transform == transform) continue;
                if (all[i].GetComponent<PlayerController>() != null) continue;

                float dist = Vector3.Distance(transform.position, all[i].transform.position);
                if (dist > MaxLockDistance) continue;

                float anglePenalty = 0f;
                if (cam != null)
                {
                    Vector3 dir = (all[i].transform.position - cam.transform.position).normalized;
                    anglePenalty = (1f - Vector3.Dot(cam.transform.forward, dir)) * 8f;
                }

                float score = dist + anglePenalty;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = all[i].transform;
                }
            }

            CurrentTarget = best;
            if (_indicatorRing != null) _indicatorRing.SetActive(CurrentTarget != null);
        }

        public void ClearTarget()
        {
            CurrentTarget = null;
            if (_indicatorRing != null) _indicatorRing.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_indicatorRing != null) Destroy(_indicatorRing);
        }
    }
}
