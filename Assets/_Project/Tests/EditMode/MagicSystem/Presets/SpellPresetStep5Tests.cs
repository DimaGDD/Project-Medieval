using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Presets;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Features.MagicSystem.Tests
{
    public class SpellPresetStep5Tests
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

        private FormRune MakeForm(string id)
        {
            var rune = ScriptableObject.CreateInstance<FormRune>();
            _created.Add(rune);
            SetId(rune, id);
            rune.DeliveryType = DeliveryType.Projectile;
            return rune;
        }

        private ElementRune MakeElement(string id)
        {
            var rune = ScriptableObject.CreateInstance<ElementRune>();
            _created.Add(rune);
            SetId(rune, id);
            rune.DamageType = Game.Features.Core.Combat.DamageType.Fire;
            rune.BaseDamage = 1f;
            return rune;
        }

        private ModifierRune MakeModifier(string id)
        {
            var rune = ScriptableObject.CreateInstance<ModifierRune>();
            _created.Add(rune);
            SetId(rune, id);
            rune.ModifierType = ModifierType.Split;
            return rune;
        }

        private AmplifierRune MakeAmplifier(string id)
        {
            var rune = ScriptableObject.CreateInstance<AmplifierRune>();
            _created.Add(rune);
            SetId(rune, id);
            rune.AmplifierType = AmplifierType.Damage;
            return rune;
        }

        private SpellPreset MakePreset(params RuneDefinition[] runes)
        {
            var preset = ScriptableObject.CreateInstance<SpellPreset>();
            _created.Add(preset);
            var field = typeof(SpellPreset).GetField("_runes", BindingFlags.NonPublic | BindingFlags.Instance);
            field.SetValue(preset, new List<RuneDefinition>(runes));
            return preset;
        }

        [Test]
        public void SpellPresetValidator_ValidPreset_ReturnsValid()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var modifier = MakeModifier("modifier");
            var amplifier = MakeAmplifier("amplifier");
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { form, element, modifier, amplifier });
            Assert.IsTrue(result.IsValid);
            Assert.AreEqual(0, result.Errors.Count);
        }

        [Test]
        public void SpellPresetValidator_TooFewRunes_ReturnsError()
        {
            var form = MakeForm("form");
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { form });
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.TooFewRunes));
        }

        [Test]
        public void SpellPresetValidator_TooManyRunes_ReturnsError()
        {
            var runes = new List<RuneDefinition>();
            for (int i = 0; i < 6; i++)
            {
                runes.Add(MakeForm("form" + i));
            }
            var result = SpellPresetValidator.Validate(runes);
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.TooManyRunes));
        }

        [Test]
        public void SpellPresetValidator_MissingForm_ReturnsError()
        {
            var element = MakeElement("element");
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { element, element });
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.MissingForm));
        }

        [Test]
        public void SpellPresetValidator_MultipleForms_ReturnsError()
        {
            var form1 = MakeForm("form1");
            var form2 = MakeForm("form2");
            var element = MakeElement("element");
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { form1, form2, element });
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.MultipleForms));
        }

        [Test]
        public void SpellPresetValidator_MissingElement_ReturnsError()
        {
            var form = MakeForm("form");
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { form, form });
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.MissingElement));
        }

        [Test]
        public void SpellPresetValidator_MultipleElements_ReturnsError()
        {
            var form = MakeForm("form");
            var element1 = MakeElement("element1");
            var element2 = MakeElement("element2");
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { form, element1, element2 });
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.MultipleElements));
        }

        [Test]
        public void SpellPresetValidator_TooManyModifiersAndAmplifiers_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var runes = new List<RuneDefinition> { form, element };
            for (int i = 0; i < 4; i++)
            {
                runes.Add(MakeModifier("modifier" + i));
            }
            var result = SpellPresetValidator.Validate(runes);
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.TooManyModifiersAndAmplifiers));
        }

        [Test]
        public void SpellPresetValidator_DuplicateNonAmplifier_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { form, element, form });
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.DuplicateRune));
        }

        [Test]
        public void SpellPresetValidator_AmplifierTwiceAllowed()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var amplifier = MakeAmplifier("amplifier");
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { form, element, amplifier, amplifier });
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void SpellPresetValidator_AmplifierThirdTime_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var amplifier = MakeAmplifier("amplifier");
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { form, element, amplifier, amplifier, amplifier });
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.AmplifierDuplicateLimitExceeded));
        }

        [Test]
        public void SpellPresetValidator_DifferentAmplifierAssets_Allowed()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var amplifier1 = MakeAmplifier("amplifier1");
            var amplifier2 = MakeAmplifier("amplifier2");
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { form, element, amplifier1, amplifier2 });
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void SpellPresetValidator_NullRune_ReturnsError()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { form, null, element });
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.NullRune));
        }

        [Test]
        public void SpellPresetValidator_MultipleErrors_ReturnsAllDistinctCodes()
        {
            var result = SpellPresetValidator.Validate(new List<RuneDefinition>());
            Assert.AreEqual(3, result.Errors.Count);
            Assert.AreEqual(result.Errors.Count, result.Errors.Distinct().Count());
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.TooFewRunes));
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.MissingForm));
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.MissingElement));
        }

        [Test]
        public void SpellPreset_NullAndDestroyedRune_BoundaryTests()
        {
            var preset = MakePreset();
            var field = typeof(SpellPreset).GetField("_runes", BindingFlags.NonPublic | BindingFlags.Instance);
            var destroyed = MakeForm("destroyed");
            UnityEngine.Object.DestroyImmediate(destroyed);
            field.SetValue(preset, new List<RuneDefinition> { null, destroyed });
            var result = preset.Validate();
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.NullRune));
        }

        [Test]
        public void SpellPreset_RunesReadOnly_CannotBeMutatedExternally()
        {
            var preset = MakePreset(MakeForm("form"), MakeElement("element"));
            Assert.Throws<InvalidCastException>(() =>
            {
                var list = (List<RuneDefinition>)preset.Runes;
                list.Add(MakeForm("extra"));
            });
        }

        [Test]
        public void SpellPreset_RealAssetRoundTrip_PreservesRunes()
        {
            string unique = Guid.NewGuid().ToString("N");
            string directory = "Assets/_Project/Tests/EditMode/MagicSystem/Presets/RT_" + unique;
            SpellPreset preset = null;

            try
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Tests/EditMode/MagicSystem/Presets"))
                {
                    AssetDatabase.CreateFolder("Assets/_Project/Tests/EditMode/MagicSystem", "Presets");
                }
                AssetDatabase.CreateFolder("Assets/_Project/Tests/EditMode/MagicSystem/Presets", "RT_" + unique);

                var form = MakeForm("rt_form");
                var element = MakeElement("rt_element");
                AssetDatabase.CreateAsset(form, directory + "/Form.asset");
                AssetDatabase.CreateAsset(element, directory + "/Element.asset");

                preset = ScriptableObject.CreateInstance<SpellPreset>();
                var runesField = typeof(SpellPreset).GetField("_runes", BindingFlags.NonPublic | BindingFlags.Instance);
                runesField.SetValue(preset, new List<RuneDefinition> { form, element });
                var idField = typeof(SpellPreset).GetField("_id", BindingFlags.NonPublic | BindingFlags.Instance);
                idField.SetValue(preset, "rt_preset");
                AssetDatabase.CreateAsset(preset, directory + "/Preset.asset");
                AssetDatabase.SaveAssets();

                var reloaded = AssetDatabase.LoadAssetAtPath<SpellPreset>(directory + "/Preset.asset");
                Assert.NotNull(reloaded);
                Assert.AreEqual(2, reloaded.Runes.Count);
                Assert.AreSame(form, reloaded.Runes[0]);
                Assert.AreSame(element, reloaded.Runes[1]);
                Assert.IsTrue(reloaded.Validate().IsValid);
            }
            finally
            {
                if (AssetDatabase.IsValidFolder(directory))
                {
                    AssetDatabase.DeleteAsset(directory);
                }
                AssetDatabase.SaveAssets();
                if (preset != null)
                {
                    UnityEngine.Object.DestroyImmediate(preset);
                }
            }
        }

        [Test]
        public void SpellAssembly_AddReplaceRemove_IncrementsVersion()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var modifier = MakeModifier("modifier");
            var assembly = new SpellAssembly();
            Assert.AreEqual(0, assembly.Version);
            Assert.IsTrue(assembly.TryAddRune(form));
            Assert.AreEqual(1, assembly.Version);
            Assert.IsTrue(assembly.TryAddRune(element));
            Assert.AreEqual(2, assembly.Version);
            Assert.IsTrue(assembly.TryReplaceRune(1, modifier));
            Assert.AreEqual(3, assembly.Version);
            Assert.IsTrue(assembly.TryRemoveRune(0));
            Assert.AreEqual(4, assembly.Version);
        }

        [Test]
        public void SpellAssembly_TryAddSixthRune_FailsWithoutChangingStateOrVersion()
        {
            var assembly = new SpellAssembly();
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(assembly.TryAddRune(MakeForm("form" + i)));
            }
            int version = assembly.Version;
            int count = assembly.Runes.Count;
            Assert.IsFalse(assembly.TryAddRune(MakeForm("extra")));
            Assert.AreEqual(version, assembly.Version);
            Assert.AreEqual(count, assembly.Runes.Count);
        }

        [Test]
        public void SpellAssembly_ConstructorPreservesInvalidData()
        {
            var form = MakeForm("form");
            var assembly = new SpellAssembly(new List<RuneDefinition> { form, null });
            Assert.AreEqual(2, assembly.Runes.Count);
            Assert.IsFalse(assembly.Validate().IsValid);
        }

        [Test]
        public void SpellAssembly_NoOpReplacement_DoesNotIncrementVersion()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = new SpellAssembly(new List<RuneDefinition> { form, element });
            int version = assembly.Version;
            Assert.IsTrue(assembly.TryReplaceRune(0, form));
            Assert.AreEqual(version, assembly.Version);
        }

        [Test]
        public void SpellAssembly_InvalidMutation_DoesNotChangeStateOrVersion()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = new SpellAssembly(new List<RuneDefinition> { form, element });
            int version = assembly.Version;
            RuneDefinition[] before = new List<RuneDefinition>(assembly.Runes).ToArray();

            Assert.IsFalse(assembly.TryAddRune(null));
            Assert.IsFalse(assembly.TryAddRune(form));
            Assert.IsFalse(assembly.TryReplaceRune(0, null));
            Assert.IsFalse(assembly.TryReplaceRune(5, MakeModifier("modifier")));
            Assert.IsFalse(assembly.TryRemoveRune(5));

            Assert.AreEqual(version, assembly.Version);
            Assert.IsTrue(assembly.Runes.SequenceEqual(before));
        }

        [Test]
        public void SpellAssembly_NullAndInvalidIndex_Behavior()
        {
            var assembly = new SpellAssembly();
            var form = MakeForm("form");
            Assert.IsFalse(assembly.TryAddRune(null));
            Assert.IsFalse(assembly.TryRemoveRune(0));
            Assert.IsFalse(assembly.TryReplaceRune(0, form));
            Assert.IsFalse(assembly.TryReplaceRune(-1, form));
        }

        [Test]
        public void SpellAssembly_FromPreset_CopiesRunes()
        {
            var preset = MakePreset(MakeForm("form"), MakeElement("element"));
            var assembly = new SpellAssembly(preset);
            Assert.AreEqual(2, assembly.Runes.Count);
            Assert.IsTrue(assembly.TryAddRune(MakeModifier("modifier")));
            Assert.AreEqual(2, preset.Runes.Count);
        }

        [Test]
        public void SpellAssembly_TwoAssembliesFromSamePreset_AreIndependent()
        {
            var preset = MakePreset(MakeForm("form"), MakeElement("element"));
            var first = new SpellAssembly(preset);
            var second = new SpellAssembly(preset);
            Assert.IsTrue(first.TryRemoveRune(0));
            Assert.AreEqual(2, second.Runes.Count);
        }

        [Test]
        public void SpellAssembly_TemplateChange_DoesNotAffectExistingAssembly()
        {
            var preset = MakePreset(MakeForm("form"), MakeElement("element"));
            var assembly = new SpellAssembly(preset);
            var runesField = typeof(SpellPreset).GetField("_runes", BindingFlags.NonPublic | BindingFlags.Instance);
            runesField.SetValue(preset, new List<RuneDefinition> { MakeForm("changed") });
            Assert.AreEqual(2, assembly.Runes.Count);
        }

        [Test]
        public void SpellAssembly_RunesReadOnly_CannotBeMutatedExternally()
        {
            var assembly = new SpellAssembly();
            Assert.Throws<InvalidCastException>(() =>
            {
                var list = (List<RuneDefinition>)assembly.Runes;
                list.Add(MakeForm("extra"));
            });
        }

        [Test]
        public void SpellAssembly_VersionDoesNotTrackRunePropertyChanges()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = new SpellAssembly(new List<RuneDefinition> { form, element });
            int version = assembly.Version;
            form.DisplayName = "changed";
            Assert.AreEqual(version, assembly.Version);
        }

        [Test]
        public void SpellAssembly_ReplaceCanRepairSingleDuplicateViolation()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var modifier = MakeModifier("modifier");
            var assembly = new SpellAssembly(new List<RuneDefinition> { form, element, form });
            int version = assembly.Version;
            Assert.IsTrue(assembly.TryReplaceRune(2, modifier));
            Assert.AreEqual(version + 1, assembly.Version);
            Assert.IsTrue(assembly.Validate().IsValid);
        }

        [Test]
        public void SpellAssembly_ReplaceCannotRepairMultipleDistinctDuplicateViolations()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = new SpellAssembly(new List<RuneDefinition> { form, form, element, element });
            int version = assembly.Version;
            RuneDefinition[] before = new List<RuneDefinition>(assembly.Runes).ToArray();

            Assert.IsFalse(assembly.TryReplaceRune(1, MakeModifier("modifier")));
            Assert.IsFalse(assembly.TryReplaceRune(3, MakeModifier("modifier2")));

            Assert.AreEqual(version, assembly.Version);
            Assert.IsTrue(assembly.Runes.SequenceEqual(before));
            Assert.IsFalse(assembly.Validate().IsValid);
        }

        [Test]
        public void SpellAssembly_RemoveCanRepairInvalidAssembly()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = new SpellAssembly(new List<RuneDefinition> { form, form, element });
            int version = assembly.Version;
            Assert.IsTrue(assembly.TryRemoveRune(1));
            Assert.AreEqual(version + 1, assembly.Version);
            Assert.IsTrue(assembly.Validate().IsValid);
        }

        [Test]
        public void SpellAssembly_NoOpReplacementOnInvalidAssembly_DoesNotChangeVersion()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = new SpellAssembly(new List<RuneDefinition> { form, element, form });
            int version = assembly.Version;
            Assert.IsTrue(assembly.TryReplaceRune(2, form));
            Assert.AreEqual(version, assembly.Version);
            Assert.IsFalse(assembly.Validate().IsValid);
        }

        [Test]
        public void SpellValidationResult_DefaultAndFactories_Behavior()
        {
            var defaultValue = default(SpellValidationResult);
            Assert.IsFalse(defaultValue.IsValid);
            Assert.NotNull(defaultValue.Errors);
            Assert.AreEqual(0, defaultValue.Errors.Count);

            var valid = SpellValidationResult.Valid();
            Assert.IsTrue(valid.IsValid);
            Assert.AreEqual(0, valid.Errors.Count);

            var invalidEmpty = SpellValidationResult.Invalid();
            Assert.IsFalse(invalidEmpty.IsValid);
            Assert.AreEqual(0, invalidEmpty.Errors.Count);

            var invalidNull = SpellValidationResult.Invalid((IEnumerable<SpellPresetErrorCode>)null);
            Assert.IsFalse(invalidNull.IsValid);
            Assert.AreEqual(0, invalidNull.Errors.Count);

            var invalidDistinct = SpellValidationResult.Invalid(
                SpellPresetErrorCode.NullRune,
                SpellPresetErrorCode.NullRune,
                SpellPresetErrorCode.TooFewRunes);
            Assert.IsFalse(invalidDistinct.IsValid);
            Assert.AreEqual(2, invalidDistinct.Errors.Count);

            Assert.Throws<NotSupportedException>(() =>
                ((IList<SpellPresetErrorCode>)invalidDistinct.Errors).Add(SpellPresetErrorCode.TooManyRunes));
            Assert.Throws<InvalidCastException>(() =>
            {
                var list = (List<SpellPresetErrorCode>)invalidDistinct.Errors;
                list.Add(SpellPresetErrorCode.TooManyRunes);
            });
        }
        [Test]
        public void SpellPresetValidator_DestroyedRune_ReturnsNullRune()
        {
            var destroyed = MakeForm("destroyed");
            UnityEngine.Object.DestroyImmediate(destroyed);
            var result = SpellPresetValidator.Validate(new List<RuneDefinition> { destroyed });
            Assert.IsTrue(result.Errors.Contains(SpellPresetErrorCode.NullRune));
        }

        [Test]
        public void SpellAssembly_MutationRejectsDestroyedRune()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var assembly = new SpellAssembly(new List<RuneDefinition> { form, element });
            int version = assembly.Version;

            var destroyed = MakeForm("destroyed");
            UnityEngine.Object.DestroyImmediate(destroyed);

            Assert.IsFalse(assembly.TryAddRune(destroyed));
            Assert.IsFalse(assembly.TryReplaceRune(0, destroyed));
            Assert.AreEqual(version, assembly.Version);
            Assert.AreEqual(2, assembly.Runes.Count);
        }

        [Test]
        public void SpellPreset_SerializedObjectListChange_DoesNotAffectExistingAssembly()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var preset = MakePreset(form, element);
            var assembly = new SpellAssembly(preset);

            var newRune = MakeModifier("modifier");
            var serialized = new SerializedObject(preset);
            var runesProperty = serialized.FindProperty("_runes");
            runesProperty.arraySize = 3;
            runesProperty.GetArrayElementAtIndex(2).objectReferenceValue = newRune;
            serialized.ApplyModifiedProperties();

            Assert.AreEqual(2, assembly.Runes.Count);

            var newAssembly = new SpellAssembly(preset);
            Assert.AreEqual(3, newAssembly.Runes.Count);
            Assert.AreSame(newRune, newAssembly.Runes[2]);
        }

        [Test]
        public void SpellAssembly_ConstructorPreservesSixRunesAndReportsTooMany()
        {
            var runes = new List<RuneDefinition>();
            for (int i = 0; i < 6; i++)
            {
                runes.Add(MakeForm("form" + i));
            }
            var assembly = new SpellAssembly(runes);
            Assert.AreEqual(6, assembly.Runes.Count);
            Assert.IsTrue(assembly.Validate().Errors.Contains(SpellPresetErrorCode.TooManyRunes));
        }
    }
}
