using System.Collections;
using System.Collections.Generic;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Bãi farm quái tự hồi sinh theo phong cách Pokexgame.
    /// </summary>
    public class EnemyCampSpawner : MonoBehaviour
    {
        public EnemyDefinitionSO EnemyDefinition;
        public int Count = 3;
        public float SpreadRadius = 5.5f;
        public float RespawnDelay = 14f;
        public bool IsBossCamp = false;

        private readonly List<EnemyBase> _activeEnemies = new List<EnemyBase>();
        private bool _respawning;

        private void Start()
        {
            SpawnAll();
        }

        public void SpawnAll()
        {
            if (EnemyDefinition == null) return;
            for (int i = 0; i < Count; i++)
            {
                Vector3 pos = transform.position;
                if (Count > 1)
                {
                    float angle = (Mathf.PI * 2f / Count) * i;
                    pos += new Vector3(Mathf.Cos(angle) * SpreadRadius, 0f, Mathf.Sin(angle) * SpreadRadius);
                }
                SpawnOne(pos);
            }
        }

        private void SpawnOne(Vector3 pos)
        {
            var go = new GameObject($"{EnemyDefinition.DisplayName}");
            go.transform.position = pos;

            var cc = go.AddComponent<CharacterController>();
            cc.height = 2.0f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 1.0f, 0f);

            var rig = go.AddComponent<StickmanVisualRig>();
            rig.IsEnemyStyle = true;
            rig.BuildRig();

            EnemyBase enemy = IsBossCamp
                ? (EnemyBase)go.AddComponent<BossThuVeController>()
                : go.AddComponent<EnemyAIController>();

            enemy.Definition = EnemyDefinition;
            enemy.ApplyDefinition();
            if (!IsBossCamp)
            {
                go.AddComponent<WorldOverheadBadge>();
            }
            enemy.OnDied += HandleEnemyDied;
            _activeEnemies.Add(enemy);
        }

        private void HandleEnemyDied(EnemyBase dead)
        {
            _activeEnemies.Remove(dead);
            if (!_respawning && _activeEnemies.Count == 0)
            {
                StartCoroutine(RespawnAfterDelay());
            }
        }

        private IEnumerator RespawnAfterDelay()
        {
            _respawning = true;
            yield return new WaitForSeconds(IsBossCamp ? RespawnDelay * 2f : RespawnDelay);
            SpawnAll();
            _respawning = false;
        }
    }
}
