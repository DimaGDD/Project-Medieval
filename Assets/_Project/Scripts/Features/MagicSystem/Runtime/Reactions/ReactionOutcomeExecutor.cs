using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Statuses;

namespace Game.Features.MagicSystem.Reactions
{
    internal static class ReactionOutcomeExecutor
    {
        // The borrowed filter cannot escape OnHit, even when status mutations are queued.
        public static void Filter(in ReactionContext context, IHitStatusFilter filter)
        {
            if (filter == null) return;
            foreach (var effect in context.Rule.Outcomes)
                if (effect.Action == ReactionAction.SuppressStatus &&
                    (context.Full || effect.Repeat == RepeatPolicy.Always))
                    filter.Suppress(effect.Status.Id);
        }

        public static void Execute(in ReactionContext context, StatusController statuses, IDamageable target,
            ISurfaceRequestSink surfaces, IReactionVfxSink visuals)
        {
            var source = context.StatusSource;
            foreach (var effect in context.Rule.Outcomes)
            {
                if (!statuses || !statuses.isActiveAndEnabled) break;
                if (!context.Full && effect.Repeat != RepeatPolicy.Always) continue;
                switch (effect.Action)
                {
                    case ReactionAction.RemoveStatus:
                        statuses.RemoveStatus(effect.Status);
                        break;
                    case ReactionAction.AddStatus:
                        // Steam may have already applied Blind synchronously during CreateSurface.
                        if (effect.Status.Stacking == StatusStacking.Refresh && statuses.IsHeld(effect.Status)) break;
                        if (source == null && context.Source != null) source = new CasterStatusSource(context.Source);
                        statuses.ApplyStatus(effect.Status, source, effect.Stacks, effect.Duration > 0 ? effect.Duration : -1);
                        break;
                    case ReactionAction.CreateSurface:
                        surfaces?.Request(new SurfaceRequest(effect.ResourceId, context.Position,
                            context.Source?.SourceObject ?? source?.SourceObject, context.Source));
                        break;
                    case ReactionAction.DealDamage:
                        target?.TakeDamage(new DamageContext
                        {
                            Source = context.Source, Target = statuses.gameObject, HitPoint = context.Position,
                            Tags = effect.DamageTags, BaseAmount = effect.Damage, Type = effect.DamageType
                        });
                        break;
                    case ReactionAction.SpawnVFX:
                        visuals?.Spawn(effect.ResourceId, context.Position);
                        break;
                }
            }
        }
    }
}
