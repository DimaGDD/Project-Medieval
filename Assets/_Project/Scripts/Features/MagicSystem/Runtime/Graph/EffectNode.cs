using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Statuses;

namespace Game.Features.MagicSystem.Graph
{
    public abstract class EffectNode
    {
    }

    public sealed class DeliveryNode : EffectNode
    {
        public DeliveryType Type { get; }
        public float Speed { get; }
        public float Range { get; }
        public float Radius { get; }
        public float Duration { get; }
        public int ProjectileCount { get; }

        public DeliveryNode(DeliveryType type, float speed, float range, float radius, float duration, int projectileCount)
        {
            Type = type;
            Speed = speed;
            Range = range;
            Radius = radius;
            Duration = duration;
            ProjectileCount = projectileCount;
        }
    }

    public sealed class DamageNode : EffectNode
    {
        public DamageType Type { get; }
        public float Amount { get; }

        public DamageNode(DamageType type, float amount)
        {
            Type = type;
            Amount = amount;
        }
    }

    public sealed class StatusNode : EffectNode
    {
        public StatusDefinition Status { get; }
        public int Stacks { get; }

        public StatusNode(StatusDefinition status, int stacks)
        {
            Status = status;
            Stacks = stacks;
        }
    }

    public sealed class ModifierNode : EffectNode
    {
        public ModifierType Type { get; }
        public float Value { get; }

        public ModifierNode(ModifierType type, float value)
        {
            Type = type;
            Value = value;
        }
    }
}