using System.Linq;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Reactions;
using Game.Features.MagicSystem.Surfaces;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Features.MagicSystem.Tests
{
    public sealed class SurfaceDefinitionTests
    {
        private SurfaceLibrary _library;

        [SetUp]
        public void Setup()
        {
            _library = AssetDatabase.LoadAssetAtPath<SurfaceLibrary>("Assets/_Project/Data/Magic/Surfaces/SurfaceLibrary.asset");
            Assert.IsTrue(_library.Rebuild());
        }

        [Test]
        public void LibraryIncludesEightValidDefinitionsAndContacts()
        {
            Assert.AreEqual(8, _library.Definitions.Select(x => x.Kind).Distinct().Count());
            Assert.IsTrue(_library.Material);
            Assert.IsTrue(_library.Contacts.Rebuild());
            Assert.IsTrue(_library.Actors.Rebuild());
            foreach (var def in _library.Definitions)
            {
                Assert.AreSame(def, _library.Find(def.Id));
                Assert.AreEqual(def.Tags, def.Tags & (MagicTag)TagMask.All.Value);
            }
            Assert.IsNull(_library.Find("unknown"));
            var water = _library.Find("Water");
            Assert.IsTrue(new TagMask(water.Tags).Has(MagicTag.Wet | MagicTag.Water));
            Assert.AreEqual(ReactionAction.Conduct, ReactionSystem.Select(_library.Contacts, MagicTag.Lightning, water.Tags).Outcomes[0].Action);
            Assert.IsNull(ReactionSystem.Select(_library.Contacts, MagicTag.Lightning, _library.Find("Oil").Tags));
        }

        [Test]
        public void InvalidDefinitionsDoNotLeavePartialIndex()
        {
            var lib = Object.Instantiate(_library);
            var def = Object.Instantiate(lib.Definitions[0]);
            try
            {
                lib.Definitions = new[] { def, def };
                Assert.False(lib.Rebuild());
                Assert.IsNull(lib.Find(def.Id));
                def.TickInterval = .15f;
                Assert.False(def.Valid);
                def.TickInterval = .1f;
                def.Radius = 0;
                Assert.False(def.Valid);
            }
            finally { Object.DestroyImmediate(lib); Object.DestroyImmediate(def); }
        }

        [TestCase(Recipients.Owner)]
        [TestCase(Recipients.Ally)]
        [TestCase(Recipients.Neutral)]
        [TestCase(Recipients.Enemy)]
        public void LightNeverHealsUndeadAndDarkOnlyHitsEnemies(Recipients group)
        {
            var light = _library.Find("Light").OnTickEffects;
            Assert.AreEqual(group == Recipients.Owner || group == Recipients.Ally, light[0].Allows(group, MagicTag.None));
            Assert.False(light[0].Allows(group, MagicTag.Undead));
            Assert.True(light[1].Allows(group, MagicTag.Undead));
            Assert.False(light[1].Allows(group, MagicTag.None));
            foreach (var e in _library.Find("Dark").OnEnterEffects.Concat(_library.Find("Dark").OnTickEffects))
                Assert.AreEqual(group == Recipients.Enemy, e.Allows(group, MagicTag.None));
        }
    }
}
