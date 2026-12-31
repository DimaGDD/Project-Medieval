using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Pool;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Modifiers;
using Game.Features.MagicSystem.Targeting;
using Game.Features.MagicSystem.Presentation;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Game.Features.MagicSystem.PlayMode.Tests")]

namespace Game.Features.MagicSystem.Execution
{
    public sealed class ProjectilePool : MonoBehaviour
    {
        private static readonly ProfilerMarker StepMarker = new ProfilerMarker("Magic.Step");
        private static readonly ProfilerMarker ReleaseMarker = new ProfilerMarker("Magic.Release");
        [SerializeField, Min(0.01f)] private float _timeout = 30f;
        [SerializeField] private LayerMask _hitMask = ~0;
        private readonly List<ProjectileDelivery> _active = new List<ProjectileDelivery>(64);
        private readonly List<ProjectileDelivery> _finished = new List<ProjectileDelivery>(64);
        private ObjectPool<ProjectileDelivery> _pool;
        private readonly Stack<ProjectileVolley> _free = new Stack<ProjectileVolley>(64);
        private readonly List<ProjectileVolley> _volleys = new List<ProjectileVolley>(64);
        internal readonly ProjectileTargetQuery Query = new ProjectileTargetQuery();
        public int VolleyCount => _volleys.Count;
        public LayerMask TargetMask = ~0;
        public LayerMask ObstacleMask = 1;
        [Range(0, 90)] public float Spread = 12f;
        [Min(1)] public float TurnSpeed = 240f;
        [Min(0.01f)] public float SearchInterval = 0.1f;
        public Material CoreMaterial, TrailMaterial;
        public int ActiveCount => _active.Count;
        public int CreatedCount { get; private set; }
        public int OverflowCount { get; internal set; }
        public float Timeout { get => _timeout; set => _timeout = Mathf.Max(0.01f, value); }
        public LayerMask HitMask { get => _hitMask; set => _hitMask = value; }

        private void Awake()
        {
            _pool = new ObjectPool<ProjectileDelivery>(Create, actionOnDestroy: DestroyShot,
                defaultCapacity: 64);
        }

        private ProjectileDelivery Create()
        {
            var go = new GameObject("Magic Projectile");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var trigger = go.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            var shot = go.AddComponent<ProjectileDelivery>();
            shot.Initialize(this, body, trigger);
            if (CoreMaterial && TrailMaterial)
                shot.View = go.AddComponent<ProjectileView>().Initialize(CoreMaterial, TrailMaterial);
            CreatedCount++;
            return shot;
        }

        private static void DestroyShot(ProjectileDelivery shot)
        {
            if (shot) Destroy(shot.gameObject);
        }

        public void Prewarm(int count)
        {
            while (_free.Count < count) _free.Push(new ProjectileVolley());
            var batch = new ProjectileDelivery[count];
            for (int i = 0; i < count; i++) batch[i] = _pool.Get();
            for (int i = 0; i < count; i++) _pool.Release(batch[i]);
        }

        internal void Launch(EffectGraph graph, in CastContext context)
        {
            var volley = _free.Count > 0 ? _free.Pop() : new ProjectileVolley();
            _volleys.Add(volley);
            volley.Launching = true;
            try
            {
                ProjectileModifierPipeline.Prepare(volley, graph, in context, Spread);
                for (int i = 0; i < volley.Count; i++)
                {
                    var shot = _pool.Get();
                    _active.Add(shot);
                    volley.Slots[i].Shot = shot;
                    volley.Remaining++;
                    shot.Reserve(volley, i, context.Origin);
                }
                volley.UpdateTargets(this, 0);
                for (int i = 0; i < volley.Count; i++)
                    if (volley.Slots[i].Shot)
                        ((ISpellDelivery)volley.Slots[i].Shot).Launch(graph, in context);
            }
            catch
            {
                for (int i = 0; i < volley.Count; i++) volley.Slots[i].Shot?.Cancel();
                throw;
            }
            finally
            {
                // Initial overlap can resolve every member synchronously, even during a nested cast.
                volley.Launching = false;
                if (volley.Remaining == 0) Recycle(volley);
            }
        }

        private void Recycle(ProjectileVolley volley)
        {
            _volleys.Remove(volley);
            volley.Clear();
            _free.Push(volley);
        }

        internal void Retire(ProjectileDelivery shot)
        {
            _active.Remove(shot);
            var volley = shot.Volley;
            volley.Slots[shot.Index].Shot = null;
            if (--volley.Remaining == 0 && !volley.Launching) Recycle(volley);
            // Do not reuse the object while trigger callbacks from this step are pending.
            _finished.Add(shot);
        }

        private void Flush()
        {
            using var scope = ReleaseMarker.Auto();
            for (int i = 0; i < _finished.Count; i++) _pool.Release(_finished[i]);
            _finished.Clear();
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        internal void Step(float dt)
        {
            using var scope = StepMarker.Auto();
            Flush();
            for (int i = 0; i < _volleys.Count; i++) _volleys[i].UpdateTargets(this, dt);
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (i < _active.Count) _active[i].Step(dt);
            }
        }

        private void OnDisable() => CancelAll();

        public void CancelAll()
        {
            while (_active.Count > 0) _active[_active.Count - 1].Cancel();
            Flush();
        }

        private void OnDestroy() => _pool?.Dispose();
    }
}
