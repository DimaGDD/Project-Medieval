using System.Collections;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Presets;
using Game.Features.MagicSystem.Statuses;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public abstract class ProjectileFixture
    {
        protected GameObject Root;
        protected ProjectilePool Pool;
        protected SpellExecutor Executor;
        protected ProjectileTestDummy Caster, Dummy;
        protected StatusDefinition Burn;
        protected FormRune Form;
        protected ElementRune Fire;
        protected CastContext Cast;
        protected static readonly Vector3 Origin = new Vector3(0, 100, 0);
        protected readonly WaitForFixedUpdate Tick = new WaitForFixedUpdate();

        protected GameObject Body(string name, Vector3 position, Transform parent = null)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent ? parent : Root.transform);
            obj.transform.position = position;
            obj.AddComponent<BoxCollider>();
            return obj;
        }

        [SetUp]
        public void SetUp()
        {
            Root = new GameObject("Step 7 test");
            Pool = Root.AddComponent<ProjectilePool>();
            Executor = Root.AddComponent<SpellExecutor>();
            Executor.Pool = Pool;
            Caster = Body("Caster", Origin).AddComponent<ProjectileTestDummy>();
            Dummy = Body("Target", Origin + Vector3.forward * 4).AddComponent<ProjectileTestDummy>();
            Cast = new CastContext(Caster, Origin, Vector3.forward * 3);
            Burn = ScriptableObject.CreateInstance<StatusDefinition>();
            Burn.Id = "burn";
            Form = ScriptableObject.CreateInstance<FormRune>();
            Form.DeliveryType = DeliveryType.Projectile;
            Form.BaseSpeed = 10;
            Form.BaseRange = 20;
            Form.BaseRadius = 0.1f;
            Form.BaseDuration = 0;
            Form.BaseProjectileCount = 1;
            Form.Tags = MagicTag.Projectile;
            Fire = ScriptableObject.CreateInstance<ElementRune>();
            Fire.BaseDamage = 10;
            Fire.DamageType = DamageType.Fire;
            Fire.Tags = MagicTag.Fire;
            Fire.StatusStacks = 2;
            Physics.SyncTransforms();
        }

        protected EffectGraph Compile(bool burn = false)
        {
            Fire.OnHitStatus = burn ? Burn : null;
            var result = SpellCompiler.Compile(new SpellAssembly(new RuneDefinition[] { Form, Fire }));
            Assert.IsTrue(result.IsSuccess);
            return result.Graph;
        }

        protected IEnumerator Drain()
        {
            for (int i = 0; Pool.ActiveCount != 0 && i < 250; i++) yield return Tick;
            Assert.Zero(Pool.ActiveCount);
            Assert.Zero(Pool.OverflowCount);
            yield return Tick;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(Root);
            Object.Destroy(Burn);
            Object.Destroy(Form);
            Object.Destroy(Fire);
            yield return null;
        }
    }
}
