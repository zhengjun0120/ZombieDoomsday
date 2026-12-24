// @trace DR-29 DR-30 SYS-14 (debug HUD placeholder)
namespace ZombieDoomsday.DebugUI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using ZombieDoomsday.Core.Clock;
    using ZombieDoomsday.Core.Diagnostics;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Gameplay.Combat;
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
        [Tooltip("Optional HUD text config for the phase label and hints (built-in defaults when empty).")]
        [SerializeField] private HudTextConfigAsset textConfig;

        private IGameClock clock;
        private readonly List<EventSubscription> subscriptions = new List<EventSubscription>();
        private int lastDisplayedSecond = -1;
        private SessionPhase currentPhase;
        private bool currentPaused;
        private HudTextConfigAsset cachedTexts;
        private int cachedTextRevision = -1;

        private HudTextConfigAsset Texts => textConfig != null ? textConfig : HudTextConfigAsset.Default;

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
            HudTextConfigAsset texts = Texts;
            if (texts != cachedTexts || texts.Revision != cachedTextRevision)
            {
                cachedTexts = texts;
                cachedTextRevision = texts.Revision;
                RefreshPhase(currentPhase);
                RefreshHint(currentPaused);
            }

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
            currentPhase = phase;
            if (phaseText != null)
            {
                phaseText.text = HudTextConfigAsset.Fill(Texts.DebugPhaseFormat, HudTextConfigAsset.DefaultDebugPhaseFormat, phase);
            }
        }

        private void RefreshHint(bool isPaused)
        {
            currentPaused = isPaused;
            if (hintText != null)
            {
                HudTextConfigAsset texts = Texts;
                hintText.text = isPaused ? texts.DebugPausedHint : texts.DebugRunningHint;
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
