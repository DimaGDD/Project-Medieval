#if UNITY_EDITOR
using System.Collections;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Reactions;
using Game.Features.MagicSystem.Statuses;
using Game.Features.MagicSystem.Surfaces;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public sealed class SurfaceWorldTests : ProjectileFixture
    {
        private SurfaceManager _world;
        private SurfaceLibrary _library;
        private StatusController _status;
        private StatusDefinition _wet, _blind;
        private Vector3 _center;
        private MagicTickManager _clock;

        [SetUp]
        public void SetupWorld()
        {
            _library = AssetDatabase.LoadAssetAtPath<SurfaceLibrary>("Assets/_Project/Data/Magic/Surfaces/SurfaceLibrary.asset");
            _center = Dummy.transform.position - Vector3.up * .5f;
            Body("Surface floor", _center - Vector3.up * .5f).transform.localScale = new Vector3(80, 1, 80);
            _status = Dummy.gameObject.AddComponent<StatusController>();
            _wet = _library.Find("Water").OnEnterEffects[0].Status;
            _blind = _library.Find("Steam").OnEnterEffects[0].Status;
            // Mirror MagicTestScene: the caster also hosts the world and its child sensors.
            _world = Caster.gameObject.AddComponent<SurfaceManager>();
            Assert.True(_world.Initialize(_library));
            _clock = _world.GetComponent<MagicTickManager>();
            Physics.SyncTransforms();
        }

        private SurfaceHandle Add(string id, float offset = 0)
        {
            Assert.True(_world.TryCreate(new SurfaceRequest(id, _center + Vector3.right * offset, Caster.gameObject, Caster), out var h));
            return h;
        }

        [Test]
        public void FireZoneReactsWithWaterWithoutTakingASurfaceSlot()
        {
            Dummy.transform.position += Vector3.right * 20;
            Physics.SyncTransforms();
            for (int i = 0; i < 9; i++) Add("Ice", 12);
            var water = Add("Water");
            Physics.SyncTransforms();
            Executor.World = _clock;
            Dummy.gameObject.layer = 6;
            var graph = new EffectGraph(new DeliveryNode(DeliveryType.Zone, 0, 20, 2, 1, 1),
                new[] { new DamageNode(DamageType.Fire, 20) }, null, null, MagicTag.Zone | MagicTag.Fire);
            var zone = Executor.StartCast(graph, new CastContext(Caster, _center + Vector3.up * 3, Vector3.down));
            Assert.AreEqual(10, _world.Count);
            Assert.NotNull(_world.Get(water));
            _clock.Advance(.1f);
            Assert.AreEqual(3, _world.Get(water).Radius, .001f);
            Assert.AreEqual(SurfaceKind.Steam, _world.At(0).Definition.Kind);
            Assert.True(zone.Active);
            Assert.AreEqual(10, _world.Count);
            _clock.Advance(.9f);
            Assert.False(zone.Active);
        }

        [Test]
        public void CapacityAndGenerationRejectStaleHandles()
        {
            var handles = new SurfaceHandle[12];
            for (int i = 0; i < 12; i++) handles[i] = Add("Ice", 10);
            Assert.AreEqual(10, _world.Count);
            for (int i = 0; i < 12; i++) Assert.AreEqual(i >= 2, _world.Get(handles[i]) != null);
            _world.Remove(handles[0]);
            _world.Resize(handles[0], 0);
            Assert.AreEqual(10, _world.Count);
            Assert.False(_world.TryCreate(new SurfaceRequest("missing", _center, null), out _));
            Assert.False(_world.TryCreate(new SurfaceRequest("Ice", _center + 200 * Vector3.up, null), out _));
            Assert.AreEqual(10, _world.Count);
            _clock.Advance(8);
            Assert.Zero(_world.Count);
        }

        [Test]
        public void SteamAndWaterReleaseOnlyLastContact()
        {
            var a = Add("Steam");
            var b = Add("Steam");
            var water = Add("Water");
            Assert.AreEqual(3, _clock.Advance(.35f));
            Assert.AreEqual(1, _clock.Advance(.05f));
            _world.Remove(a);
            _clock.Advance(3.2f);
            Assert.True(_status.HasStatus(_blind));
            _world.Remove(b);
            _world.Remove(water);
            _clock.Advance(2.9f);
            Assert.True(_status.HasStatus(_blind));
            _clock.Advance(.2f);
            Assert.False(_status.HasStatus(_blind));
            Assert.True(_status.HasStatus(_wet));
            _clock.Advance(2);
            Assert.False(_status.HasStatus(_wet));
        }

        [Test]
        public void ActorReactionCreatesOneCloudAndDoesNotApplyBlindTwice()
        {
            var receiver = Dummy.gameObject.AddComponent<ReactionReceiver>();
            receiver.Library = _library.Actors;
            receiver.Surfaces = _world;
            int blinds = 0;
            _status.OnStatusApplied += inst => { if (inst.Definition == _blind) blinds++; };
            _status.ApplyStatus(_wet, Caster);
            Dummy.TakeDamage(new DamageContext
            {
                Tags = MagicTag.Fire, BaseAmount = 10, Target = Dummy.gameObject, Source = Caster
            });
            Assert.AreEqual(1, blinds);
            Assert.AreEqual(1, _world.Count);
            Assert.AreEqual(SurfaceKind.Steam, _world.At(0).Definition.Kind);
            _clock.Advance(4.1f);
            Assert.AreEqual(0, _world.Count);
            Assert.True(_status.HasStatus(_blind));
            _clock.Advance(3);
            Assert.False(_status.HasStatus(_blind));
        }

        [Test]
        public void ShrinkingWaterReleasesStationaryActorOnlyAfterLastContact()
        {
            var first = Add("Water", 3);
            var second = Add("Water", 3);
            _world.Resize(first, 1);
            _clock.Advance(5.2f);
            Assert.True(_status.HasStatus(_wet));
            _world.Resize(second, 1);
            _clock.Advance(4.9f);
            Assert.True(_status.HasStatus(_wet));
            _clock.Advance(.2f);
            Assert.False(_status.HasStatus(_wet));
        }

        [Test]
        public void ThreeSparksConsumeOneQuarterAndCreateOneSteam()
        {
            var h = Add("Water");
            for (int i = 0; i < 3; i++) _world.Strike(h, MagicTag.Fire, 10, _center, Caster);
            Assert.AreEqual(3, _world.Get(h).Radius);
            Assert.AreEqual(2, _world.Count);
            Assert.True(_status.HasStatus(_blind));
            Assert.True(_status.HasStatus(_wet));
        }

        [Test]
        public void OilWashesAndReplacementDoesNotEvictAnotherZone()
        {
            var oil = Add("Oil");
            Add("Water", 5);
            for (int i = 0; i < 8; i++) Add("Ice", 14);
            _clock.Advance(1);
            Assert.AreEqual(2.25f, _world.Get(oil).Radius);
            _world.Strike(oil, MagicTag.Lightning, 10, _center, Caster);
            Assert.Zero(Dummy.Hits);
            _world.Strike(oil, MagicTag.Fire, 10, _center, Caster);
            Assert.IsNull(_world.Get(oil));
            var fire = _world.At(oil.Slot);
            Assert.AreEqual(SurfaceKind.Fire, fire.Definition.Kind);
            Assert.AreEqual(2.25f, fire.Radius);
            Assert.AreEqual(10, _world.Count);
            Assert.AreEqual(1, Dummy.Hits);
        }

        [Test]
        public void FireDeduplicatesCollidersAndRespectsWet()
        {
            Body("arm", Dummy.transform.position, Dummy.transform);
            Physics.SyncTransforms();
            var fire = Add("Fire");
            var burn = _library.Find("Fire").OnEnterEffects[0].Status;
            Assert.AreEqual(1, Dummy.Hits);
            Assert.True(_status.HasStatus(burn));
            _world.Remove(fire);
            _status.RemoveStatus(burn);
            _status.ApplyStatus(_wet, Caster);
            Add("Fire");
            Assert.False(_status.HasStatus(burn));
            Assert.False(_status.HasStatus(_wet));
            Assert.True(_status.HasStatus(_blind));
            Assert.AreEqual(2, Dummy.Hits);
        }

        [Test]
        public void PoisonCapsAtThreeAndExpiresTogether()
        {
            var p = Add("Poison");
            var def = _library.Find("Poison").OnEnterEffects[0].Status;
            Assert.AreEqual(1, _status.GetStacks(def));
            _clock.Advance(6);
            Assert.AreEqual(3, _status.GetStacks(def));
            Assert.AreEqual(9, Dummy.Last.BaseAmount);
            _world.Remove(p);
            _clock.Advance(4.9f);
            Assert.AreEqual(3, _status.GetStacks(def));
            _clock.Advance(.2f);
            Assert.Zero(_status.GetStacks(def));
        }

        [UnityTest]
        public IEnumerator BoltPassesSteamAndHitsWetTargetsOnce()
        {
            var wet = Body("Wet", Dummy.transform.position + 5 * Vector3.right).AddComponent<ProjectileTestDummy>();
            wet.gameObject.AddComponent<StatusController>().ApplyStatus(_wet, Caster, 1, 5);
            Body("second", wet.transform.position, wet.transform);
            var dry = Body("Dry", Dummy.transform.position + 5 * Vector3.left).AddComponent<ProjectileTestDummy>();
            var far = Body("Far", Dummy.transform.position + 9 * Vector3.right).AddComponent<ProjectileTestDummy>();
            far.gameObject.AddComponent<StatusController>().ApplyStatus(_wet, Caster);
            Physics.SyncTransforms();
            Add("Steam");
            Add("Water");
            Physics.SyncTransforms();
            var graph = new EffectGraph(new DeliveryNode(DeliveryType.Projectile, 20, 20, .08f, 0, 1),
                new[] { new DamageNode(DamageType.Lightning, 20) }, null, null, MagicTag.Lightning | MagicTag.Projectile);
            Executor.Execute(graph, new CastContext(Caster, Origin + 2 * Vector3.up, _center + Vector3.right * 2 - Origin - 2 * Vector3.up));
            yield return Drain();
            Assert.AreEqual(1, Dummy.Hits);
            Assert.AreEqual(MagicTag.Lightning | MagicTag.Chain, Dummy.Last.Tags);
            Assert.AreEqual(1, wet.Hits);
            Assert.Zero(dry.Hits);
            Assert.Zero(far.Hits);
        }
    }
}
#endif
