using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Pool;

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
            CreatedCount++;
            return shot;
        }

        private static void DestroyShot(ProjectileDelivery shot)
        {
            if (shot) Destroy(shot.gameObject);
        }

        public void Prewarm(int count)
        {
            var batch = new ProjectileDelivery[count];
            for (int i = 0; i < count; i++) batch[i] = _pool.Get();
            for (int i = 0; i < count; i++) _pool.Release(batch[i]);
        }

        internal ProjectileDelivery Rent()
        {
            var shot = _pool.Get();
            _active.Add(shot);
            return shot;
        }

        internal void Retire(ProjectileDelivery shot)
        {
            _active.Remove(shot);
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
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (i < _active.Count) _active[i].Step(dt);
            }
        }

        private void OnDisable()
        {
            while (_active.Count > 0) _active[_active.Count - 1].Cancel();
            Flush();
        }

        private void OnDestroy() => _pool?.Dispose();
    }
}
