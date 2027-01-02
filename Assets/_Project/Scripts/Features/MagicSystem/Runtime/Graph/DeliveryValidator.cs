using Game.Features.MagicSystem.Data.Runes;

namespace Game.Features.MagicSystem.Graph
{
    internal static class DeliveryValidator
    {
        internal static bool Valid(DeliveryNode d)
        {
            if (!float.IsFinite(d.Range) || !float.IsFinite(d.Radius) || !float.IsFinite(d.Speed) ||
                !float.IsFinite(d.Duration) || d.Duration < 0 || !float.IsFinite(d.ImpulseForce) ||
                !float.IsFinite(d.Absorb)) return false;
            return d.Type switch
            {
                DeliveryType.Projectile => d.Speed > 0 && d.Range > 0 && d.Radius >= 0 && d.ProjectileCount > 0,
                DeliveryType.Beam => d.Range > 0,
                DeliveryType.Aura => d.Radius > 0,
                DeliveryType.Zone => d.Range > 0 && d.Radius > 0 && d.Duration > 0,
                DeliveryType.Impulse => d.Radius > 0 && d.ImpulseForce > 0,
                DeliveryType.Shield => d.Absorb > 0 && d.Duration > 0,
                _ => false
            };
        }
    }
}
