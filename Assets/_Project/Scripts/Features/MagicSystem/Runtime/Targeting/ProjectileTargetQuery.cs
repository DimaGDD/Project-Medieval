using Game.Features.MagicSystem.Execution;
using Unity.Profiling;
using UnityEngine;

namespace Game.Features.MagicSystem.Targeting
{
    // One scratch buffer per pool. Searches are synchronous on the physics thread.
    internal sealed class ProjectileTargetQuery
    {
        private static readonly ProfilerMarker Search = new ProfilerMarker("Magic.Search");
        private readonly Collider[] _small = new Collider[32];
        private readonly Collider[] _large = new Collider[256];
        private readonly MagicTarget[] _seen = new MagicTarget[256];

        internal MagicTarget Find(ProjectilePool pool, ProjectileVolley volley, int group, Vector3 origin)
        {
            using var scope = Search.Auto();
            var buffer = _small;
            int count = Physics.OverlapSphereNonAlloc(origin, volley.Radius, buffer,
                pool.TargetMask, QueryTriggerInteraction.Ignore);
            if (count == buffer.Length)
            {
                System.Array.Clear(buffer, 0, count);
                buffer = _large;
                count = Physics.OverlapSphereNonAlloc(origin, volley.Radius, buffer,
                    pool.TargetMask, QueryTriggerInteraction.Ignore);
            }

            MagicTarget best = null;
            int seen = 0, bestLoad = int.MaxValue;
            float bestAlignment = -2f, bestDistance = float.MaxValue;
            if (count == buffer.Length) pool.OverflowCount++;
            else for (int i = 0; i < count; i++)
            {
                var target = buffer[i].GetComponentInParent<MagicTarget>();
                if (!target || !target.Available || (volley.Caster && target.transform.IsChildOf(volley.Caster))) continue;
                bool duplicate = false;
                for (int j = 0; j < seen; j++)
                    if (_seen[j] == target) { duplicate = true; break; }
                if (duplicate) continue;
                _seen[seen++] = target;
                var point = target.Position;
                var offset = point - origin;
                float distance = offset.sqrMagnitude;
                if (distance > volley.Radius * volley.Radius || !volley.CanReach(group, target, pool.ObstacleMask))
                    continue;

                int load = volley.Load(target);
                float alignment = Vector3.Dot(volley.Aim, offset.normalized);
                if (!VolleyTargetSelector.Prefer(load, alignment, distance, target,
                    bestLoad, bestAlignment, bestDistance, best)) continue;
                best = target;
                bestLoad = load;
                bestAlignment = alignment;
                bestDistance = distance;
            }
            System.Array.Clear(buffer, 0, count);
            System.Array.Clear(_seen, 0, seen);
            return best;
        }
    }
}
