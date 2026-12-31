using System;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using Unity.Profiling;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    public sealed class SpellExecutor : MonoBehaviour
    {
        private static readonly ProfilerMarker LaunchMarker = new ProfilerMarker("Magic.Launch");
        [SerializeField] private ProjectilePool _pool;

        public ProjectilePool Pool { get => _pool; set => _pool = value; }

        public void Execute(EffectGraph graph, CastContext context)
        {
            using var scope = LaunchMarker.Auto();
            if (!_pool || !_pool.isActiveAndEnabled)
                throw new InvalidOperationException("SpellExecutor needs an active projectile pool.");
            var d = graph?.Delivery ?? throw new ArgumentException("Missing delivery.", nameof(graph));
            if (d.Type != DeliveryType.Projectile || d.ProjectileCount != 1 ||
                graph.Modifiers.Count != 0 || graph.Damages.Count != 1)
                throw new NotSupportedException("Expected one unmodified projectile and one damage node.");

            var damage = graph.Damages[0];
            if (!Positive(d.Speed) || !Positive(d.Range) || !float.IsFinite(d.Radius) || d.Radius < 0 ||
                damage == null || !float.IsFinite(damage.Amount) || damage.Amount < 0)
                throw new ArgumentException("Invalid projectile parameters.", nameof(graph));

            if (context.Caster == null || context.Caster is UnityEngine.Object obj && !obj ||
                !context.Caster.SourceObject || !float.IsFinite(context.Origin.sqrMagnitude) ||
                !float.IsFinite(context.Direction.sqrMagnitude) || context.Direction.sqrMagnitude <= 1e-10f)
                throw new ArgumentException("Invalid caster, origin or direction.", nameof(context));

            if (graph.Statuses.Count > 0 && (context.StatusSource == null ||
                context.StatusSource.SourceObject != context.Caster.SourceObject))
                throw new ArgumentException("Supply a persistent status source for this caster.", nameof(context));

            var shot = _pool.Rent();
            try { ((ISpellDelivery)shot).Launch(graph, in context); }
            catch
            {
                shot.Cancel();
                throw;
            }
        }

        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
    }
}
