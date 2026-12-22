// @trace DR-10 DR-11 DR-12 DR-13
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Core.Clock;

    public sealed class GameClockTests
    {
        private FakeTimeSource source;
        private GameClock clock;

        [SetUp]
        public void SetUp()
        {
            source = new FakeTimeSource();
            clock = new GameClock(source);
        }

        [Test]
        public void Running_AccumulatesSessionTime()
        {
            clock.SetRunning(true);
            for (int i = 0; i < 3; i++)
            {
                source.Advance(0.1f);
                clock.Tick();
            }

            Assert.AreEqual(0.3f, clock.SessionTime, 0.0001f);
            Assert.IsFalse(clock.IsPaused);
        }

        [Test]
        public void Pause_WritesZeroTimeScale_AndFreezesSessionTime()
        {
            clock.SetRunning(true);
            source.Advance(0.1f);
            clock.Tick();
            var beforePause = clock.SessionTime;

            clock.SetRunning(false);
            Assert.AreEqual(0f, source.TimeScale);
            Assert.IsTrue(clock.IsPaused);

            source.Advance(0.5f);
            clock.Tick();
            Assert.AreEqual(beforePause, clock.SessionTime, 0.0001f, "session time must freeze while paused");
            Assert.AreEqual(0f, clock.DeltaTime, "game delta must be zero while paused");
            Assert.AreEqual(0.5f, clock.UnscaledDeltaTime, 0.0001f, "real time must keep flowing for presentation");
        }

        [Test]
        public void Resume_RestoresTimeScale()
        {
            clock.SetRunning(true);
            clock.SetRunning(false);
            clock.SetRunning(true);
            Assert.AreEqual(1f, source.TimeScale);
        }

        [Test]
        public void ResetForNewSession_ZeroesSessionTime()
        {
            clock.SetRunning(true);
            source.Advance(2f);
            clock.Tick();
            Assert.Greater(clock.SessionTime, 0f);

            clock.ResetForNewSession();
            Assert.AreEqual(0f, clock.SessionTime);
        }

        [Test]
        public void TickWhileNotRunning_DoesNotAccumulate()
        {
            source.Advance(0.2f);
            clock.Tick();
            Assert.AreEqual(0f, clock.SessionTime);
        }
}
}
