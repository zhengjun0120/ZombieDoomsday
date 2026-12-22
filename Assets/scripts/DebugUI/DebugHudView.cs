// @trace DR-29 DR-30 SYS-14 (debug HUD placeholder)
namespace ZombieDoomsday.DebugUI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using ZombieDoomsday.Core.Clock;
    using ZombieDoomsday.Core.Diagnostics;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Session;

    /// <summary>
    /// Minimal acceptance HUD. Refreshes on events; the time label only rebuilds its
    /// string when the displayed second changes (RL-04). This file is the ONLY place in
    /// the skeleton allowed to reference UnityEngine.UI.
    /// </summary>
    public sealed class DebugHudView : MonoBehaviour
    {
        [SerializeField] private Text phaseText;
        [SerializeField] private Text timeText;
        [SerializeField] private Text hintText;

        private IGameClock clock;
        private readonly List<EventSubscription> subscriptions = new List<EventSubscription>();
        private int lastDisplayedSecond = -1;

        public void Bind(IEventBus bus, GameSession session, IGameClock clock)
        {
            this.clock = clock;
            subscriptions.Add(bus.Subscribe<SessionPhaseChanged>(e => RefreshPhase(e.To)));
            subscriptions.Add(bus.Subscribe<SessionPauseChanged>(e => RefreshHint(e.IsPaused)));
            subscriptions.Add(bus.Subscribe<SessionCleanedUp>(e => GameLog.Info(Core.Diagnostics.GameLog.Cleanup, "hud observed cleanup, clean=" + e.Report.IsClean)));

            RefreshPhase(session.CurrentPhase);
            RefreshHint(false);
            lastDisplayedSecond = -1;
        }

        private void Update()
        {
            if (clock == null || timeText == null)
            {
                return;
            }

            int second = Mathf.FloorToInt(clock.SessionTime);
            if (second != lastDisplayedSecond)
            {
                lastDisplayedSecond = second;
                timeText.text = FormatTime(second);
            }
        }

        private void OnDisable()
        {
            foreach (var subscription in subscriptions)
            {
                subscription.Dispose();
            }

            subscriptions.Clear();
        }

        private void RefreshPhase(SessionPhase phase)
        {
            if (phaseText != null)
            {
                phaseText.text = "Phase: " + phase;
            }
        }

        private void RefreshHint(bool isPaused)
        {
            if (hintText != null)
            {
                hintText.text = isPaused
                    ? "[Esc] Resume   [Ctrl+R] Restart"
                    : "[Esc] Pause   [Ctrl+R] Restart";
            }
        }

        private static string FormatTime(int totalSeconds)
        {
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return minutes.ToString("00") + ":" + seconds.ToString("00");
        }
    }
}
