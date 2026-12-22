// @trace DR-01 DR-02 DR-03 DR-04 DR-05 DR-06 DR-07 DR-08 DR-32
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Core.Clock;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Session;

    public sealed class GameSessionTests
    {
        private EventBus bus;
        private FakeTimeSource time;
        private GameClock clock;
        private GameSession session;

        [SetUp]
        public void SetUp()
        {
            bus = new EventBus();
            time = new FakeTimeSource();
            clock = new GameClock(time);
            session = new GameSession(bus, clock, null);
        }

        private void TickFrame(float delta)
        {
            session.Tick();
            time.Advance(delta);
            clock.Tick();
        }

        [Test]
        public void Start_FromReady_EntersRunning_AndStartsClock()
        {
            Assert.AreEqual(SessionPhase.Ready, session.CurrentPhase);

            Assert.AreEqual(SessionCommandResult.Executed, session.StartSession());
            Assert.AreEqual(SessionPhase.Running, session.CurrentPhase);
            Assert.IsFalse(clock.IsPaused);

            TickFrame(1f);
            Assert.AreEqual(1f, clock.SessionTime, 0.0001f);
        }

        [Test]
        public void Pause_And_Resume_ChangeClockAndPhase()
        {
            session.StartSession();
            TickFrame(1f);

            Assert.AreEqual(SessionCommandResult.Executed, session.PauseSession());
            Assert.AreEqual(SessionPhase.Paused, session.CurrentPhase);
            Assert.AreEqual(0f, time.TimeScale);

            TickFrame(1f);
            Assert.AreEqual(1f, clock.SessionTime, 0.0001f, "session time must not advance while paused");

            Assert.AreEqual(SessionCommandResult.Executed, session.ResumeSession());
            Assert.AreEqual(SessionPhase.Running, session.CurrentPhase);
            Assert.AreEqual(1f, time.TimeScale);
        }

        [Test]
        public void DuplicatePauseRequest_InSameFrame_Refused()
        {
            session.StartSession();
            session.Tick();

            Assert.AreEqual(SessionCommandResult.Executed, session.TogglePause());
            // No session.Tick() in between: same frame.
            Assert.AreEqual(SessionCommandResult.RefusedDuplicate, session.TogglePause());
            Assert.AreEqual(SessionPhase.Paused, session.CurrentPhase);
        }

        [Test]
        public void BeginFrame_AllowsNextCommandAfterTick()
        {
            session.StartSession();
            session.Tick();
            Assert.AreEqual(SessionCommandResult.Executed, session.PauseSession(), "first command of a frame must be accepted");

            session.Tick();
            Assert.AreEqual(SessionCommandResult.Executed, session.TogglePause(), "after BeginFrame the resume must be allowed");
        }

        [Test]
        public void End_FromReady_Refused()
        {
            Assert.AreEqual(SessionCommandResult.RefusedPhase, session.EndSession("test"));
            Assert.AreEqual(SessionPhase.Ready, session.CurrentPhase);
        }

        [Test]
        public void Restart_FromRunning_CleansAndStartsFresh()
        {
            session.StartSession();
            TickFrame(3f);
            Assert.Greater(clock.SessionTime, 0f);

            Assert.AreEqual(SessionCommandResult.Executed, session.RestartSession());
            Assert.AreEqual(SessionPhase.Running, session.CurrentPhase);
            Assert.AreEqual(0f, clock.SessionTime, 0.0001f, "restart must reset session time");
            Assert.AreEqual(1, session.RestartCount);
            Assert.AreEqual(1f, time.TimeScale);
        }

        [Test]
        public void Restart_FromPaused_IsAllowed()
        {
            session.StartSession();
            session.Tick();
            session.PauseSession();
            session.Tick();

            Assert.AreEqual(SessionCommandResult.Executed, session.RestartSession());
            Assert.AreEqual(SessionPhase.Running, session.CurrentPhase);
            Assert.AreEqual(1f, time.TimeScale);
        }

        [Test]
        public void Restart_FromEnded_IsAllowed()
        {
            session.StartSession();
            session.Tick();
            session.EndSession("test");

            Assert.AreEqual(SessionCommandResult.Executed, session.RestartSession());
            Assert.AreEqual(SessionPhase.Running, session.CurrentPhase);
        }

        [Test]
        public void Start_FromRunning_Refused()
        {
            session.StartSession();
            Assert.AreEqual(SessionCommandResult.RefusedPhase, session.StartSession());
        }

        [Test]
        public void PhaseChanges_PublishEvents()
        {
            var started = 0;
            var phaseChanges = 0;
            var ended = 0;
            var cleaned = 0;
            bus.Subscribe<SessionStarted>(e => started++);
            bus.Subscribe<SessionPhaseChanged>(e => phaseChanges++);
            bus.Subscribe<SessionEnded>(e => ended++);
            bus.Subscribe<SessionCleanedUp>(e => cleaned++);

            session.StartSession();
            session.Tick();
            session.PauseSession();
            session.Tick();
            session.ResumeSession();
            session.Tick();
            session.EndSession("test");

            Assert.AreEqual(1, started);
            Assert.AreEqual(4, phaseChanges, "start, pause, resume, end");
            Assert.AreEqual(1, ended);
            Assert.AreEqual(0, cleaned, "plain end does not clean up; cleanup happens on restart/exit");
        }

        [Test]
        public void Restart_PublishesCleanedUp()
        {
            var cleaned = 0;
            bus.Subscribe<SessionCleanedUp>(e => cleaned++);

            session.StartSession();
            TickFrame(2f);
            session.RestartSession();

            Assert.AreEqual(1, cleaned, "restart must publish exactly one SessionCleanedUp");
        }

        [Test]
        public void CleanupReport_IsCleanAfterRestart()
        {
            CleanupReport? report = null;
            bus.Subscribe<SessionCleanedUp>(e => report = e.Report);

            session.StartSession();
            TickFrame(2f);
            session.RestartSession();

            Assert.IsTrue(report.HasValue, "restart must publish SessionCleanedUp");
            Assert.IsTrue(report.Value.IsClean, "residual counts must all be zero after cleanup");
        }

        [Test]
        public void Shutdown_CleansUp_AndEnds()
        {
            session.StartSession();
            TickFrame(1f);

            session.Shutdown("exit");
            Assert.AreEqual(SessionPhase.Ended, session.CurrentPhase);
            Assert.AreEqual(0f, clock.SessionTime, 0.0001f);
            Assert.AreEqual(0f, time.TimeScale);
        }
    }
}
