using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Reactions;
using Game.Features.MagicSystem.Statuses;
using Unity.Profiling;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    internal static class ProjectileHitResolver
    {
        internal static readonly ProfilerMarker HitMarker = new ProfilerMarker("Magic.Hit");

        internal static void Resolve(Collider collider, Vector3 point, Vector3 normal, Vector3 direction,
            EffectGraph graph, in CastContext cast)
            => SpellHitResolver.Resolve(collider, point, normal, direction, graph, in cast, graph.Damages[0].Amount);
    }

    internal static class SpellHitResolver
    {
        internal static void Resolve(Collider collider, Vector3 point, Vector3 normal, Vector3 direction,
            EffectGraph graph, in CastContext cast, float amount)
        {
            using var scope = ProjectileHitResolver.HitMarker.Auto();
            if (collider.TryGetComponent<Surfaces.SurfaceTrigger>(out var zone))
            {
                zone.Hit(graph.AggregateTags, amount, point, cast.Caster);
                return;
            }
            var target = collider.GetComponentInParent<IDamageable>() as Component;
            if (!target) return;

            var node = graph.Damages[0];
            using var filter = graph.Statuses.Count > 0 ? HitStatusFilter.Rent() : null;
            var result = ((IDamageable)target).TakeDamage(new DamageContext
            {
                StatusFilter = filter,
                BaseAmount = amount,
                Type = node.Type,
                Source = cast.Caster,
                Target = target.gameObject,
                Tags = graph.AggregateTags,
                HitPoint = point,
                HitNormal = normal,
                Direction = direction
            });

            if (graph.Statuses.Count == 0 || !(result.FinalDamage > 0f) || result.WasDodged ||
                result.Killed || !target || !target.TryGetComponent<StatusController>(out var controller))
                return;

            for (int i = 0; i < graph.Statuses.Count && controller; i++)
            {
                var status = graph.Statuses[i];
                if (!status.Status || filter.Contains(status.Status.Id)) continue;
                controller.ApplyStatus(status.Status, cast.StatusSource, status.Stacks);
            }
        }
    }
}
