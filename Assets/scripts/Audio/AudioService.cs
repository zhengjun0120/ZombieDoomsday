namespace ZombieDoomsday.Audio
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using UnityEngine;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Session;

    /// <summary>
    /// Subscribes to gameplay facts on the session event bus and plays the matching Wwise
    /// events. Rifle brass uses a separate emitter so its gain does not affect the shared host.
    /// </summary>
    public sealed class AudioService : IDisposable
    {
        private const string SoundBankName = "Main";
        // Fall time is independent of the weapon's firing interval.
        private const float BrassDropDelay = 0.45f;
        private const float RifleBrassGain = 0.708f; // -3 dB
        private const string RifleBrassEvent = "Play_Rifle_Shell_Drop";
        // Shotgun timing: the pump sample is 0.4605s and the base fire interval is 0.6667s,
        // so the pump starts 0.206s after the shot and finishes right as the cooldown ends.
        private const float ShotgunPumpSeconds = 0.4604535f;
        private const float ShotgunBaseFireInterval = 0.6666667f;
        private const float ShotgunShellDropDelay = 0.65f;
        private const float ShotgunReloadSoundSeconds = 0.4199f;
        // Wwise Sound "Pitch" RTPCs (cents): 0 = normal speed, +1200 = 2x speed.
        private const string ShotgunPumpPitchRtpc = "ShotgunPumpPitch";
        private const string ShotgunReloadPitchRtpc = "ShotgunReloadPitch";

        private readonly IEventBus bus;
        private readonly GameObject host;
        private readonly List<EventSubscription> subscriptions = new List<EventSubscription>();
        private AudioDelayRunner delayRunner;
        private GameObject rifleBrassEmitter;
        private int sessionVersion;
        private bool bankRequested;
        private uint reloadLoopPlayingId;
        private uint reloadEndPlayingId;
        private uint shotgunReloadPlayingId;

        public AudioService(IEventBus bus, GameObject host)
        {
            this.bus = bus ?? throw new ArgumentNullException(nameof(bus));
            this.host = host != null ? host : throw new ArgumentNullException(nameof(host));
            delayRunner = host.GetComponent<AudioDelayRunner>();
            if (delayRunner == null)
            {
                delayRunner = host.AddComponent<AudioDelayRunner>();
            }

            subscriptions.Add(bus.Subscribe<WeaponFired>(OnWeaponFired));
            subscriptions.Add(bus.Subscribe<WeaponSwitched>(_ => Post("Play_Weapon_Switch")));
            subscriptions.Add(bus.Subscribe<ZombieHit>(_ => Post("Play_Bullet_Hit")));
            subscriptions.Add(bus.Subscribe<ZombieKilled>(_ => Post("Play_Zombie_Kill")));
            subscriptions.Add(bus.Subscribe<AmmoRefilled>(_ => Post("Play_Ammo_Refill")));
            subscriptions.Add(bus.Subscribe<WeaponShellLoaded>(OnWeaponShellLoaded));
            subscriptions.Add(bus.Subscribe<WeaponReloadStarted>(OnWeaponReloadStarted));
            subscriptions.Add(bus.Subscribe<WeaponReloadEnding>(OnWeaponReloadEnding));
            subscriptions.Add(bus.Subscribe<WeaponReloadEnded>(OnWeaponReloadEnded));
            subscriptions.Add(bus.Subscribe<SessionCleanedUp>(_ =>
            {
                sessionVersion++;
                StopReloadAudio(60);
            }));
        }

        private void OnWeaponFired(WeaponFired evt)
        {
            if (IsPistol(evt.WeaponId, evt.DisplayName))
            {
                Post("Play_Pistol_Fire");
                delayRunner.StartCoroutine(DropBrass("Play_Pistol_Shell_Drop", sessionVersion));
            }
            else if (IsRifle(evt.WeaponId, evt.DisplayName))
            {
                Post("Play_Rifle_Fire");
                delayRunner.StartCoroutine(DropBrass(RifleBrassEvent, sessionVersion));
            }
            else if (IsShotgun(evt.WeaponId, evt.DisplayName))
            {
                Post("Play_Shotgun_Fire");

                float interval = evt.FireInterval > 0f ? evt.FireInterval : ShotgunBaseFireInterval;
                float pumpStart;
                float pumpRate;
                if (interval >= ShotgunPumpSeconds)
                {
                    pumpStart = interval - ShotgunPumpSeconds;
                    pumpRate = 1f;
                }
                else
                {
                    // Fire-rate buffs can shorten the cooldown below the pump sample length:
                    // start the pump at once and speed it up so it still finishes with the cooldown.
                    pumpStart = 0f;
                    pumpRate = ShotgunPumpSeconds / interval;
                }

                PostDelayedWithRate("Play_Shotgun_Pump", pumpStart, ShotgunPumpPitchRtpc, RateToPitchCents(pumpRate));

                // The spent hull drops 0.65s after firing (just before the 0.667s cooldown
                // ends); keep it pinned to the same point of the pump when the pump is sped up.
                float shellDropInPump = ShotgunShellDropDelay - (ShotgunBaseFireInterval - ShotgunPumpSeconds);
                float shellDropDelay = pumpStart + shellDropInPump / pumpRate;
                PostDelayed("Play_Shotgun_Shell_Drop", shellDropDelay);
            }
        }

        private IEnumerator DropBrass(string wwiseEvent, int shotSession)
        {
            // Cancel only the new casing sounds on restart, leaving the shotgun runner alone.
            yield return new WaitForSeconds(BrassDropDelay);
            if (shotSession == sessionVersion && host != null) Post(wwiseEvent);
        }

        private GameObject RifleBrassEmitter()
        {
            if (rifleBrassEmitter == null)
            {
                rifleBrassEmitter = new GameObject("MK18 brass");
                rifleBrassEmitter.transform.SetParent(host.transform, false);
                // A null listener applies the gain to all listeners of this emitter only.
                AkSoundEngine.SetGameObjectOutputBusVolume(rifleBrassEmitter, null, RifleBrassGain);
            }
            return rifleBrassEmitter;
        }

        private void OnWeaponShellLoaded(WeaponShellLoaded evt)
        {
            if (IsShotgun(evt.WeaponId, evt.DisplayName) && evt.ReloadContinues)
            {
                // One insert sound per shell; the sound is rate-matched to end exactly
                // when the next shell is seated.
                PostShotgunReload(evt.ShellSeconds);
            }
        }

        private void OnWeaponReloadStarted(WeaponReloadStarted evt)
        {
            StopReloadAudio(40);
            if (IsPistol(evt.WeaponId, evt.DisplayName))
            {
                Post("Play_Pistol_Reload_Start");
                reloadLoopPlayingId = Post("Play_Pistol_Reload_Loop");
            }
            else if (IsRifle(evt.WeaponId, evt.DisplayName))
            {
                Post("Play_Rifle_Reload_Start");
                reloadLoopPlayingId = Post("Play_Rifle_Reload_Loop");
            }
            else if (IsShotgun(evt.WeaponId, evt.DisplayName))
            {
                PostShotgunReload(evt.ShellSeconds);
            }
        }

        private void PostShotgunReload(float shellSeconds)
        {
            float rate = 1f;
            if (shellSeconds > 0.0001f)
            {
                rate = ShotgunReloadSoundSeconds / shellSeconds;
                if (rate < 0.1f)
                {
                    rate = 0.1f;
                }
                else if (rate > 4f)
                {
                    rate = 4f;
                }
            }

            ApplyRtpc(ShotgunReloadPitchRtpc, RateToPitchCents(rate));
            shotgunReloadPlayingId = Post("Play_Shotgun_Reload");
        }

        /// <summary>Converts a playback-speed multiplier into Wwise Pitch cents (1x = 0, 2x = 1200).</summary>
        private static float RateToPitchCents(float rate)
        {
            if (rate <= 0f || Math.Abs(rate - 1f) < 0.0001f)
            {
                return 0f;
            }

            float cents = (float)(Math.Log(rate) / Math.Log(2.0)) * 1200f;
            if (cents < -2400f)
            {
                cents = -2400f;
            }
            else if (cents > 2400f)
            {
                cents = 2400f;
            }

            return cents;
        }

        private void OnWeaponReloadEnding(WeaponReloadEnding evt)
        {
            StopReloadLoop(60);
            StopReloadEnd(0);
            if (IsPistol(evt.WeaponId, evt.DisplayName))
            {
                reloadEndPlayingId = Post("Play_Pistol_Reload_End");
            }
            else if (IsRifle(evt.WeaponId, evt.DisplayName))
            {
                reloadEndPlayingId = Post("Play_Rifle_Reload_End");
            }
        }

        private void OnWeaponReloadEnded(WeaponReloadEnded evt)
        {
            StopReloadLoop(60);
            if (IsShotgun(evt.WeaponId, evt.DisplayName))
            {
                if (!evt.Completed)
                {
                    // Firing interrupts the shell reload; cut the half-played insert sound
                    // so it does not bleed into the shot.
                    StopShotgunReload(30);
                }
                else
                {
                    shotgunReloadPlayingId = 0;
                }

                return;
            }

            if (!evt.Completed)
            {
                StopReloadEnd(60);
            }
        }

        private void StopReloadAudio(int fadeMs)
        {
            StopReloadLoop(fadeMs);
            StopReloadEnd(fadeMs);
            StopShotgunReload(fadeMs);
        }

        private void StopShotgunReload(int fadeMs)
        {
            if (shotgunReloadPlayingId != 0 && AkSoundEngine.IsInitialized())
            {
                if (fadeMs > 0)
                {
                    AkSoundEngine.StopPlayingID(shotgunReloadPlayingId, fadeMs);
                }
                else
                {
                    AkSoundEngine.StopPlayingID(shotgunReloadPlayingId);
                }
            }

            shotgunReloadPlayingId = 0;
        }

        private void StopReloadEnd(int fadeMs)
        {
            if (reloadEndPlayingId != 0 && AkSoundEngine.IsInitialized())
            {
                if (fadeMs > 0)
                {
                    AkSoundEngine.StopPlayingID(reloadEndPlayingId, fadeMs);
                }
                else
                {
                    AkSoundEngine.StopPlayingID(reloadEndPlayingId);
                }
            }

            reloadEndPlayingId = 0;
        }

        private void StopReloadLoop(int fadeMs)
        {
            if (reloadLoopPlayingId != 0 && AkSoundEngine.IsInitialized())
            {
                if (fadeMs > 0)
                {
                    AkSoundEngine.StopPlayingID(reloadLoopPlayingId, fadeMs);
                }
                else
                {
                    AkSoundEngine.StopPlayingID(reloadLoopPlayingId);
                }
            }

            reloadLoopPlayingId = 0;
        }

        private static bool IsPistol(string weaponId, string displayName)
        {
            return Contains(weaponId, "pistol") || Contains(displayName, "pistol") || Contains(displayName, "手枪");
        }

        private static bool IsRifle(string weaponId, string displayName)
        {
            return Contains(weaponId, "rifle") || Contains(displayName, "rifle") || Contains(displayName, "步枪");
        }

        private static bool IsShotgun(string weaponId, string displayName)
        {
            return Contains(weaponId, "shotgun") || Contains(displayName, "shotgun") || Contains(displayName, "霰弹");
        }

        private static bool Contains(string value, string token)
        {
            return !string.IsNullOrEmpty(value) && value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private uint Post(string wwiseEvent)
        {
            if (!AkSoundEngine.IsInitialized())
            {
                return 0;
            }

            EnsureBankLoaded();
            return AkSoundEngine.PostEvent(wwiseEvent, wwiseEvent == RifleBrassEvent ? RifleBrassEmitter() : host);
        }

        private void EnsureBankLoaded()
        {
            if (!bankRequested)
            {
                bankRequested = true;
                AkBankManager.LoadBank(SoundBankName, false, false);
            }
        }

        private void ApplyRtpc(string rtpcName, float value)
        {
            if (!AkSoundEngine.IsInitialized())
            {
                return;
            }

            EnsureBankLoaded();
            AkSoundEngine.SetRTPCValue(rtpcName, value, host);
        }

        private void PostDelayed(string wwiseEvent, float delaySeconds)
        {
            if (delayRunner != null)
            {
                delayRunner.PostAfter(delaySeconds, wwiseEvent, host);
            }
        }

        private void PostDelayedWithRate(string wwiseEvent, float delaySeconds, string rtpcName, float rtpcValue)
        {
            if (delayRunner != null)
            {
                delayRunner.PostAfter(delaySeconds, wwiseEvent, host, rtpcName, rtpcValue);
            }
        }

        public void Dispose()
        {
            StopReloadAudio(0);
            if (rifleBrassEmitter != null) UnityEngine.Object.Destroy(rifleBrassEmitter);
            if (delayRunner != null)
            {
                UnityEngine.Object.Destroy(delayRunner);
                delayRunner = null;
            }

            for (int i = 0; i < subscriptions.Count; i++)
            {
                subscriptions[i].Dispose();
            }

            subscriptions.Clear();
        }
    }
}
