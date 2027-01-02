using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    internal sealed class ShieldDelivery : ActiveDelivery
    {
        private ShieldReceiver _receiver;
        internal float RemainingAbsorb;

        public override void Launch(EffectGraph graph, in CastContext context)
        {
            base.Launch(graph, in context);
            if (!Owner.TryGetComponent(out _receiver)) _receiver = Owner.AddComponent<ShieldReceiver>();
            RemainingAbsorb = Form.Absorb;
            _receiver.Replace(new DeliveryHandle(this));
        }

        internal override void Tick(float dt)
        {
            Remaining -= dt;
            if (!_receiver || Remaining <= 1e-5f) Finish();
        }

        internal override void Detach()
        {
            if (_receiver) _receiver.Clear(this);
            _receiver = null;
            RemainingAbsorb = 0;
        }
    }
}
