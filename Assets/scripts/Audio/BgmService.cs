// @trace DR-186 FR-17 SYS-14
namespace ZombieDoomsday.Audio
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Session;

    /// <summary>
    /// Background music driver on the session event bus: intermission plays the break loop,
    /// combat rounds play the fight loop, and a boss fight plays the boss loop until the boss
    /// is defeated (then it falls back to the current phase's track). Playback uses a Unity
    /// AudioSource via <see cref="BgmPlayer"/>; Wwise one-shot SFX stay on AudioService.
    /// </summary>
    public sealed class BgmService : IDisposable
    {
        private readonly AudioClip fightClip;
        private readonly AudioClip breakClip;
        private readonly AudioClip bossClip;
        private readonly BgmTrackSelector selector = new BgmTrackSelector();
        private readonly BgmPlayer player;
        private readonly List<EventSubscription> subscriptions = new List<EventSubscription>();

        public BgmTrackSelector Selector => selector;
        public BgmPlayer Player => player;

        public BgmService(IEventBus bus, GameObject host, AudioClip fightClip, AudioClip breakClip, AudioClip bossClip)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }

            this.fightClip = fightClip;
            this.breakClip = breakClip;
            this.bossClip = bossClip;

            // Unity audio needs one AudioListener in the scene; scenes without a camera
            // listener (or the Wwise bootstrap scene) get one on the composition host.
            if (UnityEngine.Object.FindObjectOfType<AudioListener>() == null)
            {
                host.AddComponent<AudioListener>();
            }

            var go = new GameObject("BgmPlayer");
            go.transform.SetParent(host.transform, false);
            player = go.AddComponent<BgmPlayer>();

            subscriptions.Add(bus.Subscribe<RoundStarted>(_ => Apply(selector.OnRoundStarted())));
            subscriptions.Add(bus.Subscribe<IntermissionStarted>(_ => Apply(selector.OnIntermissionStarted())));
            subscriptions.Add(bus.Subscribe<BossSpawned>(_ => Apply(selector.OnBossSpawned())));
            subscriptions.Add(bus.Subscribe<BossDefeated>(_ => Apply(selector.OnBossDefeated())));
            subscriptions.Add(bus.Subscribe<SessionCleanedUp>(_ => Apply(selector.OnSessionEnded())));
        }

        /// <summary>Clip mapped to a track (null = silence / missing clip).</summary>
        public AudioClip ClipFor(BgmTrack track)
        {
            switch (track)
            {
                case BgmTrack.Combat:
                    return fightClip;
                case BgmTrack.Intermission:
                    return breakClip;
                case BgmTrack.Boss:
                    return bossClip;
                default:
                    return null;
            }
        }

        private void Apply(BgmTrack track)
        {
            player.Play(ClipFor(track));
        }

        public void Dispose()
        {
            for (int i = 0; i < subscriptions.Count; i++)
            {
                subscriptions[i].Dispose();
            }

            subscriptions.Clear();
            if (player != null)
            {
                player.Stop();
                UnityEngine.Object.Destroy(player.gameObject);
            }
        }
    }
}
