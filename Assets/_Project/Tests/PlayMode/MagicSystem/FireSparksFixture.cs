using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Statuses;
using Game.Features.MagicSystem.Targeting;
using NUnit.Framework;
using UnityEngine;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public abstract class FireSparksFixture : ProjectileFixture
    {
        protected MagicTarget Center;
        protected BurnDamageEffect Effect;
        protected StatusController Status;

        [SetUp]
        public void SetupSparks()
        {
            Dummy.transform.position = Origin + Vector3.forward * 8;
            Center = Dummy.gameObject.AddComponent<MagicTarget>();
            Status = Dummy.gameObject.AddComponent<StatusController>();
            Effect = ScriptableObject.CreateInstance<BurnDamageEffect>();
            Burn.OnTickEffects = new StatusEffect[] { Effect };
            Burn.Stacking = StatusStacking.Stack;
            Burn.MaxStacks = 3;
            Pool.Prewarm(51);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void ReleaseEffect() => Object.Destroy(Effect);

        protected MagicTarget AddTarget(float x, float z)
        {
            var obj = Body("Side", Origin + new Vector3(x, 0, z));
            obj.AddComponent<ProjectileTestDummy>();
            var target = obj.AddComponent<MagicTarget>();
            Physics.SyncTransforms();
            return target;
        }

        protected static EffectGraph Sparks(bool focus = false, bool status = false, int count = 3,
            float radius = 10, float collisionRadius = 0.1f, StatusDefinition burn = null)
        {
            var split = new ModifierNode(ModifierType.Split, count);
            var homing = new ModifierNode(ModifierType.Homing, radius);
            var mods = count == 1 ? new[] { homing } : radius == 0 ? new[] { split } :
                focus ? new[] { homing, split } : new[] { split, homing };
            return new EffectGraph(new DeliveryNode(DeliveryType.Projectile, 15, 20, collisionRadius, 0, count),
                new[] { new DamageNode(DamageType.Fire, 24) },
                status ? new[] { new StatusNode(burn, 1) } : null,
                mods, MagicTag.Projectile | MagicTag.Fire);
        }
    }
}
