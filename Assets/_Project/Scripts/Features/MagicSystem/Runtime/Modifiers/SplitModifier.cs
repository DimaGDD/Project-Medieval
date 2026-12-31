using Game.Features.MagicSystem.Execution;
using UnityEngine;

namespace Game.Features.MagicSystem.Modifiers
{
    internal static class SplitModifier
    {
        internal static void Apply(ProjectileVolley volley, int count, float spread)
        {
            var axis = Mathf.Abs(volley.Aim.y) > 0.99f ? Vector3.forward : Vector3.up;
            for (int i = 0; i < count; i++)
            {
                volley.Slots[i].Group = volley.Slots[0].Group;
                float angle = Mathf.Lerp(-spread, spread, (float)i / (count - 1));
                volley.Slots[i].Direction = Quaternion.AngleAxis(angle, axis) * volley.Aim;
            }
            volley.Count = count;
        }
    }
}
