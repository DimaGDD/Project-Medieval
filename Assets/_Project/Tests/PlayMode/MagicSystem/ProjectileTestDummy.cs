using System;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public sealed class ProjectileTestDummy : MonoBehaviour, IDamageable, IDamageSource, IStatusSource, ICombatTarget
    {
        public GameObject SourceObject => gameObject;
        public MagicTag SourceTags => Tags;
        public MagicTag Tags => MagicTag.None;
        public Faction Faction => Faction.Player;
        public event Action<DamageContext, DamageResult> OnHit;
        public bool IsDead { get; set; }
        public MagicTag Traits => MagicTag.None;
        public int Hits;
        public DamageContext Last;
        public DamageResult Result = new DamageResult { FinalDamage = 10 };

        public DamageResult TakeDamage(DamageContext context)
        {
            Hits++;
            Last = context;
            OnHit?.Invoke(context, Result);
            return Result;
        }
    }
}
