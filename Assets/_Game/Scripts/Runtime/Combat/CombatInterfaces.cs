using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    public enum AttackTelegraphType
    {
        Normal = 0,
        ParryableYellow = 1,
        UnparryableRed = 2
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        ElementType Element { get; }
        int Defense { get; }
        Transform Transform { get; }
        void ReceiveDamage(DamageBreakdown breakdown, ElementType attackElement, StatusEffectType statusEffect, Vector3 knockbackDir, float knockbackForce);
    }

    public interface IWorldInteractable
    {
        bool CanInteract { get; }
        string InteractPrompt { get; }
        void Interact(PlayerController player);
    }
}
