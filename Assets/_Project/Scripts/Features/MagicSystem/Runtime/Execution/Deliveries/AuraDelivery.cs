using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    internal sealed class AuraDelivery : AreaDelivery
    {
        internal override void Tick(float dt)
        {
            Center = Owner.transform.position;
            Apply(Graph.Damages[0].Amount * dt);
        }
    }
}
