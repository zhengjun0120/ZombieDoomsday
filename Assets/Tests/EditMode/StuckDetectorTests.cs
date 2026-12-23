// @trace DR-56 FR-04-07 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Zombies;

    public sealed class StuckDetectorTests
    {
        [Test]
        public void SteadyMovement_NeverTriggers()
        {
            var detector = new StuckDetector(1f, 0.1f, 3);
            detector.Tick(Vector2.zero, 0f); // seed

            for (int i = 1; i <= 10; i++)
            {
                bool triggered = detector.Tick(new Vector2(i * 0.5f, 0f), 1f);
                Assert.IsFalse(triggered, "moving zombie must never be reported as stuck");
            }
        }

        [Test]
        public void NoMovement_TriggersAfterMaxStrikes()
        {
            var detector = new StuckDetector(1f, 0.1f, 3);
            detector.Tick(Vector2.zero, 1f); // seed

            Assert.IsFalse(detector.Tick(Vector2.zero, 1f));
            Assert.IsFalse(detector.Tick(Vector2.zero, 1f));
            Assert.IsTrue(detector.Tick(Vector2.zero, 1f), "third consecutive no-progress sample triggers recovery");
            Assert.AreEqual(0, detector.StrikeCount, "strike counter resets after triggering");
        }

        [Test]
        public void SmallJitter_BelowMinProgress_CountsAsStuck()
        {
            var detector = new StuckDetector(1f, 0.1f, 2);
            detector.Tick(Vector2.zero, 1f); // seed

            Assert.IsFalse(detector.Tick(new Vector2(0.05f, 0f), 1f));
            Assert.IsTrue(detector.Tick(new Vector2(0.08f, 0f), 1f));
        }

        [Test]
        public void MovementResetsStrikeCounter()
        {
            var detector = new StuckDetector(1f, 0.1f, 2);
            detector.Tick(Vector2.zero, 1f); // seed

            Assert.IsFalse(detector.Tick(Vector2.zero, 1f));          // strike 1
            Assert.IsFalse(detector.Tick(new Vector2(1f, 0f), 1f));    // progress resets
            Assert.IsFalse(detector.Tick(new Vector2(1f, 0f), 1f));    // strike 1 again
            Assert.IsTrue(detector.Tick(new Vector2(1f, 0f), 1f));     // strike 2 triggers
        }

        [Test]
        public void Reset_ClearsProgressState()
        {
            var detector = new StuckDetector(1f, 0.1f, 3);
            detector.Tick(Vector2.zero, 1f);
            detector.Tick(Vector2.zero, 1f);
            detector.Reset();

            Assert.IsFalse(detector.Tick(new Vector2(5f, 5f), 1f), "first tick after reset only seeds");
            Assert.AreEqual(0, detector.StrikeCount);
        }

        [Test]
        public void ZeroDeltaTime_DoesNotAdvanceTimer()
        {
            var detector = new StuckDetector(1f, 0.1f, 1);
            detector.Tick(Vector2.zero, 1f);

            for (int i = 0; i < 5; i++)
            {
                Assert.IsFalse(detector.Tick(Vector2.zero, 0f), "paused frames must not count as stuck");
            }
        }
    }
}
