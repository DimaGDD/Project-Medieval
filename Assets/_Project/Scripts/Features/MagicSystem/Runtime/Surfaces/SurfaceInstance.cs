using System;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Statuses;
using Game.Features.MagicSystem.Reactions;
using UnityEngine;

namespace Game.Features.MagicSystem.Surfaces
{
    public readonly struct SurfaceHandle : IEquatable<SurfaceHandle>
    {
        public readonly int Slot;
        public readonly long Generation;
        internal SurfaceHandle(int slot, long generation) { Slot = slot; Generation = generation; }
        public bool Equals(SurfaceHandle other) => Slot == other.Slot && Generation == other.Generation;
        public override bool Equals(object obj) => obj is SurfaceHandle other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Slot, Generation);
    }

    // A status can outlive the zone that applied it. Never reuse its source when recycling a slot.
    internal sealed class SurfaceSource : IDamageSource, IStatusSource
    {
        public GameObject SourceObject { get; }
        public Faction Faction { get; }
        public MagicTag Tags { get; }
        public MagicTag SourceTags => Tags;

        public SurfaceSource(in SurfaceRequest request)
        {
            var owner = request.Owner ?? (request.Source ? request.Source.GetComponent<IDamageSource>() : null);
            SourceObject = request.Source ? request.Source : owner?.SourceObject;
            Faction = owner?.Faction ?? (SourceObject ? SourceObject.GetComponent<ICombatTarget>()?.Faction : null) ?? Faction.Environment;
            Tags = owner?.Tags ?? MagicTag.None;
        }

        public Recipients Relation(Component target, ICombatTarget identity)
        {
            if (SourceObject && SourceObject == target.gameObject) return Recipients.Owner;
            var faction = identity?.Faction ?? Faction.None;
            if (faction is Faction.None or Faction.Neutral or Faction.Environment) return Recipients.Neutral;
            if (Faction is Faction.Environment or Faction.None or Faction.Neutral) return Recipients.Neutral;
            return faction == Faction ? Recipients.Ally : Recipients.Enemy;
        }
    }

    public sealed class SurfaceInstance
    {
        public SurfaceDefinition Definition { get; internal set; }
        public SurfaceHandle Handle { get; internal set; }
        public Vector3 Position { get; internal set; }
        public float Radius { get; internal set; }
        public float InitialRadius { get; internal set; }
        public float RemainingTime { get; internal set; }
        public StatusController Statuses { get; internal set; }
        public bool Active => Definition != null;
        internal SurfaceSource Source;
        internal SurfaceTrigger Trigger;
        internal SurfaceView View;
        internal float UntilTick, UntilWash;
        internal readonly ReactionSystem Reactions = new();
        internal readonly SurfaceContacts Contacts = new();
    }
}
