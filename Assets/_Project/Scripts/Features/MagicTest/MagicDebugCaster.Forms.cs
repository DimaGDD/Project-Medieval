using System.Collections.Generic;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Presets;
using UnityEngine;

namespace Game.Features.MagicTest
{
    public sealed partial class MagicDebugCaster : IAimSource, ICombatTarget
    {
        public Rigidbody PushTarget;
        public DeliveryType SelectedForm;
        public float Health { get; private set; } = 100;
        public bool IsDead => Health <= 0;
        public MagicTag Traits => MagicTag.None;
        public float Absorb => TryGetComponent<ShieldReceiver>(out var shield) ? shield.RemainingAbsorb : 0;
        public DeliveryRegistry Registry => Executor.World.Deliveries;
        public float ShieldTime => _shield.Remaining;
        public float ZoneTime => _lastZone.Remaining;
        private Vector3 _pushHome;
        private DeliveryHandle _channel, _shield, _lastZone;
        private readonly EffectGraph[] _forms = new EffectGraph[6];
        private readonly List<(DeliveryHandle handle, LineRenderer line)> _zones = new();
        private readonly Stack<LineRenderer> _spare = new();
        private LineRenderer _beam, _aura;

        private void PrepareForms()
        {
            Executor.World = GetComponent<MagicTickManager>();
            Executor.Targets = Executor.Pool.TargetMask;
            Executor.Obstacles = Executor.Pool.ObstacleMask;
            if (World) Executor.Ground = World.Ground;
            if (PushTarget) _pushHome = PushTarget.position;
            _beam = Line(false);
            _aura = Line(true);
            var form = ScriptableObject.CreateInstance<FormRune>();
            var fire = ScriptableObject.CreateInstance<ElementRune>();
            fire.DamageType = DamageType.Fire;
            fire.Tags = MagicTag.Fire | MagicTag.Heat;
            fire.BaseDamage = 20;
            form.BaseImpulseForce = 7;
            form.BaseAbsorb = 50;
            form.BaseRange = 24;
            for (int i = 1; i < _forms.Length; i++)
            {
                form.DeliveryType = (DeliveryType)i;
                form.Tags = (MagicTag)(1UL << i);
                form.BaseRadius = i == (int)DeliveryType.Zone ? 3 : 9;
                form.BaseDuration = i == (int)DeliveryType.Shield ? 10 : 5;
                _forms[i] = SpellCompiler.Compile(new SpellAssembly(new RuneDefinition[] { form, fire })).Graph;
            }
            Destroy(form);
            Destroy(fire);
        }

        public bool TryGetRay(out Ray ray)
        {
            ray = Sight.ViewportPointToRay(new Vector3(.5f, .5f));
            return !IsDead;
        }

        public void StopChannel() => _channel.Cancel();

        public void Strike(float damage)
        {
            if (TryGetComponent<ShieldReceiver>(out var shield)) damage = shield.Absorb(damage);
            Health = Mathf.Max(0, Health - damage);
        }

        private void CastForm()
        {
            TryGetRay(out var ray);
            if (SelectedForm == DeliveryType.Zone)
            {
                var point = Aim();
                ray = new Ray(transform.position, point - transform.position - Vector3.up * transform.position.y);
            }
            if (SelectedForm == DeliveryType.Beam || SelectedForm == DeliveryType.Aura) StopChannel();
            var handle = Executor.StartCast(_forms[(int)SelectedForm],
                new CastContext(this, ray.origin, ray.direction, aim: this));
            switch (SelectedForm)
            {
                case DeliveryType.Shield: _shield = handle; break;
                case DeliveryType.Zone:
                    if (!handle.Active) break;
                    _lastZone = handle;
                    var line = _spare.Count > 0 ? _spare.Pop() : Line(true);
                    Ring(line, handle.Center, 3);
                    _zones.Add((handle, line));
                    break;
                case DeliveryType.Aura:
                case DeliveryType.Beam: _channel = handle; break;
            }
        }

        private LineRenderer Line(bool loop)
        {
            var line = new GameObject("Spell range").AddComponent<LineRenderer>();
            line.transform.SetParent(transform);
            line.sharedMaterial = Executor.Pool.TrailMaterial;
            line.widthMultiplier = loop ? .055f : .11f;
            line.loop = loop;
            line.positionCount = loop ? 64 : 2;
            line.enabled = false;
            return line;
        }

        private static void Ring(LineRenderer line, Vector3 center, float radius)
        {
            line.enabled = true;
            for (int i = 0; i < 64; i++)
            {
                float a = Mathf.PI * i / 32;
                line.SetPosition(i, center + new Vector3(Mathf.Cos(a) * radius, .07f, Mathf.Sin(a) * radius));
            }
        }

        private void DrawForms()
        {
            _beam.enabled = _channel.Active && Registry.Count(DeliveryType.Beam) > 0;
            _aura.enabled = _channel.Active && !_beam.enabled;
            if (_beam.enabled)
            {
                _beam.SetPosition(0, transform.position);
                _beam.SetPosition(1, _channel.End);
            }
            if (_aura.enabled) Ring(_aura, transform.position, 9);
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var zone = _zones[i];
                if (zone.handle.Active) continue;
                zone.line.enabled = false;
                _spare.Push(zone.line);
                _zones.RemoveAt(i);
            }
        }

        private void ResetForms()
        {
            Registry.CancelAll(Executor);
            Health = 100;
            DrawForms();
            if (!PushTarget) return;
            PushTarget.linearVelocity = PushTarget.angularVelocity = Vector3.zero;
            PushTarget.position = _pushHome;
            PushTarget.rotation = Quaternion.identity;
        }
    }
}
