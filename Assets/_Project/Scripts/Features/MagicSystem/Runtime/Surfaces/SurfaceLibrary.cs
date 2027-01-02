using System;
using System.Collections.Generic;
using Game.Features.MagicSystem.Reactions;
using UnityEngine;

namespace Game.Features.MagicSystem.Surfaces
{
    [CreateAssetMenu(menuName = "Game/Magic/Surface Library")]
    public sealed class SurfaceLibrary : ScriptableObject
    {
        public SurfaceDefinition[] Definitions = Array.Empty<SurfaceDefinition>();
        public ReactionRuleLibrary Contacts;
        public ReactionRuleLibrary Actors;
        public Material Material;
        private readonly Dictionary<string, SurfaceDefinition> _index = new(StringComparer.Ordinal);

        private void OnEnable() => Rebuild();

        public bool Rebuild()
        {
            _index.Clear();
            if (Definitions == null) return false;
            foreach (var d in Definitions)
                if (!d || !d.Valid || !_index.TryAdd(d.Id, d))
                {
                    _index.Clear();
                    return false;
                }
            return true;
        }

        public SurfaceDefinition Find(string id) => id != null && _index.TryGetValue(id, out var d) ? d : null;
    }
}
