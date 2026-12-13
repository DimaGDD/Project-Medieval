using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Data.Runes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.Tests
{
    public class RuneDataModelTests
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
            return rune;
        }

        private ElementRune MakeElement(string id, MagicTag tags = MagicTag.None)
        {
            var rune = ScriptableObject.CreateInstance<ElementRune>();
            _created.Add(rune);
            SetId(rune, id);
            rune.Tags = tags;
            rune.DamageType = Game.Features.Core.Combat.DamageType.Fire;
            rune.BaseDamage = 1f;
            return rune;
        }

        private ModifierRune MakeModifier(string id, MagicTag tags = MagicTag.None)
        {
            var rune = ScriptableObject.CreateInstance<ModifierRune>();
            _created.Add(rune);
            SetId(rune, id);
            rune.Tags = tags;
            rune.ModifierType = ModifierType.Split;
            return rune;
        }

        private AmplifierRune MakeAmplifier(string id, MagicTag tags = MagicTag.None)
        {
            var rune = ScriptableObject.CreateInstance<AmplifierRune>();
            _created.Add(rune);
            SetId(rune, id);
            rune.Tags = tags;
            rune.AmplifierType = AmplifierType.Damage;
            return rune;
        }

        private RuneLibrary MakeLibrary(params RuneDefinition[] runes)
        {
            var library = ScriptableObject.CreateInstance<RuneLibrary>();
            _created.Add(library);
            var field = typeof(RuneLibrary).GetField("_runes", BindingFlags.NonPublic | BindingFlags.Instance);
            field.SetValue(library, new List<RuneDefinition>(runes));
            library.RebuildIndex();
            return library;
        }

        private static List<RuneDefinition> GetRunesList(RuneLibrary library)
        {
            var field = typeof(RuneLibrary).GetField("_runes", BindingFlags.NonPublic | BindingFlags.Instance);
            return (List<RuneDefinition>)field.GetValue(library);
        }

        [Test]
        public void RuneLibrary_GetById_KnownId_ReturnsRune()
        {
            var rune = MakeForm("known");
            var library = MakeLibrary(rune);
            Assert.AreSame(rune, library.GetById("known"));
        }

        [Test]
        public void RuneLibrary_GetById_UnknownId_LogsErrorAndReturnsNull()
        {
            var library = MakeLibrary();
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            Assert.IsNull(library.GetById("unknown"));
        }

        [Test]
        public void RuneLibrary_GetById_NullId_LogsErrorAndReturnsNull()
        {
            var library = MakeLibrary();
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            Assert.IsNull(library.GetById(null));
        }

        [Test]
        public void RuneLibrary_GetById_EmptyId_LogsErrorAndReturnsNull()
        {
            var library = MakeLibrary();
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            Assert.IsNull(library.GetById(string.Empty));
        }

        [Test]
        public void RuneLibrary_GetById_WhitespaceId_LogsErrorAndReturnsNull()
        {
            var library = MakeLibrary();
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            Assert.IsNull(library.GetById("   "));
        }

        [Test]
        public void RuneLibrary_GetById_DuplicateId_LogsErrorAndReturnsFirst()
        {
            var first = MakeForm("dup");
            var second = MakeForm("dup");
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            var library = MakeLibrary(first, second);
            Assert.AreSame(first, library.GetById("dup"));
        }

        [Test]
        public void RuneLibrary_GetById_DuplicateId_MarksCatalogInvalid()
        {
            var first = MakeForm("dup");
            var second = MakeForm("dup");
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            var library = MakeLibrary(first, second);
            Assert.IsFalse(library.IsValid);
            Assert.IsTrue(library.ValidationErrors.Contains("dup"));
        }

        [Test]
        public void RuneLibrary_RebuildIndex_AfterCatalogChange()
        {
            var first = MakeForm("a");
            var library = MakeLibrary(first);
            Assert.AreEqual(1, library.Runes.Count);

            var second = MakeForm("b");
            var runes = GetRunesList(library);
            runes.Add(second);
            library.RebuildIndex();

            Assert.AreEqual(2, library.Runes.Count);
            Assert.AreSame(second, library.GetById("b"));
        }

        [Test]
        public void RuneLibrary_RebuildIndex_AfterIdChange()
        {
            var rune = MakeForm("old");
            var library = MakeLibrary(rune);
            SetId(rune, "new");
            library.RebuildIndex();

            Assert.AreSame(rune, library.GetById("new"));
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            Assert.IsNull(library.GetById("old"));
        }

        [Test]
        public void RuneLibrary_RebuildIndex_AfterSameIndexReplacement()
        {
            var original = MakeForm("old");
            var library = MakeLibrary(original);
            var replacement = MakeForm("new");
            var runes = GetRunesList(library);
            runes[0] = replacement;
            library.RebuildIndex();

            Assert.AreSame(replacement, library.GetById("new"));
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            Assert.IsNull(library.GetById("old"));
        }

        [Test]
        public void RuneLibrary_GetByCategory_FiltersRunes()
        {
            var form = MakeForm("form");
            var element = MakeElement("element");
            var library = MakeLibrary(form, element);

            Assert.AreEqual(1, library.GetByCategory(RuneCategory.Form).Count);
            Assert.AreEqual(1, library.GetByCategory(RuneCategory.Element).Count);
            Assert.AreEqual(0, library.GetByCategory(RuneCategory.Modifier).Count);
        }

        [Test]
        public void RuneDefinition_Category_MatchesConcreteType()
        {
            var form = ScriptableObject.CreateInstance<FormRune>();
            _created.Add(form);
            var element = ScriptableObject.CreateInstance<ElementRune>();
            _created.Add(element);
            var modifier = ScriptableObject.CreateInstance<ModifierRune>();
            _created.Add(modifier);
            var amplifier = ScriptableObject.CreateInstance<AmplifierRune>();
            _created.Add(amplifier);

            Assert.AreEqual(RuneCategory.Form, form.Category);
            Assert.AreEqual(RuneCategory.Element, element.Category);
            Assert.AreEqual(RuneCategory.Modifier, modifier.Category);
            Assert.AreEqual(RuneCategory.Amplifier, amplifier.Category);
        }

        [Test]
        public void RuneDefinition_EmptyId_LogsWarning()
        {
            var rune = MakeForm(string.Empty);
            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            rune.OnValidate();
        }

        [Test]
        public void RuneDefinition_Tags_RoundTripThroughUlong()
        {
            var rune = MakeForm("tags", MagicTag.Fire);
            string json = JsonUtility.ToJson(rune);
            var restored = ScriptableObject.CreateInstance<FormRune>();
            _created.Add(restored);
            JsonUtility.FromJsonOverwrite(json, restored);
            Assert.AreEqual(MagicTag.Fire, restored.Tags);
        }

        [Test]
        public void RuneDefinition_Tags_HighBitAbove31_Preserved()
        {
            var rune = MakeForm("high");
            rune.Tags = MagicTag.Shrink;
            string json = JsonUtility.ToJson(rune);
            var restored = ScriptableObject.CreateInstance<FormRune>();
            _created.Add(restored);
            JsonUtility.FromJsonOverwrite(json, restored);
            Assert.AreEqual(MagicTag.Shrink, restored.Tags);
        }

        [Test]
        public void RuneLibrary_RuneWithEmptyId_IsExcludedAndReported()
        {
            var empty = MakeForm(string.Empty);
            var valid = MakeForm("valid");
            var library = MakeLibrary(empty, valid);

            Assert.IsFalse(library.IsValid);
            Assert.IsTrue(library.ValidationErrors.Contains(string.Empty));
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            Assert.IsNull(library.GetById(string.Empty));
            Assert.AreSame(valid, library.GetById("valid"));
        }

        [Test]
        public void RuneLibrary_RuneWithWhitespaceId_IsExcludedAndReported()
        {
            var whitespace = MakeForm("   ");
            SetId(whitespace, "   ");
            var valid = MakeForm("valid");
            var library = MakeLibrary(whitespace, valid);

            Assert.IsFalse(library.IsValid);
            Assert.IsTrue(library.ValidationErrors.Contains(string.Empty));
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            Assert.IsNull(library.GetById("   "));
            Assert.AreSame(valid, library.GetById("valid"));
        }

        [Test]
        public void RuneLibrary_NullCatalogElement_IsSkippedWithWarning()
        {
            var valid = MakeForm("valid");
            var library = ScriptableObject.CreateInstance<RuneLibrary>();
            _created.Add(library);
            var runes = new List<RuneDefinition> { null, valid };
            var field = typeof(RuneLibrary).GetField("_runes", BindingFlags.NonPublic | BindingFlags.Instance);
            field.SetValue(library, runes);

            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            library.RebuildIndex();

            Assert.AreEqual(2, library.Runes.Count);
            Assert.AreSame(valid, library.GetById("valid"));
        }

        [Test]
        public void RuneLibrary_RepairInvalidCatalog_ClearsErrors()
        {
            var duplicate = MakeForm("dup");
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            var library = MakeLibrary(duplicate, duplicate);
            Assert.IsFalse(library.IsValid);
            Assert.IsTrue(library.ValidationErrors.Contains("dup"));

            var runes = GetRunesList(library);
            runes.RemoveAt(1);
            library.RebuildIndex();

            Assert.IsTrue(library.IsValid);
            Assert.AreEqual(0, library.ValidationErrors.Count);
        }

        [Test]
        public void RuneDefinition_IdChangeThroughSerializedObject_RebuildsIndex()
        {
            var rune = MakeForm("old");
            var library = MakeLibrary(rune);

            SetId(rune, "new");
            library.RebuildIndex();

            Assert.AreSame(rune, library.GetById("new"));
            LogAssert.Expect(LogType.Error, new Regex(".*"));
            Assert.IsNull(library.GetById("old"));
        }
        [Test]
        public void RuneLibrary_RealAssetRoundTrip_PreservesTagsAndReferences()
        {
            string unique = Guid.NewGuid().ToString("N");
            string directory = "Assets/_Project/Tests/EditMode/MagicSystem/Runes/RT_" + unique;
            string formPath = directory + "/Form.asset";
            string libraryPath = directory + "/Library.asset";
            FormRune form = null;
            RuneLibrary library = null;

            try
            {
                AssetDatabase.CreateFolder("Assets/_Project/Tests/EditMode/MagicSystem/Runes", "RT_" + unique);

                form = ScriptableObject.CreateInstance<FormRune>();
                SetId(form, "rt_form");
                form.Tags = MagicTag.Fire | MagicTag.Shrink;
                form.DeliveryType = DeliveryType.Projectile;
                AssetDatabase.CreateAsset(form, formPath);

                library = ScriptableObject.CreateInstance<RuneLibrary>();
                var runesField = typeof(RuneLibrary).GetField("_runes", BindingFlags.NonPublic | BindingFlags.Instance);
                runesField.SetValue(library, new List<RuneDefinition> { form });
                library.RebuildIndex();
                AssetDatabase.CreateAsset(library, libraryPath);
                AssetDatabase.SaveAssets();

                var reloadedForm = AssetDatabase.LoadAssetAtPath<FormRune>(formPath);
                var reloadedLibrary = AssetDatabase.LoadAssetAtPath<RuneLibrary>(libraryPath);

                Assert.NotNull(reloadedForm);
                Assert.NotNull(reloadedLibrary);
                Assert.AreEqual(MagicTag.Fire | MagicTag.Shrink, reloadedForm.Tags);
                Assert.AreEqual(1, reloadedLibrary.Runes.Count);
                Assert.AreSame(reloadedForm, reloadedLibrary.GetById(reloadedForm.Id));
                Assert.IsTrue(reloadedLibrary.IsValid);
            }
            finally
            {
                if (AssetDatabase.IsValidFolder(directory))
                {
                    AssetDatabase.DeleteAsset(directory);
                }
                AssetDatabase.SaveAssets();

                if (form != null)
                {
                    UnityEngine.Object.DestroyImmediate(form);
                }
                if (library != null)
                {
                    UnityEngine.Object.DestroyImmediate(library);
                }
            }
        }
    }
}
