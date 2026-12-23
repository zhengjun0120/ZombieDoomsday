// @trace DR-173 DR-174 DR-176 FR-12-03 FR-12-04 FR-12-06 SYS-12
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Drops;

    public sealed class TimedBuffsRuntimeTests
    {
        [Test]
        public void InitiallyInactive()
        {
            var buffs = new TimedBuffsRuntime();
            Assert.IsFalse(buffs.DoubleDamageActive);
            Assert.IsFalse(buffs.InfiniteAmmoActive);
            Assert.AreEqual(0f, buffs.DoubleDamageRemaining, 0.0001f);
            Assert.AreEqual(0f, buffs.InfiniteAmmoRemaining, 0.0001f);
        }

        [Test]
        public void ApplyDoubleDamage_Activates_AndRefreshDoesNotStack()
        {
            var buffs = new TimedBuffsRuntime();
            Assert.IsTrue(buffs.ApplyDoubleDamage(15f), "first application activates");
            Assert.IsTrue(buffs.DoubleDamageActive);
            Assert.AreEqual(15f, buffs.DoubleDamageRemaining, 0.0001f);

            buffs.Tick(5f);
            Assert.AreEqual(10f, buffs.DoubleDamageRemaining, 0.0001f);
            Assert.IsFalse(buffs.ApplyDoubleDamage(15f), "re-apply refreshes only");
            Assert.AreEqual(15f, buffs.DoubleDamageRemaining, 0.0001f, "timer refilled");
            Assert.IsTrue(buffs.DoubleDamageActive);
        }

        [Test]
        public void Tick_ExpiresExactlyOnce_AndClampsAtZero()
        {
            var buffs = new TimedBuffsRuntime();
            buffs.ApplyDoubleDamage(15f);
            Assert.AreEqual(TimedBuffExpiry.None, buffs.Tick(14.9f));
            Assert.AreEqual(TimedBuffExpiry.DoubleDamage, buffs.Tick(0.2f));
            Assert.IsFalse(buffs.DoubleDamageActive);
            Assert.AreEqual(0f, buffs.DoubleDamageRemaining, 0.0001f);
            Assert.AreEqual(TimedBuffExpiry.None, buffs.Tick(1f), "expiry reported only once");
        }

        [Test]
        public void Buffs_TickIndependently()
        {
            var buffs = new TimedBuffsRuntime();
            buffs.ApplyDoubleDamage(15f);
            buffs.ApplyInfiniteAmmo(20f);
            Assert.IsFalse(buffs.ApplyInfiniteAmmo(20f), "second apply refreshes only");

            Assert.AreEqual(TimedBuffExpiry.DoubleDamage, buffs.Tick(15.5f));
            Assert.IsFalse(buffs.DoubleDamageActive);
            Assert.IsTrue(buffs.InfiniteAmmoActive);
            Assert.AreEqual(4.5f, buffs.InfiniteAmmoRemaining, 0.0001f);

            Assert.AreEqual(TimedBuffExpiry.InfiniteAmmo, buffs.Tick(5f));
            Assert.IsFalse(buffs.InfiniteAmmoActive);
        }

        [Test]
        public void ZeroOrNegativeSeconds_DoesNotActivate()
        {
            var buffs = new TimedBuffsRuntime();
            Assert.IsFalse(buffs.ApplyDoubleDamage(0f));
            Assert.IsFalse(buffs.ApplyInfiniteAmmo(-1f));
            Assert.IsFalse(buffs.DoubleDamageActive);
            Assert.IsFalse(buffs.InfiniteAmmoActive);
        }

        [Test]
        public void Tick_WithZeroDeltaTime_DoesNothing()
        {
            var buffs = new TimedBuffsRuntime();
            buffs.ApplyInfiniteAmmo(5f);
            Assert.AreEqual(TimedBuffExpiry.None, buffs.Tick(0f));
            Assert.AreEqual(5f, buffs.InfiniteAmmoRemaining, 0.0001f);
        }
    }
}
