// @trace DR-01 DR-02 DR-03 DR-04 DR-05 DR-06 DR-07 DR-08 DR-32 SYS-01
namespace ZombieDoomsday.Session
{
    using System.Collections.Generic;
    using ZombieDoomsday.Config;
    using ZombieDoomsday.Core.Clock;
    using ZombieDoomsday.Core.Diagnostics;
    using ZombieDoomsday.Core.Events;

    /// <summary>
    /// Session lifecycle owner. All phase changes go through the explicit state machine;
    /// the clock is paused/resumed only from here. Publishes read-only events for HUD/tests.
    /// </summary>
    public sealed class GameSession
    {
        private readonly IEventBus bus;
        private readonly GameClock clock;
        private readonly SessionConfigAsset config;
        private readonly StateMachine<SessionPhase> machine;
        private readonly SessionRuntimeState state = new SessionRuntimeState();
        private readonly List<object> internalSubscriptions = new List<object>();

        public GameSession(IEventBus bus, GameClock clock, SessionConfigAsset config)
        {
            this.bus = bus;
            this.clock = clock;
            this.config = config;

            var transitions = new List<(SessionPhase, SessionPhase)>
            {
                (SessionPhase.Ready, SessionPhase.Running),
                (SessionPhase.Running, SessionPhase.Paused),
                (SessionPhase.Running, SessionPhase.Ended),
                (SessionPhase.Paused, SessionPhase.Running),
                (SessionPhase.Paused, SessionPhase.Ended),
                (SessionPhase.Ended, SessionPhase.Running)
            };
            if (config != null && config.AllowPauseDuringReady)
            {
                transitions.Add((SessionPhase.Ready, SessionPhase.Paused));
            }

            machine = new StateMachine<SessionPhase>(SessionPhase.Ready, transitions);
            machine.Transitioned += OnMachineTransitioned;
        }

        public SessionPhase CurrentPhase => machine.Current;
        public SessionRuntimeState State => state;
        public IGameClock Clock => clock;

        /// <summary>Cumulative across this app run; not part of per-session runtime state.</summary>
        public int RestartCount { get; private set; }

        /// <summary>Valid in Ready or Ended. From Ended the session is cleaned up first (restart).</summary>
        public SessionCommandResult StartSession()
        {
            if (CurrentPhase != SessionPhase.Ready && CurrentPhase != SessionPhase.Ended)
            {
                return SessionCommandResult.RefusedPhase;
            }

            if (CurrentPhase == SessionPhase.Ended)
            {
                Cleanup("restart");
            }

            // allowSameFrame: restart is a composite command (End + Start) within one frame.
            if (!machine.TryTransition(SessionPhase.Running, "start", allowSameFrame: true))
            {
                return SessionCommandResult.RefusedDuplicate;
            }

            clock.SetRunning(true);
            bus.Publish(new SessionStarted(clock.SessionTime));
            return SessionCommandResult.Executed;
        }

        /// <summary>Valid in Running (or Ready when the config allows pausing there).</summary>
        public SessionCommandResult PauseSession()
        {
            if (CurrentPhase != SessionPhase.Running && !(CurrentPhase == SessionPhase.Ready && AllowsPauseInReady))
            {
                return SessionCommandResult.RefusedPhase;
            }

            if (!machine.TryTransition(SessionPhase.Paused, "pause"))
            {
                return SessionCommandResult.RefusedDuplicate;
            }

            clock.SetRunning(false);
            bus.Publish(new SessionPauseChanged(true));
            return SessionCommandResult.Executed;
        }

        public SessionCommandResult ResumeSession()
        {
            if (CurrentPhase != SessionPhase.Paused)
            {
                return SessionCommandResult.RefusedPhase;
            }

            if (!machine.TryTransition(SessionPhase.Running, "resume"))
            {
                return SessionCommandResult.RefusedDuplicate;
            }

            clock.SetRunning(true);
            bus.Publish(new SessionPauseChanged(false));
            return SessionCommandResult.Executed;
        }

        /// <summary>Convenience entry for the pause key. Valid in Running and Paused.</summary>
        public SessionCommandResult TogglePause()
        {
            switch (CurrentPhase)
            {
                case SessionPhase.Running:
                    return PauseSession();
                case SessionPhase.Paused:
                    return ResumeSession();
                default:
                    return SessionCommandResult.RefusedPhase;
            }
        }

        public SessionCommandResult EndSession(string reason)
        {
            if (CurrentPhase != SessionPhase.Running && CurrentPhase != SessionPhase.Paused)
            {
                return SessionCommandResult.RefusedPhase;
            }

            if (!machine.TryTransition(SessionPhase.Ended, "end:" + reason))
            {
                return SessionCommandResult.RefusedDuplicate;
            }

            state.LastEndReason = reason;
            clock.SetRunning(false);
            bus.Publish(new SessionEnded(reason));
            return SessionCommandResult.Executed;
        }

        /// <summary>Full cleanup then a fresh start. Valid in Running, Paused and Ended.</summary>
        public SessionCommandResult RestartSession()
        {
            if (CurrentPhase == SessionPhase.Running || CurrentPhase == SessionPhase.Paused)
            {
                var endResult = EndSession("restart");
                if (endResult != SessionCommandResult.Executed)
                {
                    return endResult;
                }
            }
            else if (CurrentPhase != SessionPhase.Ended)
            {
                return SessionCommandResult.RefusedPhase;
            }

            RestartCount++;
            return StartSession();
        }

        /// <summary>Exit path used by the composition root on destroy; mirrors restart cleanup.</summary>
        public void Shutdown(string reason)
        {
            if (CurrentPhase == SessionPhase.Running || CurrentPhase == SessionPhase.Paused)
            {
                EndSession(reason);
            }

            Cleanup(reason);
        }

        /// <summary>Advances the frame guard. Called once per frame by the composition root.</summary>
        public void Tick()
        {
            machine.BeginFrame();
        }

        private bool AllowsPauseInReady => config != null && config.AllowPauseDuringReady;

        private void OnMachineTransitioned(SessionPhase from, SessionPhase to, string reason)
        {
            if (config == null || config.LogPhaseTransitions)
            {
                GameLog.Info(GameLog.Session, "phase " + from + " -> " + to + " (" + reason + ")");
            }

            bus.Publish(new SessionPhaseChanged(from, to, reason));
        }

        private void Cleanup(string reason)
        {
            clock.ResetForNewSession();
            state.Reset();
            internalSubscriptions.Clear();

            var report = new CleanupReport(clock.SessionTime, internalSubscriptions.Count);
            if (!report.IsClean)
            {
                GameLog.Error(GameLog.Cleanup, "cleanup residuals detected: sessionTime=" + report.SessionTime + " subscriptions=" + report.SessionInternalSubscriptions);
            }
            else
            {
                GameLog.Info(GameLog.Cleanup, "session cleaned (" + reason + "), residuals=0");
            }

            bus.Publish(new SessionCleanedUp(report));
        }
    }
}
