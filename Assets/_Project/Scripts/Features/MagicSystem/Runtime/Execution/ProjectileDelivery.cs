using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Modifiers;
using Game.Features.MagicSystem.Targeting;
using Game.Features.MagicSystem.Presentation;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    public sealed class ProjectileDelivery : MonoBehaviour, ISpellDelivery
    {
        // A 50-shot volley can start inside all the other projectile triggers.
        private readonly RaycastHit[] _hits = new RaycastHit[128];
        private readonly Collider[] _overlaps = new Collider[128];
        private ProjectilePool _owner;
        private Rigidbody _body;
        private SphereCollider _trigger;
        private EffectGraph _graph;
        private CastContext _context;
        private Transform _caster;
        private Vector3 _direction;
        private float _remaining;
        private float _fanTime;
        private bool _flying;
        private bool _reserved;
        private Vector3 _origin;
        internal ProjectileVolley Volley { get; private set; }
        internal int Index { get; private set; }
        internal ProjectileView View;
        public MagicTarget Target => Volley?.Target(Index);
        internal Vector3 Position => _reserved ? _origin : _body.position;

        internal void Reserve(ProjectileVolley volley, int index, Vector3 origin)
        {
            Volley = volley;
            Index = index;
            _origin = origin;
            _reserved = true;
        }

        internal void Initialize(ProjectilePool owner, Rigidbody body, SphereCollider trigger)
        {
            _owner = owner;
            _body = body;
            _trigger = trigger;
        }

        void ISpellDelivery.Launch(EffectGraph graph, in CastContext context)
        {
            if (!_reserved) throw new System.InvalidOperationException("Projectile not reserved.");
            _reserved = false;
            _flying = true;
            _graph = graph;
            _context = context;
            _caster = context.Caster.SourceObject.transform;
            _direction = Volley.Slots[Index].Direction;
            _fanTime = Volley.Count > 1 ? 0.08f : 0f;
            var d = graph.Delivery;
            _remaining = Mathf.Min(d.Range / d.Speed, _owner.Timeout);
            _trigger.radius = Mathf.Max(d.Radius, 0.0001f);
            _trigger.enabled = d.Radius > 0;
            transform.position = context.Origin;
            gameObject.SetActive(true);
            _body.position = context.Origin;
            if (View) View.Begin();

            int count = Physics.OverlapSphereNonAlloc(context.Origin, d.Radius, _overlaps,
                _owner.HitMask, QueryTriggerInteraction.Collide);
            try
            {
                if (count == _overlaps.Length)
                {
                    Overflow();
                    return;
                }
                for (int i = 0; i < count; i++)
                {
                    if (!CanHit(_overlaps[i])) continue;
                    Contact(_overlaps[i]);
                    break;
                }
            }
            finally { System.Array.Clear(_overlaps, 0, count); }
        }

        internal void Step(float dt)
        {
            if (_fanTime > 0) _fanTime -= dt;
            else if (Volley.Groups > 0) _direction = HomingModifier.Steer(this, _direction, _owner.TurnSpeed * dt);
            var d = _graph.Delivery;
            float distance = Mathf.Min(dt, _remaining) * d.Speed;
            var start = _body.position;
            int count = d.Radius > 0
                ? Physics.SphereCastNonAlloc(start, d.Radius, _direction, _hits, distance,
                    _owner.HitMask, QueryTriggerInteraction.Collide)
                : Physics.RaycastNonAlloc(start, _direction, _hits, distance,
                    _owner.HitMask, QueryTriggerInteraction.Collide);
            if (count == _hits.Length)
            {
                Overflow();
                return;
            }

            // NonAlloc results have no guaranteed ordering.
            int nearest = -1;
            for (int i = 0; i < count; i++)
            {
                if ((nearest < 0 || _hits[i].distance < _hits[nearest].distance) && CanHit(_hits[i].collider))
                    nearest = i;
            }
            if (nearest >= 0)
            {
                var hit = _hits[nearest];
                Finish(hit.collider, hit.point, hit.normal);
                return;
            }

            _body.MovePosition(start + _direction * distance);
            _remaining -= dt;
            if (_remaining <= 0f) Cancel();
        }

        private bool CanHit(Collider other)
        {
            if (!_flying || !other || (_owner.HitMask.value & (1 << other.gameObject.layer)) == 0)
                return false;
            // A scene can host the world and the caster on the same transform.
            // Pooled ground sensors belong to the world, not to the caster's body.
            if (other.TryGetComponent<Surfaces.SurfaceTrigger>(out var zone))
                return zone.Accepts(_graph.AggregateTags);
            if (_caster && other.transform.IsChildOf(_caster)) return false;
            return !other.TryGetComponent<ProjectileDelivery>(out _);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (CanHit(other)) Contact(other);
        }

        private void Contact(Collider other)
        {
            // ClosestPoint is undefined for non-convex mesh and terrain colliders.
            var point = other is BoxCollider || other is SphereCollider || other is CapsuleCollider ||
                other is MeshCollider mesh && mesh.convex ? other.ClosestPoint(_body.position) : _body.position;
            var delta = _body.position - point;
            Finish(other, point, delta.sqrMagnitude > 1e-10f ? delta.normalized : -_direction);
        }

        private void Overflow()
        {
            _owner.OverflowCount++;
            Cancel();
        }

        internal void Cancel() => Finish(null, default, default);

        private void Finish(Collider other, Vector3 point, Vector3 normal)
        {
            if (!_flying && !_reserved) return;
            _reserved = false;
            _flying = false;
            _trigger.enabled = false;
            _owner.Retire(this);
            Volley = null;
            try
            {
                if (other) ProjectileHitResolver.Resolve(other, point, normal, _direction, _graph, in _context);
            }
            finally
            {
                _graph = null;
                _caster = null;
                _context = default;
                _direction = default;
                _remaining = 0;
                if (View) View.End();
                gameObject.SetActive(false);
            }
        }
    }
}
