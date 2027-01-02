using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.Reactions
{
    public readonly struct SurfaceRequest
    {
        public readonly string Id;
        public readonly Vector3 Position;
        public readonly GameObject Source;
        public readonly IDamageSource Owner;
        public SurfaceRequest(string id, Vector3 position, GameObject source, IDamageSource owner = null)
        {
            Owner = owner;
            Id = id;
            Position = position;
            Source = source;
        }
    }

    public interface ISurfaceRequestSink { void Request(in SurfaceRequest request); }
    public interface IReactionVfxSink { void Spawn(string id, Vector3 position); }

    internal readonly struct ReactionContext
    {
        public readonly ReactionRule Rule;
        public readonly bool Full;
        public readonly IDamageSource Source;
        public readonly IStatusSource StatusSource;
        public readonly Vector3 Position;

        public ReactionContext(ReactionRule rule, bool full, IDamageSource source, IStatusSource statusSource, Vector3 position)
        {
            Rule = rule;
            Full = full;
            Source = source;
            StatusSource = statusSource;
            Position = position;
        }
    }
}
