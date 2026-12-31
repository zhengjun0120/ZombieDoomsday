namespace ZombieDoomsday.Audio
{
    using System.Collections.Generic;
    using UnityEngine;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Drops;
    using ZombieDoomsday.Session;

    internal enum Cue
    {
        Step1, Step2, Step3, Hurt, Death, Growl, AcidSpit, Roar, Dash, Spit, Charge, Warn, Blast,
        Buy, Denied, Door, Repair, Break, Pickup, Upgrade, Chest, RoundStart, RoundClear
    }

    // Scene-owned, separate from the Wwise weapon bank. One voice per cue caps overlapping sounds.
    internal sealed class CombatSounds
    {
        private const float Stride = 0.9f; // Three animation frames at base speed.
        private readonly AudioSource[] voices;
        private readonly float[] nextPlay;
        private Vector2 previousPosition;
        private float distance;
        private bool tracking;
        private int step;
        private float scanIn;
        private ZombieView charging;
        private ZombieView warning;

        internal CombatSounds(Transform parent, IEventBus bus, List<EventSubscription> subscriptions)
        {
            var host = new GameObject("Combat sounds");
            host.transform.SetParent(parent, false);
            var cues = (Cue[])System.Enum.GetValues(typeof(Cue));
            voices = new AudioSource[cues.Length];
            nextPlay = new float[cues.Length];
            foreach (Cue cue in cues)
            {
                AudioSource source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.volume = 1f;
                source.clip = Resources.Load<AudioClip>("GameplaySfx/" + cue);
                voices[(int)cue] = source;
            }

            subscriptions.Add(bus.Subscribe<PlayerDamaged>(e => { if (e.Health > 0f) Play(Cue.Hurt); }));
            subscriptions.Add(bus.Subscribe<PlayerDied>(_ => { Reset(); Play(Cue.Death); }));
            subscriptions.Add(bus.Subscribe<RoundStarted>(_ => Play(Cue.RoundStart)));
            subscriptions.Add(bus.Subscribe<RoundCleared>(_ => Play(Cue.RoundClear)));
            subscriptions.Add(bus.Subscribe<BossSpawned>(_ => Play(Cue.Roar)));
            subscriptions.Add(bus.Subscribe<DoorOpened>(_ => Play(Cue.Door)));
            subscriptions.Add(bus.Subscribe<DropPickedUp>(e => { if (e.Kind != DropKind.AmmoRefill) Play(Cue.Pickup); }));
            subscriptions.Add(bus.Subscribe<WeaponUpgraded>(e => { if (!e.FromMysteryBox) Play(Cue.Upgrade); }));
            subscriptions.Add(bus.Subscribe<MysteryBoxOpened>(_ => Play(Cue.Chest)));
            subscriptions.Add(bus.Subscribe<SessionCleanedUp>(_ => Reset()));
            subscriptions.Add(bus.Subscribe<SessionPauseChanged>(e =>
            {
                foreach (var source in voices)
                {
                    if (e.IsPaused) source.Pause();
                    else source.UnPause();
                }
            }));
        }

        internal void Play(Cue cue, float cooldown = 0.12f, float pitch = 1f)
        {
            int i = (int)cue;
            AudioSource source = voices[i];
            if (source == null || source.clip == null || Time.time < nextPlay[i]) return;
            nextPlay[i] = Time.time + cooldown;
            source.pitch = pitch;
            source.Play();
        }

        internal void Tick(float dt, Vector2 player, bool moving, IReadOnlyList<ZombieView> zombies)
        {
            float travel = Vector2.Distance(player, previousPosition);
            previousPosition = player;
            // Ignore spawn/teleport jumps and movement input against a wall.
            if (!moving || !tracking || travel > 2f) distance = Stride * 0.6f;
            else distance += travel;
            tracking = moving;
            if (distance >= Stride)
            {
                distance %= Stride;
                Play((Cue)((int)Cue.Step1 + step));
                step = (step + 1) % 3;
            }

            scanIn -= dt;
            if (scanIn > 0f) return;
            scanIn = 0.15f;
            bool nearby = false;
            ZombieView closest = null;
            float danger = float.MaxValue;
            for (int i = 0; i < zombies.Count; i++)
            {
                ZombieView zombie = zombies[i];
                if (zombie == null || !zombie.IsAlive || zombie.IsBoss) continue;
                float sqr = (zombie.Position - player).sqrMagnitude;
                if (!zombie.IsExploder)
                {
                    nearby |= sqr < 36f;
                    continue;
                }
                float range = zombie.ExplosionRadius + 1f;
                if (sqr < range * range && sqr < danger)
                {
                    closest = zombie;
                    danger = sqr;
                }
            }
            if (closest != null)
            {
                warning = closest;
                bool close = danger < closest.ExplosionRadius * closest.ExplosionRadius;
                Play(Cue.Warn, close ? 1.25f : 2.5f, close ? 1.15f : 0.9f);
            }
            else
            {
                if (warning != null) StopWarning();
                if (nearby) Play(Cue.Growl, 6f);
            }
        }

        internal void Charge(ZombieView boss, float duration)
        {
            if (voices[(int)Cue.Charge].clip == null) return;
            charging = boss;
            Play(Cue.Charge, 0f, voices[(int)Cue.Charge].clip.length / Mathf.Max(0.1f, duration));
        }

        internal void Silence(ZombieView zombie)
        {
            if (warning == zombie) StopWarning();
            if (charging != zombie) return;
            charging = null;
            var source = voices[(int)Cue.Charge];
            if (source != null) source.Stop();
        }

        private void StopWarning()
        {
            warning = null;
            var source = voices[(int)Cue.Warn];
            if (source != null) source.Stop();
        }

        private void Reset()
        {
            foreach (var source in voices)
                if (source != null) source.Stop();
            System.Array.Clear(nextPlay, 0, nextPlay.Length);
            warning = charging = null;
            tracking = false;
            distance = scanIn = 0f;
            step = 0;
        }
    }
}
