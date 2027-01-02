using System.Collections.Generic;
using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    internal sealed class DeliveryPool
    {
        private readonly Dictionary<DeliveryType, Stack<ActiveDelivery>> _free = new();
        internal int Created { get; private set; }

        internal ActiveDelivery Rent(DeliveryType type)
        {
            if (!_free.TryGetValue(type, out var pool))
                _free[type] = pool = new Stack<ActiveDelivery>();
            if (pool.Count > 0) return pool.Pop();
            Created++;
            return type switch
            {
                DeliveryType.Beam => new BeamDelivery(),
                DeliveryType.Zone => new ZoneDelivery(),
                DeliveryType.Aura => new AuraDelivery(),
                DeliveryType.Impulse => new ImpulseDelivery(),
                DeliveryType.Shield => new ShieldDelivery(),
                _ => throw new System.NotSupportedException()
            };
        }

        internal void Release(ActiveDelivery item)
        {
            var type = item.Form.Type;
            item.Graph = null;
            item.Cast = default;
            item.Owner = null;
            item.Executor = null;
            item.Registry = null;
            _free[type].Push(item);
        }
    }
}
