using System.Collections;
using System.Linq;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Targeting;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public sealed class HomingTargetTests : FireSparksFixture
    {
        private int Assigned(MagicTarget target) =>
            Pool.GetComponentsInChildren<ProjectileDelivery>().Count(s => s.Target == target);

        [TestCase(0, false, 0)]
        [TestCase(1, false, 3)]
        [TestCase(2, false, 2)]
        [TestCase(3, false, 1)]
        [TestCase(0, true, 0)]
        [TestCase(1, true, 3)]
        [TestCase(2, true, 3)]
        [TestCase(3, true, 3)]
        public void AimWinsBeforeDistanceAndChildrenAreDeduplicated(int count, bool focus, int center)
        {
            Center.Alive = count > 0;
            Body("Child", Center.Position, Center.transform);
            var b = count > 1 ? AddTarget(-2, 3) : null;
            var c = count > 2 ? AddTarget(3, 5) : null;
            Executor.Execute(Sparks(focus), Cast);
            Assert.AreEqual(3, Pool.ActiveCount);
            Assert.AreEqual(center, Assigned(Center));
            if (count == 0) Assert.AreEqual(3, Assigned(null));
            if (b) Assert.AreEqual(focus ? 0 : 1, Assigned(b));
            if (c) Assert.AreEqual(focus ? 0 : 1, Assigned(c));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void ReacquisitionPreservesGroups(bool focus, bool loseOne)
        {
            Executor.Execute(Sparks(focus), Cast);
            if (loseOne) Pool.GetComponentsInChildren<ProjectileDelivery>()[0].Cancel();
            Center.Alive = false;
            Pool.Step(.02f);
            var b = AddTarget(1, 7);
            var c = AddTarget(-3, 6);
            for (int i = 0; i < 6; i++) Pool.Step(.02f);
            int total = loseOne ? 2 : 3;
            Assert.AreEqual(focus ? total : total - 1, Assigned(b));
            Assert.AreEqual(focus ? 0 : 1, Assigned(c));
            Pool.CancelAll();
            Assert.Zero(Pool.VolleyCount);
        }

        [Test]
        public void EqualAnglesPreferNearestAndKeepExistingLock()
        {
            Pool.ObstacleMask = 0;
            var near = AddTarget(0, 5);
            Executor.Execute(Sparks(true), Cast);
            Assert.AreEqual(3, Assigned(near));
            var closer = AddTarget(0, 3);
            Pool.Step(.02f);
            Executor.Execute(Sparks(true), Cast);
            Assert.AreEqual(3, Assigned(near));
            Assert.AreEqual(3, Assigned(closer));
        }

        [UnityTest]
        public IEnumerator MovingTargetAndSingleHoming()
        {
            Executor.Execute(Sparks(count: 1), Cast);
            yield return Tick;
            Center.transform.position += Vector3.right * 1.4f;
            yield return Drain();
            Assert.AreEqual(1, Dummy.Hits);
        }

        [UnityTest]
        public IEnumerator WallOccludesTargetAndStopsVolley()
        {
            var wall = Body("Wall", Origin + Vector3.forward * 3);
            wall.transform.localScale = new Vector3(6, 3, 0.1f);
            Physics.SyncTransforms();
            Executor.Execute(Sparks(), Cast);
            Assert.AreEqual(3, Assigned(null));
            yield return Drain();
            Assert.Zero(Dummy.Hits);
        }

        [TestCase(2)]
        [TestCase(10)]
        public void SplitOnlyHasNoLock(int count)
        {
            Executor.Execute(Sparks(count: count, radius: 0), Cast);
            Assert.AreEqual(count, Assigned(null));
            Pool.CancelAll();
            Assert.Zero(Pool.VolleyCount);
        }

        [Test]
        public void InvalidHomingDoesNotReserveShots()
        {
            Assert.Throws<System.NotSupportedException>(() => Executor.Execute(Sparks(radius: -1), Cast));
            Assert.Zero(Pool.VolleyCount);
            Assert.Zero(Pool.ActiveCount);
        }
    }
}
