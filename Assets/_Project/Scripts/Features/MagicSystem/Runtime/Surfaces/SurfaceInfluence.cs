using System.Collections.Generic;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Reactions;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.Surfaces
{
    // One aggregate per actor. Recompute from active zones instead of undoing multipliers.
    internal sealed class SurfaceInfluence
    {
        internal readonly Component Root;
        internal readonly ICombatTarget Identity;
        private readonly StatusController _statuses;
        private readonly IDamageable _damage;
        private readonly IHealable _heal;
        private readonly ITerrainMovement _movement;
        private readonly IResistancePenalty _penalty;
        private readonly List<SurfaceInstance> _zones = new(10);
        private readonly List<StatusInstance> _held = new(4);
        private readonly float[] _speed = new float[8], _grip = new float[8];
        private float _poisonTime;
        public bool Empty => _zones.Count == 0;
        internal bool Alive => Root && Root.gameObject.activeInHierarchy && Identity?.IsDead != true;
        private bool Wet => _statuses && _statuses.GetAggregateTags().Has(MagicTag.Wet);

        internal SurfaceInfluence(Component root)
        {
            Root = root;
            Identity = root.GetComponent<ICombatTarget>();
            _damage = root.GetComponent<IDamageable>();
            _heal = root.GetComponent<IHealable>();
            _movement = root.GetComponent<ITerrainMovement>();
            _penalty = root.GetComponent<IResistancePenalty>();
            _statuses = root.GetComponent<StatusController>();
        }

        private bool Allows(SurfaceInstance zone, SurfaceEffect effect) =>
            effect.Allows(zone.Source.Relation(Root, Identity), Identity?.Traits ?? MagicTag.None);

        public void Enter(SurfaceInstance zone)
        {
            _zones.Add(zone);
            Apply(zone, zone.Definition.OnEnterEffects);
        }

        public void Leave(SurfaceInstance zone, bool reset = false)
        {
            _zones.Remove(zone);
            if (!reset) Apply(zone, zone.Definition.OnExitEffects);
        }

        public void Apply(SurfaceInstance zone, SurfaceEffect[] effects)
        {
            foreach (var effect in effects)
            {
                if (!Alive || !Allows(zone, effect)) continue;
                switch (effect.Action)
                {
                    case SurfaceAction.Heal:
                        _heal?.Heal(effect.Amount);
                        break;
                    case SurfaceAction.Damage:
                        _damage?.TakeDamage(Hit(zone, effect));
                        break;
                    case SurfaceAction.Ignite:
                        if (_damage == null) break;
                        using (var filter = HitStatusFilter.Rent())
                        {
                            var hit = Hit(zone, effect);
                            hit.StatusFilter = filter;
                            bool wet = Wet;
                            var result = _damage.TakeDamage(hit);
                            if (Alive && _statuses && !result.Killed && !result.WasDodged && result.FinalDamage > 0 &&
                                !wet && !filter.Contains(effect.Status.Id))
                                _statuses.ApplyStatus(effect.Status, zone.Source);
                        }
                        break;
                }
            }
        }

        private DamageContext Hit(SurfaceInstance zone, SurfaceEffect effect) => new()
        {
            BaseAmount = effect.Amount, Type = effect.Type, Source = zone.Source, Target = Root.gameObject,
            Tags = zone.Definition.Tags, HitPoint = Root.transform.position
        };

        private StatusInstance Find(StatusDefinition def)
        {
            var active = _statuses.ActiveStatuses;
            for (int i = 0; i < active.Count; i++) if (active[i].Definition == def) return active[i];
            return null;
        }

        private void Hold(SurfaceInstance zone, StatusDefinition def, bool stack)
        {
            if (!_statuses) return;
            var inst = Find(def);
            if (inst == null || stack) inst = _statuses.ApplyStatus(def, zone.Source);
            if (inst == null || inst.Removed) return;
            if (!_held.Contains(inst)) _held.Add(inst);
            inst.Held = true;
        }

        public void Sync(float dt, bool reset)
        {
            if (!Root) return;
            foreach (var inst in _held) inst.Held = false;
            for (int i = 0; i < 8; i++) _speed[i] = _grip[i] = 1;
            float penalty = 0;
            bool poison = false;
            foreach (var zone in _zones)
            {
                if (reset || !Alive) break;
                int k = (int)zone.Definition.Kind;
                foreach (var effect in zone.Definition.OnEnterEffects)
                {
                    if (!Allows(zone, effect)) continue;
                    switch (effect.Action)
                    {
                        case SurfaceAction.Movement:
                            _speed[k] = Mathf.Min(_speed[k], 1 - effect.Amount);
                            _grip[k] = Mathf.Min(_grip[k], effect.Grip);
                            break;
                        case SurfaceAction.Resistance:
                            penalty = Mathf.Max(penalty, effect.Amount);
                            break;
                        case SurfaceAction.Hold:
                            Hold(zone, effect.Status, false);
                            break;
                        case SurfaceAction.Poison:
                            if (poison || !_statuses) break;
                            poison = true;
                            _poisonTime += dt;
                            bool add = _poisonTime + .00001f >= zone.Definition.PoisonInterval;
                            if (add) _poisonTime = 0;
                            Hold(zone, effect.Status, add && _statuses.GetStacks(effect.Status) < effect.Status.MaxStacks);
                            break;
                    }
                }
            }
            if (!poison) _poisonTime = 0;
            for (int i = _held.Count - 1; i >= 0; i--)
            {
                var inst = _held[i];
                if (inst.Held && !inst.Removed) continue;
                _held.RemoveAt(i);
                if (inst.Removed) continue;
                if (reset || !Alive) _statuses.RemoveStatus(inst.Definition);
                else inst.RemainingTime = inst.Definition.DefaultDuration;
            }
            float speed = 1, grip = 1;
            for (int i = 0; i < 8; i++) { speed *= _speed[i]; grip *= _grip[i]; }
            _movement?.SetTerrain(speed, grip);
            if (_penalty != null) _penalty.ResistancePenalty = penalty;
        }
    }
}
