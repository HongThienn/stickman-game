using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Vật phẩm rơi dưới đất dạng cầu ánh sáng theo màu độ hiếm.
    /// Tự động nhặt khi tới gần hoặc nhấn [E].
    /// </summary>
    public class LootPickup : MonoBehaviour, IWorldInteractable
    {
        public ItemDefinitionSO Item;
        public int Quantity = 1;

        private float _spawnTime;
        private Vector3 _basePos;

        public bool CanInteract => Item != null;
        public string InteractPrompt => Item != null ? $"[E] Nhặt {Item.DisplayName} x{Quantity}" : "";

        public static LootPickup Spawn(Vector3 position, ItemDefinitionSO item, int quantity)
        {
            if (item == null) return null;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = $"Loot_{item.ItemId}";
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.42f;

            var col = go.GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.4f;

            Color c = ItemDefinitionSO.GetRarityColor(item.Rarity);
            go.GetComponent<Renderer>().sharedMaterial = StickmanVisualRig.CreateUrpMaterial(c, 0.85f, 0.2f, c * 2.5f);

            var pickup = go.AddComponent<LootPickup>();
            pickup.Item = item;
            pickup.Quantity = Mathf.Max(1, quantity);
            pickup._basePos = position;
            pickup._spawnTime = Time.time;
            return pickup;
        }

        private void Update()
        {
            float elapsed = Time.time - _spawnTime;
            if (elapsed > 120f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position = _basePos + Vector3.up * (Mathf.Sin(elapsed * 3.2f) * 0.14f);
            transform.Rotate(0f, 120f * Time.deltaTime, 0f);

            // Auto-magnetize when player walks close without per-frame FindFirstObjectByType
            if (elapsed > 0.45f)
            {
                var player = PlayerController.ActivePlayer;
                if (player != null && Vector3.Distance(player.transform.position + Vector3.up * 0.8f, transform.position) <= 1.85f)
                {
                    Collect();
                }
            }
        }

        public void Interact(PlayerController player)
        {
            Collect();
        }

        private void Collect()
        {
            if (Item == null) return;
            var session = GameSession.Instance;
            if (session != null && session.Inventory != null)
            {
                session.Inventory.AddItem(Item, Quantity);
                GameAudioManager.EnsureInstance().PlayPickup();
                session.NotifyToast($"Nhặt: {Item.DisplayName} x{Quantity} ({ItemDefinitionSO.GetRarityLabelVi(Item.Rarity)})");
                CombatFeelManager.EnsureInstance().SpawnFloatingText(transform.position, $"+{Item.DisplayName} x{Quantity}", ItemDefinitionSO.GetRarityColor(Item.Rarity), 21);
            }
            Destroy(gameObject);
        }
    }
}
