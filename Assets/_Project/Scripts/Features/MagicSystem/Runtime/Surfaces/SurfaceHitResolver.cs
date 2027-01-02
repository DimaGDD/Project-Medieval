using System.Collections.Generic;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Reactions;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.Surfaces
{
    public sealed partial class SurfaceManager
    {
        private readonly HashSet<Component> _struck = new();

        internal ReactionRule Select(SurfaceInstance zone, MagicTag tags) => Library.Contacts
            ? ReactionSystem.Select(Library.Contacts, tags, zone.Statuses.GetAggregateTags().Add(zone.Definition.Tags))
            : null;

        public void Strike(SurfaceHandle h, MagicTag tags, float amount, Vector3 point, IDamageSource caster)
        {
            Submit(new Command
            {
                Action = Op.Strike, Handle = h, Tags = tags, Value = amount,
                Request = new SurfaceRequest(null, point, caster?.SourceObject, caster)
            });
        }

        private void Resolve(SurfaceInstance zone, MagicTag tags, float damage, in SurfaceRequest hit)
        {
            var rule = Select(zone, tags);
            if (!rule) return;
            bool full = zone.Reactions.Begin(rule, Time.timeAsDouble);
            Vector3 center = zone.Position;
            float radius = zone.Radius;
            foreach (var effect in rule.Outcomes)
            {
                if (!full && effect.Repeat != RepeatPolicy.Always) continue;
                switch (effect.Action)
                {
                    case ReactionAction.ShrinkSurface:
                        SetRadius(zone, radius - zone.InitialRadius * zone.Definition.ShrinkFraction);
                        break;
                    case ReactionAction.CreateSurface:
                        Request(new SurfaceRequest(effect.ResourceId, hit.Position, hit.Source, hit.Owner));
                        break;
                    case ReactionAction.ReplaceSurface:
                        var def = Library.Find(effect.ResourceId);
                        if (!def) break;
                        int slot = zone.Handle.Slot;
                        Release(zone);
                        Spawn(slot, def, center, radius, new SurfaceSource(hit));
                        return;
                    case ReactionAction.Conduct:
                        Conduct(zone, damage, hit.Owner);
                        break;
                }
            }
        }

        private void Wash(SurfaceInstance oil, float dt)
        {
            foreach (var water in _slots)
            {
                if (!water.Active || water.Definition.Kind != SurfaceKind.Water) continue;
                var d = water.Position - oil.Position;
                float r = water.Radius + oil.Radius;
                if (Mathf.Abs(d.y) > .25f || d.x*d.x + d.z*d.z > r*r) continue;
                if ((oil.UntilWash -= dt) <= .00001f)
                {
                    oil.UntilWash += oil.Definition.WashInterval;
                    Strike(oil.Handle, MagicTag.Water, 0, oil.Position, water.Source);
                }
                return;
            }
            oil.UntilWash = oil.Definition.WashInterval;
        }

        private void Conduct(SurfaceInstance zone, float damage, IDamageSource caster)
        {
            _struck.Clear();
            float range = zone.Radius + zone.Definition.ChainRange;
            int count = Query(zone, range);
            for (int i = 0; i < count; i++)
            {
                var collider = Buffer[i];
                var root = SurfaceContacts.Root(collider);
                if (!root || root is not IDamageable receiver || _struck.Contains(root)) continue;
                if (!SurfaceContacts.Inside(collider, zone, range)) continue;
                if (!SurfaceContacts.Inside(collider, zone, zone.Radius) &&
                    (!root.TryGetComponent<StatusController>(out var statuses) ||
                     !statuses.GetAggregateTags().Has(MagicTag.Wet))) continue;
                var relation = zone.Source.Relation(root, root.GetComponent<ICombatTarget>());
                if ((relation & zone.Definition.ConductTo) == 0) continue;
                _struck.Add(root);
                // Only surface contacts can start conduction. Secondary hits are actor-only.
                receiver.TakeDamage(new DamageContext
                {
                    Target = root.gameObject, Source = caster, Type = DamageType.Lightning, BaseAmount = damage,
                    Tags = MagicTag.Lightning | MagicTag.Chain, HitPoint = root.transform.position
                });
            }
            _struck.Clear();
        }
    }
}
