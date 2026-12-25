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
        [Tooltip("Shows the debug overlay (phase label / session timer / hint) in the bottom-left corner. Off by default to keep the in-game HUD clean.")]
        [SerializeField] private bool showDebugOverlay;

        private IGameClock clock;
        private readonly List<EventSubscription> subscriptions = new List<EventSubscription>();
        private int lastDisplayedSecond = -1;
        private SessionPhase currentPhase;
        private bool currentPaused;
        private bool overlayVisible;
        private HudTextConfigAsset cachedTexts;
        private int cachedTextRevision = -1;

        private HudTextConfigAsset Texts => textConfig != null ? textConfig : HudTextConfigAsset.Default;

        private void Awake()
        {
            overlayVisible = showDebugOverlay;
            if (!overlayVisible)
            {
                // The debug overlay (phase / timer / hint) is removed from the in-game HUD.
                Hide(phaseText);
                Hide(timeText);
                Hide(hintText);
                return;
            }

            // The combat HUD (UI v2) owns the top-left corner (health bar + ammo); keep the
            // debug overlay out of the way in the bottom-left corner.
            MoveToBottomLeft(phaseText, 20f, 16f, 20);
            MoveToBottomLeft(timeText, 20f, 42f, 20);
            MoveToBottomLeft(hintText, 20f, 68f, 16);
        }

        private static void Hide(Text text)
        {
            if (text != null)
            {
                text.gameObject.SetActive(false);
            }
        }

        private static void MoveToBottomLeft(Text text, float x, float y, int fontSize)
        {
            if (text == null)
            {
                return;
            }

            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(900f, 26f);
            text.fontSize = fontSize;
            text.alignment = TextAnchor.LowerLeft;
        }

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
            if (!overlayVisible)
            {
                return;
            }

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
