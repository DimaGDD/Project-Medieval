using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Presets;
using NUnit.Framework;
using UnityEngine;

namespace Game.Features.MagicSystem.Tests
{
    public sealed class DeliveryCompilationTests
    {
        [Test]
        public void AllFormsValidateTheirOwnParameters([Values] DeliveryType type)
        {
            var form = ScriptableObject.CreateInstance<FormRune>();
            var element = ScriptableObject.CreateInstance<ElementRune>();
            try
            {
                form.DeliveryType = type;
                form.BaseSpeed = type == DeliveryType.Projectile ? 1 : 0;
                form.BaseRadius = form.BaseRange = form.BaseDuration = 1;
                form.BaseImpulseForce = 7;
                form.BaseAbsorb = 25;
                var assembly = new SpellAssembly(new RuneDefinition[] { form, element });
                var graph = SpellCompiler.Compile(assembly).Graph;
                Assert.AreEqual(type, graph.Delivery.Type);
                Assert.AreEqual(type == DeliveryType.Shield ? 0 : 1, graph.Damages.Count);
                form.BaseRange = float.NaN;
                Assert.False(SpellCompiler.Compile(assembly).IsSuccess);
                form.BaseRange = float.PositiveInfinity;
                Assert.False(SpellCompiler.Compile(assembly).IsSuccess);
                form.BaseRange = form.BaseSpeed = form.BaseRadius = form.BaseAbsorb = form.BaseImpulseForce = 0;
                Assert.False(SpellCompiler.Compile(assembly).IsSuccess);
            }
            finally
            {
                Object.DestroyImmediate(form);
                Object.DestroyImmediate(element);
            }
        }
    }
}
