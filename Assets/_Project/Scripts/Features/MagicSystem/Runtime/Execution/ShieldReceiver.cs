using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    [DisallowMultipleComponent]
    public sealed class ShieldReceiver : MonoBehaviour, IDamageAbsorber
    {
        private DeliveryHandle _current;
        public float RemainingAbsorb => _current.Active ? ((ShieldDelivery)_current.Item).RemainingAbsorb : 0;

        internal void Replace(DeliveryHandle next)
        {
            _current.Cancel();
            _current = next;
        }

        internal void Clear(ShieldDelivery item)
        {
            if (_current.Item == item && _current.Generation == item.Generation) _current = default;
        }

        public float Absorb(float incoming)
        {
            if (!_current.Active || incoming <= 0) return incoming;
            var shield = (ShieldDelivery)_current.Item;
            float absorbed = Mathf.Min(shield.RemainingAbsorb, incoming);
            shield.RemainingAbsorb -= absorbed;
            if (shield.RemainingAbsorb <= 0) _current.Cancel();
            return incoming - absorbed;
        }

        private void OnDisable() => _current.Cancel();
    }
}
