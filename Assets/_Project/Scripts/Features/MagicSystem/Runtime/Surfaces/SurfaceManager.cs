using System;
using System.Collections.Generic;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Reactions;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.Surfaces
{
    [DisallowMultipleComponent, RequireComponent(typeof(StatusTickSystem))]
    public sealed partial class SurfaceManager : MonoBehaviour, ISurfaceRequestSink
    {
        public const int Limit = 10;
        public SurfaceLibrary Library;
        public LayerMask Ground = 1, Actors = ~0;
        public int Count { get; private set; }
        public long Ticks { get; private set; }
        public event Action<SurfaceInstance> Created;
        public event Action<SurfaceHandle> Removed;
        private readonly SurfaceInstance[] _slots = new SurfaceInstance[Limit];
        private readonly Dictionary<Component, SurfaceInfluence> _actors = new(32);
        private readonly List<Component> _prune = new(32);
        private readonly SurfacePool _pool = new();
        private readonly Queue<Command> _pending = new(32);
        internal Collider[] Buffer = new Collider[128];
        private long _serial;
        private Mesh _disk;
        private bool _busy, _ready;
        internal bool Dirty;
        private enum Op { Create, Remove, Resize, Strike }
        private struct Command
        {
            public Op Action;
            public SurfaceHandle Handle;
            public SurfaceRequest Request;
            public float Value;
            public MagicTag Tags;
        }

        private void Start()
        {
            if (!Initialize(Library)) Debug.LogError("SurfaceManager needs a valid SurfaceLibrary.", this);
        }

        public bool Initialize(SurfaceLibrary library)
        {
            if (_ready) return Library == library;
            if (!library || !library.Rebuild()) return false;
            if (library.Contacts && !library.Contacts.Rebuild()) return false;
            Library = library;
            var clock = GetComponent<MagicTickManager>();
            if (!clock) clock = gameObject.AddComponent<MagicTickManager>();
            clock.Bind(this);
            _pool.Prewarm(transform, library);
            _disk = SurfaceTrigger.Disk();
            for (int i = 0; i < Limit; i++)
            {
                var obj = new GameObject("Surface " + i) { layer = 2 };
                obj.SetActive(false);
                obj.transform.SetParent(transform, false);
                var z = _slots[i] = new SurfaceInstance
                {
                    Statuses = obj.AddComponent<StatusController>(),
                    Trigger = obj.AddComponent<SurfaceTrigger>()
                };
                z.Trigger.Init(this, z, _disk);
            }
            return _ready = true;
        }

        public SurfaceInstance At(int index) => _slots[index];
        public SurfaceInstance Get(SurfaceHandle h)
        {
            if (!_ready || h.Generation == 0 || (uint)h.Slot >= Limit) return null;
            var zone = _slots[h.Slot];
            return zone.Active && zone.Handle.Equals(h) ? zone : null;
        }

        public void Request(in SurfaceRequest request) =>
            Submit(new Command { Action = Op.Create, Request = request });

        public bool TryCreate(in SurfaceRequest request, out SurfaceHandle handle)
        {
            handle = default;
            if (_busy || !_ready || !isActiveAndEnabled) return false;
            _busy = true;
            try
            {
                handle = Create(request);
                if (handle.Generation != 0) Reconcile(0);
                Drain();
                return handle.Generation != 0;
            }
            finally { _busy = false; }
        }

        public void Remove(SurfaceHandle h) => Submit(new Command { Action = Op.Remove, Handle = h });
        public void Resize(SurfaceHandle h, float radius) =>
            Submit(new Command { Action = Op.Resize, Handle = h, Value = radius });

        private void Submit(Command cmd)
        {
            if (!_ready || !isActiveAndEnabled) return;
            _pending.Enqueue(cmd);
            if (_busy) return;
            _busy = true;
            try { Drain(); }
            finally { _busy = false; }
        }

        private void Drain()
        {
            int budget = 64;
            while (_pending.Count > 0)
            {
                if (--budget < 0)
                {
                    _pending.Clear();
                    Debug.LogWarning("Surface command chain limit reached", this);
                    break;
                }
                var cmd = _pending.Dequeue();
                var z = Get(cmd.Handle);
                if (cmd.Action == Op.Create) Create(cmd.Request);
                else if (z == null) continue;
                else if (cmd.Action == Op.Remove) Release(z);
                else if (cmd.Action == Op.Resize) SetRadius(z, cmd.Value);
                else Resolve(z, cmd.Tags, cmd.Value, cmd.Request);
                Reconcile(0);
            }
        }

        private SurfaceHandle Create(in SurfaceRequest request)
        {
            var def = Library.Find(request.Id);
            if (!def || !float.IsFinite(request.Position.sqrMagnitude) ||
                !Physics.Raycast(request.Position + Vector3.up * .5f, Vector3.down,
                    out var hit, 12, Ground, QueryTriggerInteraction.Ignore)) return default;
            int index = 0;
            for (int i = 0; i < Limit; i++)
            {
                if (!_slots[i].Active) { index = i; break; }
                if (_slots[i].Handle.Generation < _slots[index].Handle.Generation) index = i;
            }
            if (_slots[index].Active) Release(_slots[index]);
            return Spawn(index, def, hit.point, def.Radius, new SurfaceSource(request));
        }

        private SurfaceHandle Spawn(int slot, SurfaceDefinition def, Vector3 position, float radius, SurfaceSource source)
        {
            var z = _slots[slot];
            z.Definition = def;
            z.Handle = new SurfaceHandle(slot, ++_serial);
            z.Position = position;
            z.InitialRadius = z.Radius = radius;
            z.Source = source;
            z.RemainingTime = def.Lifetime;
            z.UntilTick = def.TickInterval;
            z.UntilWash = def.WashInterval;
            z.Trigger.transform.position = position;
            z.Trigger.Resize();
            z.Trigger.gameObject.SetActive(true);
            z.View = _pool.Rent(z);
            Count++;
            Created?.Invoke(z);
            return z.Handle;
        }

        private void SetRadius(SurfaceInstance z, float radius)
        {
            if (!float.IsFinite(radius)) return;
            if (radius <= .0001f) { Release(z); return; }
            z.Radius = Mathf.Min(radius, z.InitialRadius);
            z.Trigger.Resize();
            if (z.View) z.View.Show(z);
        }

        private void Release(SurfaceInstance z, bool reset = false)
        {
            z.Contacts.Clear(z, reset);
            if (z.Statuses) z.Statuses.ResetForPool();
            z.Reactions.Reset();
            if (z.Trigger) z.Trigger.gameObject.SetActive(false);
            _pool.Return(z);
            z.Definition = null;
            z.Source = null;
            Count--;
            Removed?.Invoke(z.Handle);
        }

        internal int Query(SurfaceInstance z, float radius)
        {
            float half = z.Definition.Height * .5f;
            while (true)
            {
                int count = Physics.OverlapSphereNonAlloc(z.Position + Vector3.up * half,
                    Mathf.Sqrt(radius * radius + half * half) + .06f, Buffer, Actors, QueryTriggerInteraction.Collide);
                if (count < Buffer.Length) return count;
                Array.Resize(ref Buffer, Buffer.Length * 2);
            }
        }

        internal SurfaceInfluence Influence(Component root)
        {
            if (!_actors.TryGetValue(root, out var state))
            {
                if (root is ICombatTarget && !root.TryGetComponent<StatusController>(out _))
                    root.gameObject.AddComponent<StatusController>();
                if (Library.Actors && root is IDamageable && root.TryGetComponent<StatusController>(out _))
                {
                    if (!root.TryGetComponent<ReactionReceiver>(out var receiver))
                        receiver = root.gameObject.AddComponent<ReactionReceiver>();
                    if (!receiver.Library) receiver.Library = Library.Actors;
                    receiver.Surfaces = this;
                }
                _actors.Add(root, state = new SurfaceInfluence(root));
            }
            return state;
        }

        private void Reconcile(float dt)
        {
            Dirty = false;
            foreach (var z in _slots) if (z.Active) z.Contacts.Scan(this, z);
            _prune.Clear();
            foreach (var pair in _actors)
            {
                pair.Value.Sync(dt, false);
                if (pair.Value.Empty) _prune.Add(pair.Key);
            }
            foreach (var root in _prune) _actors.Remove(root);
        }

        private void FixedUpdate()
        {
            if (!_ready || _busy || !Dirty) return;
            _busy = true;
            try { Reconcile(0); Drain(); }
            finally { _busy = false; }
        }

        public void Tick()
        {
            if (!_ready || _busy) return;
            _busy = true;
            try
            {
                Ticks++;
                const float dt = MagicTickManager.Interval;
                Reconcile(dt);
                foreach (var z in _slots)
                {
                    if (!z.Active) continue;
                    if ((z.UntilTick -= dt) <= .00001f)
                    {
                        z.UntilTick += z.Definition.TickInterval;
                        foreach (var member in z.Contacts.Members) member.Apply(z, z.Definition.OnTickEffects);
                    }
                    if ((z.RemainingTime -= dt) <= .00001f) Remove(z.Handle);
                    else if (z.Definition.Kind == SurfaceKind.Oil) Wash(z, dt);
                }
                Drain();
            }
            finally { _busy = false; }
        }

        public void ResetWorld()
        {
            if (!_ready || _busy) return;
            _busy = true;
            try
            {
                foreach (var z in _slots) if (z.Active) Release(z, true);
                foreach (var item in _actors.Values) item.Sync(0, true);
                _actors.Clear();
                _prune.Clear();
                _pending.Clear();
                _struck.Clear();
                Array.Clear(Buffer, 0, Buffer.Length);
                Ticks = 0;
            }
            finally { _busy = false; }
        }

        private void OnDisable() => ResetWorld();
        private void OnDestroy() { if (_disk) Destroy(_disk); }
    }
}
