using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    internal sealed class ZoneDelivery : AreaDelivery
    {
        public override void Launch(EffectGraph graph, in CastContext context)
        {
            base.Launch(graph, in context);
            if (!Physics.Raycast(Center, Cast.Direction, out var hit, Form.Range,
                    Executor.Ground, QueryTriggerInteraction.Ignore) || hit.normal.y <= 0)
            {
                Finish();
                return;
            }
            Center = hit.point;
        }

        internal override void Tick(float dt)
        {
            Apply(Graph.Damages[0].Amount * Mathf.Min(dt, Remaining));
            Remaining -= dt;
            if (Remaining <= 1e-5f) Finish();
        }
    }
}
