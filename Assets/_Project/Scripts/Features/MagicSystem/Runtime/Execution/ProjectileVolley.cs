using Game.Features.MagicSystem.Targeting;
using Unity.Profiling;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    internal sealed class ProjectileVolley
    {
        internal const int Capacity = 10;
        internal struct Slot
        {
            public int Group;
            public Vector3 Direction;
            public ProjectileDelivery Shot;
        }

        private static readonly ProfilerMarker Reacquire = new ProfilerMarker("Magic.Reacquire");
        internal readonly Slot[] Slots = new Slot[Capacity];
        private readonly MagicTarget[] _targets = new MagicTarget[Capacity];
        private readonly float[] _retry = new float[Capacity];
        internal Transform Caster;
        internal Vector3 Aim;
        internal int Groups, Count, Remaining;
        internal bool Launching;
        internal float Radius;

        internal MagicTarget Target(int slot)
        {
            int group = Slots[slot].Group;
            return group >= 0 ? _targets[group] : null;
        }

        internal int Load(MagicTarget target)
        {
            int load = 0;
            for (int i = 0; i < Count; i++)
                if (Slots[i].Shot && Target(i) == target) load++;
            return load;
        }

        internal bool CanReach(int group, MagicTarget candidate, LayerMask obstacles)
        {
            var point = candidate.Position;
            for (int i = 0; i < Count; i++)
            {
                ref var slot = ref Slots[i];
                if (!slot.Shot || slot.Group != group) continue;
                var origin = slot.Shot.Position;
                if ((point - origin).sqrMagnitude > Radius * Radius ||
                    (Physics.Linecast(origin, point, out var hit, obstacles, QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(candidate.transform))) return false;
            }
            return true;
        }

        internal void UpdateTargets(ProjectilePool pool, float dt)
        {
            if (Groups == 0) return;
            using var scope = Reacquire.Auto();
            for (int g = 0; g < Groups; g++)
            {
                var old = _targets[g];
                if (old && old.Available) continue;
                if (ReferenceEquals(old, null) && (_retry[g] -= dt) > 0) continue;
                _targets[g] = null;
                int members = 0;
                var center = Vector3.zero;
                for (int i = 0; i < Count; i++)
                {
                    if (Slots[i].Group != g || !Slots[i].Shot) continue;
                    center += Slots[i].Shot.Position;
                    members++;
                }
                if (members == 0) continue;
                _targets[g] = pool.Query.Find(pool, this, g, center / members);
                _retry[g] = pool.SearchInterval;
            }
        }

        internal void Clear()
        {
            System.Array.Clear(Slots, 0, Count);
            System.Array.Clear(_targets, 0, Groups);
            System.Array.Clear(_retry, 0, Groups);
            Caster = null;
            Count = Groups = Remaining = 0;
            Radius = 0;
        }
    }
}
