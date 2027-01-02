using System.Collections.Generic;
using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.Surfaces
{
    internal sealed class SurfaceContacts
    {
        internal readonly List<SurfaceInfluence> Members = new(16);
        private readonly List<Component> _found = new(16);

        internal static Component Root(Collider collider)
        {
            if (!collider || collider.TryGetComponent<SurfaceTrigger>(out _)) return null;
            var target = collider.GetComponentInParent<IDamageable>() as Component;
            if (!target) target = collider.GetComponentInParent<StatusController>();
            if (!target || target.TryGetComponent<SurfaceTrigger>(out _) ||
                (target is ICombatTarget identity && identity.IsDead)) return null;
            return target;
        }

        internal static bool Inside(Collider c, SurfaceInstance zone, float radius)
        {
            var bounds = c.bounds;
            var p = zone.Position;
            if (bounds.min.y > p.y + zone.Definition.Height || bounds.max.y < p.y - .05f) return false;
            p.y = Mathf.Clamp(bounds.center.y, p.y, p.y + zone.Definition.Height);
            var closest = c is BoxCollider or CapsuleCollider or SphereCollider ||
                c is MeshCollider mesh && mesh.convex ? c.ClosestPoint(p) : bounds.ClosestPoint(p);
            var delta = closest - p;
            return delta.x * delta.x + delta.z * delta.z <= radius * radius + .00001f;
        }

        public void Scan(SurfaceManager manager, SurfaceInstance zone)
        {
            _found.Clear();
            int count = manager.Query(zone, zone.Radius);
            for (int i = 0; i < count; i++)
            {
                var collider = manager.Buffer[i];
                if (collider.TryGetComponent<SurfaceTrigger>(out _) || !Inside(collider, zone, zone.Radius)) continue;
                var root = Root(collider);
                if (root && !_found.Contains(root)) _found.Add(root);
            }
            for (int i = Members.Count - 1; i >= 0; i--)
            {
                var member = Members[i];
                if (member.Root && _found.Contains(member.Root)) continue;
                Members.RemoveAt(i);
                member.Leave(zone);
            }
            foreach (var root in _found)
            {
                if (!root) continue;
                var member = manager.Influence(root);
                if (Members.Contains(member)) continue;
                Members.Add(member);
                member.Enter(zone);
            }
            _found.Clear();
        }

        public void Clear(SurfaceInstance zone, bool reset)
        {
            foreach (var member in Members) member.Leave(zone, reset);
            Members.Clear();
            _found.Clear();
        }
    }
}
