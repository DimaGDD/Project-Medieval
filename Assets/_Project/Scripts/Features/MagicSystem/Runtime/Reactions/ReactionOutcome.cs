using System;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.Reactions
{
    public enum ReactionAction { RemoveStatus, AddStatus, CreateSurface, DealDamage, SpawnVFX, SuppressStatus,
        ShrinkSurface, ReplaceSurface, Conduct }
    public enum RepeatPolicy { RespectCooldown, Always }

    [Serializable]
    public struct ReactionOutcome
    {
        public ReactionAction Action;
        public RepeatPolicy Repeat;
        public StatusDefinition Status;
        [Min(0)] public int Stacks;
        [Tooltip("Zero uses the status default.")] [Min(0)] public float Duration;
        public string ResourceId;
        public DamageType DamageType;
        [Min(0)] public float Damage;
        [SerializeField] private ulong _damageTags;
        public MagicTag DamageTags { get => (MagicTag)_damageTags; set => _damageTags = (ulong)value; }

        internal bool Valid => Enum.IsDefined(typeof(RepeatPolicy), Repeat) && (Action switch
        {
            ReactionAction.DealDamage => Damage > 0 && float.IsFinite(Damage),
            ReactionAction.ShrinkSurface or ReactionAction.Conduct => true,
            ReactionAction.SpawnVFX or ReactionAction.CreateSurface or ReactionAction.ReplaceSurface => !string.IsNullOrWhiteSpace(ResourceId),
            ReactionAction.AddStatus => Status && Duration >= 0 && float.IsFinite(Duration) && Stacks >= 0,
            ReactionAction.SuppressStatus or ReactionAction.RemoveStatus => Status && !string.IsNullOrWhiteSpace(Status.Id),
            _ => false
        });
    }
}
