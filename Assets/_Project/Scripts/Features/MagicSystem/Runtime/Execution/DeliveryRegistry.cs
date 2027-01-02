using System.Collections.Generic;
using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    public sealed class DeliveryRegistry
    {
        private readonly DeliveryPool _pool = new();
        private readonly List<ActiveDelivery> _items = new();
        private int _depth;
        private bool _dirty;
        public int ActiveCount { get; private set; }
        public int CreatedCount => _pool.Created;

        public int Count(DeliveryType type)
        {
            int count = 0;
            foreach (var item in _items)
                if (item.Active && item.Form.Type == type) count++;
            return count;
        }

        internal DeliveryHandle Start(SpellExecutor executor, EffectGraph graph, in CastContext context)
        {
            var item = _pool.Rent(graph.Delivery.Type);
            item.Executor = executor;
            item.Registry = this;
            item.Generation++;
            item.Active = true;
            _items.Add(item);
            ActiveCount++;
            var handle = new DeliveryHandle(item);
            _depth++;
            try
            {
                item.Launch(graph, in context);
                return handle;
            }
            catch
            {
                Cancel(handle);
                throw;
            }
            finally { EndPass(); }
        }

        public void Cancel(DeliveryHandle handle)
        {
            if (!handle.Active || handle.Item.Registry != this) return;
            handle.Item.Active = false;
            ActiveCount--;
            _dirty = true;
            handle.Item.Detach();
            if (_depth == 0) Sweep();
        }

        public void CancelAll(SpellExecutor executor = null)
        {
            _depth++;
            try
            {
                foreach (var item in _items)
                    if (executor == null || item.Executor == executor) item.Finish();
            }
            finally { EndPass(); }
        }

        internal void Tick(float dt)
        {
            _depth++;
            try
            {
                int count = _items.Count;
                for (int i = 0; i < count; i++)
                {
                    var item = _items[i];
                    if (!item.Active) continue;
                    if (!item.Executor || !item.Owner || (item.Form.Type != DeliveryType.Zone && !item.Alive))
                        item.Finish();
                    else item.Tick(dt);
                }
            }
            finally { EndPass(); }
        }

        // Calls from damage callbacks can start or cancel casts during traversal.
        private void EndPass()
        {
            if (--_depth == 0 && _dirty) Sweep();
        }

        private void Sweep()
        {
            int write = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                if (item.Active) _items[write++] = item;
                else _pool.Release(item);
            }
            _items.RemoveRange(write, _items.Count - write);
            _dirty = false;
        }
    }
}
