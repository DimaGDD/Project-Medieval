using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Presets;
using Game.Features.MagicSystem.Statuses;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Features.MagicSystem.Tests
{
    public class SpellCompilerStep6PermanentTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        private static void SetId(RuneDefinition rune, string id)
        {
            var serialized = new SerializedObject(rune);
            serialized.FindProperty("_id").stringValue = id;
            serialized.ApplyModifiedProperties();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_created[i]);
                }
            }
            _created.Clear();
        }

        private FormRune MakeForm(string id, MagicTag tags = MagicTag.None)
        {
            var rune = ScriptableObject.CreateInstance<FormRune>();
            _created.Add(rune);
            SetId(rune, id);
            rune.Tags = tags;
            rune.DeliveryType = DeliveryType.Projectile;
            rune.BaseSpeed = 10f;
            rune.BaseRange = 20f;
            rune.BaseRadius = 1f;
            rune.BaseDuration = 2f;
            rune.BaseProjectileCount = 1;
            return rune;
        }

        private ElementRune MakeElement(string id, MagicTag tags = MagicTag.None)
        {
            var rune = ScriptableObject.CreateInstance<ElementRune>();
            _created.Add(rune);
            SetId(rune, id);
            rune.Tags = tags;
            rune.DamageType = DamageType.Fire;
            rune.BaseDamage = 10f;
            rune.StatusStacks = 1;
            return rune;
        }

        private ModifierRune MakeModifier(string id, ModifierType type, float value, MagicTag tags = MagicTag.None)
        {
            var rune = ScriptableObject.CreateInstance<ModifierRune>();
            _created.Add(rune);
            SetId(rune, id);
            rune.Tags = tags;
            rune.ModifierType = type;
            rune.Value = value;
            return rune;
        }

        private AmplifierRune MakeAmplifier(string id, float multiplier, int flatBonus, MagicTag tags = MagicTag.None)
        {
            var rune = ScriptableObject.CreateInstance<AmplifierRune>();
            _created.Add(rune);
            SetId(rune, id);
            rune.Tags = tags;
            rune.AmplifierType = AmplifierType.Damage;
            rune.Multiplier = multiplier;
            rune.FlatBonus = flatBonus;
            return rune;
        }

        private StatusDefinition MakeStatus(string id, MagicTag tags = MagicTag.None)
        {
            var status = ScriptableObject.CreateInstance<StatusDefinition>();
            _created.Add(status);
            status.Id = id;
            status.Tags = tags;
            return status;
        }

        private SpellAssembly MakeAssembly(params RuneDefinition[] runes)
        {
            return new SpellAssembly(new List<RuneDefinition>(runes));
        }

        private SpellPreset MakePreset(params RuneDefinition[] runes)
        {
            var preset = ScriptableObject.CreateInstance<SpellPreset>();
            _created.Add(preset);
            var field = typeof(SpellPreset).GetField("_runes", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field.SetValue(preset, new List<RuneDefinition>(runes));
            return preset;
        }

        [Test]
        public void SpellCompiler_ValidProjectilePreset_CompilesGraph()
        {
            var form = MakeForm("form", MagicTag.Projectile);
            var element = MakeElement("element", MagicTag.Fire);
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            Assert.IsTrue(result.IsSuccess);
            Assert.NotNull(result.Graph);
            Assert.AreEqual(DeliveryType.Projectile, result.Graph.Delivery.Type);
            Assert.AreEqual(1, result.Graph.Damages.Count);
            Assert.AreEqual(10f, result.Graph.Damages[0].Amount);
            Assert.AreEqual(MagicTag.Projectile | MagicTag.Fire, result.Graph.AggregateTags);
        }

        [Test]
        public void SpellCompiler_InvalidPreset_ReturnsValidationErrors()
        {
            var form = MakeForm("form");
            var result = SpellCompiler.Compile(MakeAssembly(form));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
            Assert.IsTrue(result.Validation.Errors.Contains(SpellPresetErrorCode.TooFewRunes));
        }

        [Test]
        public void SpellCompiler_UnsupportedForm_ReturnsError()
        {
            var form = MakeForm("form");
            form.DeliveryType = DeliveryType.Beam;
            var element = MakeElement("element");
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.UnsupportedForm));
        }

        [Test]
        public void SpellCompiler_UnsupportedModifier_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var modifier = MakeModifier("modifier", ModifierType.Chain, 1f);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, modifier));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.UnsupportedModifier));
        }

        [Test]
        public void SpellCompiler_UnsupportedAmplifier_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var amplifier = ScriptableObject.CreateInstance<AmplifierRune>();
            _created.Add(amplifier);
            SetId(amplifier, "amp");
            amplifier.AmplifierType = AmplifierType.Speed;
            var result = SpellCompiler.Compile(MakeAssembly(form, element, amplifier));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.UnsupportedAmplifier));
        }

        [Test]
        public void SpellCompiler_InvalidFormData_ReturnsError()
        {
            var form = MakeForm("form");
            form.BaseSpeed = 0f;
            var element = MakeElement("element");
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidForm));
        }

        [Test]
        public void SpellCompiler_InvalidElementData_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            element.BaseDamage = -1f;
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidElement));
        }

        [Test]
        public void SpellCompiler_InvalidAmplifierData_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var amplifier = MakeAmplifier("amp", float.NaN, 0);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, amplifier));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidAmplifier));
        }

        [Test]
        public void SpellCompiler_InvalidSplitValue_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var split = MakeModifier("split", ModifierType.Split, 1f);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, split));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidModifier));
        }

        [Test]
        public void SpellCompiler_MultipleSplits_LastSplitWins()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var first = MakeModifier("split1", ModifierType.Split, 2f);
            var second = MakeModifier("split2", ModifierType.Split, 5f);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, first, second));
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(5, result.Graph.Delivery.ProjectileCount);
            Assert.AreEqual(2, result.Graph.Modifiers.Count(m => m.Type == ModifierType.Split));
        }

        [Test]
        public void SpellCompiler_MultipleSplits_InvalidSplit_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var first = MakeModifier("split1", ModifierType.Split, 2f);
            var second = MakeModifier("split2", ModifierType.Split, 1f);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, first, second));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidModifier));
        }

        [Test]
        public void SpellCompiler_NullStatus_DoesNotCreateStatusNode()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            element.OnHitStatus = null;
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(0, result.Graph.Statuses.Count);
        }

        [Test]
        public void SpellCompiler_StatusPresent_CreatesStatusNodeAndTags()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var status = MakeStatus("status", MagicTag.Burn);
            element.OnHitStatus = status;
            element.StatusStacks = 3;
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(1, result.Graph.Statuses.Count);
            Assert.AreSame(status, result.Graph.Statuses[0].Status);
            Assert.AreEqual(3, result.Graph.Statuses[0].Stacks);
            Assert.IsTrue((result.Graph.AggregateTags & MagicTag.Burn) != 0);
        }

        [Test]
        public void SpellCompiler_InvalidStatusStacks_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var status = MakeStatus("status");
            element.OnHitStatus = status;
            element.StatusStacks = 0;
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidElement));
        }

        [Test]
        public void SpellCompiler_AmplifierDamage_AppliesSequentially()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            element.BaseDamage = 20f;
            var first = MakeAmplifier("amp1", 0.2f, 2);
            var second = MakeAmplifier("amp2", 0.2f, 3);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, first, second));
            Assert.IsTrue(result.IsSuccess);
            float expected = MathF.Max(0f, (MathF.Max(0f, (20f + 2f) * 1.2f) + 3f) * 1.2f);
            Assert.AreEqual(expected, result.Graph.Damages[0].Amount, 0.0001f);
        }

        [Test]
        public void SpellCompiler_AmplifierNegativeBonus_ClampsDamageToZero()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            element.BaseDamage = 5f;
            var amplifier = MakeAmplifier("amp", -2f, 0);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, amplifier));
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(0f, result.Graph.Damages[0].Amount);
        }

        [Test]
        public void SpellCompiler_SplitTotalCount_UsesValue()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var split = MakeModifier("split", ModifierType.Split, 3f);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, split));
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(3, result.Graph.Delivery.ProjectileCount);
        }

        [Test]
        public void SpellCompiler_Homing_IsMarkerOnly()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var homing = MakeModifier("homing", ModifierType.Homing, 7f);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, homing));
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(1, result.Graph.Modifiers.Count);
            Assert.AreEqual(ModifierType.Homing, result.Graph.Modifiers[0].Type);
            Assert.AreEqual(7f, result.Graph.Modifiers[0].Value);
        }

        [Test]
        public void SpellCompiler_InvalidHomingValue_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var homing = MakeModifier("homing", ModifierType.Homing, float.NaN);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, homing));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidModifier));

            var homingInfinity = MakeModifier("homing2", ModifierType.Homing, float.PositiveInfinity);
            var result2 = SpellCompiler.Compile(MakeAssembly(MakeForm("form2"), MakeElement("element2"), homingInfinity));
            Assert.IsFalse(result2.IsSuccess);
            Assert.IsTrue(result2.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidModifier));
        }

        [Test]
        public void SpellCompiler_AggregateTags_UsesActualRuneTags()
        {
            var form = MakeForm("form", MagicTag.Projectile | MagicTag.Split);
            var element = MakeElement("element", MagicTag.Fire);
            var split = MakeModifier("split", ModifierType.Split, 3f, MagicTag.Split);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, split));
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(MagicTag.Projectile | MagicTag.Fire | MagicTag.Split, result.Graph.AggregateTags);
        }

        [Test]
        public void SpellCompiler_DeterministicIndependentResults()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = MakeAssembly(form, element);
            var first = SpellCompiler.Compile(assembly);
            var second = SpellCompiler.Compile(assembly);
            Assert.IsTrue(first.IsSuccess && second.IsSuccess);
            Assert.AreEqual(first.Graph.Delivery.Speed, second.Graph.Delivery.Speed);
            Assert.AreEqual(first.Graph.Damages[0].Amount, second.Graph.Damages[0].Amount);
            Assert.AreEqual(first.Graph.AggregateTags, second.Graph.AggregateTags);
            Assert.AreNotSame(first.Graph, second.Graph);
        }

        [Test]
        public void SpellCompiler_PresetInput_Compiles()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var preset = MakePreset(form, element);
            var result = SpellCompiler.Compile(preset);
            Assert.IsTrue(result.IsSuccess);
            Assert.NotNull(result.Graph);
        }

        [Test]
        public void SpellCompilationResult_SuccessHasGraph()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            Assert.IsTrue(result.IsSuccess);
            Assert.NotNull(result.Graph);
        }

        [Test]
        public void SpellCompilationResult_FailureHasNoGraph()
        {
            var form = MakeForm("form");
            var result = SpellCompiler.Compile(MakeAssembly(form));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(result.Graph);
        }

        [Test]
        public void SpellCompilationResult_SuccessFactoryRejectsNullGraph()
        {
            Assert.Throws<ArgumentNullException>(() => SpellCompilationResult.Success(null));
        }

        [Test]
        public void EffectGraph_CollectionsAreReadOnly()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            Assert.Throws<NotSupportedException>(() => ((IList<DamageNode>)result.Graph.Damages).Add(new DamageNode(DamageType.Fire, 1f)));
            Assert.Throws<NotSupportedException>(() => ((IList<StatusNode>)result.Graph.Statuses).Add(new StatusNode(null, 1)));
            Assert.Throws<NotSupportedException>(() => ((IList<ModifierNode>)result.Graph.Modifiers).Add(new ModifierNode(ModifierType.Split, 2f)));
        }

        [Test]
        public void EffectGraph_HasNoDirectGameObjectFields()
        {
            foreach (var type in new[] { typeof(EffectGraph), typeof(DeliveryNode), typeof(DamageNode), typeof(StatusNode), typeof(ModifierNode) })
            {
                foreach (var field in type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance))
                {
                    Assert.IsFalse(typeof(UnityEngine.Component).IsAssignableFrom(field.FieldType), type.Name + " " + field.Name);
                    Assert.IsFalse(typeof(UnityEngine.GameObject).IsAssignableFrom(field.FieldType), type.Name + " " + field.Name);
                }
                foreach (var property in type.GetProperties())
                {
                    Assert.IsFalse(typeof(UnityEngine.Component).IsAssignableFrom(property.PropertyType), type.Name + " " + property.Name);
                    Assert.IsFalse(typeof(UnityEngine.GameObject).IsAssignableFrom(property.PropertyType), type.Name + " " + property.Name);
                }
            }
        }

        [Test]
        public void EffectGraph_ShallowImmutabilityLimitation()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var status = MakeStatus("status");
            element.OnHitStatus = status;
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            status.Tags = MagicTag.Burn;
            Assert.AreSame(status, result.Graph.Statuses[0].Status);
        }

        [Test]
        public void SpellCompilationCache_ReturnsSameGraphForSameVersion()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = MakeAssembly(form, element);
            var cache = new SpellCompilationCache(assembly);
            var first = cache.GetOrCompile();
            var second = cache.GetOrCompile();
            Assert.IsTrue(first.IsSuccess && second.IsSuccess);
            Assert.AreSame(first.Graph, second.Graph);
        }

        [Test]
        public void SpellCompilationCache_RecompilesAfterVersionChange()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = MakeAssembly(form, element);
            var cache = new SpellCompilationCache(assembly);
            var first = cache.GetOrCompile();
            Assert.IsTrue(assembly.TryAddRune(MakeModifier("split", ModifierType.Split, 3f)));
            var second = cache.GetOrCompile();
            Assert.IsTrue(second.IsSuccess);
            Assert.AreNotSame(first.Graph, second.Graph);
        }

        [Test]
        public void SpellCompilationCache_ExplicitInvalidation()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = MakeAssembly(form, element);
            var cache = new SpellCompilationCache(assembly);
            var first = cache.GetOrCompile();
            cache.Invalidate();
            var second = cache.GetOrCompile();
            Assert.IsTrue(first.IsSuccess && second.IsSuccess);
            Assert.AreNotSame(first.Graph, second.Graph);
        }

        [Test]
        public void SpellCompilationCache_InvalidAssemblyRepeated()
        {
            var form = MakeForm("form");
            var assembly = MakeAssembly(form);
            var cache = new SpellCompilationCache(assembly);
            var first = cache.GetOrCompile();
            var second = cache.GetOrCompile();
            Assert.IsFalse(first.IsSuccess);
            Assert.IsFalse(second.IsSuccess);
            Assert.IsNull(first.Graph);
            Assert.IsNull(second.Graph);
            Assert.AreSame(first, second);
        }

        [Test]
        public void SpellCompilationCache_InvalidateAllowsRecompile()
        {
            var form = MakeForm("form");
            var assembly = MakeAssembly(form);
            var cache = new SpellCompilationCache(assembly);
            var first = cache.GetOrCompile();
            cache.Invalidate();
            var second = cache.GetOrCompile();
            Assert.IsFalse(first.IsSuccess);
            Assert.IsFalse(second.IsSuccess);
            Assert.AreNotSame(first, second);
        }

        [Test]
        public void SpellCompilationCache_VersionChangeRecompilesInvalidAssembly()
        {
            var form = MakeForm("form");
            var assembly = MakeAssembly(form);
            var cache = new SpellCompilationCache(assembly);
            var first = cache.GetOrCompile();
            Assert.IsTrue(assembly.TryAddRune(MakeElement("element")));
            var second = cache.GetOrCompile();
            Assert.IsTrue(second.IsSuccess);
            Assert.AreNotSame(first, second);
        }

        [Test]
        public void SpellCompiler_InvalidFormData_NonFinite()
        {
            foreach (var setup in new Action<FormRune>[]
            {
                f => f.BaseSpeed = float.NaN,
                f => f.BaseRange = float.PositiveInfinity,
                f => f.BaseRadius = float.NegativeInfinity,
                f => f.BaseDuration = float.NaN,
                f => f.BaseProjectileCount = 0
            })
            {
                var form = MakeForm("form");
                setup(form);
                var element = MakeElement("element");
                var result = SpellCompiler.Compile(MakeAssembly(form, element));
                Assert.IsFalse(result.IsSuccess);
                Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidForm));
            }
        }

        [Test]
        public void SpellCompiler_InvalidElementData_NonFiniteOrStacks()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            element.BaseDamage = float.NaN;
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidElement));

            var form2 = MakeForm("form2");
            var element2 = MakeElement("element2");
            var status = MakeStatus("status");
            element2.OnHitStatus = status;
            element2.StatusStacks = 0;
            var result2 = SpellCompiler.Compile(MakeAssembly(form2, element2));
            Assert.IsFalse(result2.IsSuccess);
            Assert.IsTrue(result2.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidElement));
        }

        [Test]
        public void SpellCompiler_AmplifierOverflow_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            element.BaseDamage = float.MaxValue;
            var amplifier = MakeAmplifier("amp", 1f, 0);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, amplifier));
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(result.UnsupportedErrors.Contains(SpellCompilationErrorCode.InvalidAmplifier));
        }

        [Test]
        public void SpellCompiler_AmplifierClampsAfterFirstAmplifier()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            element.BaseDamage = 5f;
            var first = MakeAmplifier("amp1", 0f, -100);
            var second = MakeAmplifier("amp2", 0f, 3);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, first, second));
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(3f, result.Graph.Damages[0].Amount, 0.0001f);
        }

        [Test]
        public void SpellCompiler_AggregateTags_IncludesAmplifierTagAndNotAutomaticSplitTag()
        {
            var form = MakeForm("form", MagicTag.Projectile);
            var element = MakeElement("element", MagicTag.Fire);
            var split = MakeModifier("split", ModifierType.Split, 3f, MagicTag.None);
            var amplifier = MakeAmplifier("amp", 0.2f, 2, MagicTag.Shrink);
            var result = SpellCompiler.Compile(MakeAssembly(form, element, split, amplifier));
            Assert.IsTrue(result.IsSuccess);
            Assert.IsTrue((result.Graph.AggregateTags & MagicTag.Shrink) != 0);
            Assert.IsFalse((result.Graph.AggregateTags & MagicTag.Split) != 0);
        }

        [Test]
        public void SpellCompiler_IndependentCompilationsWithStatusAndModifiers_AreContentEqual()
        {
            var status = MakeStatus("status", MagicTag.Burn);

            var form1 = MakeForm("form1", MagicTag.Projectile);
            var element1 = MakeElement("element1", MagicTag.Fire);
            element1.OnHitStatus = status;
            element1.StatusStacks = 2;
            var split1 = MakeModifier("split1", ModifierType.Split, 4f, MagicTag.Split);
            var homing1 = MakeModifier("homing1", ModifierType.Homing, 9f);
            var amplifier1 = MakeAmplifier("amp1", 0.25f, 1, MagicTag.Shrink);
            var result1 = SpellCompiler.Compile(MakeAssembly(form1, element1, split1, homing1, amplifier1));

            var form2 = MakeForm("form2", MagicTag.Projectile);
            var element2 = MakeElement("element2", MagicTag.Fire);
            element2.OnHitStatus = status;
            element2.StatusStacks = 2;
            var split2 = MakeModifier("split2", ModifierType.Split, 4f, MagicTag.Split);
            var homing2 = MakeModifier("homing2", ModifierType.Homing, 9f);
            var amplifier2 = MakeAmplifier("amp2", 0.25f, 1, MagicTag.Shrink);
            var result2 = SpellCompiler.Compile(MakeAssembly(form2, element2, split2, homing2, amplifier2));

            Assert.IsTrue(result1.IsSuccess && result2.IsSuccess);
            Assert.AreNotSame(result1.Graph, result2.Graph);

            Assert.AreEqual(result1.Graph.Delivery.Type, result2.Graph.Delivery.Type);
            Assert.AreEqual(result1.Graph.Delivery.Speed, result2.Graph.Delivery.Speed);
            Assert.AreEqual(result1.Graph.Delivery.Range, result2.Graph.Delivery.Range);
            Assert.AreEqual(result1.Graph.Delivery.Radius, result2.Graph.Delivery.Radius);
            Assert.AreEqual(result1.Graph.Delivery.Duration, result2.Graph.Delivery.Duration);
            Assert.AreEqual(result1.Graph.Delivery.ProjectileCount, result2.Graph.Delivery.ProjectileCount);

            Assert.AreEqual(result1.Graph.Damages.Count, result2.Graph.Damages.Count);
            for (int i = 0; i < result1.Graph.Damages.Count; i++)
            {
                Assert.AreEqual(result1.Graph.Damages[i].Type, result2.Graph.Damages[i].Type);
                Assert.AreEqual(result1.Graph.Damages[i].Amount, result2.Graph.Damages[i].Amount);
            }

            Assert.AreEqual(result1.Graph.Statuses.Count, result2.Graph.Statuses.Count);
            for (int i = 0; i < result1.Graph.Statuses.Count; i++)
            {
                Assert.AreSame(result1.Graph.Statuses[i].Status, result2.Graph.Statuses[i].Status);
                Assert.AreEqual(result1.Graph.Statuses[i].Stacks, result2.Graph.Statuses[i].Stacks);
            }

            Assert.AreEqual(result1.Graph.Modifiers.Count, result2.Graph.Modifiers.Count);
            for (int i = 0; i < result1.Graph.Modifiers.Count; i++)
            {
                Assert.AreEqual(result1.Graph.Modifiers[i].Type, result2.Graph.Modifiers[i].Type);
                Assert.AreEqual(result1.Graph.Modifiers[i].Value, result2.Graph.Modifiers[i].Value);
            }

            Assert.AreEqual(result1.Graph.AggregateTags, result2.Graph.AggregateTags);
        }

        [Test]
        public void SpellCompilationCache_RuneParameterChangeRequiresInvalidation()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = MakeAssembly(form, element);
            var cache = new SpellCompilationCache(assembly);

            var first = cache.GetOrCompile();
            Assert.IsTrue(first.IsSuccess);
            float oldSpeed = first.Graph.Delivery.Speed;

            form.BaseSpeed = 999f;

            var cached = cache.GetOrCompile();
            Assert.AreSame(first, cached);
            Assert.AreEqual(oldSpeed, cached.Graph.Delivery.Speed);

            cache.Invalidate();
            var recompiled = cache.GetOrCompile();
            Assert.IsTrue(recompiled.IsSuccess);
            Assert.AreNotSame(first, recompiled);
            Assert.AreEqual(999f, recompiled.Graph.Delivery.Speed);
        }

        [Test]
        public void SpellCompiler_NullStatus_NoStatusTags()
        {
            var form = MakeForm("form", MagicTag.Projectile);
            var element = MakeElement("element", MagicTag.Fire);
            element.OnHitStatus = null;
            var result = SpellCompiler.Compile(MakeAssembly(form, element));
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(MagicTag.Projectile | MagicTag.Fire, result.Graph.AggregateTags);
        }
    }
}