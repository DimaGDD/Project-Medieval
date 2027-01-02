using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    internal sealed class BeamDelivery : ActiveDelivery
    {
        private RaycastHit[] _hits = new RaycastHit[8];

        internal override void Tick(float dt)
        {
            var ray = new Ray(Cast.Origin, Cast.Direction);
            if (Cast.Aim != null && (Cast.Aim is Object o && !o || !Cast.Aim.TryGetRay(out ray)))
            {
                Finish();
                return;
            }
            Center = ray.origin;
            End = ray.GetPoint(Form.Range);
            int count;
            while ((count = Physics.RaycastNonAlloc(ray, _hits, Form.Range, Executor.Targets | Executor.Obstacles,
                       QueryTriggerInteraction.Collide)) == _hits.Length)
                System.Array.Resize(ref _hits, _hits.Length * 2);
            float best = float.PositiveInfinity;
            RaycastHit hit = default;
            for (int i = 0; i < count; i++)
            {
                var h = _hits[i];
                var c = h.collider;
                if (h.distance >= best || c.transform.IsChildOf(Owner.transform)) continue;
                if (c.isTrigger && !(c.GetComponentInParent<IDamageable>() is Component)) continue;
                best = h.distance;
                hit = h;
            }
            if (!hit.collider) return;
            End = hit.point;
            if ((Executor.Targets.value & (1 << hit.collider.gameObject.layer)) != 0)
                SpellHitResolver.Resolve(hit.collider, End, hit.normal, ray.direction, Graph, in Cast,
                    Graph.Damages[0].Amount * dt);
        }
    }
}
