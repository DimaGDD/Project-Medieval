using System.Collections;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public sealed class BurnDamageTests : FireSparksFixture
    {
        [UnityTest]
        public IEnumerator FireSparksDeliverExactly108()
        {
            float direct = 0, ticks = 0;
            Dummy.OnHit += (hit, _) =>
            {
                Assert.AreSame(Caster, hit.Source);
                if ((hit.Tags & MagicTag.Projectile) != 0) direct += hit.BaseAmount;
                else ticks += hit.BaseAmount;
            };
            Executor.Execute(Sparks(true, true, burn: Burn), Cast);
            yield return Drain();
            Assert.AreEqual(72, direct);
            Assert.AreEqual(3, Status.GetStacks(Burn));
            for (int i = 0; i < 6; i++) Status.Tick(0.5f);
            Assert.AreEqual(36, ticks);
            Assert.AreEqual(108, direct + ticks);
            Assert.AreEqual(9, Dummy.Hits);
            Assert.IsFalse(Status.HasStatus(Burn));
        }

        [Test]
        public void FourthHitRefreshesDurationWithoutResettingTick()
        {
            Status.ApplyStatus(Burn, Caster, 3);
            Status.Tick(.4f);
            Status.ApplyStatus(Burn, Caster);
            Assert.AreEqual(3, Status.ActiveStatuses[0].RemainingTime);
            Assert.AreEqual(3, Status.GetStacks(Burn));
            Status.Tick(.11f);
            Assert.AreEqual(1, Dummy.Hits);
            Assert.AreEqual(6, Dummy.Last.BaseAmount);
        }

        [TestCase(0.1f)]
        [TestCase(0.17f)]
        [TestCase(5f)]
        public void LargeOrFractionalStepsStopAtSixTicks(float dt)
        {
            Status.ApplyStatus(Burn, Caster);
            for (int i = 0; i < 50 && Status.HasStatus(Burn); i++) Status.Tick(dt);
            Assert.AreEqual(6, Dummy.Hits);
            Assert.AreEqual(2, Dummy.Last.BaseAmount);
            Assert.IsFalse(Status.HasStatus(Burn));
        }

        [Test]
        public void LethalBurnStopsCatchUp()
        {
            Status.ApplyStatus(Burn, Caster);
            Dummy.Result = new DamageResult { FinalDamage = 2, Killed = true };
            Status.Tick(4);
            Assert.AreEqual(1, Dummy.Hits);
            Assert.IsFalse(Center.Available);
            Assert.IsFalse(Status.HasStatus(Burn));
        }
    }
}
