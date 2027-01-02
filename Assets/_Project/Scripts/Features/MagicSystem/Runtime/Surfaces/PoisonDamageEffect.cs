using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.Surfaces
{
    [CreateAssetMenu(menuName = "Game/Magic/Effects/Poison Damage")]
    public sealed class PoisonDamageEffect : StatusEffect
    {
        [Min(0)] public float DamagePerStack = 3;
        public override void Apply(StatusInstance instance)
        {
            var actor = instance.Target;
            if (!actor || !actor.TryGetComponent<IDamageable>(out var target)) return;
            target.TakeDamage(new DamageContext
            {
                BaseAmount = DamagePerStack * instance.Stacks, Type = DamageType.Poison,
                Tags = MagicTag.Poison | MagicTag.Poisoned, Source = instance.Source as IDamageSource,
                Target = actor, HitPoint = actor.transform.position
            });
        }
    }
}
