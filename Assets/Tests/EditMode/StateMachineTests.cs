// @trace DR-01 DR-08
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Session;

    public sealed class StateMachineTests
    {
        public enum TestState
        {
            A,
            B,
            C
        }

        private static StateMachine<TestState> BuildMachine()
        {
            return new StateMachine<TestState>(
                TestState.A,
                new[] { (TestState.A, TestState.B), (TestState.B, TestState.C), (TestState.C, TestState.A) });
        }

        [Test]
        public void LegalTransition_Succeeds_AndRaisesEvent()
        {
            var machine = BuildMachine();
            var raised = 0;
            machine.Transitioned += (from, to, reason) =>
            {
                raised++;
                Assert.AreEqual(TestState.A, from);
                Assert.AreEqual(TestState.B, to);
                Assert.AreEqual("unit", reason);
            };

            Assert.IsTrue(machine.TryTransition(TestState.B, "unit"));
            Assert.AreEqual(TestState.B, machine.Current);
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void IllegalTransition_Refused_NoEvent()
        {
            var machine = BuildMachine();
            var raised = 0;
            machine.Transitioned += (from, to, reason) => raised++;

            Assert.IsFalse(machine.TryTransition(TestState.C, "unit"));
            Assert.AreEqual(TestState.A, machine.Current);
            Assert.AreEqual(0, raised);
        }

        [Test]
        public void DuplicateTransitionInSameFrame_Refused()
        {
            var machine = BuildMachine();
            Assert.IsTrue(machine.TryTransition(TestState.B, "first"));
            Assert.IsFalse(machine.TryTransition(TestState.C, "second"));
            Assert.AreEqual(TestState.B, machine.Current);
        }

        [Test]
        public void BeginFrame_ResetsDuplicateGuard()
        {
            var machine = BuildMachine();
            Assert.IsTrue(machine.TryTransition(TestState.B, "first"));
            machine.BeginFrame();
            Assert.IsTrue(machine.TryTransition(TestState.C, "second"));
            Assert.AreEqual(TestState.C, machine.Current);
        }

        [Test]
        public void AllowSameFrame_BypassesDuplicateGuard()
        {
            var machine = BuildMachine();
            Assert.IsTrue(machine.TryTransition(TestState.B, "first"));
            Assert.IsTrue(machine.TryTransition(TestState.C, "second", allowSameFrame: true));
        }

        [Test]
        public void CanTransition_ReflectsRegisteredTable()
        {
            var machine = BuildMachine();
            Assert.IsTrue(machine.CanTransition(TestState.B));
            Assert.IsFalse(machine.CanTransition(TestState.C));
            Assert.IsTrue(machine.TryTransition(TestState.B, "go"));
            Assert.IsTrue(machine.CanTransition(TestState.C));
        }
    }
}
