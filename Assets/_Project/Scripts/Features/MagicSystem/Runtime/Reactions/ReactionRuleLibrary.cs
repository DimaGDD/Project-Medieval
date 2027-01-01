using System;
using System.Collections.Generic;
using Game.Features.Core.Tags;
using UnityEngine;

namespace Game.Features.MagicSystem.Reactions
{
    [CreateAssetMenu(menuName = "Game/Magic/Reaction Rule Library")]
    public sealed class ReactionRuleLibrary : ScriptableObject
    {
        public ReactionRule[] Rules = Array.Empty<ReactionRule>();
        private readonly Dictionary<(MagicTag, MagicTag), List<ReactionRule>> _index = new();

        private static (MagicTag, MagicTag) Key(MagicTag a, MagicTag b) => a <= b ? (a, b) : (b, a);
        internal static int Compare(ReactionRule x, ReactionRule y) => x.Priority == y.Priority
            ? string.CompareOrdinal(x.Id, y.Id) : (int)x.Priority - (int)y.Priority;

        private void OnEnable() => Rebuild();

        public bool Rebuild()
        {
            _index.Clear();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rule in Rules ?? Array.Empty<ReactionRule>())
            {
                if (!rule || !rule.IsValid() || !ids.Add(rule.Id))
                {
                    _index.Clear();
                    Debug.LogError($"Invalid or duplicate reaction rule in {name}: {(rule ? rule.Id : "missing")}", this);
                    return false;
                }
                var key = Key(rule.RequiredTagA, rule.RequiredTagB);
                if (!_index.TryGetValue(key, out var group)) _index.Add(key, group = new List<ReactionRule>());
                group.Add(rule);
            }
            foreach (var group in _index.Values) group.Sort(Compare);
            return true;
        }

        public IReadOnlyList<ReactionRule> Find(MagicTag a, MagicTag b) =>
            _index.TryGetValue(Key(a, b), out var group) ? group : Array.Empty<ReactionRule>();
    }
}
