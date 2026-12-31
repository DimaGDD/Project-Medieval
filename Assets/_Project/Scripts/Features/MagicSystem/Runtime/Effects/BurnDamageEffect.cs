using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Statuses;
using Game.Features.MagicSystem.Targeting;
using UnityEngine;

namespace Game.Features.MagicSystem
{
    [CreateAssetMenu(menuName = "Game/Magic/Effects/Burn Damage")]
    public sealed class BurnDamageEffect : StatusEffect
    {
        [Min(0)] public float DamagePerStack = 2f;

        public override void Apply(StatusInstance instance)
        {
            var target = instance.Target;
            if (!target || !target.TryGetComponent<IDamageable>(out var receiver)) return;
            if (target.TryGetComponent<MagicTarget>(out var marker) && !marker.Alive) return;
            var source = instance.Source is CasterStatusSource adapter
                ? adapter.Caster : instance.Source as IDamageSource;
            var result = receiver.TakeDamage(new DamageContext
            {
                BaseAmount = DamagePerStack * instance.Stacks,
                Type = DamageType.Fire,
                Tags = MagicTag.Fire | MagicTag.Burn,
                Source = source,
                Target = target,
                HitPoint = target.transform.position
            });
            if (result.Killed)
            {
                if (marker) marker.Alive = false;
                instance.RemainingTime = 0;
                instance.TickTimer = 0;
            }
        }
    }
}
