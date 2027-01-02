using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    public readonly struct DeliveryHandle
    {
        internal readonly ActiveDelivery Item;
        internal readonly ulong Generation;
        internal DeliveryHandle(ActiveDelivery item)
        {
            Item = item;
            Generation = item.Generation;
        }

        public bool Active => Item != null && Item.Generation == Generation && Item.Active;
        public float Remaining => Active ? Item.Remaining : 0;
        public Vector3 Center => Active ? Item.Center : default;
        public Vector3 End => Active ? Item.End : default;
        public void Cancel() { if (Active) Item.Registry.Cancel(this); }
    }

    internal abstract class ActiveDelivery : ISpellDelivery
    {
        internal DeliveryRegistry Registry;
        internal SpellExecutor Executor;
        internal ulong Generation;
        internal bool Active;
        internal float Remaining;
        internal Vector3 Center, End;
        internal EffectGraph Graph;
        internal CastContext Cast;
        internal GameObject Owner;
        internal DeliveryNode Form => Graph.Delivery;
        internal bool Alive => Owner && Owner.activeInHierarchy &&
            !(Owner.TryGetComponent<ICombatTarget>(out var target) && target.IsDead);

        public virtual void Launch(EffectGraph graph, in CastContext context)
        {
            Graph = graph;
            Cast = context;
            Owner = context.Caster.SourceObject;
            Center = End = context.Origin;
            Remaining = Form.Duration;
        }

        internal abstract void Tick(float dt);
        internal virtual void Detach() { }
        internal void Finish() => Registry.Cancel(new DeliveryHandle(this));
    }
}
