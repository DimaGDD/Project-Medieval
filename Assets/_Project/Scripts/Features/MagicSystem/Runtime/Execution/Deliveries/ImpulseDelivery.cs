using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    internal sealed class ImpulseDelivery : AreaDelivery
    {
        public override void Launch(EffectGraph graph, in CastContext context)
        {
            base.Launch(graph, in context);
            Center = Owner.transform.position;
            Apply(Graph.Damages[0].Amount, true);
            Finish();
        }

        internal override void Tick(float dt) { }
    }
}
