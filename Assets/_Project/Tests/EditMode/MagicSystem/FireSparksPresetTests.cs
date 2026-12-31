using System.Collections.Generic;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Presets;
using Game.Features.MagicSystem.Statuses;
using NUnit.Framework;
using UnityEditor;

namespace Game.Features.MagicSystem.Tests
{
    public sealed class FireSparksPresetTests
    {
        private const string Root = "Assets/_Project/Data/Magic/";

        [TestCase(false)]
        [TestCase(true)]
        public void RealAssetsPreserveModifierOrderAndDamage(bool focus)
        {
            var preset = AssetDatabase.LoadAssetAtPath<SpellPreset>(Root + "Presets/Spell_FireSparks.asset");
            var library = AssetDatabase.LoadAssetAtPath<RuneLibrary>(Root + "RuneLibrary.asset");
            library.RebuildIndex();
            Assert.IsTrue(library.IsValid);
            Assert.IsTrue(preset.Validate().IsValid);
            var runes = new List<RuneDefinition>(preset.Runes);
            Assert.AreSame(library.GetById("rune_modifier_homing"), runes[3]);
            if (focus) (runes[2], runes[3]) = (runes[3], runes[2]);
            var graph = SpellCompiler.Compile(new SpellAssembly(runes)).Graph;
            Assert.AreEqual(3, graph.Delivery.ProjectileCount);
            Assert.AreEqual(15, graph.Delivery.Speed);
            Assert.AreEqual(20, graph.Delivery.Range);
            Assert.AreEqual(24, graph.Damages[0].Amount);
            Assert.AreEqual(2, graph.Modifiers.Count);
            Assert.AreEqual(ModifierType.Split, graph.Modifiers[focus ? 1 : 0].Type);
            Assert.AreEqual(ModifierType.Homing, graph.Modifiers[focus ? 0 : 1].Type);
            Assert.AreEqual(10, graph.Modifiers[focus ? 0 : 1].Value);
            Assert.AreEqual(MagicTag.Fire | MagicTag.Projectile | MagicTag.Homing | MagicTag.Split |
                MagicTag.Burn, graph.AggregateTags);
            Assert.AreEqual(1, graph.Statuses.Count);
            Assert.AreEqual(1, graph.Statuses[0].Stacks);
            var burn = graph.Statuses[0].Status;
            Assert.AreEqual(StatusStacking.Stack, burn.Stacking);
            Assert.AreEqual(3, burn.DefaultDuration);
            Assert.AreEqual(3, burn.MaxStacks);
            Assert.AreEqual(0.5f, burn.TickInterval);
            Assert.AreEqual(2, ((BurnDamageEffect)burn.OnTickEffects[0]).DamagePerStack);
        }
    }
}
