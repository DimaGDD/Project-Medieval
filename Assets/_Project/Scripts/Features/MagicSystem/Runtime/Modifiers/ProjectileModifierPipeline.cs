using System;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Graph;
using Unity.Profiling;

namespace Game.Features.MagicSystem.Modifiers
{
    internal static class ProjectileModifierPipeline
    {
        private static readonly ProfilerMarker PrepareMarker = new ProfilerMarker("Magic.Prepare");

        internal static void Validate(EffectGraph graph)
        {
            int count = 1;
            bool homing = false;
            for (int i = 0; i < graph.Modifiers.Count; i++)
            {
                var node = graph.Modifiers[i];
                if (node == null || !float.IsFinite(node.Value))
                    throw new ArgumentException("Invalid modifier.");
                switch (node.Type)
                {
                    case ModifierType.Split when count == 1 && node.Value >= 2 &&
                        node.Value <= ProjectileVolley.Capacity && node.Value == (int)node.Value:
                        count = (int)node.Value;
                        break;
                    case ModifierType.Homing when !homing && node.Value > 0:
                        homing = true;
                        break;
                    default: throw new NotSupportedException("Unsupported, duplicate or invalid modifier.");
                }
            }
            if (count != graph.Delivery.ProjectileCount)
                throw new NotSupportedException("Projectile count does not match Split.");
        }

        internal static void Prepare(ProjectileVolley volley, EffectGraph graph, in CastContext context, float spread)
        {
            using var scope = PrepareMarker.Auto();
            volley.Caster = context.Caster.SourceObject.transform;
            volley.Aim = context.Direction.normalized;
            volley.Count = 1;
            volley.Slots[0].Direction = volley.Aim;
            volley.Slots[0].Group = -1;
            for (int i = 0; i < graph.Modifiers.Count; i++)
            {
                var node = graph.Modifiers[i];
                switch (node.Type)
                {
                    case ModifierType.Split: SplitModifier.Apply(volley, (int)node.Value, spread); break;
                    case ModifierType.Homing: HomingModifier.Apply(volley, node.Value); break;
                }
            }
        }
    }
}
