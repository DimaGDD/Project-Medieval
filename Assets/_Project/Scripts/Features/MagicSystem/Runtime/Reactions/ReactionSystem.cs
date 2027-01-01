using System.Collections.Generic;
using Game.Features.Core.Tags;

namespace Game.Features.MagicSystem.Reactions
{
    // One instance per target. The shared catalog contains no combat state.
    public sealed class ReactionSystem
    {
        private readonly Dictionary<string, double> _readyAt = new();

        public static ReactionRule Select(ReactionRuleLibrary library, TagMask incoming, TagMask target)
        {
            ReactionRule best = null;
            for (ulong a = incoming.Value; a != 0; a &= a - 1)
            for (ulong b = target.Value; b != 0; b &= b - 1)
            {
                var group = library.Find((MagicTag)(a & (~a + 1)), (MagicTag)(b & (~b + 1)));
                if (group.Count > 0 && (!best || ReactionRuleLibrary.Compare(group[0], best) < 0))
                    best = group[0];
            }
            return best;
        }

        public bool Begin(ReactionRule rule, double now)
        {
            if (_readyAt.TryGetValue(rule.Id, out double ready) && now < ready) return false;
            _readyAt[rule.Id] = now + rule.CooldownPerTarget;
            return true;
        }

        public void Reset() => _readyAt.Clear();
    }
}
