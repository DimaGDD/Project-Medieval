using System.Collections.Generic;
using Game.Features.MagicSystem.Surfaces;
using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    internal abstract class AreaDelivery : ActiveDelivery
    {
        private Collider[] _hits = new Collider[16];
        private readonly HashSet<Component> _seen = new();
        private readonly List<(SurfaceTrigger sensor, SurfaceHandle id)> _surfaces = new();

        protected void Apply(float damage, bool impulse = false)
        {
            int count;
            int mask = Form.Type == DeliveryType.Zone ? ~0 : Executor.Targets.value;
            while ((count = Physics.OverlapSphereNonAlloc(Center, Form.Radius, _hits, mask,
                       QueryTriggerInteraction.Collide)) == _hits.Length)
                System.Array.Resize(ref _hits, _hits.Length * 2);
            try
            {
                for (int i = 0; i < count && Active; i++)
                {
                    var c = _hits[i];
                    if (!c || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                    if (c.TryGetComponent<SurfaceTrigger>(out var sensor))
                    {
                        if (Form.Type == DeliveryType.Zone && _seen.Add(sensor))
                            _surfaces.Add((sensor, sensor.Handle));
                        continue;
                    }
                    if ((Executor.Targets.value & (1 << c.gameObject.layer)) == 0 ||
                        c.transform.IsChildOf(Owner.transform)) continue;
                    var target = c.GetComponentInParent<IDamageable>() as Component;
                    if (target && target.gameObject == Owner) continue;
                    var body = c.attachedRigidbody;
                    var delta = (body ? body.worldCenterOfMass : c.bounds.center) - Center;
                    var direction = delta.sqrMagnitude > 1e-8f ? delta.normalized : Vector3.up;
                    if (impulse && body && !body.isKinematic && _seen.Add(body))
                        body.AddForce(direction * Form.ImpulseForce, ForceMode.Impulse);
                    if (target && _seen.Add(target))
                        SpellHitResolver.Resolve(c, c.ClosestPoint(Center), -direction, direction, Graph, in Cast, damage);
                }
                foreach (var (sensor, id) in _surfaces)
                {
                    if (!Active) break;
                    if (sensor && sensor.Handle.Generation == id.Generation && sensor.Accepts(Graph.AggregateTags))
                        sensor.Hit(Graph.AggregateTags, damage, sensor.transform.position, Cast.Caster);
                }
            }
            finally
            {
                _seen.Clear();
                _surfaces.Clear();
                System.Array.Clear(_hits, 0, count);
            }
        }
    }
}
