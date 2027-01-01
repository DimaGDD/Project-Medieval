using System;
using Game.Features.Core.Tags;
using UnityEngine;

namespace Game.Features.MagicSystem.Reactions
{
    [CreateAssetMenu(menuName = "Game/Magic/Reaction Rule")]
    public sealed class ReactionRule : ScriptableObject
    {
        public string Id;
        // Unity enum serialization cannot preserve high bits such as Wet (34).
        [SerializeField] private ulong _requiredTagA, _requiredTagB;
        public MagicTag RequiredTagA { get => (MagicTag)_requiredTagA; set => _requiredTagA = (ulong)value; }
        public MagicTag RequiredTagB { get => (MagicTag)_requiredTagB; set => _requiredTagB = (ulong)value; }
        public ReactionPriority Priority;
        public ReactionOutcome[] Outcomes;
        [Min(0)] public float CooldownPerTarget = .1f;

        private static bool Single(ulong bit) => bit != 0 && (bit & (bit - 1)) == 0 && (bit & TagMask.All.Value) != 0;

        public bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(Id) || !Single(_requiredTagA) || !Single(_requiredTagB) ||
                !Enum.IsDefined(typeof(ReactionPriority), Priority) || !float.IsFinite(CooldownPerTarget) ||
                CooldownPerTarget < 0 || Outcomes == null || Outcomes.Length == 0) return false;
            foreach (var effect in Outcomes) if (!effect.Valid) return false;
            return true;
        }
    }
}
