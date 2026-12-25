// @trace DR-14 DR-15
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Input;
    using ZombieDoomsday.Session;

    public sealed class InputSnapshotGateTests
    {
        private static InputSnapshot Raw()
        {
            return new InputSnapshot(
                new Vector2(1f, 0f),
                new Vector3(5f, 5f, 0f),
                true,
                true,
                true,
                true,
                true,
                true,
                true);
        }

        [Test]
        public void Running_PassesRawSnapshotThrough()
        {
            var raw = Raw();
            var gated = InputSnapshotGate.Apply(raw, SessionPhase.Running);

            Assert.AreEqual(raw.Move, gated.Move);
            Assert.IsTrue(gated.FireHeld);
            Assert.IsTrue(gated.FirePressed);
            Assert.IsFalse(gated.ReloadPressed, "manual reload input was removed (auto reload)");
            Assert.IsTrue(gated.InteractHeld);
            Assert.IsTrue(gated.SwapPressed);
            Assert.IsTrue(gated.PausePressed);
            Assert.IsTrue(gated.NextRoundPressed, "Tab start-round press passes through while running");
        }

        [Test]
        public void Paused_ZeroesEverythingExceptPauseKey()
        {
            var gated = InputSnapshotGate.Apply(Raw(), SessionPhase.Paused);

            Assert.AreEqual(Vector2.zero, gated.Move);
            Assert.IsFalse(gated.FireHeld);
            Assert.IsFalse(gated.FirePressed);
            Assert.IsFalse(gated.ReloadPressed);
            Assert.IsFalse(gated.InteractPressed);
            Assert.IsFalse(gated.InteractHeld);
            Assert.IsFalse(gated.SwapPressed);
            Assert.IsFalse(gated.NextRoundPressed, "next-round key must be gated while paused");
            Assert.IsTrue(gated.PausePressed, "pause key must survive the gate");
        }

        [Test]
        public void Ended_ZeroesGameplayInput()
        {
            var gated = InputSnapshotGate.Apply(Raw(), SessionPhase.Ended);

            Assert.AreEqual(Vector2.zero, gated.Move);
            Assert.IsFalse(gated.FireHeld);
            Assert.IsFalse(gated.NextRoundPressed);
            Assert.AreEqual(Raw().AimWorld, gated.AimWorld, "aim point is inert data and may pass through");
        }
    }
}
