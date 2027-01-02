using System;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Modifiers;
using Unity.Profiling;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    public sealed class SpellExecutor : MonoBehaviour
    {
        private static readonly ProfilerMarker LaunchMarker = new ProfilerMarker("Magic.Launch");
        [SerializeField] private ProjectilePool _pool;

        public ProjectilePool Pool { get => _pool; set => _pool = value; }

        public MagicTickManager World;
        public LayerMask Targets = ~0, Obstacles = 1, Ground = 1;
        public void Execute(EffectGraph graph, CastContext context) => StartCast(graph, context);

        private void OnDisable()
        {
            if (World) World.Deliveries.CancelAll(this);
        }

        public DeliveryHandle StartCast(EffectGraph graph, CastContext context)
        {
            using var scope = LaunchMarker.Auto();
            var d = graph?.Delivery ?? throw new ArgumentException("Missing delivery.", nameof(graph));
            if (!DeliveryValidator.Valid(d)) throw new ArgumentException("Invalid delivery.", nameof(graph));
            if (d.Type == DeliveryType.Projectile)
            {
                if (!_pool || !_pool.isActiveAndEnabled)
                    throw new InvalidOperationException("SpellExecutor needs an active projectile pool.");
                ProjectileModifierPipeline.Validate(graph);
            }
            else if (graph.Modifiers.Count != 0) throw new NotSupportedException("Unsupported delivery modifier.");

            if (d.Type != DeliveryType.Shield && (graph.Damages.Count != 1 || graph.Damages[0] == null ||
                !float.IsFinite(graph.Damages[0].Amount) || graph.Damages[0].Amount < 0))
                throw new ArgumentException("Expected one valid damage node.", nameof(graph));

            if (context.Caster == null || context.Caster is UnityEngine.Object obj && !obj ||
                !context.Caster.SourceObject || !float.IsFinite(context.Origin.sqrMagnitude) ||
                !float.IsFinite(context.Direction.sqrMagnitude) || ((d.Type == DeliveryType.Projectile || d.Type == DeliveryType.Beam ||
                d.Type == DeliveryType.Zone) && context.Direction.sqrMagnitude <= 1e-10f))
                throw new ArgumentException("Invalid caster, origin or direction.", nameof(context));

            if (graph.Statuses.Count > 0 && (context.StatusSource == null ||
                context.StatusSource.SourceObject != context.Caster.SourceObject))
                throw new ArgumentException("Supply a persistent status source for this caster.", nameof(context));

            if (d.Type == DeliveryType.Projectile)
            {
                _pool.Launch(graph, in context);
                return default;
            }

            if (!World && Statuses.StatusTickSystem.Instance)
                World = Statuses.StatusTickSystem.Instance.GetComponent<MagicTickManager>();
            if (!World || !World.isActiveAndEnabled || !isActiveAndEnabled)
                throw new InvalidOperationException("A running magic world is required.");
            var owner = context.Caster.SourceObject;
            if (!owner.activeInHierarchy || (owner.TryGetComponent<Game.Features.Core.Combat.ICombatTarget>(out var target) && target.IsDead))
                return default;
            return World.Deliveries.Start(this, graph, in context);
        }
    }
}
