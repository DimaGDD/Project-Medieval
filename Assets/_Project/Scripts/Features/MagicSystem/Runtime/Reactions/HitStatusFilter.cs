using System;
using System.Collections.Generic;
using Game.Features.Core.Combat;
using UnityEngine.Pool;

namespace Game.Features.MagicSystem.Reactions
{
    internal sealed class HitStatusFilter : IHitStatusFilter, IDisposable
    {
        private static readonly ObjectPool<HitStatusFilter> Pool = new(() => new HitStatusFilter());
        private readonly HashSet<string> _ids = new(StringComparer.Ordinal);

        public static HitStatusFilter Rent() => Pool.Get();
        public void Suppress(string statusId) => _ids.Add(statusId);
        public bool Contains(string statusId) => _ids.Contains(statusId);
        public void Dispose()
        {
            _ids.Clear();
            Pool.Release(this);
        }
    }
}
