using Game.Features.MagicSystem.Statuses;
using Game.Features.MagicSystem.Surfaces;
using Unity.Profiling;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    [DefaultExecutionOrder(-190), DisallowMultipleComponent]
    public sealed class MagicTickManager : MonoBehaviour
    {
        private static readonly ProfilerMarker Marker = new("Magic.WorldTick");
        public const float Interval = .1f;
        private double _elapsed;
        private StatusTickSystem _statuses;
        private SurfaceManager _surfaces;

        public DeliveryRegistry Deliveries { get; } = new();
        private void OnDisable() => Deliveries.CancelAll();

        private void Awake() => _statuses = GetComponent<StatusTickSystem>();
        public void Bind(SurfaceManager world) => _surfaces = world;

        private void Update()
        {
            if ((_statuses && StatusTickSystem.Instance == _statuses) || (!_statuses && Deliveries.ActiveCount > 0)) Advance(Time.deltaTime);
        }

        public int Advance(float dt)
        {
            if (!float.IsFinite(dt) || dt <= 0) return 0;
            _elapsed += dt;
            int steps = 0;
            while (_elapsed + 1e-7 >= .1)
            {
                using var scope = Marker.Auto();
                _elapsed -= .1;
                steps++;
                if (_statuses && _statuses.isActiveAndEnabled) _statuses.Tick(Interval);
                if (_surfaces && _surfaces.isActiveAndEnabled) _surfaces.Tick();
                Deliveries.Tick(Interval);
            }
            return steps;
        }
    }
}
