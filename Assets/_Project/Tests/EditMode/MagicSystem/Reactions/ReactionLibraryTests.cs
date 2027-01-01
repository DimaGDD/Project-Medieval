using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Reactions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.Tests
{
    public sealed class ReactionLibraryTests
    {
        private ReactionRuleLibrary _library;
        private ReactionRule _a, _b;

        [SetUp]
        public void Setup()
        {
            _library = ScriptableObject.CreateInstance<ReactionRuleLibrary>();
            _a = Create("a");
            _b = Create("b");
            _library.Rules = new[] { _b, _a };
        }

        private static ReactionRule Create(string id)
        {
            var rule = ScriptableObject.CreateInstance<ReactionRule>();
            rule.Id = id;
            rule.RequiredTagA = MagicTag.Fire;
            rule.RequiredTagB = MagicTag.Wet;
            rule.Outcomes = new[] { new ReactionOutcome { Action = ReactionAction.CreateSurface, ResourceId = "Steam" } };
            return rule;
        }

        [TearDown]
        public void Cleanup()
        {
            Object.DestroyImmediate(_library);
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
        }

        [Test]
        public void SymmetricStableIndexAndGlobalPriority()
        {
            Assert.True(_library.Rebuild());
            Assert.True(_library.Rebuild());
            var group = _library.Find(MagicTag.Wet, MagicTag.Fire);
            Assert.AreSame(group, _library.Find(MagicTag.Fire, MagicTag.Wet));
            CollectionAssert.AreEqual(new[] { _a, _b }, group);
            _b.RequiredTagB = MagicTag.Blind;
            _a.Priority = ReactionPriority.Status;
            Assert.True(_library.Rebuild());
            Assert.AreSame(_b, ReactionSystem.Select(_library, MagicTag.Fire | MagicTag.Projectile, MagicTag.Blind | MagicTag.Wet));
            Assert.IsNull(ReactionSystem.Select(_library, TagMask.None, MagicTag.Wet));
        }

        [Test]
        public void RejectsMalformedOrDuplicateRules()
        {
            _a.RequiredTagB = MagicTag.Blind | MagicTag.Wet;
            Assert.False(_a.IsValid());
            _a.RequiredTagB = MagicTag.Wet;
            _a.CooldownPerTarget = -1;
            Assert.False(_a.IsValid());
            _a.CooldownPerTarget = 0;
            _a.Id = _b.Id;
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Invalid or duplicate reaction"));
            Assert.False(_library.Rebuild());
            Assert.IsEmpty(_library.Find(MagicTag.Fire, MagicTag.Wet));
        }

        [Test]
        public void TimersAreIndependentAndDoNotSlide()
        {
            var first = new ReactionSystem();
            var second = new ReactionSystem();
            Assert.True(first.Begin(_a, 0));
            Assert.False(first.Begin(_a, .05));
            Assert.True(second.Begin(_a, .05));
            Assert.True(first.Begin(_b, .05));
            Assert.True(first.Begin(_a, _a.CooldownPerTarget));
            first.Reset();
            Assert.True(first.Begin(_a, .11));
        }

        [Test]
        public void SavedRuleKeepsHighBitsAndOrderedActions()
        {
            var library = AssetDatabase.LoadAssetAtPath<ReactionRuleLibrary>(
                "Assets/_Project/Data/Magic/Reactions/ReactionRuleLibrary.asset");
            var rule = library.Find(MagicTag.Wet, MagicTag.Fire)[0];
            Assert.True(rule.IsValid());
            CollectionAssert.AreEqual(new[] { ReactionAction.SuppressStatus, ReactionAction.RemoveStatus,
                ReactionAction.RemoveStatus, ReactionAction.CreateSurface, ReactionAction.AddStatus },
                System.Array.ConvertAll(rule.Outcomes, effect => effect.Action));
            Assert.AreEqual(MagicTag.Wet, rule.Outcomes[2].Status.Tags);
            Assert.AreEqual(MagicTag.Blind, rule.Outcomes[4].Status.Tags);
            Assert.AreEqual(3f, rule.Outcomes[4].Duration);
        }
    }
}
