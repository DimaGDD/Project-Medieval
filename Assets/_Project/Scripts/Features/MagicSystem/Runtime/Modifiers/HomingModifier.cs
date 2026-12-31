using Game.Features.MagicSystem.Execution;
using Unity.Profiling;
using UnityEngine;

namespace Game.Features.MagicSystem.Modifiers
{
    internal static class HomingModifier
    {
        private static readonly ProfilerMarker Turn = new ProfilerMarker("Magic.Turn");

        internal static void Apply(ProjectileVolley volley, float radius)
        {
            volley.Radius = radius;
            volley.Groups = volley.Count;
            for (int i = 0; i < volley.Count; i++) volley.Slots[i].Group = i;
        }

        internal static Vector3 Steer(ProjectileDelivery shot, Vector3 direction, float degrees)
        {
            using var scope = Turn.Auto();
            var target = shot.Target;
            if (!target || !target.Available) return direction;
            var delta = target.Position - shot.Position;
            return delta.sqrMagnitude < 1e-8f ? direction :
                Vector3.RotateTowards(direction, delta.normalized, degrees * Mathf.Deg2Rad, 0f).normalized;
        }
    }
}
